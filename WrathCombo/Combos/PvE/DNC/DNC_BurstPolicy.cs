using System;
using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     舞者接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     只擋「開始」技巧舞步；已經在跳的舞步與結束動作、標準舞步（30 秒、增益要維持）、提拉納、流星舞、
///     扇舞・急／終與各觸發技（30 秒內會過期）屬一般循環，永不保留。
/// </summary>
internal static class DncBurstPolicy
{
    /// <summary> 設定 <c>DNC_Burst_Hold</c> 的索引，只能追加。 </summary>
    internal enum Slot
    {
        Feathers = 0,
        TechnicalStep = 1,
        Devilment = 2,
        Flourish = 3,
        SaberDance = 4,
        LastDance = 5,
    }

    /// <summary> 幻扇上限。 </summary>
    internal const int FeatherCap = 4;

    /// <summary> 劍舞：伶俐 ≥ 此值時再存可能溢出，放掉一發。 </summary>
    internal const int EspritCap = 85;

    /// <summary> 爆發時劍舞的最低伶俐（劍舞消耗量）。 </summary>
    internal const int SaberCost = 50;

    /// <summary> 爆發時進攻之探戈只在技巧舞步這麼多秒內轉好時等它。 </summary>
    internal const float TechSoonSeconds = 5f;

    private static BurstProfile? _p;

    internal static BurstProfile Profile => _p ??= Build();

    private static BurstProfile Build() => new(38,
    [
        new(0, BurstCategory.GaugeSpender, [16007, 16008], HoldRule.SpendAtCap, true),
        new(1, BurstCategory.RaidBuff, [15998], HoldRule.Always, true),
        new(2, BurstCategory.SelfBuff, [16011], HoldRule.Always, true),
        new(3, BurstCategory.SelfBuff, [16013], HoldRule.Always, true),
        new(4, BurstCategory.GaugeSpender, [16005, 36985], HoldRule.SpendAtCap | HoldRule.UnlessExpiring, true, ExpireStatus: 3869,
            ExpireLeadSeconds: 5f),
        new(5, BurstCategory.BurstGcd, [36983], HoldRule.UnlessExpiring, true, ExpireStatus: 3867, ExpireLeadSeconds: 4f),
    ]);

    /// <summary> 幻扇滿 4 根、而且身上有會再給幻扇的觸發（下一個觸發技會溢出）才放一根。 </summary>
    internal static HoldFacts FeatherFacts(int feathers, bool procPending) =>
        new(0, 0, 0f, feathers >= FeatherCap && procPending);

    /// <param name="dawnReadyRemaining"> 拂曉舞預備剩餘秒數（不在身上＝0）。 </param>
    internal static HoldFacts SaberFacts(int esprit, float dawnReadyRemaining) =>
        new(0, 0, dawnReadyRemaining, esprit >= EspritCap);

    /// <summary>
    ///     進攻之探戈的對齊（現行：技巧舞步結束中或 70 級前）：技巧舞步被扣住（等不到）時放行；
    ///     爆發時技巧舞步不在 5 秒內轉好也放行，轉好在即就照舊等它跳完。
    /// </summary>
    internal static bool DevilmentAligned(in BurstContext ctx, bool legacy, bool techHeld, bool techLearned, float techCd) =>
        legacy || techHeld || ctx.Mode == BurstMode.Burst && (!techLearned || techCd > TechSoonSeconds);

    /// <summary> 百花爭艷等進攻之探戈的對齊：爆發時、或探戈被扣住時放行；其餘前置（觸發技沒用完不放）照舊。 </summary>
    internal static bool FlourishAligned(in BurstContext ctx, bool legacy, bool devilmentHeld) =>
        BurstRules.GateOpen(ctx, GateKind.AlignmentWait, legacy || devilmentHeld);

    /// <summary> 70 級起幻扇只在技巧舞步結束中全倒（現行）；爆發時有就倒。 </summary>
    internal static bool FeatherBurstWindow(in BurstContext ctx, bool hasTechnicalFinish) =>
        BurstRules.GateOpen(ctx, GateKind.AlignmentWait, hasTechnicalFinish);

    /// <summary> 進階劍舞的伶俐門檻：爆發時降到 50（劍舞消耗量）；使用者設得更低照他的。 </summary>
    internal static int SaberThreshold(in BurstContext ctx, int configured) =>
        BurstRules.GateOpen(ctx, GateKind.AlignmentWait, false) ? Math.Min(configured, SaberCost) : configured;
}
