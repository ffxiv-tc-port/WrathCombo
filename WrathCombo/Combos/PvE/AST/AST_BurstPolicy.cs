using System;
using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     占星術士接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     契約：只用在輸出分支；治療（含治療卡、王冠之貴婦、天宮圖等）、復活、減傷不呼叫本檔＝補血優先、爆發不放行也不扣。
///     燒灼系、神諭（占卜附帶的預備）、大宇宙永不保留；光速只有「對齊占卜」那一格跟著占卜扣（移動用的照常）。
///     <see cref="BurstMode.Auto" /> 時每個函式都回傳呼叫端給的舊答案。
/// </summary>
internal static class AstBurstPolicy
{
    /// <summary> 設定 <c>AST_Burst_Hold</c> 的索引；只能追加。 </summary>
    internal enum Slot
    {
        Divination = 0,
        Card = 1,
        Lord = 2,
        EarthlyStar = 3,
    }

    internal const int SlotCount = 4;

    private static BurstProfile? _p;

    /// <summary>
    ///     出卡與王冠之領主是 SpendAtCap：抽卡好了（下一次抽卡會蓋掉手上的牌）就照放，抽卡節奏不變、手上隨時有一張留給爆發。
    ///     地星會補血（星體爆轟回復周圍隊友），預設不勾。
    /// </summary>
    internal static BurstProfile Profile => _p ??= Build();

    private static BurstProfile Build() => new(33,
    [
        new(0, BurstCategory.RaidBuff, [16552], HoldRule.Always, true),
        new(1, BurstCategory.BurstOgcd, [37019], HoldRule.SpendAtCap, true),
        new(2, BurstCategory.BurstOgcd, [7444], HoldRule.SpendAtCap, true),
        new(3, BurstCategory.BurstOgcd, [7439], HoldRule.Always, false),
    ]);

    internal static bool Held(in BurstContext ctx, ReadOnlySpan<bool> on, Slot slot, bool drawReady = false) =>
        BurstJobKit.Held(ctx, on, Profile, (int)slot, new HoldFacts(0, 0, 0f, drawReady));

    /// <summary> 占卜：爆發時不看「目標血量低於多少不放」（簡易模式的 10% 也算）；保留時有勾就不放。 </summary>
    internal static bool DivinationAllowed(in BurstContext ctx, ReadOnlySpan<bool> on, bool hpGateAllows) =>
        BurstRules.GateOpen(ctx, GateKind.TargetHpCutoff, hpGateAllows) && !Held(ctx, on, Slot.Divination);

    /// <summary>
    ///     出卡（<see cref="Slot.Card" />）或王冠之領主（<see cref="Slot.Lord" />）：爆發時不等占卜；
    ///     保留時有勾就扣，抽卡好了照放。<paramref name="poolGateAllows" />＝進階「等占卜再出」的舊答案（簡易模式傳 true）。
    /// </summary>
    internal static bool CardAllowed(in BurstContext ctx, ReadOnlySpan<bool> on, Slot slot, bool poolGateAllows, bool drawReady) =>
        BurstRules.GateOpen(ctx, GateKind.AlignmentWait, poolGateAllows) && !Held(ctx, on, slot, drawReady);

    /// <summary> 進階「光速對齊占卜」（占卜冷卻剩 5 秒內就放）：占卜被扣住時冷卻一直是 0，不放，免得保留期間把光速層數耗光。 </summary>
    internal static bool LightspeedBurstAllowed(in BurstContext ctx, ReadOnlySpan<bool> on) =>
        !Held(ctx, on, Slot.Divination);
}
