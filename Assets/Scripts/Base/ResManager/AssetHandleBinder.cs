using System.Collections.Generic;
using UnityEngine;
using YooAsset;

namespace Base
{
    public static class AssetHandleBinder
    {
        private static readonly List<AssetHandle> handleBinders = new List<AssetHandle>(300);
        private static readonly List<GameObject> goBinders = new List<GameObject>(300);

        public static int Count => goBinders.Count;

        public static void BindHandle(AssetHandle handle, GameObject refUser)
        {
            if (handle == null) return;
            handleBinders.Add(handle);
            goBinders.Add(refUser);
        }

        public static bool ReleaseRef()
        {
            int count = goBinders.Count;
            int write = 0;
            List<AssetHandle> toRelease = null;

            for (int i = 0; i < count; i++)
            {
                if (goBinders[i] == null)
                {
                    if (toRelease == null) toRelease = new List<AssetHandle>();
                    if (handleBinders[i] != null) toRelease.Add(handleBinders[i]);
                    goBinders[i] = null;
                    handleBinders[i] = null;
                    continue;
                }

                goBinders[write] = goBinders[i];
                handleBinders[write] = handleBinders[i];
                write++;
            }

            if (write >= count) return false;

            int tail = count - write;
            goBinders.RemoveRange(write, tail);
            handleBinders.RemoveRange(write, tail);

            // 裁表完成后统一释放，避免 Release 同步触发的回调改动两张表
            if (toRelease != null)
            {
                for (int i = 0; i < toRelease.Count; i++)
                    toRelease[i].Release();
            }
            return true;
        }
    }
}
