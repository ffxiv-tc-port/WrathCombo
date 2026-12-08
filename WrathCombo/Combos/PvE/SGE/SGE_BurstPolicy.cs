using System;
using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     賢者接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     契約：只用在輸出分支；治療、心關、拯救、蛇膽保護（靈橡清汁）、復活、減傷不呼叫本檔＝補血優先、爆發不放行也不扣。
///     均衡注藥／均衡失衡、箭毒、魂靈風息、根素永不保留。<see cref="BurstMode.Auto" /> 時每個函式都回傳呼叫端給的舊答案。
/// </summary>
internal static class SgeBurstPolicy
{
    /// <summary> 設定 <c>SGE_Burst_Hold</c> 的索引；只能追加。 </summary>
    internal enum Slot
    {
        Phlegma = 0,
        Psyche = 1,
    }

    internal const int SlotCount = 2;

    private static BurstProfile? _p;

    /// <summary> 發炎是 SpendAtCap：滿層時放一層（充能不停），其餘留到爆發。 </summary>
    internal static BurstProfile Profile => _p ??= Build();

    private static BurstProfile Build() => new(40,
    [
        new(0, BurstCategory.ChargeSkill, [24289, 24307, 24313], HoldRule.SpendAtCap, true),
        new(1, BurstCategory.BurstOgcd, [37033], HoldRule.Always, true),
    ]);

    internal static bool PhlegmaHeld(in BurstContext ctx, ReadOnlySpan<bool> on, uint charges, int maxCharges) =>
        BurstJobKit.Held(ctx, on, Profile, (int)Slot.Phlegma, HoldFacts.ForCharges(charges, maxCharges));

    internal static bool PsycheHeld(in BurstContext ctx, ReadOnlySpan<bool> on) =>
        BurstJobKit.Held(ctx, on, Profile, (int)Slot.Psyche, default);

    /// <summary> 發炎「保留的充能數」：爆發時歸零（全部打掉）。 </summary>
    internal static int PhlegmaReserve(in BurstContext ctx, int configured) => BurstJobKit.PoolOrZero(ctx, configured);

    /// <summary> 發炎「等心神風息」：爆發時不等。 </summary>
    internal static bool PhlegmaAligned(in BurstContext ctx, bool legacyAligned) =>
        BurstRules.GateOpen(ctx, GateKind.AlignmentWait, legacyAligned);
}
