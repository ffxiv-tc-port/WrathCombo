using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     繪靈法師接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     彩繪（動物／武器／風景）是準備不是消耗：保留期間照常畫好。紅綠藍、青黃紫連段、神聖之白、
///     重錘連擊（30 秒到期）、天星棱光、彩虹點滴、移動中的隕星之黑永不保留。
/// </summary>
internal static class PctBurstPolicy
{
    /// <summary> 設定 <c>PCT_Burst_Hold</c> 的索引，只能追加。 </summary>
    internal enum Slot
    {
        StarryMuse = 0,
        LivingMuse = 1,
        MogOfTheAges = 2,
        SteelMuse = 3,
        SubtractivePalette = 4,
        CometInBlack = 5,
    }

    /// <summary> 隕星之黑：調色值 ≥ 此值時下一個水花之藍（+25）會溢出（色調反轉期間不能減色混合）。 </summary>
    internal const int PaletteCometCap = 75;

    /// <summary> 白色顏料上限。 </summary>
    internal const int PaintCap = 5;

    /// <summary> 被扣住的星空構想當成「一整個冷卻之後才會來」：等它的對齊全部不成立。 </summary>
    internal const float HeldCooldown = 120f;

    private static BurstProfile? _p;

    internal static BurstProfile Profile => _p ??= Build();

    // 重錘構想 86 級前只有 1 次：KeepLastCharge 在單次時整格扣住，2 次起只扣最後一次。
    private static BurstProfile Build() => new(42,
    [
        new(0, BurstCategory.RaidBuff, [34675, 35349], HoldRule.Always, true),
        new(1, BurstCategory.ChargeSkill, [35347, 34670, 34671, 34672, 34673], HoldRule.SpendAtCap, true),
        new(2, BurstCategory.BurstOgcd, [34676, 34677], HoldRule.SpendAtCap, true),
        new(3, BurstCategory.ChargeSkill, [35348, 34674], HoldRule.KeepLastCharge, true),
        new(4, BurstCategory.GaugeSpender, [34683], HoldRule.SpendAtCap, true),
        new(5, BurstCategory.GaugeSpender, [34663], HoldRule.SpendAtCap, true),
    ]);

    /// <summary> 莫古利激流／馬蒂恩懲罰：動物構想滿格（下一隻構想要放、可能蓋掉標識）時放。 </summary>
    internal static HoldFacts MogFacts(uint livingCharges, int livingMax) =>
        new(0, 0, 0f, livingMax > 0 && livingCharges >= livingMax);

    /// <summary> 減色混合：調色值 100，或身上有減色混合預備（免費的那一發）。 </summary>
    internal static HoldFacts PaletteFacts(int palette, bool spectrum) => new(0, 0, 0f, palette >= 100 || spectrum);

    internal static HoldFacts CometFacts(int palette, int paint) =>
        new(0, 0, 0f, palette >= PaletteCometCap || paint >= PaintCap);

    /// <summary> 等星空構想的對齊用的冷卻：被扣住時當成一整個冷卻之後（彩繪的預畫窗不套這個）。 </summary>
    internal static float ScenicCd(bool scenicHeld, float cooldownRemaining) =>
        scenicHeld ? HeldCooldown : cooldownRemaining;

    /// <summary>
    ///     保留期間莫古利有勾、此刻要放（動物構想滿格才會放行它）：動物構想讓一個能力技窗，先放莫古利，免得下一隻翅膀構想把標識蓋掉。
    ///     <paramref name="mogNow" />＝莫古利這一窗的完整判斷（含保留）。莫古利沒勾＝照現行順序。
    /// </summary>
    internal static bool LivingDefersToMog(in BurstContext ctx, System.ReadOnlySpan<bool> on, bool mogNow) =>
        ctx.Mode == BurstMode.Hold && BurstRules.SlotOn(on, (int)Slot.MogOfTheAges) && mogNow;
}
