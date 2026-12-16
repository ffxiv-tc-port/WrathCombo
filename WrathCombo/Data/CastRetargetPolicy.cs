using System;

namespace WrathCombo.Data;

// 本檔假設與契約：
// - 純判斷，不碰遊戲、IPC、log；離線探針直接編譯本檔。遊戲端在 CastRetarget。
// - 只換這一發送出的目標，玩家選中的目標不動；回 0＝照舊打原目標。
// - BMR「不要打」清單讀不到（null）＝不換：寧可白唸一發，也不冒險打到會滅團的目標。
// - BMR 清單不含優先度 -2（沒參加的 FATE 怪等）、建提示失敗那幀回空清單 ⇒ 另靠 FATE 與「正在打我方」兩條自己判。

internal static class CastRetargetPolicy
{
    internal const float SearchRadius = 25f;

    /// <summary> 候選估計要比這一發多活這麼久才換過去；估不出存活的候選一律不換過去。 </summary>
    internal const float CandidateMarginSeconds = 1f;

    /// <param name="EntityId"> 遊戲 EntityId（＝BMR InstanceID）。 </param>
    /// <param name="Engaged"> 敵人自己的戰鬥中旗標。 </param>
    /// <param name="Distance"> 與自己的距離（米）。 </param>
    /// <param name="FateId"> 敵人所屬 FATE（0＝不是 FATE 怪）。 </param>
    /// <param name="TargetObjectId"> 敵人目前的目標（GameObjectId；0＝沒有）。 </param>
    /// <param name="Attackable"> 自動循環自己的選目標條件（無敵、最遠距離、高低差、視線）與這一招的射程都過。 </param>
    internal readonly record struct Candidate(uint EntityId, bool Engaged, bool TtkKnown, float TtkSeconds, float Distance,
        uint FateId, ulong TargetObjectId, bool Attackable);

    /// <summary> 這一幀的我方狀態。 </summary>
    internal readonly ref struct Scope(float radius, uint myFateId, ulong selfId, ReadOnlySpan<ulong> party)
    {
        /// <summary> 搜尋半徑，見 <see cref="RadiusFor" />。 </summary>
        internal readonly float Radius = radius;
        /// <summary> 自己參加中的 FATE（0＝沒有）。 </summary>
        internal readonly uint MyFateId = myFateId;
        internal readonly ulong SelfId = selfId;
        /// <summary> 隊員的 GameObjectId。 </summary>
        internal readonly ReadOnlySpan<ulong> Party = party;
    }

    /// <summary> 不超出自動循環本身的「最遠目標距離」。 </summary>
    internal static float RadiusFor(float maxDistance) => Math.Min(SearchRadius, maxDistance);

    /// <summary> 原目標值不值得找替代：單體詠唱招、存活秒數估得出而且短於詠唱秒數。估不出＝不換。 </summary>
    internal static bool TargetDiesFirst(bool singleTargetCast, float castSeconds, bool ttkKnown, float ttkSeconds) =>
        singleTargetCast && castSeconds > 0 && ttkKnown && ttkSeconds < castSeconds;

    /// <summary> 不是 FATE 怪，或是自己參加中的那場 FATE 的怪。 </summary>
    internal static bool FateOk(uint candidateFateId, uint myFateId) => candidateFateId == 0 || candidateFateId == myFateId;

    /// <summary> 已和我方交戰：敵人的目標是自己或隊員。 </summary>
    internal static bool TargetsUs(ulong targetObjectId, ulong selfId, ReadOnlySpan<ulong> party) =>
        targetObjectId != 0 && (targetObjectId == selfId || party.Contains(targetObjectId));

    /// <summary> 不碰遊戲的條件（不含 <see cref="Candidate.Attackable" />：遊戲端先過這裡才去算它）。 </summary>
    internal static bool CandidateOk(in Candidate c, float castSeconds, ulong[] forbidden, in Scope s) =>
        c.Engaged && c.Distance <= s.Radius && FateOk(c.FateId, s.MyFateId) && TargetsUs(c.TargetObjectId, s.SelfId, s.Party) &&
        c.TtkKnown && c.TtkSeconds > castSeconds + CandidateMarginSeconds &&
        Array.IndexOf(forbidden, (ulong)c.EntityId) < 0;

    /// <summary> 挑最近的合格候選；0＝不換。 </summary>
    internal static uint Pick(bool singleTargetCast, float castSeconds, bool targetTtkKnown, float targetTtkSeconds,
        ulong[]? forbidden, ReadOnlySpan<Candidate> candidates, in Scope scope)
    {
        if (forbidden is null || !TargetDiesFirst(singleTargetCast, castSeconds, targetTtkKnown, targetTtkSeconds))
            return 0;
        uint best = 0;
        var bestDistance = float.MaxValue;
        foreach (ref readonly var c in candidates)
        {
            if (!c.Attackable || !CandidateOk(c, castSeconds, forbidden, scope) || c.Distance >= bestDistance)
                continue;
            best = c.EntityId;
            bestDistance = c.Distance;
        }
        return best;
    }
}
