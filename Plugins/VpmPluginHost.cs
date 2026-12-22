using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.Loader;

namespace VPM.Plugins
{
    public sealed class VpmPluginHost
    {
        private readonly List<IVpmPlugin> _loaded = new();

        public IReadOnlyList<IVpmPlugin> LoadedPlugins => _loaded;

        public static string DefaultPluginsDirectory()
        {
            var overrideDir = Environment.GetEnvironmentVariable("VPM_PLUGINS_DIR");
            if (!string.IsNullOrWhiteSpace(overrideDir))
                return overrideDir.Trim();
            return Path.Combine(AppContext.BaseDirectory, "plugins");
        }

        public int LoadAndStartAll(VpmPluginContext context, string pluginsDirectoryOverride = null)
        {
            var dir = string.IsNullOrWhiteSpace(pluginsDirectoryOverride)
                ? DefaultPluginsDirectory()
                : pluginsDirectoryOverride;

            if (!Directory.Exists(dir))
                return 0;

            int started = 0;
            string[] dlls;
            try
            {
                dlls = Directory.GetFiles(dir, "*.dll", SearchOption.TopDirectoryOnly)
                    .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[VpmPluginHost] Failed to enumerate plugins directory '{dir}': {ex.Message}");
                return 0;
            }

            foreach (var dll in dlls)
            {
                try
                {
                    var fullPath = Path.GetFullPath(dll);
                    var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(fullPath);
                    var types = assembly.GetExportedTypes()
                        .Where(t => !t.IsAbstract && !t.IsInterface && typeof(IVpmPlugin).IsAssignableFrom(t));

                    foreach (var type in types)
                    {
                        if (type.GetConstructor(Type.EmptyTypes) == null)
                            continue;

                        try
                        {
                            var plugin = (IVpmPlugin)Activator.CreateInstance(type);
                            plugin.OnStart(context);
                            _loaded.Add(plugin);
                            started++;
                            Debug.WriteLine($"[VpmPluginHost] Started plugin '{plugin.Id}' v{plugin.Version}");
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine($"[VpmPluginHost] Failed to start plugin type '{type.FullName}' from '{fullPath}': {ex.Message}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[VpmPluginHost] Failed to load plugin assembly '{dll}': {ex.Message}");
                }
            }

            return started;
        }

        public void ShutdownAll()
        {
            for (int i = _loaded.Count - 1; i >= 0; i--)
            {
                var plugin = _loaded[i];
                try
                {
                    plugin.OnShutdown();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[VpmPluginHost] Error shutting down plugin '{plugin.Id}': {ex.Message}");
                }
            }
            _loaded.Clear();
        }
    }
}
