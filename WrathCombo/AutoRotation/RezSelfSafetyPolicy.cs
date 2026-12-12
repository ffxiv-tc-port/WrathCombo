namespace WrathCombo.AutoRotation;

/// <summary>
///     自動復活前的自保判斷：純函式，不碰遊戲物件，離線探針直接編譯本檔。
/// </summary>
internal static class RezSelfSafetyPolicy
{
    /// <summary> 被這麼多隻以上的敵人選中才算「正在挨打」。 </summary>
    internal const int MinAttackers = 2;

    /// <summary>
    ///     自己血量低於 <paramref name="thresholdPct" />％、而且被 ≥<see cref="MinAttackers" /> 隻敵人選中時先不拉人，
    ///     即刻詠唱與 GCD 留給自保／自補。門檻 0＝不檢查（舊行為）。
    /// </summary>
    internal static bool HoldRez(int thresholdPct, float myHpPct, int enemiesTargetingMe) =>
        thresholdPct > 0 && myHpPct < thresholdPct && enemiesTargetingMe >= MinAttackers;

    /// <summary> 呼叫端只在血量已低於門檻時才去數敵人（數敵人要掃物件表）。 </summary>
    internal static bool NeedsAttackerCount(int thresholdPct, float myHpPct) =>
        thresholdPct > 0 && myHpPct < thresholdPct;
}
