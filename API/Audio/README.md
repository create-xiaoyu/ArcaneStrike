# ArcaneStrike Audio API

`AudioManager` streams an MP3, Ogg Vorbis, or uncompressed PCM/IEEE-float WAV file through SCP:SL's `SpeakerToy` system.
Input is downmixed and resampled to the 48 kHz mono format required by the game's Opus encoder.

Relative paths are resolved below:

`%AppData%/EXILED/Audio/ArcaneStrike`

Non-blocking playback (recommended during gameplay):

```csharp
using ArcaneStrike.API.Audio;

AudioManager.PlayAsync("music.ogg");
```

`PlayAsync` reads, decodes, downmixes, and resamples on a worker thread. It then returns to a MEC coroutine on the Unity main thread before creating and spawning the EXILED `Speaker`. Calls for the same resolved path share one decode operation.

Preload configured files when the plugin starts:

```csharp
if (Config.CASSIEEnable)
    AudioManager.Preload(Config.CASSIEAudio);

if (Config.AudioEnable)
    AudioManager.Preload(Config.AudioFile);
```

`Preload` starts background work and reports its result through EXILED's log. `PreloadAsync` returns a `Task` when the caller needs to observe completion. Disabled entries are not opened or validated, and filenames may be different on every server. A later `PlayAsync` reuses an in-progress preload or the decoded cache.

The synchronous `Play` method remains available for compatibility:

```csharp
AudioPlayback music = AudioManager.Play("music.ogg");
music.Pause();
music.Resume();
music.Stop();
```

`Play` starts immediately for a preloaded file, but a cache miss blocks until the complete file has been decoded. Start all `AudioManager` methods from the server's Unity main thread (for example, an EXILED event handler or MEC coroutine); calls from other threads are rejected before Unity or EXILED objects are accessed. `AudioPlayback` controls must also run on that thread. Continuations attached to the task returned by `PlayAsync` are not guaranteed to run there.

To keep malformed or unexpectedly large files from exhausting the game server, decoded audio is limited to 10 minutes per file (high sample-rate inputs may reach the intermediate-memory limit earlier), and the shared PCM cache is limited to 256 MiB. MP3, Ogg, and WAV input is downmixed while it is read so a full interleaved copy is not retained.

Spatial or player-targeted playback:

```csharp
AudioPlayback music = AudioManager.Play(
    @"C:\Music\strike.wav",
    new AudioPlaybackOptions
    {
        Position = new Vector3(21f, 325f, -42f),
        IsSpatial = true,
        MinDistance = 5f,
        MaxDistance = 100f,
        Volume = 0.8f,
        Loop = false,
        Targets = new[] { player },
    });
```

Call `AudioManager.StopAll()` when the owning feature ends. It also cancels requests that are still waiting for decoding, so they cannot begin playing after the feature stops. The decoded cache survives round end/restart and is cleared by `Shutdown()` when the plugin is disabled.

Deployment note: place only `ArcaneStrike.dll` in EXILED's `Plugins` directory. The managed audio decoders are embedded in the plugin assembly and loaded automatically; no separate dependency DLL is required.
