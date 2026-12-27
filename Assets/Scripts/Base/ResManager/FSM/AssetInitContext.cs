using Framework.Machine;
using YooAsset;

namespace Base
{
    /// <summary>
    /// 资源初始化状态机黑板，在各状态间传递参数与结果。
    /// </summary>
    public class AssetInitContext
    {
        public EPlayMode PlayMode;
        public string PackageName;
        public string BuildPipeline;
        public string CdnUrl;
        public string LocalVersion;
        public string ActualVersion;
        public string AppVersion;
        public string PackageVersion;
        public ResourcePackage Package;
        public DownloaderOperation Downloader;
        public HotUpdateUICSCallback Callback;
        public string Error;
        public AssetEngineOperation Operation;
        public FlowMachine<AssetInitState, AssetInitContext> Machine;

        public void SendState(EUpdateState state, float progress, string msg)
        {
            Callback?.SendMessage(new UpdateStateInfo { state = state, progress = progress, msg = msg });
        }

        public void Fail(string error)
        {
            Error = error;
            SendState(EUpdateState.Error, 0f, error);
            Machine.RequestChange(AssetInitState.UpdaterDone);
        }
    }
}
