using System;
using UnityEngine;
using YooAsset;

namespace Base
{
    public delegate void AsyncLoadDelegate(string path, UnityEngine.Object obj);

    public static class AssetLoadFacade
    {
        private static ResourcePackage GetPackage(string packageName)
        {
            var pkg = YooAssets.GetPackage(packageName);
            if (pkg == null) throw new Exception($"YooAsset package not found: {packageName}");
            return pkg;
        }

        public static AssetHandle LoadPrefabAsync(string path, Transform parent,
            Action<string, GameObject> complete, string packageName = "main")
        {
            var handle = GetPackage(packageName).LoadAssetAsync<GameObject>(path);
            handle.Completed += h =>
            {
                var template = h.AssetObject as GameObject;
                var instance = template != null
                    ? h.InstantiateSync(new InstantiateOptions(true, parent, false))
                    : null;
                AssetHandleBinder.BindHandle(h, parent != null ? parent.gameObject : instance);
                complete?.Invoke(path, instance);
            };
            return handle;
        }

        public static AssetHandle LoadAssetAsync<T>(string path, GameObject refUser,
            Action<string, T> complete, string packageName = "main") where T : UnityEngine.Object
        {
            var handle = GetPackage(packageName).LoadAssetAsync<T>(path);
            handle.Completed += h =>
            {
                AssetHandleBinder.BindHandle(h, refUser);
                complete?.Invoke(path, h.AssetObject as T);
            };
            return handle;
        }

        public static AssetHandle LoadAssetAsync(string path, Type type, GameObject refUser,
            AsyncLoadDelegate complete, string packageName = "main")
        {
            var handle = GetPackage(packageName).LoadAssetAsync(path, type);
            handle.Completed += h =>
            {
                AssetHandleBinder.BindHandle(h, refUser);
                complete?.Invoke(path, h.AssetObject);
            };
            return handle;
        }
    }
}
