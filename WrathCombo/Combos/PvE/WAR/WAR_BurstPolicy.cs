using System;
using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     戰士（含斧術士）接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     解放層數、連擊、戰場風暴維持、飛斧屬一般循環，永不保留。
/// </summary>
internal static class WarBurstPolicy
{
    /// <summary> 設定 <c>WAR_Burst_Hold</c> 的索引，只能追加。 </summary>
    internal enum Slot
    {
        InnerRelease = 0,
        Infuriate = 1,
        FellCleave = 2,
        Decimate = 3,
        Onslaught = 4,
        Upheaval = 5,
        InnerChaos = 6,
        PrimalRend = 7,
        PrimalRuination = 8,
        PrimalWrath = 9,
    }

    private static BurstProfile? _p;

    internal static BurstProfile Profile => _p ??= Build();

    private static BurstProfile Build() => new(21,
    [
        new(0, BurstCategory.SelfBuff, [38, 7389], HoldRule.Always, true),
        new(1, BurstCategory.ChargeSkill, [52], HoldRule.KeepLastCharge, true),
        new(2, BurstCategory.GaugeSpender, [49, 3549, 16465], HoldRule.SpendAtCap, true),
        new(3, BurstCategory.GaugeSpender, [51, 3550, 16463], HoldRule.SpendAtCap, true),
        new(4, BurstCategory.ChargeSkill, [7386], HoldRule.SpendAtCap, true),
        new(5, BurstCategory.BurstOgcd, [7387, 25752], HoldRule.Always, false),
        new(6, BurstCategory.BurstGcd, [16465, 16463], HoldRule.UnlessExpiring, true, ExpireStatus: 1897, ExpireLeadSeconds: 6f),
        new(7, BurstCategory.BurstGcd, [25753], HoldRule.UnlessExpiring, true, ExpireStatus: 2624, ExpireLeadSeconds: 10f),
        new(8, BurstCategory.BurstGcd, [36925], HoldRule.UnlessExpiring, true, ExpireStatus: 3834, ExpireLeadSeconds: 6f),
        new(9, BurstCategory.BurstOgcd, [36924], HoldRule.UnlessExpiring, true, ExpireStatus: 3901, ExpireLeadSeconds: 6f),
    ]);

    /// <summary>
    ///     獸魂該放掉一發：下一個連擊會溢出；或戰嚎次數已滿（停止充能）而獸魂擋住了戰嚎（戰嚎要獸魂 ≤ 50 才放）。
    ///     <paramref name="infuriateInUse" />＝這套循環會放戰嚎；不會放時不為它消耗。
    /// </summary>
    internal static bool SpenderAtCap(int gauge, int nextComboGauge, bool infuriateInUse, uint infuriateCharges,
        ushort infuriateMax) =>
        gauge + nextComboGauge > 100 ||
        infuriateInUse && infuriateMax > 0 && infuriateCharges >= infuriateMax && gauge >= 50;

    /// <summary>
    ///     消耗技（裂石飛環系或地毀人亡系）此刻要不要扣。有解放層數＝免費的那幾發，不扣。
    ///     原初的混沌中（狂魂／混沌旋風）改看 <see cref="Slot.InnerChaos" />：勾了才扣、快到期就放；溢出照樣放。
    /// </summary>
    /// <param name="spenderSlot"> <see cref="Slot.FellCleave" /> 或 <see cref="Slot.Decimate" />（範圍循環在少怪時也可能打單體消耗技）。 </param>
    /// <param name="chaosSpender"> 這一發是狂魂或混沌旋風。 </param>
    /// <param name="chaosRemaining"> 原初的混沌剩餘秒數（不在身上＝0）。 </param>
    internal static bool SpenderHeld(in BurstContext ctx, ReadOnlySpan<bool> on, Slot spenderSlot, bool hasReleaseStacks,
        bool chaosSpender, float chaosRemaining, bool atCap)
    {
        if (ctx.Mode != BurstMode.Hold || hasReleaseStacks)
            return false;

        var gaugeFacts = new HoldFacts(0, 0, 0f, atCap);
        if (!chaosSpender)
            return BurstJobKit.Held(ctx, on, Profile, (int)spenderSlot, gaugeFacts);

        return BurstJobKit.Held(ctx, on, Profile, (int)Slot.InnerChaos, HoldFacts.ForStatus(chaosRemaining)) &&
               BurstRules.Holds(Profile.Slots[(int)spenderSlot], gaugeFacts);
    }

    /// <summary> 爆發時消耗門檻降到 50（不再存到 90）；使用者設得更低就照他的。 </summary>
    internal static int SpendGauge(in BurstContext ctx, int configured) =>
        BurstRules.GateOpen(ctx, GateKind.AlignmentWait, false) ? Math.Min(configured, 50) : configured;
}
