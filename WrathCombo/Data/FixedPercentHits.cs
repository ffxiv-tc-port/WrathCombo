#region

using System;
using ECommons.Logging;
using WrathCombo.Combos.PvE;
using WrathCombo.Services;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;

#endregion

namespace WrathCombo.Data;

/// <summary>
///     扣「最大 HP 固定比例」、減傷無效的首領招式：大招前優先內丹、團減不浪費在它身上。
/// </summary>
/// <remarks>
///     契約：表只在 <see cref="FractionOf" /> 一處；BMR 的 <c>KnownPercentHits</c> 有同一份表但沒有 IPC 端點，加招式兩邊要一起加。
///     預告來源＝BMR 的「下一次全體傷害」（<see cref="RaidwideForecast" />，單幀快取、只在框架執行緒）；BMR 不在或沒有預告＝完全不介入。
/// </remarks>
internal static class FixedPercentHits
{
    /// <summary>死者宮殿 180 層首領的黃道隕石。</summary>
    internal const uint EclipticMeteor = 7166;

    /// <summary>預告剩餘秒數在這之內才算「快到了」（隕石間隔約 10 秒、讀條約 6 秒）。</summary>
    internal const float LookaheadSeconds = 10f;

    #region 純函式

    /// <returns>扣最大 HP 的比例（0..1）；0＝不是已知的固定比例招式。</returns>
    internal static float FractionOf(uint actionId) => actionId switch
    {
        EclipticMeteor => 0.80f,
        _ => 0f,
    };

    /// <summary>預告剩餘秒數落在 [0, <see cref="LookaheadSeconds" />]；沒有預告為假。</summary>
    internal static bool Imminent(float? secondsToHit) =>
        secondsToHit is { } t && t >= 0f && t <= LookaheadSeconds;

    /// <summary>
    ///     這一格能力技空檔要不要先給內丹：戰鬥中、內丹可用、有空檔、HP 低於門檻，而且下一發是已知固定比例大招且快到了。
    /// </summary>
    internal static bool SecondWindFirst(float fraction, float? secondsToHit, float hpPercent, int thresholdPercent,
        bool inCombat, bool secondWindReady, bool canWeave) =>
        fraction > 0f && Imminent(secondsToHit) && inCombat && secondWindReady && canWeave && hpPercent < thresholdPercent;

    /// <summary>團減遇到固定比例大招一律不放（開關關閉＝照舊）。</summary>
    internal static bool SkipsMitigation(bool enabled, uint sourceAction) =>
        enabled && FractionOf(sourceAction) > 0f;

    /// <summary>會內丹的職業（含基本職）：武僧、龍騎士、忍者、武士、奪魂者、毒蛇劍士、吟遊詩人、機工士、舞者。</summary>
    internal static bool HasSecondWind(uint jobId) => jobId is
        MNK.JobID or MNK.ClassID or DRG.JobID or DRG.ClassID or NIN.JobID or NIN.ClassID or
        SAM.JobID or RPR.JobID or VPR.JobID or BRD.JobID or BRD.ClassID or MCH.JobID or DNC.JobID;

    #endregion

    /// <summary>
    ///     由 <c>CustomCombo.TryInvoke</c> 在主循環預設呼叫；回真＝這一次直接出內丹。
    /// </summary>
    /// <remarks>便宜的條件在前：BMR 端點呼叫會配置，只在 HP 已低於門檻、內丹可用且有空檔時才問。</remarks>
    internal static bool SecondWindFirstNow()
    {
        var config = Service.Configuration;
        if (!InCombat())
            return false;

        // 死者宮殿 180 層首領由機工自己的保留規則決定，門檻不適用；開關關著也要呼叫，它靠這裡數隕石。
        var dd180 = MCH.Dd180SecondWindFirst(config.FixedPercentSecondWindFirst);
        if (!config.FixedPercentSecondWindFirst)
            return false;
        if (dd180 is { } decided)
            return decided;

        var hp = PlayerHealthPercentageHp();
        var threshold = Math.Clamp(config.FixedPercentSecondWindHpThreshold, 1, 100);
        if (hp >= threshold || !CanWeave() || !ActionReady(RoleActions.Physical.SecondWind))
            return false;

        var seconds = RaidwideForecast.NextRaidwideIn();
        if (!Imminent(seconds))
            return false;

        var source = RaidwideForecast.NextRaidwideSourceAction();
        var fraction = FractionOf(source);
        if (!SecondWindFirst(fraction, seconds, hp, threshold, true, true, true))
            return false;

        LogSecondWind(source, fraction, seconds!.Value, hp, threshold);
        return true;
    }

    private static long _secondWindLoggedAt = long.MinValue / 2;

    private static void LogSecondWind(uint source, float fraction, float seconds, float hp, int threshold)
    {
        var now = Environment.TickCount64;
        if (now - _secondWindLoggedAt < 15_000)
            return;
        _secondWindLoggedAt = now;
        PluginLog.Information(
            $"[FixedPct] BMR 預告 {seconds:0.0} 秒後固定比例傷害（來源 {source}，扣 {fraction * 100f:0}%），HP {hp:0}% < {threshold}%，內丹排在所有能力技之前");
    }
}
