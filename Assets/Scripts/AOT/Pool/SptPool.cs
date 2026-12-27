using System;
using System.Collections.Generic;
using System.Text;
using Framework;

public static class SptStatistic
{
#if UNITY_EDITOR
    public static readonly Dictionary<Type, int> s_TypeCount = new Dictionary<Type, int>();
#endif
    private static readonly List<Action> s_ResetList = new List<Action>(60);

    public static void Clear()
    {
#if UNITY_EDITOR
        StringBuilder sb = new StringBuilder();
        foreach (var iter in s_TypeCount)
        {
            sb.Append($"Type: {iter.Key}, Count: {iter.Value}").Append("\n");
        }
        FLogger.Log(sb.ToString());
        s_TypeCount.Clear();
#endif
        for (int i = 0; i < s_ResetList.Count; i++)
        {
            s_ResetList[i].Invoke();
        }
    }

    public static void RegisterReset(Action reset)
    {
        s_ResetList.Add(reset);
    }
}

public interface ISptPool
{
    void Reset();
}

/// <summary>
/// 无 GC 的临时对象池，对象需实现 <see cref="ISptPool"/> 以在回池时重置状态
/// </summary>
public static class SptPool<T> where T : class, ISptPool, new()
{
    private static readonly Queue<T> s_Pool = new Queue<T>();

    static SptPool()
    {
        SptStatistic.RegisterReset(Clear);
    }

    public static void Malloc(ref T ret)
    {
        if (ret != null)
        {
            FLogger.Error($"{typeof(T)} 接受的对象不为空，检查一下是否存在泄露");
        }

        ret = Malloc();
    }

    public static T Malloc()
    {
        if (s_Pool.Count > 0)
        {
            return s_Pool.Dequeue();
        }
#if UNITY_EDITOR
        if (SptStatistic.s_TypeCount.TryGetValue(typeof(T), out var count) == false)
        {
            SptStatistic.s_TypeCount.Add(typeof(T), 1);
        }
        else
        {
            SptStatistic.s_TypeCount[typeof(T)] = count + 1;
        }
#endif
        return new T();
    }

    public static void Free(ref T obj)
    {
        if (obj == null)
            return;

        obj.Reset();
        s_Pool.Enqueue(obj);
        obj = null;
    }

    private static void Clear()
    {
        s_Pool.Clear();
    }
}

/// <summary>
/// 按运行时类型区分的临时对象池，适用于需要以 Type 驱动创建的场景
/// </summary>
public static class SptPool
{
    private static readonly Dictionary<Type, Queue<object>> s_PoolDic = new Dictionary<Type, Queue<object>>();

    static SptPool()
    {
        SptStatistic.RegisterReset(Clear);
    }

    public static object Malloc(Type type)
    {
        if (s_PoolDic.TryGetValue(type, out var pool))
        {
            if (pool.Count > 0)
            {
                return pool.Dequeue();
            }
        }
#if UNITY_EDITOR
        if (SptStatistic.s_TypeCount.TryGetValue(type, out var count) == false)
        {
            SptStatistic.s_TypeCount.Add(type, 1);
        }
        else
        {
            SptStatistic.s_TypeCount[type] = count + 1;
        }
#endif
        return Activator.CreateInstance(type);
    }

    public static void Free(Type type, ISptPool obj)
    {
        if (obj == null)
            return;

        obj.Reset();
        if (s_PoolDic.TryGetValue(type, out var pool) == false)
        {
            pool = new Queue<object>();
            s_PoolDic.Add(type, pool);
        }
        pool.Enqueue(obj);
    }

    private static void Clear()
    {
        s_PoolDic.Clear();
    }
}
