using System.Collections;
using Framework.Machine;
using UnityEngine;
using YooAsset;

namespace Base
{
    public class FsmInitializePackage : IState<AssetInitContext>
    {
        public void OnEnter(AssetInitContext context)
        {
            AssetManager.Instance.StartCoroutine(InitPackage(context));
        }

        public void OnExit(AssetInitContext context)
        {
        }

        private IEnumerator InitPackage(AssetInitContext context)
        {
            context.SendState(EUpdateState.Initialize, 0f, "初始化资源包");

            var packageName = context.PackageName;
            if (!YooAssets.TryGetPackage(packageName, out var package))
                package = YooAssets.CreatePackage(packageName);
            context.Package = package;

            InitializePackageOperation initOp = null;
            switch (context.PlayMode)
            {
                case EPlayMode.EditorSimulateMode:
                {
#if UNITY_EDITOR
                    var buildResult = EditorSimulateBuildInvoker.Build(packageName, (int)EBundleType.VirtualAssetBundle);
                    var options = new EditorSimulateModeOptions
                    {
                        EditorFileSystemParameters = FileSystemParameters.CreateDefaultEditorFileSystemParameters(buildResult.PackageRootDirectory)
                    };
                    initOp = package.InitializePackageAsync(options);
#else
                    context.Fail("EditorSimulateMode is only supported in Unity Editor.");
                    yield break;
#endif
                    break;
                }
                case EPlayMode.HostPlayMode:
                {
                    var remoteService = new RemoteService($"{context.CdnUrl.TrimEnd('/')}/{context.ActualVersion}");
                    var options = new HostPlayModeOptions
                    {
                        // 纯 HFS 下载测试：不启用内置文件系统，避免 StreamingAssets 缺少 BuiltinCatalog.bytes
                        BuiltinFileSystemParameters = null,
                        CacheFileSystemParameters = FileSystemParameters.CreateDefaultSandboxFileSystemParameters(remoteService)
                    };
                    initOp = package.InitializePackageAsync(options);
                    break;
                }
                case EPlayMode.WebPlayMode:
                {
#if UNITY_WEBGL && (WEIXINMINIGAME || UNITY_WECHATMINIGAME) && !UNITY_EDITOR
                    var remoteService = new RemoteService($"{context.CdnUrl.TrimEnd('/')}/{context.ActualVersion}");
                    string packageRoot = $"{WeChatWASM.WX.env.USER_DATA_PATH}/__GAME_FILE_CACHE";
                    var options = new WebPlayModeOptions
                    {
                        WebNetworkFileSystemParameters = WechatFileSystemCreater.CreateFileSystemParameters(packageRoot, remoteService)
                    };
                    initOp = package.InitializePackageAsync(options);
#else
                    var options = new WebPlayModeOptions
                    {
                        WebServerFileSystemParameters = FileSystemParameters.CreateDefaultWebServerFileSystemParameters()
                    };
                    initOp = package.InitializePackageAsync(options);
#endif
                    break;
                }
            }

            if (initOp != null)
            {
                yield return initOp;
                if (initOp.Status != EOperationStatus.Succeeded)
                {
                    context.Fail(initOp.Error);
                    yield break;
                }
            }

            context.Machine.RequestChange(AssetInitState.RequestPackageVersion);
        }
    }
}
