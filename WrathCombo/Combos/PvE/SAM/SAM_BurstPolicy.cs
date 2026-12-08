using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     武士接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     連擊、居合術（含彼岸花持續傷害）、燕回返、回返斬浪、葉隱屬一般循環，永不保留。
///     照破要 3 層劍壓才放得出來、平常就是 3 層才放，扣了也只能在溢出時放＝沒有可扣的，刻意不列。
/// </summary>
internal static class SamBurstPolicy
{
    /// <summary> 設定 <c>SAM_Burst_Hold</c> 的索引，只能追加。 </summary>
    internal enum Slot
    {
        Shinten = 0,
        Kyuten = 1,
        Meikyo = 2,
        Ikishoten = 3,
        Senei = 4,
        OgiNamikiri = 5,
        Zanshin = 6,
    }

    /// <summary> 劍氣 ≥ 此值時下一個雪風（+15）可能溢出：保留期間照放一發消耗技。 </summary>
    internal const int KenkiCap = 85;

    private static BurstProfile? _p;

    internal static BurstProfile Profile => _p ??= Build();

    // 殘心一列掛兩條規則：殘心預備快到期或劍氣快溢出（殘心本身耗 50 劍氣），任一成立就放。
    private static BurstProfile Build() => new(34,
    [
        new(0, BurstCategory.GaugeSpender, [7490], HoldRule.SpendAtCap, true),
        new(1, BurstCategory.GaugeSpender, [7491], HoldRule.SpendAtCap, true),
        new(2, BurstCategory.ChargeSkill, [7499], HoldRule.KeepLastCharge, true),
        new(3, BurstCategory.SelfBuff, [16482], HoldRule.Always, true),
        new(4, BurstCategory.BurstOgcd, [16481, 7496], HoldRule.Always, true),
        new(5, BurstCategory.BurstGcd, [25781], HoldRule.UnlessExpiring, true, ExpireStatus: 2959, ExpireLeadSeconds: 10f),
        new(6, BurstCategory.BurstOgcd, [36964], HoldRule.UnlessExpiring | HoldRule.SpendAtCap, true, ExpireStatus: 3855,
            ExpireLeadSeconds: 8f),
    ]);

    internal static HoldFacts KenkiFacts(int kenki) => new(0, 0, 0f, kenki >= KenkiCap);

    /// <param name="readyRemaining"> 殘心預備剩餘秒數（不在身上＝0）。 </param>
    internal static HoldFacts ZanshinFacts(int kenki, float readyRemaining) => new(0, 0, readyRemaining, kenki >= KenkiCap);

    /// <summary>
    ///     震天「閃影轉好時先不放、劍氣留給閃影」：閃影被保留扣住時等不到，當成沒轉好，否則劍氣溢出也放不掉。
    /// </summary>
    internal static bool SeneiNotReady(bool seneiReady, bool seneiHeld) => !seneiReady || seneiHeld;

    /// <summary> 回返斬浪（奧義斬浪之後）不屬奧義斬浪那一格：奧義斬浪預備已用掉，照規則會被誤扣。 </summary>
    internal static bool OgiHeld(bool slotHeld, bool kaeshiNamikiriReady) => slotHeld && !kaeshiNamikiriReady;
}
