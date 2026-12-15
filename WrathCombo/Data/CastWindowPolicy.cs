namespace WrathCombo.Data;

// 本檔假設與契約：
// - 純判斷，不碰遊戲、IPC、log；離線探針直接編譯本檔。
// - 「詠唱上限」＝BossMod(Reborn) 的 AIHints.MaxCastTime：還能站著唸多久才必須動身（秒）；float.MaxValue＝不限制。

internal enum CastWindowStep : byte
{
    Send = 0,
    RetryInstant,
    Block,
}

internal enum CastWindowPinEvent : byte
{
    None = 0,
    Pinned,
    Recovered,
}

/// <summary>
///     判斷 BossMod(Reborn) 的詠唱上限是不是被釘在 0（例如 AI 預設的施放策略「只放瞬發」每幀歸 0）：
///     人站著不動、連續 <see cref="PinMs" /> 毫秒都 &lt; <see cref="PinFloor" /> 秒＝不可信，
///     之後一律當不限制，直到讀到 ≥ <see cref="PinFloor" /> 的值才恢復採信。
/// </summary>
/// <remarks>
///     真的要閃時 BMR 會帶人走、自動循環的「移動中不起詠唱」先擋；站著不動卻一直說「現在就得走」＝策略寫的 0。
///     刻意不看危險區數：深層迷宮的牆與陷阱圈是常駐危險區，看它＝釘死偵測在那裡永不觸發。
///     移動中、或兩次讀值間隔超過 <see cref="GapMs" />＝連續計時重來。
/// </remarks>
internal sealed class CastWindowPinTracker
{
    internal const float PinFloor = 0.1f;
    internal const long PinMs = 5_000;
    internal const long GapMs = 1_000;

    private bool _candidate;
    private long _candidateSince;
    private long _lastAt;
    private bool _primed;

    internal bool Pinned { get; private set; }

    /// <summary> 釘住那一段從開始算起多久（只在 <see cref="CastWindowPinEvent.Pinned" /> 或之後有意義）。 </summary>
    internal long PinnedSince { get; private set; }

    /// <returns> true＝這次的讀值可以採信。 </returns>
    internal bool Update(long now, float seconds, bool standingStill, out CastWindowPinEvent ev)
    {
        ev = CastWindowPinEvent.None;
        var gap = !_primed || now - _lastAt > GapMs;
        _primed = true;
        _lastAt = now;

        if (!(seconds < PinFloor))
        {
            _candidate = false;
            if (Pinned)
            {
                Pinned = false;
                ev = CastWindowPinEvent.Recovered;
            }
            return true;
        }

        if (Pinned)
            return false;

        if (!standingStill)
        {
            _candidate = false;
            return true;
        }

        if (!_candidate || gap)
        {
            _candidate = true;
            _candidateSince = now;
        }

        if (now - _candidateSince < PinMs)
            return true;

        Pinned = true;
        PinnedSince = _candidateSince;
        _candidate = false;
        ev = CastWindowPinEvent.Pinned;
        return false;
    }
}

internal static class CastWindowPolicy
{
    /// <summary> BMR 的原始讀值轉成上限：非有限值或 <see cref="float.MaxValue" />＝不限制（<see langword="null" />），負值夾 0。 </summary>
    internal static float? Normalize(float raw) =>
        float.IsFinite(raw) && raw < float.MaxValue ? (raw < 0f ? 0f : raw) : null;

    /// <summary>
    ///     用 BMR 的 <c>Hints.MaxCastTimeSource</c>（0 沒限制／1 有危險類寫入／2 只有預設策略寫入）決定上限。
    ///     2 且 AI 沒在帶路＝確定沒有危險在限制 ⇒ 不限制；1＝照讀值限制。
    ///     2 但 AI 帶路中或不知道（BMR 快到目的地時原地停住、導航目標不清，站著也可能回帶路中）、端點不存在＝<see langword="null" />、
    ///     0 卻有上限、未知值 ＝不能判，交回釘死偵測（人真的在走時自動循環本來就不在移動中起詠唱）。
    /// </summary>
    /// <returns> true＝已決定（<paramref name="result" /> 即答案），不必再看釘死偵測。 </returns>
    internal static bool ResolveBySource(float? value, int? source, bool? navigating, out float? result)
    {
        result = value;
        if (value is null)
            return false;
        switch (source)
        {
            case 2 when navigating == false:
                result = null;
                return true;
            case 1:
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    ///     送招前看詠唱上限：唸得完＝照送（同改前）；唸不完且還沒重問過＝把連段當成「移動中」重問一次，讓各職業既有的移動分支挑瞬發；
    ///     重問出來的仍唸不完＝擋下（同改前），不再重問。
    /// </summary>
    internal static CastWindowStep Step(bool blocked, bool retrying) =>
        !blocked ? CastWindowStep.Send : retrying ? CastWindowStep.Block : CastWindowStep.RetryInstant;

    /// <summary> 這個詠唱（毫秒，0＝瞬發）唸不唸得完；比較方式同 BMR 自己的佇列（詠唱秒數 &gt; 上限就不放）。 </summary>
    internal static bool Blocks(float? maxCastSeconds, int castMs) =>
        castMs > 0 && maxCastSeconds is { } m && castMs / 1000f > m;
}
