using System;
using VPM.Services;
using VPM.Services.Vpb;

namespace VPM.Plugins
{
    public interface IVpmPlugin
    {
        string Id { get; }
        string Version { get; }
        void OnStart(VpmPluginContext context);
        void OnShutdown();
    }

    public sealed class VpmPluginContext
    {
        public const int HostApiVersion = 1;

        private readonly Func<string> _getVamRoot;
        private readonly Func<ScanControlService> _getScanControl;

        public VpmPluginContext(
            Func<string> getVamRoot,
            PackageManager packages,
            Func<ScanControlService> getScanControl,
            Action<Action> dispatchToUi,
            Action refreshGrid)
        {
            _getVamRoot = getVamRoot ?? (() => string.Empty);
            Packages = packages;
            _getScanControl = getScanControl ?? (() => null);
            DispatchToUi = dispatchToUi ?? (action => action?.Invoke());
            RefreshGrid = refreshGrid ?? (() => { });
        }

        public string VamRoot => _getVamRoot() ?? string.Empty;
        public PackageManager Packages { get; }
        public ScanControlService ScanControl => _getScanControl();
        public DependencyGraph Dependencies => Packages?.DependencyGraph;
        public Action<Action> DispatchToUi { get; }
        public Action RefreshGrid { get; }
    }
}
