using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Exiled.API.Features;
using Exiled.API.Features.Toys;
using Exiled.Events.EventArgs.Server;
using MEC;
using UnityEngine;
using VoiceChat.Playbacks;

namespace ArcaneStrike.API.Audio
{
    /// <summary>
    /// Loads music files and streams them to EXILED speaker toys.
    /// Speaker and playback operations must be called on the server's Unity main thread;
    /// preload and asynchronous playback move only file reading and decoding to worker threads.
    /// </summary>
    public static class AudioManager
    {
        /// <summary>
        /// The sample rate required by SCP:SL's voice codec.
        /// </summary>
        public const int SampleRate = 48000;

        /// <summary>
        /// The number of mono samples in one ten-millisecond Opus packet.
        /// </summary>
        public const int FrameSamples = 480;

        private const long MaximumCachedPcmBytes = 256L * 1024L * 1024L;

        private static readonly Dictionary<Guid, AudioPlayback> Playbacks = new Dictionary<Guid, AudioPlayback>();
        private static readonly HashSet<byte> ControllerIds = new HashSet<byte>();
        private static readonly Dictionary<Guid, PendingPlaybackRequest> PendingPlaybackRequests =
            new Dictionary<Guid, PendingPlaybackRequest>();
        private static readonly Dictionary<string, PreloadNotification> PreloadNotifications =
            new Dictionary<string, PreloadNotification>(StringComparer.OrdinalIgnoreCase);

        private static readonly object LoadSync = new object();
        private static readonly object LifecycleSync = new object();
        private static readonly Dictionary<string, DecodedAudio> AudioCache =
            new Dictionary<string, DecodedAudio>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, Task<DecodedAudio>> PendingLoads =
            new Dictionary<string, Task<DecodedAudio>>(StringComparer.OrdinalIgnoreCase);

        private static CancellationTokenSource decodeCancellation;
        private static CoroutineHandle preloadMonitorHandle;
        private static bool preloadMonitorRunning;
        private static bool isInitialized;
        private static long cachedPcmBytes;
        private static int decodeGeneration;
        private static int mainThreadId;
        private static int playbackGeneration;

        /// <summary>
        /// Gets the directory used to resolve relative audio paths.
        /// </summary>
        public static string AudioDirectory
        {
            get { return Path.Combine(Paths.Exiled, "Audio", "ArcaneStrike"); }
        }

        /// <summary>
        /// Gets a snapshot of all active playbacks.
        /// </summary>
        public static IReadOnlyCollection<AudioPlayback> ActivePlaybacks
        {
            get
            {
                EnsureMainThread();
                return Playbacks.Values.ToArray();
            }
        }

        /// <summary>
        /// Creates the default audio directory and registers lifecycle handlers.
        /// Call this method on the Unity main thread.
        /// </summary>
        public static void Initialize()
        {
            EnsureMainThread();
            lock (LifecycleSync)
            {
                if (isInitialized)
                {
                    EnsureMainThread();
                    return;
                }

                Directory.CreateDirectory(AudioDirectory);
                mainThreadId = Thread.CurrentThread.ManagedThreadId;

                lock (LoadSync)
                {
                    decodeGeneration++;
                    decodeCancellation = new CancellationTokenSource();
                }

                Exiled.Events.Handlers.Server.RoundEnded += OnRoundEnded;
                Exiled.Events.Handlers.Server.RestartingRound += OnRestartingRound;
                isInitialized = true;
            }
        }

        /// <summary>
        /// Stops playback, cancels pending work, clears decoded audio, and unregisters lifecycle handlers.
        /// </summary>
        public static void Shutdown()
        {
            EnsureMainThread();
            lock (LifecycleSync)
            {
                if (isInitialized)
                {
                    Exiled.Events.Handlers.Server.RoundEnded -= OnRoundEnded;
                    Exiled.Events.Handlers.Server.RestartingRound -= OnRestartingRound;
                    isInitialized = false;
                }

                StopPreloadMonitor();
                StopAll();

                CancellationTokenSource cancellation;
                lock (LoadSync)
                {
                    decodeGeneration++;
                    cancellation = decodeCancellation;
                    decodeCancellation = null;
                    PendingLoads.Clear();
                    AudioCache.Clear();
                    cachedPcmBytes = 0L;
                }

                if (cancellation != null)
                {
                    cancellation.Cancel();
                    cancellation.Dispose();
                }

                mainThreadId = 0;
            }
        }

