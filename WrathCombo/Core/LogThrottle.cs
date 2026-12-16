using System.Collections.Generic;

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

    /// <summary> 每個鍵各自節流，判斷同上；<paramref name="cap" /> &gt; 0 時表滿 cap 筆先整張清空再記（不換新表）。 </summary>
    internal static bool Due<TKey>(Dictionary<TKey, long> nextAt, TKey key, long now, long intervalMs, int cap) where TKey : notnull
    {
        if (nextAt.TryGetValue(key, out var next) && now < next)
            return false;
        if (cap > 0 && nextAt.Count >= cap)
            nextAt.Clear();
        nextAt[key] = now + intervalMs;
        return true;
    }
}
