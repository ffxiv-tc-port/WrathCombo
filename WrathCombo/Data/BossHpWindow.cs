// 本檔只放純函式、不參考遊戲與 Dalamud（離線探針直接 Compile Include 這一份）。
namespace WrathCombo.Data;

/// <summary> 首領血量窗的階段：一般、保留爆發資源、爆發。 </summary>
internal enum BossHpPhase : byte
{
    None,
    Hold,
    Burst,
}

/// <summary> 這次判斷的階段與目標血量（沒有目標或不是名單首領時血量為 0）。 </summary>
internal readonly record struct BossHpState(BossHpPhase Phase, float HpPercent);

/// <summary>
///     「特定首領在某段血量保留、低於某血量一口氣爆發」的共用判斷，各職業的循環各自決定保留什麼、怎麼爆發。
///     門檻都是目標血量百分比：≤ burstAt＝爆發；(burstAt, holdFrom]＝保留；其餘＝一般。
/// </summary>
internal static class BossHpWindow
{
    /// <summary> 死者宮殿 180 層首領（BNpcBase）：血量 15% 起反覆讀條黃道隕石，一發約扣最大 HP 八成。 </summary>
    internal const uint PotD180Boss = 0x181F;

    /// <summary> 黃道隕石（Action 7166）：固定扣最大 HP 80%，減傷無效。 </summary>
    internal const uint PotD180Meteor = 7166;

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

    /// <summary> 這發黃道隕石會打死自己：讀條剩 ≤ <paramref name="leadSeconds" /> 秒，且自己血量 ≤ 80%。 </summary>
    internal static bool LethalMeteorImminent(uint castActionId, float castRemaining, float playerHpPercent,
        float leadSeconds = 1f) =>
        castActionId == PotD180Meteor && castRemaining <= leadSeconds && playerHpPercent > 0f && playerHpPercent <= 80f;
}

internal enum PreBurstGateEvent : byte
{
    None,
    Started,
    ReleasedReady,
    ReleasedTimeout,
    ReleasedLeftBand,
}

/// <summary>
///     爆發前閘門：首領血量剛進 (burstAt, gateTop] 那一刻爆發資源沒備齊，就停手等資源或等到逾時。
///     每次推過門檻只等一次；血量回到 gateTop 以上或沒有目標（換一場）才重新武裝。時間由呼叫端給毫秒。
/// </summary>
internal struct PreBurstGate
{
    internal bool Waiting;
    internal bool Released;
    internal long StartMs;

    internal PreBurstGateEvent Step(bool enabled, float hpPercent, int burstAt, float gateTop, bool ready, long nowMs,
        long maxWaitMs)
    {
        if (hpPercent <= 0f || hpPercent > gateTop)
        {
            bool wasWaiting = Waiting;
            Waiting = false;
            Released = false;
            return wasWaiting ? PreBurstGateEvent.ReleasedLeftBand : PreBurstGateEvent.None;
        }

        if (!enabled || hpPercent <= burstAt)
        {
            if (!Waiting)
                return PreBurstGateEvent.None;
            Waiting = false;
            Released = true;
            return PreBurstGateEvent.ReleasedLeftBand;
        }

        if (Released)
            return PreBurstGateEvent.None;

        if (!Waiting)
        {
            if (ready)
            {
                Released = true;
                return PreBurstGateEvent.None;
            }

            Waiting = true;
            StartMs = nowMs;
            return PreBurstGateEvent.Started;
        }

        if (ready)
        {
            Waiting = false;
            Released = true;
            return PreBurstGateEvent.ReleasedReady;
        }

        if (nowMs - StartMs < maxWaitMs)
            return PreBurstGateEvent.None;

        Waiting = false;
        Released = true;
        return PreBurstGateEvent.ReleasedTimeout;
    }
}
