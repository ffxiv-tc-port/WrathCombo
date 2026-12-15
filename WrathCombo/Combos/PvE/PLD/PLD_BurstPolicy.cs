using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     騎士（含劍術士）接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     連擊、贖罪三段、神聖魔法效果提高的聖靈／聖環、瀝血劍、悔罪系、榮耀之劍屬一般循環，永不保留；減傷不經過這裡。
/// </summary>
internal static class PldBurstPolicy
{
    /// <summary> 設定 <c>PLD_Burst_Hold</c> 的索引，只能追加。 </summary>
    internal enum Slot
    {
        FightOrFlight = 0,
        Requiescat = 1,
        Intervene = 2,
        CircleOfScorn = 3,
        SpiritsWithin = 4,
    }

    private static BurstProfile? _p;

    internal static BurstProfile Profile => _p ??= Build();

    private static BurstProfile Build() => new(19,
    [
        new(0, BurstCategory.SelfBuff, [20], HoldRule.Always, true),
        new(1, BurstCategory.SelfBuff, [7383, 36921], HoldRule.Always, true),
        new(2, BurstCategory.ChargeSkill, [16461], HoldRule.SpendAtCap, true),
        new(3, BurstCategory.BurstOgcd, [23], HoldRule.Always, false),
        new(4, BurstCategory.BurstOgcd, [29, 25747], HoldRule.Always, false),
    ]);

    /// <summary>
    ///     「等戰逃反應冷卻走到某段」這類對齊等待：保留中戰逃反應被扣住、而這一槽此刻不扣時放行（不然等於跟著扣到爆發）；
    ///     <paramref name="openInBurst" />＝爆發時也放行。其他情況照舊閘門。
    /// </summary>
    internal static bool AnchorWaitOpen(in BurstContext ctx, bool anchorHeld, bool slotHeld, bool legacy, bool openInBurst = true) =>
        legacy || openInBurst && ctx.Mode == BurstMode.Burst || ctx.Mode == BurstMode.Hold && anchorHeld && !slotHeld;

    /// <summary>
    ///     68 級起的戰逃反應：舊判斷＝安魂祈禱快轉好、MP 夠 3.6 發聖靈、能早插、接在王權劍後。
    ///     爆發時不等王權劍；安魂祈禱還在冷卻就不等它，轉好時照樣要 MP 夠。
    /// </summary>
    internal static bool FightOrFlightAt68(in BurstContext ctx, float requiescatCooldown, bool hasRequiescatMp, bool canEarlyWeave,
        bool afterRoyalAuthority)
    {
        if (ctx.Mode != BurstMode.Burst)
            return requiescatCooldown < 0.5f && hasRequiescatMp && canEarlyWeave && afterRoyalAuthority;
        return canEarlyWeave && (requiescatCooldown >= 0.5f || hasRequiescatMp);
    }
}
