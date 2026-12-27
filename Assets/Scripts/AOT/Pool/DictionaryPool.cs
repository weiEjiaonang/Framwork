using System.Collections.Generic;

/// <summary>
/// Dictionary 临时对象池
/// </summary>
public static class DictionaryPool<K, V>
{
    private static readonly Stack<Dictionary<K, V>> s_Dictionaries = new Stack<Dictionary<K, V>>(1024);

    public static Dictionary<K, V> Pop()
    {
        return Pop(16);
    }

    public static Dictionary<K, V> Pop(int capacity)
    {
        if (s_Dictionaries.Count >= 1)
            return s_Dictionaries.Pop();
        return new Dictionary<K, V>(capacity);
    }

    public static void Push(ref Dictionary<K, V> dic)
    {
        if (dic == null)
            return;

        dic.Clear();
        s_Dictionaries.Push(dic);
        dic = null;
    }
}
