namespace WrathCombo.Core;

/// <summary> 「到了下一次可記的時間才寫一行」的共用判斷；時間欄位留在呼叫端，本身無狀態。 </summary>
internal static class LogThrottle
{
    /// <summary> <paramref name="now" /> 已到 <paramref name="nextAt" />：推到 now＋間隔並回 true；還沒到＝不動、回 false。 </summary>
    internal static bool Due(ref long nextAt, long now, long intervalMs)
    {
        if (now < nextAt)
            return false;
        nextAt = now + intervalMs;
        return true;
    }
}
