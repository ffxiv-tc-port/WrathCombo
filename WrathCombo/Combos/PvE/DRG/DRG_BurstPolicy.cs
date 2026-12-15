using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     龍騎士（含槍術士）接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     連擊、龍槍與櫻花怒放維持、紅蓮龍血期間的技能（死者之岸、墜星衝等）、各種預備屬一般循環，永不保留；
///     位移技照舊判 DashAllowed，爆發也不放行。
/// </summary>
internal static class DrgBurstPolicy
{
    /// <summary> 設定 <c>DRG_Burst_Hold</c> 的索引，只能追加。 </summary>
    internal enum Slot
    {
        LanceCharge = 0,
        BattleLitany = 1,
        LifeSurge = 2,
        Geirskogul = 3,
        DragonfireDive = 4,
        Jump = 5,
    }

    private static BurstProfile? _p;

    internal static BurstProfile Profile => _p ??= Build();

    // 龍劍只扣最後一層：88 級前 1 層＝整格扣住，88 級起滿 2 層照放一次。跳躍 30 秒冷卻、扣了只多 1 發，預設不扣。
    private static BurstProfile Build() => new(22,
    [
        new(0, BurstCategory.SelfBuff, [85], HoldRule.Always, true),
        new(1, BurstCategory.RaidBuff, [3557], HoldRule.Always, true),
        new(2, BurstCategory.ChargeSkill, [83], HoldRule.KeepLastCharge, true),
        new(3, BurstCategory.BurstOgcd, [3555], HoldRule.Always, true),
        new(4, BurstCategory.BurstOgcd, [96], HoldRule.Always, true),
        new(5, BurstCategory.BurstOgcd, [92, 16478], HoldRule.Always, false),
    ]);

    /// <summary>
    ///     等對齊對象的舊閘門：爆發時放行；保留中對齊對象被扣住（這段時間不會來）＝當成沒學，不等它。其他情況照舊閘門。
    /// </summary>
    internal static bool AlignOpen(in BurstContext ctx, bool partnerHeld, bool legacy) =>
        BurstRules.GateOpen(ctx, GateKind.AlignmentWait, legacy) || ctx.Mode == BurstMode.Hold && partnerHeld;
}