        /// <summary>
        /// Starts loading and decoding an audio file on a worker thread.
        /// Completion and failures are reported through EXILED's log on the main thread.
        /// </summary>
        /// <param name="path">An absolute path, or a path relative to <see cref="AudioDirectory"/>.</param>
        public static void Preload(string path)
        {
            EnsureMainThread();
            string fullPath = path;

            try
            {
                ValidatePath(path);
                Initialize();
                fullPath = ResolvePath(path);
                Task<DecodedAudio> loadTask = GetOrStartDecode(fullPath);

                if (loadTask.IsCompleted)
                {
                    ReportPreloadResult(fullPath, loadTask);
                    return;
                }

                PreloadNotifications[fullPath] = new PreloadNotification(fullPath, loadTask);
                EnsurePreloadMonitor();
            }
            catch (Exception exception)
            {
                Log.Error(string.Format("[ArcaneStrike.Audio] Could not preload '{0}': {1}", fullPath, exception));
            }
        }

        /// <summary>
        /// Loads and decodes an audio file on a worker thread and caches the result.
        /// Multiple calls for the same resolved path share one decode operation.
        /// </summary>
        /// <param name="path">An absolute path, or a path relative to <see cref="AudioDirectory"/>.</param>
        /// <returns>A task that completes when the decoded audio is cached.</returns>
        public static Task PreloadAsync(string path)
        {
            EnsureMainThread();
            ValidatePath(path);
            Initialize();
            return GetOrStartDecode(ResolvePath(path));
        }

        /// <summary>
        /// Synchronously plays an MP3, Ogg Vorbis, or PCM/IEEE-float WAV file.
        /// A preloaded file starts without decoding again; a cache miss blocks until decoding finishes.
        /// </summary>
        /// <param name="path">An absolute path, or a path relative to <see cref="AudioDirectory"/>.</param>
        /// <param name="options">Optional speaker and playback settings.</param>
        /// <returns>A handle that can pause, resume, or stop the audio.</returns>
        public static AudioPlayback Play(string path, AudioPlaybackOptions options = null)
        {
            EnsureMainThread();
            ValidatePath(path);
            Initialize();

            string fullPath = ResolvePath(path);
            AudioPlaybackOptions playbackOptions = PreparePlaybackOptions(options);
            EnsureSpeakerAvailable();

            DecodedAudio audio = GetOrStartDecode(fullPath).GetAwaiter().GetResult();
            return CreatePlayback(fullPath, audio, playbackOptions);
        }

        /// <summary>
        /// Decodes a file on a worker thread when necessary, then creates and starts its speaker on the Unity main thread.
        /// </summary>
        /// <param name="path">An absolute path, or a path relative to <see cref="AudioDirectory"/>.</param>
        /// <param name="options">Optional speaker and playback settings.</param>
        /// <returns>A task whose result is the playback created on the main thread.</returns>
        public static Task<AudioPlayback> PlayAsync(string path, AudioPlaybackOptions options = null)
        {
            EnsureMainThread();
            try
            {
                ValidatePath(path);
                Initialize();

                string fullPath = ResolvePath(path);
                AudioPlaybackOptions playbackOptions = PreparePlaybackOptions(options);
                EnsureSpeakerAvailable();
                Task<DecodedAudio> loadTask = GetOrStartDecode(fullPath);

                if (loadTask.IsCompleted)
                    return CompletePlaybackImmediately(fullPath, loadTask, playbackOptions);

                TaskCompletionSource<AudioPlayback> completion = CreatePlaybackCompletionSource();
                PendingPlaybackRequest request = new PendingPlaybackRequest(
                    Guid.NewGuid(),
                    playbackGeneration,
                    fullPath,
                    playbackOptions,
                    loadTask,
                    completion);

                PendingPlaybackRequests.Add(request.Id, request);
                request.Coroutine = Timing.RunCoroutine(WaitForDecode(request), Segment.Update);

                if (!request.Coroutine.IsValid)
                {
                    PendingPlaybackRequests.Remove(request.Id);
                    InvalidOperationException exception =
                        new InvalidOperationException("MEC failed to start the asynchronous audio-loading coroutine.");
                    LogPlaybackFailure(fullPath, exception);
                    completion.TrySetException(exception);
                }

                return completion.Task;
            }
            catch (Exception exception)
            {
                LogPlaybackFailure(path, exception);
                TaskCompletionSource<AudioPlayback> completion = CreatePlaybackCompletionSource();
                completion.TrySetException(exception);
                return completion.Task;
            }
        }

