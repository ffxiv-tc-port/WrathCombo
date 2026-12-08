namespace WrathCombo.Combos.PvE;

/// <summary> 龍騎士的純判斷：不碰遊戲物件，離線探針直接編譯本檔。 </summary>
internal static class DrgPolicy
{
    /// <summary>
    ///     龍劍的時機條件（下一發是哪一招另外判）：猛槍或戰鬥連禱在身上，或龍劍快滿層
    ///     （滿層，或差一層而下一層在 <paramref name="capWindow" /> 秒內回來）。不看紅蓮龍血：它只有 20 秒／60 秒，龍劍冷卻 40 秒。
    ///     最大層數讀不到（0）時只認增益。
    /// </summary>
    internal static bool LifeSurgeTiming(bool lanceOrLitany, int charges, int maxCharges, float nextChargeIn, float capWindow) =>
        lanceOrLitany ||
        maxCharges > 0 && (charges >= maxCharges || charges == maxCharges - 1 && nextChargeIn <= capWindow);

    /// <summary>
    ///     幻象衝：紅蓮龍血中就放；否則等到預備剩不到一個 GCD（最後一個插入窗）才放，
    ///     武神槍 3 秒內會好時再等它，但預備剩不到 3 秒就不等。
    /// </summary>
    internal static bool MirageDiveNow(bool lotdActive, float diveReadyLeft, float gcd, float geirskogulCooldown) =>
        lotdActive || diveReadyLeft <= Gcd(gcd) && (geirskogulCooldown > 3 || diveReadyLeft < 3);

    /// <summary> 櫻花怒放的持續傷害沒了，或在開膛槍線打到它之前（約兩個 GCD）就會到期：走開膛槍線。 </summary>
    internal static bool ChaosThrustDue(bool hasDot, float dotLeft, float gcd) =>
        !hasDot || dotLeft < 2 * Gcd(gcd);

    /// <summary> 範圍進階：死天槍（40 級）學會前、選項開著時整段改走簡易的單體循環（那時範圍沒有能用的範圍技）。 </summary>
    internal static bool AoEUsesSingleTarget(bool doomSpikeLearned, bool lowLevelSingleTargetOption) =>
        lowLevelSingleTargetOption && !doomSpikeLearned;

    /// <summary>
    ///     範圍的貫穿尖：死天槍學會後，打不到死天槍（10 米直線）才丟；3～10 米死天槍打得到，丟貫穿尖是虧的。
    ///     死天槍未學時退回「離開近戰距離」。
    /// </summary>
    internal static bool AoEPiercingTalon(bool doomSpikeLearned, bool inDoomSpikeRange, bool inMeleeRange) =>
        doomSpikeLearned ? !inDoomSpikeRange : !inMeleeRange;

    // 還沒放過任何 GCD 時遊戲回 0；用基準 2.5 秒，免得門檻變成 0。
    private static float Gcd(float gcd) => gcd > 0 ? gcd : 2.5f;
}
