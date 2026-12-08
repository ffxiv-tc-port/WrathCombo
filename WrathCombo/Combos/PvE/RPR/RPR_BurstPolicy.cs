using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     鐮刀接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     連擊、死亡之影維持、絞決／縊殺／斷首、夜遊魂衣內的連段（收割、夜遊魂切割、團契、祭牲、完人）永不保留。
///     大豐收刻意不列：神秘環給的死亡祭品在身上時，隱匿揮割、靈魂切片、死亡之影都不放，扣住它會整段卡住。
/// </summary>
internal static class RprBurstPolicy
{
    /// <summary> 設定 <c>RPR_Burst_Hold</c> 的索引，只能追加。 </summary>
    internal enum Slot
    {
        ArcaneCircle = 0,
        Gluttony = 1,
        Enshroud = 2,
        BloodStalk = 3,
        GrimSwathe = 4,
        SoulSlice = 5,
        SoulScythe = 6,
        HarvestMoon = 7,
    }

    /// <summary> 靈魂 ≥ 此值時下一個連擊段（+10）可能溢出。 </summary>
    internal const int SoulCap = 90;

    /// <summary> 魂衣 ≥ 此值時下一個絞決／縊殺（+10）可能溢出。 </summary>
    internal const int ShroudCap = 90;

    /// <summary> 被扣住的神秘環當成「一整個冷卻之後才會來」：等它的對齊全部不成立。 </summary>
    internal const float HeldCooldown = 120f;

    private static BurstProfile? _p;

    internal static BurstProfile Profile => _p ??= Build();

    // 夜遊魂衣一列掛兩條規則：魂衣快溢出或夜遊魂衣預備快到期，任一成立就放。
    // 靈魂切片／靈魂鐮刀 78 級前只有 1 次：扣住會讓靈魂停止累積，所以單次時不扣。
    private static BurstProfile Build() => new(39,
    [
        new(0, BurstCategory.RaidBuff, [24405], HoldRule.Always, true),
        new(1, BurstCategory.BurstOgcd, [24393], HoldRule.Always, true),
        new(2, BurstCategory.GaugeSpender, [24394], HoldRule.SpendAtCap | HoldRule.UnlessExpiring, true, ExpireStatus: 3905,
            ExpireLeadSeconds: 10f),
        new(3, BurstCategory.GaugeSpender, [24389], HoldRule.SpendAtCap, true),
        new(4, BurstCategory.GaugeSpender, [24392], HoldRule.SpendAtCap, true),
        new(5, BurstCategory.ChargeSkill, [24380], HoldRule.KeepLastCharge | HoldRule.FreeWhenSingleCharge, true),
        new(6, BurstCategory.ChargeSkill, [24381], HoldRule.KeepLastCharge | HoldRule.FreeWhenSingleCharge, true),
        new(7, BurstCategory.BurstGcd, [24388], HoldRule.Always, true),
    ]);

    /// <summary> 靈魂消耗（隱匿揮割／束縛揮割）：靈魂快溢出，或靈魂 &gt; 50 擋住了快溢出的靈魂切片（切片要靈魂 ≤ 50 才放）。 </summary>
    internal static HoldFacts SoulFacts(int soul, bool soulSliceCapping) =>
        new(0, 0, 0f, soul >= SoulCap || soul > 50 && soulSliceCapping);

    /// <param name="idealHostRemaining"> 夜遊魂衣預備剩餘秒數（不在身上＝0）。 </param>
    internal static HoldFacts EnshroudFacts(int shroud, float idealHostRemaining) =>
        new(0, 0, idealHostRemaining, shroud >= ShroudCap);

    /// <summary> 等神秘環的對齊用的冷卻：被扣住時當成一整個冷卻之後。 </summary>
    internal static float ArcaneCd(bool arcaneHeld, float cooldownRemaining) =>
        arcaneHeld ? HeldCooldown : cooldownRemaining;

    /// <summary> 「神秘環已轉好」：被扣住時不算（否則等它的雙夜遊魂衣前置會在每個收割後補死亡之影）。 </summary>
    internal static bool ArcaneOffCooldown(bool arcaneHeld, bool offCooldown) => !arcaneHeld && offCooldown;

    /// <summary> 暴食被扣住時不為它留靈魂、不交真北、不為它延後夜遊魂衣。 </summary>
    internal static bool GluttonyPlanned(bool planned, bool gluttonyHeld) => planned && !gluttonyHeld;
}
