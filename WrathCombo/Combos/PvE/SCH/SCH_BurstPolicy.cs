using System;
using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     學者接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔（連同 Data/BurstArbiter.cs、BossHpWindow.cs）。
///     契約：只用在輸出分支；治療分支（含治療的轉化、生命活性法）不呼叫本檔＝補血優先、爆發不放行也不扣。
///     <see cref="BurstMode.Auto" /> 時每個函式都回傳呼叫端給的舊答案。
/// </summary>
internal static class SchBurstPolicy
{
    /// <summary> 設定 <c>SCH_Burst_Hold</c> 的索引；只能追加。 </summary>
    internal enum Slot
    {
        ChainStratagem = 0,
        BanefulImpaction = 1,
        EnergyDrain = 2,
        Dissipation = 3,
    }

    internal const int SlotCount = 4;

    private static BurstProfile? _profile;

    /// <summary>
    ///     吸取能量是 SpendAtCap：乙太超流快轉好時照常清層（否則乙太超流跟著漂移），只扣掉提早清層（替轉化騰層）的那些。
    ///     轉化只在輸出分支的「轉化當輸出技」開著時才會被這一槽扣到。乙太超流、毒化、毀滅系永不保留。
    /// </summary>
    internal static BurstProfile Profile => _profile ??= Build();

    private static BurstProfile Build() => new(28,
    [
        new(0, BurstCategory.RaidBuff, [7436], HoldRule.Always, true),
        new(1, BurstCategory.BurstOgcd, [37012], HoldRule.UnlessExpiring, true, ExpireStatus: 3882),
        new(2, BurstCategory.GaugeSpender, [167], HoldRule.SpendAtCap, true),
        new(3, BurstCategory.GaugeSpender, [3587], HoldRule.Always, true),
    ]);

    private static bool[]? _defaultHold;

    /// <summary> 簡易模式沒有勾選介面：用 profile 的預設勾選。 </summary>
    internal static bool[] DefaultHold => _defaultHold ??= Array.ConvertAll(Profile.Slots, s => s.DefaultOn);

    internal static bool SlotHeld(in BurstContext ctx, ReadOnlySpan<bool> stored, Slot slot, in HoldFacts facts) =>
        ctx.Mode == BurstMode.Hold && BurstRules.SlotOn(stored, (int)slot) &&
        BurstRules.Holds(Profile.Slots[(int)slot], facts);

    /// <summary>
    ///     吸取能量的時機（不含等連環計）：<paramref name="legacyDue" />＝舊條件（乙太超流快轉好，或替轉化清層）；
    ///     <paramref name="aetherflowDue" />＝其中「乙太超流快轉好」那一半。爆發＝有層數就放；保留＝只剩快轉好的那一半。
    /// </summary>
    internal static bool EnergyDrainDue(in BurstContext ctx, ReadOnlySpan<bool> stored, bool aetherflowDue, bool legacyDue) =>
        BurstRules.GateOpen(ctx, GateKind.AlignmentWait, legacyDue) &&
        !SlotHeld(ctx, stored, Slot.EnergyDrain, new HoldFacts(0, 0, 0f, aetherflowDue));

    /// <summary> 連環計：爆發時不看目標血量門檻；保留時有勾就不放。 </summary>
    internal static bool ChainAllowed(in BurstContext ctx, ReadOnlySpan<bool> stored, bool hpCutoffAllows) =>
        BurstRules.GateOpen(ctx, GateKind.TargetHpCutoff, hpCutoffAllows) &&
        !SlotHeld(ctx, stored, Slot.ChainStratagem, default);
}
