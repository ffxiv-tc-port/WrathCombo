namespace WrathCombo.Combos.PvE;

/// <summary> 繪靈法師自動循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。 </summary>
internal static class PctPolicy
{
    /// <summary>
    ///     重錘連擊現在要不要打：星空構想 10 秒內轉好時留給爆發。
    ///     70 級前沒有星空構想、冷卻恆讀 0，照字面比會站著永遠不打、重錘連擊 30 秒到期作廢。
    /// </summary>
    internal static bool HammerStampNow(bool scenicLearned, float scenicRemaining) =>
        !scenicLearned || scenicRemaining > 10f;

    /// <summary> 爆發前預畫的窗口（星空構想 20 秒內轉好）。沒學會時冷卻恆讀 0，不算窗口。 </summary>
    internal static bool PreBurstMotifWindow(bool scenicLearned, float scenicRemaining) =>
        scenicLearned && scenicRemaining <= 20f;
}
