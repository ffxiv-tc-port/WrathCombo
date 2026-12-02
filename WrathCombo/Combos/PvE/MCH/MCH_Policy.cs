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

    /// <summary>
    ///     下一個 GCD 該是熱衝擊（高熱衝擊波／烈焰彈）：量表在過熱且熱衝擊可用；或身上的過熱狀態還在（還有層數）且已學會。
    ///     後者是為了遊戲在過熱中途偶爾回報熱衝擊「目前狀態無法使用」的那一瞬間：寧可等它恢復，
    ///     也不要掉到工具技或連擊上把一層過熱吃掉。過熱狀態消失（層數用完或時間到）就不再等。
    /// </summary>
    internal static bool OverheatGcdDue(bool gaugeOverheated, bool heatBlastReady, bool heatBlastLearned, bool overheatedStatus) =>
        gaugeOverheated && heatBlastReady || heatBlastLearned && overheatedStatus;

    /// <summary>
    ///     浮游砲塔為野火讓路：野火已學會、冷卻剩不到一個 GCD，而且野火自己的設定閘門（啟用、首領限定、目標血量）會放行。
    ///     閘門不放行時野火根本不會放，讓路＝砲塔無限期卡住、電能溢出。
    ///     <paramref name="wildfireAllowed" /> 只在前兩項成立時才呼叫。
    /// </summary>
    internal static bool QueenHeldForWildfire(bool wildfireLearned, float wildfireRemaining, float gcd,
        System.Func<bool> wildfireAllowed) =>
        wildfireLearned && wildfireRemaining <= gcd && wildfireAllowed();
}
