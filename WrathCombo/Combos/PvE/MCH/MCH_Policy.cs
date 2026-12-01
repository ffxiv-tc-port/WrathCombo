namespace WrathCombo.Combos.PvE;

/// <summary>
///     機工士自動循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
/// </summary>
internal static class MchPolicy
{
    /// <summary>
    ///     連擊第二段（獨頭彈）之後要不要先放整備給第三段：學會鑽頭後整備留給工具技；
    ///     還沒學會狙擊彈時連擊在獨頭彈就結束，下一發是分裂彈，整備會白放。
    /// </summary>
    internal static bool ReassembleForCleanShot(bool comboIsSlugShot, bool drillLearned, bool cleanShotLearned) =>
        comboIsSlugShot && !drillLearned && cleanShotLearned;

    /// <summary>
    ///     鑽頭保留給野火窗：野火冷卻剩 (10, 20) 秒時不放鑽頭。
    ///     <paramref name="lookahead" />＝要判斷的時刻離現在幾秒（整備看下一個 GCD）；
    ///     <paramref name="slack" />＝兩端再各放寬幾秒，吸收 GCD 提早或晚送的時間差。
    ///     野火沒學會時冷卻讀到 0，恆不保留。
    /// </summary>
    internal static bool DrillHeldForWildfire(float wildfireRemaining, float lookahead = 0f, float slack = 0f)
    {
        float wf = wildfireRemaining - lookahead;
        return wf > 10f - slack && wf < 20f + slack;
    }
}
