using System;
using System.Collections.Generic;
using System.Text;
using Base;
using UnityEngine;
using YooAsset;
using Framework;

/// <summary>
/// 按资源路径索引的预制体实例池总入口
/// </summary>
public static class GoPoolDic
{
    public static readonly Dictionary<string, ReuseGameObjectPool> s_PoolDic = new Dictionary<string, ReuseGameObjectPool>();
    public static ReuseGameObjectPool dummyPool = null;
    public static GameObject s_Root = null;
    public static bool s_Debug = true;

    public static void Init(GameObject root)
    {
        s_Root = root;
        if (s_Root == null)
        {
            s_Root = new GameObject("GoPoolDic");
        }
    }

    public static void Reset()
    {
        DestroyAllGo();
        s_PoolDic.Clear();
    }

    public static void ReleaseGo(ReuseGoData reuseGoData)
    {
        if (reuseGoData == null)
            return;

        GetPool(reuseGoData.path).ReleaseGo(reuseGoData);
    }

    public static ReuseGameObjectPool GetPool(string path, bool createDefault = false)
    {
        if (Application.isEditor)
        {
            if (path != null)
            {
                string oldPath = path;
                path = path.Trim();
                if (path != oldPath)
                {
                    FLogger.Warning("GetPool" + oldPath + "中含有空格等 这个警告战斗中只打印一次");
                }
            }
        }
        else
        {
            if (path != null)
            {
                path = path.Trim();
            }
        }

        if (string.IsNullOrEmpty(path))
        {
            path = "Model/Empty.prefab";
            FLogger.Warning("路径空，使用默认路径" + path);
        }

        if (s_PoolDic.TryGetValue(path, out var pool))
        {
            return pool;
        }

        if (s_Root == null)
        {
            Init(null);
        }

        pool = new ReuseGameObjectPool();
        var assetHandle = AssetLoadFacade.LoadAssetAsync<GameObject>(path, s_Root, null);

        pool.Init(assetHandle, path);
        s_PoolDic.Add(path, pool);
        return pool;
    }

    public static void DestroyAllGo()
    {
        foreach (var iter in s_PoolDic)
        {
            iter.Value.DestroyAllGo();
        }

        StringBuilder sb = new StringBuilder();
        foreach (var iter in s_PoolDic)
        {
            string tmp = iter.Value.GetStatisticInfo();
            if (!string.IsNullOrEmpty(tmp))
            {
                sb.Append(tmp).Append("\n");
            }
        }
        FLogger.Log(sb.ToString());
    }

    public static void HideAllGo()
    {
        foreach (var iter in s_PoolDic)
        {
            iter.Value.HideAllGo();
        }
    }
}

public class ReuseGoData
{
    public GameObject go;
    public bool isUsing;
    public int interlockInd;
    public object param;
    public string path;
}

public class ReuseGameObjectPool
{
    public string prefabPath = null;
    public AssetHandle assetHandle = null;
    public readonly List<ReuseGoData> releaseList = new List<ReuseGoData>();
    public readonly List<ReuseGoData> useList = new List<ReuseGoData>();
    public const bool AutoSetDeactive = true;
    public const bool StopByBattleSpeed = true;
    private int m_PreCount = 0;
#if UNITY_EDITOR_WIN
    public int maxCount = 0;
    public int initCount = 0;
    public int maxUse = 0;
#endif

    public void Init(AssetHandle ah, string prefabPath)
    {
        assetHandle = ah;
        this.prefabPath = prefabPath;
        if (assetHandle == null)
        {
            FLogger.Warning("初始化资源池 找不到资源 " + prefabPath);
        }
    }

    public void AddPreloadGameObject(int count)
    {
        if (m_PreCount > 0)
            return;
        if (assetHandle == null)
            return;
        if (count <= 0)
            return;

        m_PreCount = count;
        if (assetHandle.IsDone == false)
        {
            assetHandle.Completed += _PreloadGameObject;
            return;
        }
        _PreloadGameObject(assetHandle);
#if UNITY_EDITOR_WIN
        maxCount += count;
        initCount += count;
#endif
    }

    private void _PreloadGameObject(AssetHandle ah)
    {
        Transform parent = GoPoolDic.s_Root != null ? GoPoolDic.s_Root.transform : null;
        if (parent == null)
        {
            GoPoolDic.Init(null);
            parent = GoPoolDic.s_Root.transform;
        }

        for (int i = 0; i < m_PreCount; ++i)
        {
            GameObject newGo = ah.InstantiateSync(new InstantiateOptions(false, parent, false));
            ReuseGoData data = new ReuseGoData
            {
                go = newGo,
                isUsing = false,
                path = prefabPath
            };
            releaseList.Add(data);
        }
    }

    /// <summary>
    /// 从池中获取一个实例，必要时异步实例化
    /// </summary>
    public ReuseGoData GetNewGo(Action<ReuseGoData> callback, object param)
    {
        return GetNewGo(callback, -1, param);
    }

