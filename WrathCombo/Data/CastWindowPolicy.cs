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

internal enum SwapCheck : byte
{
    Ignore = 0,
    Match,
    Mismatch,
}

/// <summary>
///     重問改放的招有沒有真的放出：記下挑出的招與它的冷卻群組，<see cref="WindowMs" /> 內第一個同群組（主或額外）送出的技能
///     是它＝<see cref="SwapCheck.Match" />、是別招＝<see cref="SwapCheck.Mismatch" />；判過或逾時就放掉。
/// </summary>
internal sealed class InstantSwapWatch
{
    internal const long WindowMs = 5_000;

    private uint _picked;
    private int _group;
    private long _until;

    internal uint Picked => _picked;

    internal void Arm(long now, uint picked, int group)
    {
        _picked = picked;
        _group = group;
        _until = now + WindowMs;
    }

    internal SwapCheck OnSent(long now, uint sentId, int sentGroup, int sentGroup2)
    {
        if (_picked == 0)
            return SwapCheck.Ignore;
        if (now > _until)
        {
            _picked = 0;
            return SwapCheck.Ignore;
        }
        // 群組 0＝沒有冷卻群組：只認 ID，否則額外群組 0 的技能全部會被當成別招。
        if (sentId != _picked && (_group == 0 || sentGroup != _group && sentGroup2 != _group))
            return SwapCheck.Ignore;
        var result = sentId == _picked ? SwapCheck.Match : SwapCheck.Mismatch;
        _picked = 0;
        return result;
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
    ///     重問出來的仍唸不完、或放出時會被換成別招（<paramref name="pickRebinds" />，見 <see cref="PickRebinds" />）＝擋下（同改前），不再重問。
    /// </summary>
    internal static CastWindowStep Step(bool blocked, bool retrying, bool pickRebinds) =>
        retrying
            ? blocked || pickRebinds ? CastWindowStep.Block : CastWindowStep.Send
            : blocked ? CastWindowStep.RetryInstant : CastWindowStep.Send;

    /// <summary>
    ///     重問挑出的招送進遊戲後會不會被換成別招：遊戲原生佇列與 BMR 手動佇列放出那一刻會從送出的 ID 再換一次（遊戲原生替換＋WrathCombo 的按鈕替換），
    ///     那時已不在重問中。原生替換不是它自己、快捷列替換上次換成別招、或它是目前職業某個已啟用連段的按鈕＝會被換。
    /// </summary>
    internal static bool PickRebinds(uint picked, uint nativeAdjusted, uint? lastButtonResult, bool enabledComboButton) =>
        nativeAdjusted != picked || lastButtonResult is { } last && last != 0 && last != picked || enabledComboButton;

    /// <summary>
    ///     送給 <c>UseAction</c> 的 ID：快捷列替換 hook 開著時平常送按鈕（由 hook 換成連段的招）；重問中一律送挑出的招本身，
    ///     放出時才換就會在重問外算回被擋的詠唱。
    /// </summary>
    internal static uint SendId(uint button, uint picked, bool buttonHookOn, bool retrying) =>
        buttonHookOn && !retrying ? button : picked;

    /// <summary> 這個詠唱（毫秒，0＝瞬發）唸不唸得完；比較方式同 BMR 自己的佇列（詠唱秒數 &gt; 上限就不放）。 </summary>
    internal static bool Blocks(float? maxCastSeconds, int castMs) =>
        castMs > 0 && maxCastSeconds is { } m && castMs / 1000f > m;
}
