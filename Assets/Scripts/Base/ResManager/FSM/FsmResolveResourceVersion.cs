using System;
using System.Collections;
using Framework.Machine;
using UnityEngine;
using UnityEngine.Networking;

namespace Base
{
    /// <summary>
    /// 从 CDN 的 version_map.json 中解析当前代码迭代 ID 对应的资源版本。
    /// </summary>
    public class FsmResolveResourceVersion : IState<AssetInitContext>
    {
        private const string VersionMapFileName = "version_map.json";

        public void OnEnter(AssetInitContext context)
        {
            AssetManager.Instance.StartCoroutine(ResolveVersion(context));
        }

        public void OnExit(AssetInitContext context)
        {
        }

        private IEnumerator ResolveVersion(AssetInitContext context)
        {
            if (context.PlayMode == EPlayMode.EditorSimulateMode)
            {
                context.ActualVersion = context.LocalVersion;
                context.Machine.RequestChange(AssetInitState.InitializePackage);
                yield break;
            }

            context.SendState(EUpdateState.Initialize, 0f, "解析资源版本");

            string baseUrl = RemoteService.NormalizeHost(context.CdnUrl);
            if (string.IsNullOrEmpty(baseUrl))
            {
                const string error = "AssetManager.cdnUrl 未配置";
                Debug.LogError(error);
                context.Fail(error);
                yield break;
            }

            string url = $"{baseUrl.TrimEnd('/')}/{VersionMapFileName}?t={DateTime.UtcNow.Ticks}";
            using (var request = UnityWebRequest.Get(url))
            {
                request.timeout = 60;
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    string error = $"下载 {VersionMapFileName} 失败: {url}, {request.error}";
                    Debug.LogError(error);
                    context.Fail(error);
                    yield break;
                }

                string json = request.downloadHandler.text;
                VersionMapConfig config = null;
                try
                {
                    config = JsonUtility.FromJson<VersionMapConfig>(json);
                }
                catch (Exception e)
                {
                    Debug.LogError($"解析 {VersionMapFileName} 失败: {e.Message}");
                }

                if (config == null || !config.TryGetResourceVersion(context.LocalVersion, out string resourceVersion))
                {
                    string error = $"{VersionMapFileName} 中未找到 codeId={context.LocalVersion} 对应的资源版本";
                    Debug.LogError(error);
                    context.Fail(error);
                    yield break;
                }

                context.ActualVersion = resourceVersion;
                context.Machine.RequestChange(AssetInitState.InitializePackage);
            }
        }
    }
}
