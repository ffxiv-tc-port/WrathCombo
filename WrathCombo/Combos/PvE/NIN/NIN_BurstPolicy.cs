using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     忍者（含雙劍師）接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     保留只擋「開始」：結印中（含忍術、天地人的後續）一律照舊；連擊、風纏、雷遁蓄層、各種預備屬一般循環，永不保留。
/// </summary>
internal static class NinBurstPolicy
{
    /// <summary> 設定 <c>NIN_Burst_Hold</c> 的索引，只能追加。 </summary>
    internal enum Slot
    {
        TrickAttack = 0,
        Mug = 1,
        Kassatsu = 2,
        Assassinate = 3,
        TenChiJin = 4,
        Bunshin = 5,
        Meisui = 6,
        Ninki = 7,
    }

    /// <summary> 忍氣 ≥ 此值時下一次累積可能溢出，照放（同舊循環「攻其不備前先用掉」的門檻）。 </summary>
    internal const int NinkiCap = 85;

    private static BurstProfile? _p;

    internal static BurstProfile Profile => _p ??= Build();

    // 攻其不備一列連同準備用的水遁／風遁一起扣（分開扣會鎖死）；身上已有忍隱而快到期時照放，免得白燒一層。
    private static BurstProfile Build() => new(30,
    [
        new(0, BurstCategory.BurstOgcd, [2258, 36958], HoldRule.UnlessExpiring, true, ExpireStatus: 3848, ExpireLeadSeconds: 6f),
        new(1, BurstCategory.RaidBuff, [2248, 36957], HoldRule.Always, true),
        new(2, BurstCategory.SelfBuff, [2264], HoldRule.Always, true),
        new(3, BurstCategory.BurstOgcd, [2246, 3566], HoldRule.Always, true),
        new(4, BurstCategory.BurstOgcd, [7403], HoldRule.Always, true),
        new(5, BurstCategory.Summon, [16493], HoldRule.Always, true),
        new(6, BurstCategory.SelfBuff, [16489], HoldRule.Always, true),
        new(7, BurstCategory.GaugeSpender, [7402, 7401], HoldRule.SpendAtCap, true),
    ]);

    internal static HoldFacts NinkiFacts(int ninki) => new(0, 0, 0f, ninki >= NinkiCap);

    /// <summary>
    ///     各個「攻其不備窗」判斷要用的冷卻：攻其不備被扣住＝這段時間不會來，當成冷卻還很久
    ///     （不為它存雷遁、不開水遁、夢幻三段等不等它），其餘照實際冷卻。
    /// </summary>
    internal static float TrickCdForWindows(bool trickHeld, float cooldown) => trickHeld ? float.MaxValue : cooldown;

    /// <summary>
    ///     等對齊對象的舊閘門：爆發時放行；保留中對齊對象被扣住（這段時間不會來）＝當成沒學，不等它。其他情況照舊閘門。
    /// </summary>
    internal static bool AlignOpen(in BurstContext ctx, bool partnerHeld, bool legacy) =>
        BurstRules.GateOpen(ctx, GateKind.AlignmentWait, legacy) || ctx.Mode == BurstMode.Hold && partnerHeld;
}
