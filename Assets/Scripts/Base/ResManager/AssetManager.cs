using System.Collections;
using UnityEngine;
using YooAsset;

namespace Base
{
    public enum EPlayMode
    {
        EditorSimulateMode,
        HostPlayMode,
        WebPlayMode,
    }

    public class AssetManager : MonoBehaviour
    {
        public EPlayMode PlayMode = EPlayMode.EditorSimulateMode;
        public string cdnUrl;
        public string codeIterationId = "1";
        public float bundleUnloadInterval = 10f;
        public string packageName = "main";

        private static AssetManager _instance;
        private static bool _yooAssetsInitialized;
        private static bool _initializeFlowStarted;

        private double _nextCleanupTime;
        private UnloadUnusedAssetsOperation _unloadOp;
        private bool _pendingUnload;

        public static AssetManager Instance => _instance;

        private void Awake()
        {
            _instance = this;
            _nextCleanupTime = Time.realtimeSinceStartupAsDouble + bundleUnloadInterval;
        }

        public static IEnumerator Initialize(HotUpdateUICSCallback callback = null)
        {
            // 整个运行周期只初始化一次，避免中途重新解析版本导致新老资源混用
            if (_initializeFlowStarted) yield break;
            _initializeFlowStarted = true;

            if (!_yooAssetsInitialized)
            {
                YooAssets.Initialize();
                _yooAssetsInitialized = true;
            }

            var mainPmo = new AssetEngineOperation();
            mainPmo.FillBlackboard(Instance.packageName, "BuiltinBuildPipeline",
                Instance.PlayMode, Instance.cdnUrl, Instance.codeIterationId, callback);
            YooAssets.StartOperation(mainPmo);

            while (mainPmo.Steps < AssetEngineOperation.ESteps.Done)
                yield return null;
        }

        private void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < _nextCleanupTime) return;
            _nextCleanupTime = now + bundleUnloadInterval;

            if (AssetHandleBinder.ReleaseRef())
                _pendingUnload = true;

            TryUnLoadAssets();
        }

        private void TryUnLoadAssets()
        {
            if (!_pendingUnload) return;
            if (_unloadOp != null && !_unloadOp.IsDone) return;
            _pendingUnload = false;

            var pkg = YooAssets.GetPackage(packageName);
            if (pkg != null && pkg.InitializeStatus == EOperationStatus.Succeeded)
                _unloadOp = pkg.UnloadUnusedAssetsAsync();
        }
    }
}