        /// <summary>
        /// Attempts to start synchronous playback without propagating expected file/format errors to command code.
        /// </summary>
        public static bool TryPlay(
            string path,
            out AudioPlayback playback,
            out string error,
            AudioPlaybackOptions options = null)
        {
            EnsureMainThread();
            try
            {
                playback = Play(path, options);
                error = null;
                return true;
            }
            catch (Exception exception)
            {
                playback = null;
                error = exception.Message;
                Log.Error(string.Format("[ArcaneStrike.Audio] Could not play '{0}': {1}", path, exception));
                return false;
            }
        }

        /// <summary>
        /// Stops a playback by its identifier.
        /// </summary>
        public static bool Stop(Guid id)
        {
            EnsureMainThread();
            AudioPlayback playback;
            if (!Playbacks.TryGetValue(id, out playback))
                return false;

            playback.Stop();
            return true;
        }

        /// <summary>
        /// Cancels pending playback requests, then stops and destroys every active speaker owned by this manager.
        /// Decoded audio remains cached until plugin shutdown.
        /// </summary>
        public static void StopAll()
        {
            EnsureMainThread();
            playbackGeneration++;

            foreach (PendingPlaybackRequest request in PendingPlaybackRequests.Values.ToArray())
            {
                if (request.Coroutine.IsValid)
                    Timing.KillCoroutines(request.Coroutine);

                request.Completion.TrySetCanceled();
            }

            PendingPlaybackRequests.Clear();

            foreach (AudioPlayback playback in Playbacks.Values.ToArray())
                playback.Stop();

            Playbacks.Clear();
            ControllerIds.Clear();
        }

        internal static void OnPlaybackStopped(AudioPlayback playback)
        {
            if (playback == null)
                return;

            Playbacks.Remove(playback.Id);
            ControllerIds.Remove(playback.ControllerId);
        }

        private static IEnumerator<float> WaitForDecode(PendingPlaybackRequest request)
        {
            while (!request.LoadTask.IsCompleted)
            {
                if (!isInitialized || request.Generation != playbackGeneration ||
                    !PendingPlaybackRequests.ContainsKey(request.Id))
                {
                    request.Completion.TrySetCanceled();
                    yield break;
                }

                yield return Timing.WaitForOneFrame;
            }

            if (!PendingPlaybackRequests.Remove(request.Id))
                yield break;

            request.Coroutine = default(CoroutineHandle);

            if (!isInitialized || request.Generation != playbackGeneration)
            {
                request.Completion.TrySetCanceled();
                yield break;
            }

            CompletePlaybackRequest(request);
        }

        private static void CompletePlaybackRequest(PendingPlaybackRequest request)
        {
            try
            {
                DecodedAudio audio = request.LoadTask.GetAwaiter().GetResult();
                AudioPlayback playback = CreatePlayback(request.FullPath, audio, request.Options);
                if (!request.Completion.TrySetResult(playback))
                    playback.Stop();
            }
            catch (OperationCanceledException)
            {
                request.Completion.TrySetCanceled();
            }
            catch (Exception exception)
            {
                LogPlaybackFailure(request.FullPath, exception);
                request.Completion.TrySetException(exception);
            }
        }

        private static Task<AudioPlayback> CompletePlaybackImmediately(
            string fullPath,
            Task<DecodedAudio> loadTask,
            AudioPlaybackOptions options)
        {
            TaskCompletionSource<AudioPlayback> completion = CreatePlaybackCompletionSource();

            try
            {
                DecodedAudio audio = loadTask.GetAwaiter().GetResult();
                completion.TrySetResult(CreatePlayback(fullPath, audio, options));
            }
            catch (OperationCanceledException)
            {
                completion.TrySetCanceled();
            }
            catch (Exception exception)
            {
                LogPlaybackFailure(fullPath, exception);
                completion.TrySetException(exception);
            }

            return completion.Task;
        }

        private static AudioPlayback CreatePlayback(
            string fullPath,
            DecodedAudio audio,
            AudioPlaybackOptions playbackOptions)
        {
            EnsureSpeakerAvailable();

            byte controllerId = 0;
            bool hasControllerId = false;
            Speaker speaker = null;
            AudioPlayback playback = null;

            try
            {
                controllerId = AllocateControllerId();
                hasControllerId = true;
                speaker = Speaker.Create(playbackOptions.Position, null, Vector3.one, false);
                if (speaker == null)
                    throw new InvalidOperationException("EXILED failed to create a speaker toy.");

                speaker.ControllerId = controllerId;
                speaker.Volume = playbackOptions.Volume;
                speaker.IsSpatial = playbackOptions.IsSpatial;
                speaker.MinDistance = playbackOptions.MinDistance;
                speaker.MaxDistance = playbackOptions.MaxDistance;
                speaker.Spawn();

                playback = new AudioPlayback(
                    Guid.NewGuid(),
                    fullPath,
                    controllerId,
                    audio,
                    playbackOptions,
                    speaker);

                Playbacks.Add(playback.Id, playback);
                playback.Start();
                return playback;
            }
            catch
            {
                if (playback != null)
                {
                    playback.Stop();
                }
                else
                {
                    try
                    {
                        if (speaker != null && speaker.AdminToyBase != null)
                            speaker.Destroy();
                    }
                    finally
                    {
                        if (hasControllerId)
                            ControllerIds.Remove(controllerId);
                    }
                }

                throw;
            }
        }

