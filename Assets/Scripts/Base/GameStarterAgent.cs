using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using YooAsset;
#if HYBRID_CLR
using HybridCLR;
#endif

namespace Base
{
    public class GameStarterAgent : MonoBehaviour
    {
        public Image testImage ;

#if HYBRID_CLR
        // 热更程序集按依赖顺序加载：Config 不依赖 UI，UI 依赖 Config
        private static readonly string[] HotUpdateDllAddresses =
        {
            "HydClr/Hot/Config.dll.bytes",
            "HydClr/Hot/UI.dll.bytes",
        };
        private const string AotDllEntryAddress = "HydClr/Aot/AOT.dll.bytes";
#endif

        protected void Awake()
        {
            if (gameObject.scene.buildIndex != -1)
            DontDestroyOnLoad(gameObject);
        }

        protected IEnumerator Start()
        {
            yield return Startup();
        }

        public IEnumerator Startup()
        {
            var callback = new HotUpdateUICSCallback();
            yield return AssetManager.Initialize(callback);
            if (callback.LastInfo.state == EUpdateState.Error)
            {
                Debug.LogError($"Asset initialize failed: {callback.LastInfo.msg}");
                yield break;
            }

            Assembly uiAssembly = null;
#if HYBRID_CLR && !UNITY_EDITOR
            var package = YooAssets.GetPackage(AssetManager.Instance.packageName);
            if (package == null)
            {
                Debug.LogError($"YooAsset package not found: {AssetManager.Instance.packageName}");
                yield break;
            }

            // 1. 按依赖顺序加载热更程序集：Config 在前，UI 在后
            Assembly configAssembly = null;
            for (int i = 0; i < HotUpdateDllAddresses.Length; i++)
            {
                string dllAddress = HotUpdateDllAddresses[i];
                var handle = package.LoadAssetAsync<TextAsset>(dllAddress);
                yield return handle;
                var dllAsset = handle.AssetObject as TextAsset;
                if (dllAsset == null)
                {
                    Debug.LogError($"Load hot update dll failed: {dllAddress}");
                    yield break;
                }
                byte[] dllBytes = dllAsset.bytes;
                handle.Release();
                var loadedAssembly = Assembly.Load(dllBytes);
                string assemblyName = loadedAssembly.GetName().Name;
                Debug.Log($"热更dll加载完毕: {assemblyName}");
                if (assemblyName == "Config") configAssembly = loadedAssembly;
                else if (assemblyName == "UI") uiAssembly = loadedAssembly;
            }
            if (configAssembly == null || uiAssembly == null)
            {
                Debug.LogError("Hot update assemblies not fully loaded: Config/UI");
                yield break;
            }

            // 2. 补充 AOT 元数据：HydClr/Aot 下所有 DLL 由 PackDirectory 打进同一个 bundle，
            //    用入口资源 AOT.dll.bytes 执行一次 LoadAllAssetsAsync，再从 AllAssetObjects 中按名称取各元数据 DLL
            var patchedAOTAssemblyList = AOTGenericReferences.PatchedAOTAssemblyList;
            var aotHandle = package.LoadAllAssetsAsync<TextAsset>(AotDllEntryAddress);
            yield return aotHandle;
            var aotAssetObjects = aotHandle.AllAssetObjects;
            for (int i = 0; i < patchedAOTAssemblyList.Count; i++)
            {
                string aotDllName = patchedAOTAssemblyList[i];
                TextAsset aotAsset = null;
                for (int j = 0; j < aotAssetObjects.Count; j++)
                {
                    var textAsset = aotAssetObjects[j] as TextAsset;
                    if (textAsset != null && (textAsset.name == aotDllName || textAsset.name == aotDllName + ".bytes"))
                    {
                        aotAsset = textAsset;
                        break;
                    }
                }
                if (aotAsset == null)
                {
                    Debug.LogError($"AOT dll not found in bundle: {aotDllName}");
                    aotHandle.Release();
                    yield break;
                }

                byte[] dllBytes = aotAsset.bytes;
                LoadImageErrorCode err = RuntimeApi.LoadMetadataForAOTAssembly(dllBytes, HomologousImageMode.SuperSet);
                Debug.Log($"LoadMetadataForAOTAssembly:{aotDllName}. ret:{err}");
                if (err != LoadImageErrorCode.OK)
                {
                    Debug.LogError($"LoadMetadataForAOTAssembly failed:{aotDllName}. ret:{err}");
                    aotHandle.Release();
                    yield break;
                }
            }
            aotHandle.Release();
            Debug.Log("AOT加载完毕");
#else
            var assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                if (assemblies[i].GetName().Name == "UI")
                {
                    uiAssembly = assemblies[i];
                    break;
                }
            }
#endif
            if (uiAssembly == null)
            {
                Debug.LogError("UI Assembly not found");
                yield break;
            }

            var type = uiAssembly.GetType("UI.GameStarter");
            gameObject.AddComponent(type);

            AssetLoadFacade.LoadAssetAsync<Sprite>("Icon/Gun/G_AR_3001_P.png", testImage.gameObject, (path, sprite) =>
            {
                if (testImage != null && sprite != null)
                    testImage.sprite = sprite;
            });

            yield break;
        }
    }
}
