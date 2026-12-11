#region

using ECommons.DalamudServices;
using WrathCombo.Core;
using WrathCombo.Data.Conflicts;

#endregion

namespace WrathCombo.Data;

/// <summary>
///     BossMod(Reborn) 的「下一次全體傷害還有幾秒」，帶單幀快取。給赤魔的昏亂／抗死選項與 <see cref="RaidwideMitigationPolicy" /> 用。
/// </summary>
/// <remarks>
///     刻意不併進 <c>RaidWideCasting()</c>：那是 BMR 給不出危險度時的退路，治療職業與暗黑騎士靠它維持現行行為。
///     只在框架執行緒問 BMR，其他執行緒一律回「沒有預告」。
/// </remarks>
internal static class RaidwideForecast
{
    private static readonly PerFrameGate FrameGate = new();
    private static float? _cached;

    /// <returns>秒數；<see langword="null" />＝BMR 不可用、沒有預告、呼叫失敗或不在框架執行緒。</returns>
    internal static float? NextRaidwideIn()
    {
        if (!Svc.Framework.IsInFrameworkUpdateThread)
            return null;

        if (!FrameGate.IsNewFrame())
            return _cached;

        _cached = Sanitize(ConflictingPluginsChecks.PreferredBossMod?.NextRaidwideDamageIn());
        return _cached;
    }

    private static readonly PerFrameGate SourceGate = new();
    private static uint _source;

    /// <summary>
    ///     <see cref="NextRaidwideIn" /> 那一筆預告的來源技能；BMR 沒有來源端點、沒有預告或不在框架執行緒＝0。
    /// </summary>
    internal static uint NextRaidwideSourceAction()
    {
        if (!Svc.Framework.IsInFrameworkUpdateThread)
            return 0;

        if (!SourceGate.IsNewFrame())
            return _source;

        _source = ConflictingPluginsChecks.PreferredBossMod?.NextRaidwideSourceAction() ?? 0;
        return _source;
    }

    /// <summary>
    ///     <see cref="NextRaidwideIn" /> 那一筆預告的傷害屬性（BMR 的來源技能查 Action 表）；
    ///     BMR 沒有來源端點、來源為 0、查不到或不在框架執行緒＝不知道。
    /// </summary>
    internal static RaidwideMitigationPolicy.DamageKind NextRaidwideKind() =>
        RaidwideMitigationPolicy.KindOfAction(NextRaidwideSourceAction());

    /// <summary>BMR 以 <see cref="float.MaxValue" /> 表示沒有預告；非有限值也當沒有。</summary>
    internal static float? Sanitize(float? raw) =>
        raw is { } s && float.IsFinite(s) && s < float.MaxValue ? s : null;

    /// <summary>
    ///     有預告：0 ≤ 剩餘秒數 ≤ <paramref name="leadSeconds" /> 才算將至（已過觸發點就來不及了）。
    ///     沒有預告回 <see langword="null" />，由呼叫端退回詠唱判斷。
    /// </summary>
    internal static bool? Verdict(float? forecast, float leadSeconds) =>
        forecast is { } s ? s >= 0f && s <= leadSeconds : null;
}