    public ReuseGoData GetNewGo(Action<ReuseGoData> callback, int interlockIdx = -1, object param = null)
    {
        if (assetHandle == null)
        {
            var reuseGoData = new ReuseGoData();
            FLogger.Warning("GetNewGo assetHandle is null " + prefabPath);
            reuseGoData.go = new GameObject("dummyGo " + prefabPath);
            reuseGoData.isUsing = true;
            reuseGoData.interlockInd = interlockIdx;
            reuseGoData.path = prefabPath;
            reuseGoData.param = param;
            callback?.Invoke(reuseGoData);
            return reuseGoData;
        }

        ReuseGoData ret = _GetNewGo();
        if (ret != null)
        {
            ret.interlockInd = interlockIdx;
            ret.param = param;
            callback?.Invoke(ret);
            return ret;
        }

        ret = new ReuseGoData();
        ret.isUsing = true;
        ret.interlockInd = interlockIdx;
        ret.param = param;
        ret.path = prefabPath;
        useList.Add(ret);
        if (assetHandle.IsDone)
        {
            ret.go = assetHandle.InstantiateSync();
            callback?.Invoke(ret);
        }
        else
        {
            // ah没有资源，只能生成闭包喽，基本上只是初始化会走到这，不用优化
            assetHandle.Completed += ah =>
            {
                // GetNew() -> ReleaseGo() -> GetNew()，可能被其他异步初始化了
                if (!ret.go)
                {
                    ret.go = ah.InstantiateSync();
                }
                // 有可能在这个时候已经被释放了
                if (ret.isUsing == false)
                {
                    ret.go.SetActiveWrap(false);
                    FLogger.Warning("reuseGoData 已经被逻辑层释放了");
                    return;
                }
                callback?.Invoke(ret);
            };
        }

#if UNITY_EDITOR_WIN
        maxCount++;
#endif
        return ret;
    }

    private ReuseGoData _GetNewGo()
    {
        ReuseGoData ret = null;
        if (releaseList.Count > 0)
        {
            ret = releaseList[^1];
            // 资源管理还没加载完成，但是已经被释放了，这时候从新拿一个
            if (ret.go == null)
            {
                return null;
            }
            releaseList.RemoveAt(releaseList.Count - 1);
            ret.isUsing = true;
            ret.go.SetActiveWrap(true);
            useList.Add(ret);

            if (GoPoolDic.s_Debug)
            {
                if (ret.go == null)
                    FLogger.Warning("缓存池中获取到了null的Go，估计是go因为某种原因被销毁了，比如跟着父物体被销毁了。。");
            }
        }

        return ret;
    }

    public bool isDirty = false;

    public void ReleaseGo(ReuseGoData reuseGoData)
    {
        if (reuseGoData == null)
            return;

        if (GoPoolDic.s_Debug)
        {
            if (reuseGoData.isUsing == false)
            {
                FLogger.Warning("缓存池中的go已经被释放了");
                return;
            }
        }

        var reuseGo = reuseGoData.go;
        if (GoPoolDic.s_Debug)
        {
            bool found = false;
            foreach (var iter in useList)
            {
                if (iter.go == reuseGo)
                {
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                FLogger.Warning("ReuseGameObjectPool.ReleaseGo useList中不包含go " + prefabPath);
            }
        }

        if (AutoSetDeactive)
        {
            if (reuseGo)
            {
                reuseGo.SetActiveWrap(false);
                if (GoPoolDic.s_Root && reuseGo.transform.parent != GoPoolDic.s_Root.transform)
                    reuseGo.transform.SetParent(GoPoolDic.s_Root.transform, false);

                reuseGo.transform.localScale = Vector3.one;
            }
        }

        for (int i = 0; i < useList.Count; ++i)
        {
            if (useList[i].GetHashCode() == reuseGoData.GetHashCode())
            {
                useList.RemoveAt(i);
                break;
            }
        }
        if (GoPoolDic.s_Debug)
        {
            if (reuseGoData.go == null)
                FLogger.Warning($"缓存池中释放了null的Go，可能是异步加载为完成 {reuseGoData.path}");
        }
        reuseGoData.isUsing = false;
        releaseList.Add(reuseGoData);
        isDirty = true;
    }

    public void DestroyAllGo()
    {
        foreach (var iter in useList)
        {
            iter.go.DestroyWrap();
        }
        foreach (var iter in releaseList)
        {
            iter.go.DestroyWrap();
        }
        useList.Clear();
        releaseList.Clear();
    }

    public string GetStatisticInfo()
    {
#if UNITY_EDITOR_WIN
        if (initCount == 0 && maxCount != 0)
        {
            return "资源需要配置预加载 {\"path\":\"" + prefabPath + "\",\"m_count\":" + maxCount + "}";
        }
#endif
        return "";
    }

    public void HideAllGo()
    {
        foreach (var iter in useList)
        {
            if (iter.go != null)
                iter.go.SetActiveWrap(false);
        }
        foreach (var iter in releaseList)
        {
            if (iter.go != null)
                iter.go.SetActiveWrap(false);
        }
    }

    public int GetTotalCount()
    {
        return useList.Count + releaseList.Count;
    }
}
