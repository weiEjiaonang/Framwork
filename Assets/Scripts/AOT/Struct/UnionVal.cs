using System.Runtime.InteropServices;

/// <summary>
/// 32 位联合体，可用于按位比较 int / float
/// </summary>
[StructLayout(LayoutKind.Explicit)]
public struct Union32Val
{
    [FieldOffset(0)] public int intVal;
    [FieldOffset(0)] public float floatVal;

    public static implicit operator Union32Val(int val)
    {
        return new Union32Val { intVal = val };
    }

    public static implicit operator Union32Val(float val)
    {
        return new Union32Val { floatVal = val };
    }
}

/// <summary>
/// 64 位联合体，可用于按位比较 long / double
/// </summary>
[StructLayout(LayoutKind.Explicit)]
public struct Union64Val
{
    [FieldOffset(0)] public long longVal;
    [FieldOffset(0)] public double doubleVal;
}
