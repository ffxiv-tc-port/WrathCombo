using System;

namespace WrathCombo.Data;

// 本檔假設與契約：
// - 純判斷，不碰遊戲、IPC、log；離線探針直接編譯本檔。
// - 只在框架執行緒用：自動循環每輪送招時呼叫 Note*，每幀呼叫一次 Next，照回傳的指令打 BossMod.AI.RequestApproach／ReleaseApproach。
// - 目標只存 GameObjectId（＝BMR InstanceID），不存物件。

internal enum ApproachCommandKind : byte
{
    None = 0,
    Request,
    Release,
}

internal enum ApproachReleaseReason : byte
{
    None = 0,
    Hit,
    Cleared,
    NotAllowed,
    TargetUnavailable,
}

internal readonly record struct ApproachCommand(ApproachCommandKind Kind, ulong TargetId, float Range, bool NewTarget, ApproachReleaseReason Reason);

/// <summary>
///     自動循環「送招因射程／視線失敗」⇒ 請 BossMod(Reborn) 帶到可施放位置的租約：條件持續就每 <see cref="RenewMs" /> 續約，
///     對那個目標出招成功、連續 <see cref="StaleMs" /> 沒再失敗、或條件不符（<c>allowed</c>＝false）就釋放；換目標＝直接對新目標送。
/// </summary>
/// <remarks>
///     讀條中不續約也不釋放（BMR 讀條中本來就不起步），讀條結束起重新計時，避免長詠唱讓要求在唸完那一刻被當成過期。
/// </remarks>
internal sealed class ApproachTracker
{
    internal const long RenewMs = 500;
    internal const long StaleMs = 1_500;
    internal const float TtlSeconds = 2f;

    private ulong _wantTarget;
    private float _wantRange;
    private long _wantSeenAt;
    private long _lastCastingAt;
    private ulong _sentTarget;
    private long _sentAt;
    private ApproachReleaseReason _pendingReason;

    internal ulong SentTarget => _sentTarget;
    internal bool HasWork => _wantTarget != 0 || _sentTarget != 0;

    /// <summary> 只給 log 用：最近一次失敗的技能與是不是視線問題。 </summary>
    internal uint WantAction { get; private set; }
    internal bool WantNoLineOfSight { get; private set; }

    internal void NoteOutOfReach(long now, ulong targetId, float range, uint actionId, bool noLineOfSight)
    {
        if (targetId == 0 || !(range > 0f) || !float.IsFinite(range))
            return;
        _wantTarget = targetId;
        _wantRange = range;
        _wantSeenAt = now;
        WantAction = actionId;
        WantNoLineOfSight = noLineOfSight;
    }

    /// <summary> 自動循環對 <paramref name="targetId" /> 出招成功（遊戲收下＝已在射程與視線內）。 </summary>
    internal void NoteHit(ulong targetId)
    {
        if (targetId == 0 || targetId != _wantTarget)
            return;
        _wantTarget = 0;
        _pendingReason = ApproachReleaseReason.Hit;
    }

    /// <summary> BMR 回報目標不在或已死：放掉，直到又對某個目標失敗。 </summary>
    internal void DropTarget()
    {
        if (_wantTarget == 0 && _sentTarget == 0)
            return;
        _wantTarget = 0;
        _pendingReason = ApproachReleaseReason.TargetUnavailable;
    }

    /// <summary> 送出失敗或被拒：當作沒送過（BMR 端若有舊租約，最多 <see cref="TtlSeconds" /> 秒自己失效）。 </summary>
    internal void Reset()
    {
        _wantTarget = 0;
        _sentTarget = 0;
        _pendingReason = ApproachReleaseReason.None;
    }

    internal ApproachCommand Next(long now, bool allowed, bool casting)
    {
        if (!allowed)
        {
            _wantTarget = 0;
            return ReleaseIfSent(ApproachReleaseReason.NotAllowed);
        }

        if (casting)
        {
            _lastCastingAt = now;
            return default;
        }

        if (_wantTarget != 0 && now - Math.Max(_wantSeenAt, _lastCastingAt) > StaleMs)
        {
            _wantTarget = 0;
            _pendingReason = ApproachReleaseReason.Cleared;
        }

        if (_wantTarget == 0)
            return ReleaseIfSent(_pendingReason == ApproachReleaseReason.None ? ApproachReleaseReason.Cleared : _pendingReason);

        _pendingReason = ApproachReleaseReason.None;
        var newTarget = _wantTarget != _sentTarget;
        if (!newTarget && now - _sentAt < RenewMs)
            return default;
        _sentTarget = _wantTarget;
        _sentAt = now;
        return new ApproachCommand(ApproachCommandKind.Request, _wantTarget, _wantRange, newTarget, ApproachReleaseReason.None);
    }

    private ApproachCommand ReleaseIfSent(ApproachReleaseReason reason)
    {
        _pendingReason = ApproachReleaseReason.None;
        if (_sentTarget == 0)
            return default;
        var target = _sentTarget;
        _sentTarget = 0;
        return new ApproachCommand(ApproachCommandKind.Release, target, 0f, false, reason);
    }
}
