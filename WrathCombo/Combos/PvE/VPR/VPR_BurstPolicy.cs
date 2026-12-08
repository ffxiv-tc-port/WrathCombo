using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     毒蛇劍士接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     65 級前整張表都學不到＝空策略（死者宮殿 51 層以上同步 60 級就是這樣）。
/// </summary>
internal static class VprBurstPolicy
{
    /// <summary> 設定 <c>VPR_Burst_Hold</c> 的索引，只能追加。 </summary>
    internal enum Slot
    {
        SerpentsIre = 0,
        Reawaken = 1,
        UncoiledFury = 2,
        Vicewinder = 3,
        Vicepit = 4,
    }

    /// <summary> 祖靈降臨：靈力值 ≥ 此值時下一個參之牙（+10）可能溢出，先放。 </summary>
    internal const int OfferingCap = 90;

    private static BurstProfile? _p;

    internal static BurstProfile Profile => _p ??= Build();

    // 祖靈降臨一列掛兩條規則：靈力值快溢出或祖靈降臨預備快到期，任一成立就放。
    private static BurstProfile Build() => new(41,
    [
        new(0, BurstCategory.BurstOgcd, [34647], HoldRule.Always, true),
        new(1, BurstCategory.BurstGcd, [34626], HoldRule.SpendAtCap | HoldRule.UnlessExpiring, true, ExpireStatus: 3671,
            ExpireLeadSeconds: 8f),
        new(2, BurstCategory.GaugeSpender, [34633], HoldRule.SpendAtCap, true),
        new(3, BurstCategory.ChargeSkill, [34620], HoldRule.KeepLastCharge, true),
        new(4, BurstCategory.ChargeSkill, [34623], HoldRule.KeepLastCharge, true),
    ]);

    /// <param name="readyRemaining"> 祖靈降臨預備剩餘秒數（不在身上＝0）。 </param>
    internal static HoldFacts ReawakenFacts(int serpentOffering, float readyRemaining) =>
        new(0, 0, readyRemaining, serpentOffering >= OfferingCap);

    /// <summary> 飛蛇之魂上限：82～87 級 2 層、88 級起 3 層。 </summary>
    internal static HoldFacts CoilFacts(int coilStacks, bool enhancedRattle) =>
        HoldFacts.ForCharges((uint)coilStacks, enhancedRattle ? 3 : 2);

    /// <summary> 爆發中祖靈降臨不等 1 分鐘／2 分鐘窗：靈力值夠（或有預備）就開，其餘前置照舊。 </summary>
    internal static bool ReawakenBurstNow(in BurstContext ctx, int serpentOffering, bool hasReady) =>
        ctx.Mode == BurstMode.Burst && (serpentOffering >= 50 || hasReady);
}
