using System;

namespace Base
{
    public enum EUpdateState
    {
        None,
        Initialize,
        FatchVersion,
        UpdateManifest,
        DownloadFiles,
        DownloadError,
        Done,
        Error,
    }

    public struct UpdateStateInfo
    {
        public EUpdateState state;
        public float progress;
        public string msg;
    }

    /// <summary>
    /// 资源初始化/更新状态回调，只负责状态数据的记录与分发，不依赖具体 UI。
    /// </summary>
    public class HotUpdateUICSCallback
    {
        public UpdateStateInfo LastInfo { get; private set; }
        public event Action<UpdateStateInfo> OnStateChanged;

        public void SendMessage(in UpdateStateInfo info)
        {
            LastInfo = info;
            OnStateChanged?.Invoke(info);
        }

        public void Close()
        {
            LastInfo = default;
            OnStateChanged = null;
        }
    }
}
