using Framework.Machine;
using YooAsset;

namespace Base
{
    /// <summary>
    /// 由 YooAssets.StartOperation 驱动的资源初始化/更新异步操作，内部使用官方 FlowMachine 控制状态流转。
    /// </summary>
    public class AssetEngineOperation : CustomAsyncOperation
    {
        public enum ESteps
        {
            None,
            Update,
            Download,
            Done,
        }

        private ESteps _steps = ESteps.None;
        public ESteps Steps => _steps;

        private readonly AssetInitContext _context = new AssetInitContext();
        private FlowMachine<AssetInitState, AssetInitContext> _machine;

        public AssetEngineOperation FillBlackboard(string packageName, string buildPipeline,
            EPlayMode playMode, string cdnUrl, string codeIterationId, HotUpdateUICSCallback callback = null)
        {
            _context.PackageName = packageName;
            _context.BuildPipeline = buildPipeline;
            _context.PlayMode = playMode;
            _context.CdnUrl = cdnUrl;
            _context.LocalVersion = codeIterationId;
            _context.AppVersion = "v1";
            _context.Callback = callback;
            _context.Operation = this;
            return this;
        }

        protected override void InternalStart()
        {
            _steps = ESteps.Update;
            _machine = new FlowMachineBuilder<AssetInitState, AssetInitContext>()
                .AddState<FsmResolveResourceVersion>(AssetInitState.ResolveResourceVersion)
                .AddState<FsmInitializePackage>(AssetInitState.InitializePackage)
                .AddState<FsmRequestPackageVersion>(AssetInitState.RequestPackageVersion)
                .AddState<FsmUpdatePackageManifest>(AssetInitState.UpdatePackageManifest)
                .AddState<FsmCreatePackageDownloader>(AssetInitState.CreatePackageDownloader)
                .AddState<FsmUpdaterDone>(AssetInitState.UpdaterDone)
                .SetStartState(AssetInitState.ResolveResourceVersion)
                .Build(_context);
            _context.Machine = _machine;
            _machine.Start();
        }

        protected override void InternalUpdate()
        {
            if (_steps == ESteps.Done) return;
            _machine.Update();

            switch (_machine.CurrentState)
            {
                case AssetInitState.CreatePackageDownloader:
                    _steps = ESteps.Download;
                    break;
                case AssetInitState.UpdaterDone:
                    _steps = ESteps.Done;
                    break;
            }
        }

        protected override void InternalDispose()
        {
            _machine?.Stop();
        }

        internal void Finish(bool success, string error)
        {
            // FlowMachine 在协程里触发的切换会立即执行 OnEnter，此时操作随即 IsDone，
            // AsyncOperationSystem 不再调用 InternalUpdate，因此必须在这里同步推进 Steps。
            _steps = ESteps.Done;
            if (success)
                SetResult();
            else
                SetError(error);
        }
    }
}
