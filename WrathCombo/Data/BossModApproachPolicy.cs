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

// NewTarget：換目標或換要求種類（射程／近戰連段），呼叫端據此重記一行 log。
internal readonly record struct ApproachCommand(ApproachCommandKind Kind, ulong TargetId, float Range, bool NewTarget, ApproachReleaseReason Reason);

/// <summary>
///     自動循環「送招因射程／視線失敗」⇒ 請 BossMod(Reborn) 帶到可施放位置的租約：條件持續就每 <see cref="RenewMs" /> 續約，
///     對那個目標出招成功、連續 <see cref="StaleMs" /> 沒再失敗、或條件不符（<c>allowed</c>＝false）就釋放；換目標＝直接對新目標送。
/// </summary>
/// <remarks>
///     任何兩次要求（含換目標、放掉後重送）至少隔 <see cref="RenewMs" />，送出與 log 都不會每幀一次。
///     讀條中照常續約（BMR 讀條中不起步，但租約不能在長讀條中過期），過期計時從讀條結束起算。
///     BMR 回報目標不在或已死的那一隻，<see cref="DroppedCooldownMs" /> 內不再送。
///     近戰連段的要求（<c>meleeCombo</c>）：出招成功不放掉（那一招照舊走遠程，打中不代表回到近戰）；還有效時同一隻的射程要求不蓋掉它（較近的優先）。
/// </remarks>
internal sealed class ApproachTracker
{
    internal const long RenewMs = 500;
    internal const long StaleMs = 1_500;
    internal const float TtlSeconds = 2f;
    internal const long DroppedCooldownMs = 3_000;

    private ulong _wantTarget;
    private float _wantRange;
    private long _wantSeenAt;
    private bool _wantMelee;
    private long _lastCastingAt;
    private ulong _sentTarget;
    private bool _sentMelee;
    private long _sentAt = long.MinValue / 2;
    private ApproachReleaseReason _pendingReason;
    private ulong _droppedTarget;
    private long _droppedUntil;

    internal ulong SentTarget => _sentTarget;
    internal bool HasWork => _wantTarget != 0 || _sentTarget != 0;

    /// <summary> 只給 log 用：最近一次失敗的技能與是不是視線問題。 </summary>
    internal uint WantAction { get; private set; }
    internal bool WantNoLineOfSight { get; private set; }
    internal bool WantMeleeCombo { get; private set; }

    internal void NoteOutOfReach(long now, ulong targetId, float range, uint actionId, bool noLineOfSight, bool meleeCombo = false)
    {
        if (targetId == 0 || !(range > 0f) || !float.IsFinite(range) || targetId == _droppedTarget && now < _droppedUntil)
            return;
        if (!meleeCombo && _wantMelee && targetId == _wantTarget && now - _wantSeenAt <= StaleMs)
            return;
        _wantTarget = targetId;
        _wantRange = range;
        _wantSeenAt = now;
        _wantMelee = meleeCombo;
        WantAction = actionId;
        WantNoLineOfSight = noLineOfSight;
        WantMeleeCombo = meleeCombo;
    }

    /// <summary> 自動循環對 <paramref name="targetId" /> 出招成功（遊戲收下＝已在射程與視線內）；近戰連段的要求不因此放掉。 </summary>
    internal void NoteHit(ulong targetId)
    {
        if (targetId == 0 || targetId != _wantTarget || _wantMelee)
            return;
        ClearWant();
        _pendingReason = ApproachReleaseReason.Hit;
    }

    private void ClearWant()
    {
        _wantTarget = 0;
        _wantMelee = false;
    }

    /// <summary> BMR 回報目標不在或已死：放掉，直到又對某個目標失敗。 </summary>
    internal void DropTarget(long now)
    {
        if (_wantTarget == 0 && _sentTarget == 0)
            return;
        _droppedTarget = _sentTarget != 0 ? _sentTarget : _wantTarget;
        _droppedUntil = now + DroppedCooldownMs;
        ClearWant();
        _pendingReason = ApproachReleaseReason.TargetUnavailable;
    }

    /// <summary> 送出失敗或被拒：當作沒送過（BMR 端若有舊租約，最多 <see cref="TtlSeconds" /> 秒自己失效）。 </summary>
    internal void Reset()
    {
        ClearWant();
        _sentTarget = 0;
        _sentMelee = false;
        _pendingReason = ApproachReleaseReason.None;
    }

    internal ApproachCommand Next(long now, bool allowed, bool casting)
    {
        if (!allowed)
        {
            ClearWant();
            return ReleaseIfSent(ApproachReleaseReason.NotAllowed);
        }

        if (casting)
            _lastCastingAt = now;

        if (_wantTarget != 0 && now - Math.Max(_wantSeenAt, _lastCastingAt) > StaleMs)
        {
            ClearWant();
            _pendingReason = ApproachReleaseReason.Cleared;
        }

        if (_wantTarget == 0)
            return ReleaseIfSent(_pendingReason == ApproachReleaseReason.None ? ApproachReleaseReason.Cleared : _pendingReason);

        _pendingReason = ApproachReleaseReason.None;
        if (now - _sentAt < RenewMs)
            return default;
        var newTarget = _wantTarget != _sentTarget || _wantMelee != _sentMelee;
        _sentTarget = _wantTarget;
        _sentMelee = _wantMelee;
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
        _sentMelee = false;
        return new ApproachCommand(ApproachCommandKind.Release, target, 0f, false, reason);
    }
}
