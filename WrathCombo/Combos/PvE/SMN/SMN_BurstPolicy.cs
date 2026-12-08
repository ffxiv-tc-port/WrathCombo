using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     召喚（含秘術師）接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     亞靈神是三神的唯一來源（固定 60 秒節奏），扣住會整輪往後延，所以預設不勾。
/// </summary>
internal static class SmnBurstPolicy
{
    /// <summary> 設定 <c>SMN_Burst_Hold</c> 的索引，只能追加。 </summary>
    internal enum Slot
    {
        SearingLight = 0,
        SearingFlash = 1,
        Fester = 2,
        Demi = 3,
    }

    private static BurstProfile? _p;

    internal static BurstProfile Profile => _p ??= Build();

    private static BurstProfile Build() => new(27,
    [
        new(0, BurstCategory.RaidBuff, [25801], HoldRule.Always, true),
        new(1, BurstCategory.BurstOgcd, [36991], HoldRule.UnlessExpiring, true, ExpireStatus: 3873, ExpireLeadSeconds: 10f),
        new(2, BurstCategory.GaugeSpender, [181, 36990, 3578], HoldRule.SpendAtCap, true),
        new(3, BurstCategory.Summon, [25800, 3581, 7427, 25831, 36992], HoldRule.Always, false),
    ]);

    /// <summary> 潰爛爆發系：以太超流只來自能量吸收，它一個 GCD 內轉好時層數還在＝會被拖延，先放掉。 </summary>
    internal static HoldFacts FesterFacts(int aetherflowStacks, float drainCooldown, float gcd) =>
        new(aetherflowStacks, 2, 0f, aetherflowStacks > 0 && drainCooldown <= gcd);

    /// <summary>
    ///     灼熱之光被保留扣住時，所有「等灼熱之光」的對齊都當成不會有灼熱之光，
    ///     否則能量吸收、潰爛爆發、亞靈神能力技整段放不出來。
    /// </summary>
    internal static bool SearingPlanned(bool planned, bool searingHeld) => planned && !searingHeld;

    /// <summary> 亞靈神等灼熱之光 3～8 秒：爆發時不等；灼熱之光被扣住時也不等（等不到）。 </summary>
    internal static bool DemiDriftWait(in BurstContext ctx, bool driftCheck, bool searingHeld) =>
        !BurstRules.GateOpen(ctx, GateKind.AlignmentWait, !(driftCheck && !searingHeld));
}
