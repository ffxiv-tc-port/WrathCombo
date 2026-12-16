using System;

namespace WrathCombo.Data;

// 本檔假設與契約：
// - 純判斷，不碰遊戲、IPC、log；離線探針直接編譯本檔。遊戲端在 CastRetarget。
// - 只換這一發送出的目標，玩家選中的目標不動；回 0＝照舊打原目標。
// - BMR「不要打」清單讀不到（null）＝不換：寧可白唸一發，也不冒險打到會滅團的目標。

internal static class CastRetargetPolicy
{
    internal const float SearchRadius = 25f;

    /// <summary> 候選估計要比這一發多活這麼久才換過去（估不出＝當成活得夠久）。 </summary>
    internal const float CandidateMarginSeconds = 1f;

    /// <param name="EntityId"> 遊戲 EntityId（＝BMR InstanceID）。 </param>
    /// <param name="Engaged"> 敵人自己的戰鬥中旗標。 </param>
    /// <param name="Distance"> 與自己的距離（米）。 </param>
    internal readonly record struct Candidate(uint EntityId, bool Engaged, bool TtkKnown, float TtkSeconds, float Distance);

    /// <summary> 原目標值不值得找替代：單體詠唱招、存活秒數估得出而且短於詠唱秒數。估不出＝不換。 </summary>
    internal static bool TargetDiesFirst(bool singleTargetCast, float castSeconds, bool ttkKnown, float ttkSeconds) =>
        singleTargetCast && castSeconds > 0 && ttkKnown && ttkSeconds < castSeconds;

    internal static bool CandidateOk(in Candidate c, float castSeconds, ulong[] forbidden) =>
        c.Engaged && c.Distance <= SearchRadius && Array.IndexOf(forbidden, (ulong)c.EntityId) < 0 &&
        (!c.TtkKnown || c.TtkSeconds > castSeconds + CandidateMarginSeconds);

    /// <summary> 挑最近的合格候選；0＝不換。 </summary>
    internal static uint Pick(bool singleTargetCast, float castSeconds, bool targetTtkKnown, float targetTtkSeconds,
        ulong[]? forbidden, ReadOnlySpan<Candidate> candidates)
    {
        if (forbidden is null || !TargetDiesFirst(singleTargetCast, castSeconds, targetTtkKnown, targetTtkSeconds))
            return 0;
        uint best = 0;
        var bestDistance = float.MaxValue;
        foreach (ref readonly var c in candidates)
        {
            if (!CandidateOk(c, castSeconds, forbidden) || c.Distance >= bestDistance)
                continue;
            best = c.EntityId;
            bestDistance = c.Distance;
        }
        return best;
    }
}
