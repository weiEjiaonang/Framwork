using System;
using System.Collections.Generic;

/// <summary>
/// 轻量级字符串名称句柄，字符串驻留到全局表后以 64 位句柄做比较
/// </summary>
public struct FName : IEquatable<FName>
{
    public FNameEntryId comparisonIndex;

    public static explicit operator FName(string str)
    {
        return UnrealNames.GetFName(str);
    }

    public string DisplayString => GetDisplayString();

    public readonly string GetDisplayString()
    {
        return UnrealNames.s_Entries.GetValueOrDefault(comparisonIndex.value);
    }

    public readonly bool IsValid()
    {
        return comparisonIndex.value != 0;
    }

    public override bool Equals(object obj)
    {
        return obj is FName other && Equals(other);
    }

    public bool Equals(FName other)
    {
        return comparisonIndex == other.comparisonIndex;
    }

    public static bool operator ==(FName a, FName b)
    {
        return a.comparisonIndex == b.comparisonIndex;
    }

    public static bool operator !=(FName a, FName b)
    {
        return !(a == b);
    }

    public override int GetHashCode()
    {
        return (int)(comparisonIndex.value >> 32 ^ comparisonIndex.value);
    }
}

public sealed class FNameEqualityComparer : IEqualityComparer<FName>
{
    public static readonly FNameEqualityComparer Instance = new FNameEqualityComparer();

    public bool Equals(FName x, FName y)
    {
        return x.comparisonIndex == y.comparisonIndex;
    }

    public int GetHashCode(FName obj)
    {
        return (int)(obj.comparisonIndex.value >> 32 ^ obj.comparisonIndex.value);
    }
}
