using System.Collections.Generic;
using Framework;

/// <summary>
/// List 临时对象池
/// </summary>
public static class ListPool<T>
{
    private static readonly Stack<List<T>> s_Lists = new Stack<List<T>>(1024);

    public static List<T> Pop()
    {
        return Pop(16);
    }

    public static void Pop(ref List<T> ret)
    {
        if (ret != null)
        {
            FLogger.Error($"ListPool<{typeof(T)}> 接受的引用不为空，检查一下是否存在泄露");
        }

        ret = Pop();
    }

    public static List<T> Pop(int capacity)
    {
        if (s_Lists.Count >= 1)
            return s_Lists.Pop();
        return new List<T>(capacity);
    }

    public static void Push(ref List<T> list)
    {
        if (list == null)
            return;

        list.Clear();
        s_Lists.Push(list);
        list = null;
    }
}
