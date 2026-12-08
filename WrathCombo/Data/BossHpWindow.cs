// 本檔只放純函式、不參考遊戲與 Dalamud（離線探針直接 Compile Include 這一份）。
namespace WrathCombo.Data;

/// <summary> 首領血量窗的階段：一般、保留爆發資源、爆發。 </summary>
internal enum BossHpPhase : byte
{
    None,
    Hold,
    Burst,
}

/// <summary>
///     「特定首領在某段血量保留、低於某血量一口氣爆發」的共用判斷，各職業的循環各自決定保留什麼、怎麼爆發。
///     門檻都是目標血量百分比：≤ burstAt＝爆發；(burstAt, holdFrom]＝保留；其餘＝一般。
/// </summary>
internal static class BossHpWindow
{
    /// <summary> 死者宮殿 180 層首領（BNpcBase）：血量 15% 起反覆讀條黃道隕石，一發約扣最大 HP 八成。 </summary>
    internal const uint PotD180Boss = 0x181F;

    internal static bool IsListedBoss(uint baseId) => baseId == PotD180Boss;

    /// <summary>
    ///     <paramref name="hpPercent" /> ≤ 0（沒有目標、目標已倒）＝一般，免得對屍體或空目標判成爆發。
    ///     <paramref name="holdFrom" /> ≤ <paramref name="burstAt" /> 時保留窗是空的，只剩爆發。
    /// </summary>
    internal static BossHpPhase Classify(bool listedBoss, float hpPercent, int holdFrom, int burstAt)
    {
        if (!listedBoss || hpPercent <= 0f)
            return BossHpPhase.None;
        if (hpPercent <= burstAt)
            return BossHpPhase.Burst;
        return hpPercent <= holdFrom ? BossHpPhase.Hold : BossHpPhase.None;
    }
}
