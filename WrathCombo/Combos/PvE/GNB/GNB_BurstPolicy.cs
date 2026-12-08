using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     絕槍戰士接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     連擊、續劍系、音速破、心有靈獅系、命運之印、晶壤溢出屬一般循環，永不保留；減傷不經過這裡。
/// </summary>
internal static class GnbBurstPolicy
{
    /// <summary> 設定 <c>GNB_Burst_Hold</c> 的索引，只能追加。 </summary>
    internal enum Slot
    {
        NoMercy = 0,
        Bloodfest = 1,
        GnashingFang = 2,
        DoubleDown = 3,
        BowShock = 4,
        DangerZone = 5,
        Cartridges = 6,
    }

    private static BurstProfile? _p;

    internal static BurstProfile Profile => _p ??= Build();

    private static BurstProfile Build() => new(37,
    [
        new(0, BurstCategory.SelfBuff, [16138], HoldRule.Always, true),
        new(1, BurstCategory.BurstOgcd, [16164], HoldRule.Always, true),
        new(2, BurstCategory.BurstGcd, [16146], HoldRule.Always, true),
        new(3, BurstCategory.BurstGcd, [25760], HoldRule.Always, true),
        new(4, BurstCategory.BurstOgcd, [16159], HoldRule.Always, true),
        new(5, BurstCategory.BurstOgcd, [16144, 16165], HoldRule.Always, false),
        new(6, BurstCategory.GaugeSpender, [16162, 16163], HoldRule.SpendAtCap, true),
    ]);

    /// <summary>
    ///     「等無情冷卻走到某段／在無情中」這類對齊等待：保留中無情被扣住、而這一槽此刻不扣時放行（不然等於跟著扣到爆發）；
    ///     <paramref name="openInBurst" />＝爆發時也放行（GCD 類不放行：無情還沒插進去前先打掉＝爆發技落在無情外）。
    /// </summary>
    internal static bool AnchorWaitOpen(in BurstContext ctx, bool anchorHeld, bool slotHeld, bool legacy, bool openInBurst = true) =>
        legacy || openInBurst && ctx.Mode == BurstMode.Burst || ctx.Mode == BurstMode.Hold && anchorHeld && !slotHeld;

    /// <summary> 晶壤槽的「滿了」：再一個連擊就溢出時不扣（現行的溢出改打爆發擊照常）。上限 0（30 級前）＝不算滿。 </summary>
    internal static bool CartridgesAtCap(int ammo, int maxCartridges) => maxCartridges > 0 && ammo >= maxCartridges;

    /// <summary>
    ///     無情的晶壤條件：舊判斷照 <paramref name="legacyCartridgeOk" />；爆發時不等晶壤（保留期間晶壤已存滿或照溢出規則打掉）。
    /// </summary>
    internal static bool NoMercyCartridgeOk(in BurstContext ctx, bool legacyCartridgeOk) =>
        BurstRules.GateOpen(ctx, GateKind.AlignmentWait, legacyCartridgeOk);
}
