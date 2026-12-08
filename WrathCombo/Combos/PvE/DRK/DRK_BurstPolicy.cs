using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     暗黑騎士接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     連擊、暗黑維持、暗技、血亂連段與層數、掠影的蔑視、腐穢黑暗、量表溢出屬一般循環，永不保留；減傷與打斷不經過這裡。
/// </summary>
internal static class DrkBurstPolicy
{
    /// <summary> 設定 <c>DRK_Burst_Hold</c> 的索引，只能追加。 </summary>
    internal enum Slot
    {
        LivingShadow = 0,
        Delirium = 1,
        SaltedEarth = 2,
        CarveAndSpit = 3,
        Shadowbringer = 4,
        BloodSpender = 5,
        ManaSpender = 6,
    }

    private static BurstProfile? _p;

    internal static BurstProfile Profile => _p ??= Build();

    private static BurstProfile Build() => new(32,
    [
        new(0, BurstCategory.Summon, [16472], HoldRule.Always, true),
        new(1, BurstCategory.SelfBuff, [7390, 3625], HoldRule.Always, true),
        new(2, BurstCategory.BurstOgcd, [3639], HoldRule.Always, true),
        new(3, BurstCategory.BurstOgcd, [3643, 3641], HoldRule.Always, true),
        new(4, BurstCategory.ChargeSkill, [25757], HoldRule.SpendAtCap, true),
        new(5, BurstCategory.GaugeSpender, [7392, 7391], HoldRule.SpendAtCap, true),
        new(6, BurstCategory.GaugeSpender, [16467, 16466, 16470, 16469], HoldRule.SpendAtCap, true),
    ]);

    /// <summary>
    ///     「等錨點（掠影示現／血亂）冷卻走到某段」這類對齊等待：保留中錨點被扣住、而這一槽此刻不扣時放行（不然等於跟著扣到爆發）；
    ///     <paramref name="openInBurst" />＝爆發時也放行。其他情況照舊閘門。
    /// </summary>
    internal static bool AnchorWaitOpen(in BurstContext ctx, bool anchorHeld, bool slotHeld, bool legacy, bool openInBurst = true) =>
        legacy || openInBurst && ctx.Mode == BurstMode.Burst || ctx.Mode == BurstMode.Hold && anchorHeld && !slotHeld;

    /// <summary> 血亂槽只在學會血亂後扣：68 級前的嗜血只回 MP，扣住只會少放。 </summary>
    internal static bool DeliriumHeld(bool slotHeld, bool deliriumLearned) => slotHeld && deliriumLearned;

    /// <summary> 範圍的吸血深淵：自身血量 ≤ 門檻時是回血用，永不扣；只在當輸出用（3 隻以上、血量健康）時扣。 </summary>
    internal static bool DrainHeld(bool slotHeld, float playerHpPercent, int selfHpThreshold) =>
        slotHeld && playerHpPercent > selfHpThreshold;
}
