using System;
using System.Collections.Generic;

public ref struct FNameEntryIds
{
    public FNameEntryId ComparisonIndex;
    public FNameEntryId DisplayId;
}

public struct FNameEntryId : IEquatable<FNameEntryId>
{
    public readonly ulong value;

    public FNameEntryId(ulong value)
    {
        this.value = value;
    }

    public override bool Equals(object obj)
    {
        return obj is FNameEntryId other && Equals(other);
    }

    public bool Equals(FNameEntryId other)
    {
        return value == other.value;
    }

    public override int GetHashCode()
    {
        return value.GetHashCode();
    }

    public static bool operator ==(FNameEntryId a, FNameEntryId b)
    {
        return a.value == b.value;
    }

    public static bool operator !=(FNameEntryId a, FNameEntryId b)
    {
        return !(a == b);
    }

    public static implicit operator ulong(FNameEntryId id)
    {
        return id.value;
    }

    public static implicit operator FNameEntryId(ulong id)
    {
        return new FNameEntryId(id);
    }
}

public enum FindName
{
    Find,
    Add
}

/// <summary>
/// FName 字符串驻留表，使用 FNV-1a 64 位哈希作为 Key
/// </summary>
public class UnrealNames
{
    public static Dictionary<ulong, string> s_Entries = new Dictionary<ulong, string>(8192);

    public static FName GetFName(string str)
    {
        if (string.IsNullOrEmpty(str))
        {
            return new FName
            {
                comparisonIndex = 0,
            };
        }
        var comparisonIndex = FindOrStoreString(str, FindName.Add).ComparisonIndex;
        return new FName
        {
            comparisonIndex = comparisonIndex
        };
    }

    public static FNameEntryIds FindOrStoreString(string str, FindName findType)
    {
        var comparisonIndex = GetComparisonIndex(str);
        if (s_Entries.TryGetValue(comparisonIndex, out var value))
        {
#if UNITY_EDITOR
            if (value != str)
            {
                throw new Exception($"Hash collision: {str} and {value} have the same hash {comparisonIndex}");
            }
#endif
            return new FNameEntryIds
            {
                ComparisonIndex = comparisonIndex,
                DisplayId = comparisonIndex
            };
        }
        if (findType == FindName.Add)
        {
            s_Entries.Add(comparisonIndex, str);
            return new FNameEntryIds
            {
                ComparisonIndex = comparisonIndex,
                DisplayId = comparisonIndex
            };
        }

        return default;
    }

    public static ulong GetComparisonIndex(string str)
    {
        return FNV1aHashUnsafe(str);
    }

    // 64 位版本适用于大多数一般用途，但仍然可能在海量数据（如 10 亿级别）时出现碰撞。
    public static unsafe ulong FNV1aHashUnsafe(string input)
    {
        const ulong FNV_OFFSET_BASIS = 14695981039346656037UL;
        const ulong FNV_PRIME = 1099511628211UL;

        ulong hash = FNV_OFFSET_BASIS;

        fixed (char* pInput = input)
        {
            int length = input.Length;

            for (int i = 0; i < length; i++)
            {
                char c = *(pInput + i);
                hash ^= (ulong)c;
                hash *= FNV_PRIME;
            }
        }

        return hash;
    }
}
