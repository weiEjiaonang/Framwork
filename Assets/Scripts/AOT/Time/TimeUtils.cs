using System;
using Framework;

/// <summary>
/// 时间相关辅助方法
/// </summary>
public static class TimeUtils
{
    private static readonly DateTime s_DateTime1970Utc = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime s_DateTime1970Local = s_DateTime1970Utc.ToLocalTime();

    /// <summary>
    /// 当前本地时间相对 1970-01-01 本地时间的毫秒数
    /// </summary>
    public static long NowMs()
    {
        TimeSpan ts = DateTime.Now - s_DateTime1970Local;
        long timeMs = (long)ts.TotalMilliseconds;
        if (timeMs < 0)
        {
            FLogger.Warning($"current utc {timeMs} is negative");
        }
        return timeMs;
    }
}
