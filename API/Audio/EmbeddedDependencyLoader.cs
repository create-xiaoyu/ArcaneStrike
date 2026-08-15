using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ArcaneStrike.API.Audio
{
    /// <summary>
    /// Loads audio dependencies embedded in ArcaneStrike.dll so the plugin can be deployed as one assembly.
    /// </summary>
    internal static class EmbeddedDependencyLoader
    {
        private static readonly object SyncRoot = new object();
        private static readonly DependencyInfo[] Dependencies =
        {
            new DependencyInfo("NVorbis", new Version(0, 8, 5, 0), "ArcaneStrike.Dependencies.NVorbis.dll"),
            new DependencyInfo("NLayer", new Version(1, 16, 0, 0), "ArcaneStrike.Dependencies.NLayer.dll"),
        };
        private static readonly Dictionary<string, Assembly> LoadedDependencies =
            new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);

        private static ResolveEventHandler resolveHandler;
        private static bool isInitialized;

        /// <summary>
        /// Registers the fallback resolver and eagerly loads audio decoders from this plugin's resources.
        /// </summary>
        public static void Initialize()
        {
            lock (SyncRoot)
            {
                if (isInitialized)
                    return;

                resolveHandler = ResolveDependency;
                AppDomain.CurrentDomain.AssemblyResolve += resolveHandler;

                try
                {
                    foreach (DependencyInfo dependency in Dependencies)
                    {
                        LoadedDependencies[dependency.Name] =
                            FindLoadedDependency(dependency) ?? LoadDependency(dependency);
                    }

                    isInitialized = true;
                }
                catch
                {
                    AppDomain.CurrentDomain.AssemblyResolve -= resolveHandler;
                    resolveHandler = null;
                    LoadedDependencies.Clear();
                    throw;
                }
            }
        }

        /// <summary>
        /// Removes the fallback resolver. Assemblies already loaded into the application domain remain available.
        /// </summary>
        public static void Shutdown()
        {
            lock (SyncRoot)
            {
                if (resolveHandler != null)
                {
                    AppDomain.CurrentDomain.AssemblyResolve -= resolveHandler;
                    resolveHandler = null;
                }

                LoadedDependencies.Clear();
                isInitialized = false;
            }
        }

        private static Assembly ResolveDependency(object sender, ResolveEventArgs args)
        {
            AssemblyName requestedName;

            try
            {
                requestedName = new AssemblyName(args.Name);
            }
            catch (ArgumentException)
            {
                return null;
            }

            DependencyInfo dependency = Dependencies.FirstOrDefault(
                candidate => candidate.Matches(requestedName));
            if (dependency == null)
                return null;

            lock (SyncRoot)
            {
                Assembly assembly;
                if (!LoadedDependencies.TryGetValue(dependency.Name, out assembly))
                {
                    assembly = FindLoadedDependency(dependency) ?? LoadDependency(dependency);
                    LoadedDependencies[dependency.Name] = assembly;
                }

                return assembly;
            }
        }

        private static Assembly FindLoadedDependency(DependencyInfo dependency)
        {
            return AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(
                assembly => dependency.Matches(assembly.GetName()));
        }

        private static Assembly LoadDependency(DependencyInfo dependency)
        {
            Assembly owner = typeof(EmbeddedDependencyLoader).Assembly;

            using (Stream stream = owner.GetManifestResourceStream(dependency.ResourceName))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException(
                        string.Format(
                            "Embedded audio dependency resource '{0}' was not found.",
                            dependency.ResourceName));
                }

                if (stream.Length > int.MaxValue)
                    throw new InvalidOperationException("The embedded audio dependency is too large to load.");

                byte[] data = new byte[(int)stream.Length];
                int offset = 0;

                while (offset < data.Length)
                {
                    int read = stream.Read(data, offset, data.Length - offset);
                    if (read == 0)
                        throw new EndOfStreamException("The embedded audio dependency ended unexpectedly.");

                    offset += read;
                }

                Assembly loaded = Assembly.Load(data);
                if (!dependency.Matches(loaded.GetName()))
                {
                    throw new FileLoadException(
                        string.Format(
                            "The embedded audio dependency resolved to '{0}' instead of '{1}, Version={2}'.",
                            loaded.FullName,
                            dependency.Name,
                            dependency.Version));
                }

                return loaded;
            }
        }

        private sealed class DependencyInfo
        {
            public DependencyInfo(string name, Version version, string resourceName)
            {
                Name = name;
                Version = version;
                ResourceName = resourceName;
            }

            public string Name { get; private set; }

            public Version Version { get; private set; }

            public string ResourceName { get; private set; }

            public bool Matches(AssemblyName name)
            {
                if (name == null
                    || !string.Equals(name.Name, Name, StringComparison.OrdinalIgnoreCase)
                    || name.Version != Version
                    || !string.IsNullOrEmpty(name.CultureName))
                {
                    return false;
                }

                byte[] publicKeyToken = name.GetPublicKeyToken();
                return publicKeyToken == null || publicKeyToken.Length == 0;
            }
        }
    }
}