        private static Task<DecodedAudio> GetOrStartDecode(string fullPath)
        {
            lock (LoadSync)
            {
                DecodedAudio cachedAudio;
                if (AudioCache.TryGetValue(fullPath, out cachedAudio))
                    return Task.FromResult(cachedAudio);

                Task<DecodedAudio> pendingLoad;
                if (PendingLoads.TryGetValue(fullPath, out pendingLoad))
                    return pendingLoad;

                if (decodeCancellation == null || decodeCancellation.IsCancellationRequested)
                    throw new InvalidOperationException("The audio manager is not accepting decode requests.");

                int generation = decodeGeneration;
                CancellationToken cancellationToken = decodeCancellation.Token;
                Task<DecodedAudio> loadTask = Task.Run(
                    () => DecodeAndCache(fullPath, generation, cancellationToken),
                    cancellationToken);

                PendingLoads.Add(fullPath, loadTask);
                ObserveFault(loadTask);
                return loadTask;
            }
        }

        private static DecodedAudio DecodeAndCache(
            string fullPath,
            int generation,
            CancellationToken cancellationToken)
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!File.Exists(fullPath))
                    throw new FileNotFoundException("The requested audio file does not exist.", fullPath);

                DecodedAudio audio = AudioFileDecoder.Decode(fullPath, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();

                lock (LoadSync)
                {
                    if (generation != decodeGeneration)
                        throw new OperationCanceledException(cancellationToken);

                    long decodedBytes = audio.Samples.LongLength * sizeof(float);
                    DecodedAudio previousAudio;
                    long previousBytes = AudioCache.TryGetValue(fullPath, out previousAudio)
                        ? previousAudio.Samples.LongLength * sizeof(float)
                        : 0L;
                    long nextCachedBytes = cachedPcmBytes - previousBytes + decodedBytes;
                    if (nextCachedBytes > MaximumCachedPcmBytes)
                    {
                        throw new InvalidDataException(string.Format(
                            "Decoded audio would exceed the {0} MiB cache limit.",
                            MaximumCachedPcmBytes / (1024L * 1024L)));
                    }

                    AudioCache[fullPath] = audio;
                    cachedPcmBytes = nextCachedBytes;
                }

                return audio;
            }
            finally
            {
                lock (LoadSync)
                {
                    if (generation == decodeGeneration)
                        PendingLoads.Remove(fullPath);
                }
            }
        }

        private static void EnsurePreloadMonitor()
        {
            if (preloadMonitorRunning)
                return;

            preloadMonitorRunning = true;
            preloadMonitorHandle = Timing.RunCoroutine(MonitorPreloads(), Segment.Update);
            if (!preloadMonitorHandle.IsValid)
            {
                preloadMonitorRunning = false;
                Log.Error("[ArcaneStrike.Audio] MEC failed to start the preload status coroutine.");
            }
        }

        private static IEnumerator<float> MonitorPreloads()
        {
            while (isInitialized && PreloadNotifications.Count > 0)
            {
                foreach (PreloadNotification notification in PreloadNotifications.Values.ToArray())
                {
                    if (!notification.LoadTask.IsCompleted)
                        continue;

                    PreloadNotifications.Remove(notification.FullPath);
                    ReportPreloadResult(notification.FullPath, notification.LoadTask);
                }

                if (PreloadNotifications.Count > 0)
                    yield return Timing.WaitForOneFrame;
            }

            preloadMonitorRunning = false;
            preloadMonitorHandle = default(CoroutineHandle);
        }

        private static void ReportPreloadResult(string fullPath, Task<DecodedAudio> loadTask)
        {
            try
            {
                DecodedAudio audio = loadTask.GetAwaiter().GetResult();
                Log.Info(string.Format(
                    "[ArcaneStrike.Audio] Preloaded '{0}' ({1:0.###} seconds).",
                    fullPath,
                    audio.Duration.TotalSeconds));
            }
            catch (OperationCanceledException)
            {
                if (isInitialized)
                    Log.Debug(string.Format("[ArcaneStrike.Audio] Preload canceled for '{0}'.", fullPath));
            }
            catch (Exception exception)
            {
                Log.Error(string.Format("[ArcaneStrike.Audio] Could not preload '{0}': {1}", fullPath, exception));
            }
        }

        private static void StopPreloadMonitor()
        {
            if (preloadMonitorHandle.IsValid)
                Timing.KillCoroutines(preloadMonitorHandle);

            preloadMonitorHandle = default(CoroutineHandle);
            preloadMonitorRunning = false;
            PreloadNotifications.Clear();
        }

        private static AudioPlaybackOptions PreparePlaybackOptions(AudioPlaybackOptions options)
        {
            AudioPlaybackOptions playbackOptions = (options ?? new AudioPlaybackOptions()).Clone();
            playbackOptions.Validate();
            return playbackOptions;
        }

        private static void EnsureSpeakerAvailable()
        {
            if (Speaker.Prefab == null)
            {
                throw new InvalidOperationException(
                    "The EXILED speaker prefab is not available yet. Wait until the server has initialized.");
            }
        }

        private static void EnsureMainThread()
        {
            Thread currentThread = Thread.CurrentThread;
            Thread mecMainThread = Timing.MainThread;
            if ((mecMainThread != null && currentThread.ManagedThreadId != mecMainThread.ManagedThreadId) ||
                (mainThreadId != 0 && currentThread.ManagedThreadId != mainThreadId))
            {
                throw new InvalidOperationException(
                    "AudioManager speaker, playback, and scheduling methods must be called on the Unity main thread.");
            }
        }

        private static TaskCompletionSource<AudioPlayback> CreatePlaybackCompletionSource()
        {
            TaskCompletionSource<AudioPlayback> completion = new TaskCompletionSource<AudioPlayback>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            ObserveFault(completion.Task);
            return completion;
        }

        private static void ObserveFault(Task task)
        {
            task.ContinueWith(
                completedTask =>
                {
                    Exception ignored = completedTask.Exception;
                },
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }

        private static void LogPlaybackFailure(string path, Exception exception)
        {
            Log.Error(string.Format("[ArcaneStrike.Audio] Could not play '{0}': {1}", path, exception));
        }

        private static void ValidatePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("An audio file path is required.", nameof(path));
        }

        private static string ResolvePath(string path)
        {
            if (Path.IsPathRooted(path))
                return Path.GetFullPath(path);

            string root = Path.GetFullPath(AudioDirectory);
            string candidate = Path.GetFullPath(Path.Combine(root, path));
            string rootPrefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;

            if (!candidate.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("Relative audio paths must remain inside the ArcaneStrike audio directory.");

            return candidate;
        }

        private static byte AllocateControllerId()
        {
            for (int value = 0; value < byte.MaxValue; value++)
            {
                byte id = (byte)value;
                if (ControllerIds.Contains(id) || IsControllerIdInUseByScene(id))
                    continue;

                ControllerIds.Add(id);
                return id;
            }

            throw new InvalidOperationException("No free speaker controller ID is available.");
        }

        private static bool IsControllerIdInUseByScene(byte controllerId)
        {
            foreach (SpeakerToyPlaybackBase playback in SpeakerToyPlaybackBase.AllInstances)
            {
                if (playback != null && playback.ControllerId == controllerId)
                    return true;
            }

            return false;
        }

        private static void OnRoundEnded(RoundEndedEventArgs eventArgs)
        {
            StopAll();
        }

        private static void OnRestartingRound()
        {
            StopAll();
        }

        private sealed class PendingPlaybackRequest
        {
            public PendingPlaybackRequest(
                Guid id,
                int generation,
                string fullPath,
                AudioPlaybackOptions options,
                Task<DecodedAudio> loadTask,
                TaskCompletionSource<AudioPlayback> completion)
            {
                Id = id;
                Generation = generation;
                FullPath = fullPath;
                Options = options;
                LoadTask = loadTask;
                Completion = completion;
            }

            public Guid Id { get; private set; }

            public int Generation { get; private set; }

            public string FullPath { get; private set; }

            public AudioPlaybackOptions Options { get; private set; }

            public Task<DecodedAudio> LoadTask { get; private set; }

            public TaskCompletionSource<AudioPlayback> Completion { get; private set; }

            public CoroutineHandle Coroutine { get; set; }
        }

        private sealed class PreloadNotification
        {
            public PreloadNotification(string fullPath, Task<DecodedAudio> loadTask)
            {
                FullPath = fullPath;
                LoadTask = loadTask;
            }

            public string FullPath { get; private set; }

            public Task<DecodedAudio> LoadTask { get; private set; }
        }
    }
}
