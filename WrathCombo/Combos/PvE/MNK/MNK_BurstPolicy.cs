using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     武僧（含格鬥家）接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     身形連擊、震腳中的三發、必殺技、鬥氣消耗、乾坤鬥氣彈／絕空拳預備屬一般循環，永不保留（扣的是開始，不是中途）。
/// </summary>
internal static class MnkBurstPolicy
{
    /// <summary> 設定 <c>MNK_Burst_Hold</c> 的索引，只能追加。 </summary>
    internal enum Slot
    {
        PerfectBalance = 0,
        Brotherhood = 1,
        RiddleOfFire = 2,
        RiddleOfWind = 3,
    }

    private static BurstProfile? _p;

    internal static BurstProfile Profile => _p ??= Build();

    // 震腳只扣到滿層：滿 2 次照放一次，充能不停。
    private static BurstProfile Build() => new(20,
    [
        new(0, BurstCategory.ChargeSkill, [69], HoldRule.SpendAtCap, true),
        new(1, BurstCategory.RaidBuff, [7396], HoldRule.Always, true),
        new(2, BurstCategory.SelfBuff, [7395], HoldRule.Always, true),
        new(3, BurstCategory.SelfBuff, [25766], HoldRule.Always, false),
    ]);

    /// <summary>
    ///     等對齊對象的舊閘門：爆發時放行；保留中對齊對象被扣住（這段時間不會來）＝當成沒學，不等它，
    ///     免得沒勾的技能跟著被鎖死或讓預備過期。其他情況照舊閘門。
    /// </summary>
    internal static bool AlignOpen(in BurstContext ctx, bool partnerHeld, bool legacy) =>
        BurstRules.GateOpen(ctx, GateKind.AlignmentWait, legacy) || ctx.Mode == BurstMode.Hold && partnerHeld;
}
