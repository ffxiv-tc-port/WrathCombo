#region

using System;
using System.Collections.Generic;
using ECommons.DalamudServices;
using ECommons.Logging;
using WrathCombo.Core;
using WrathCombo.Data.Conflicts;
using WrathCombo.Extensions;
using WrathCombo.Services;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;

#endregion

namespace WrathCombo.Data;

/// <summary>
///     依 BossMod(Reborn) 預告的下一筆全體傷害危險度，決定自動團減要不要放。
/// </summary>
/// <remarks>
///     契約：開關關閉、不在框架執行緒、BMR 沒有危險度端點（不在／舊版／呼叫失敗）或沒有全體傷害預告＝完全照舊（呼叫端的舊判斷，預設 <c>RaidWideCasting()</c>）。
///     BMR 有 <c>NextMitigableRaidwide*</c> 時看「下一筆值得減傷的」那筆（低危散開不擋後面），沒有就看第一筆。
///     有預告時只看預告：命中前 [下限, min(持續−1, 提前量)＋讀條] 內才考慮（下限：瞬發 0.8 秒、讀條＝讀條＋0.3 秒）；高全放、低不放、中與未知只放冷卻 ≤60 秒的 oGCD，
///     帶傷害屬性偏向的（昏亂）只在來源技能屬性對上時放；進階開關打開時中危也放大招與 GCD 盾。
///     只減單一屬性的（抗死，<c>only</c>）不論危險度與有沒有預告，屬性對不上一律不放；判不出屬性時由呼叫端的開關決定。
///     保留冷卻（開關，BMR 有 <c>NextHighRaidwideIn</c> 才生效）：非高危的這一發要放時，若下一次高危落在這一發之後、冷卻轉好之前，改成不放。
///     持續秒數由呼叫端給各等級最短值：技能放下去之前讀不到狀態。
///     固定比例大招（<see cref="FixedPercentHits" />，開關）減傷無效：本來要放的一律改成不放，有沒有危險度排程都一樣。
/// </remarks>
internal static class RaidwideMitigationPolicy
{
    internal enum DamageKind : byte
    {
        Unknown,
        Physical,
        Magic,
    }

    internal enum Verdict : byte
    {
        NotDue,
        Use,
        Skip,
        SkipKind,
        SkipFixed,
    }

    internal const float MinLeadSeconds = 0.8f;
    internal const float CastMinLeadSeconds = 0.3f;
    internal const float CheapCooldownSeconds = 60f;

    #region 純函式

    /// <summary>危險度（0 未知、1 低、2 中、3 高；其他值當未知）是否允許這一招。</summary>
    internal static bool SeverityAllows(int severity, float cooldownSeconds, bool isGcd,
        DamageKind bias, DamageKind incoming, bool mediumUsesMajor)
    {
        if (severity == 3)
            return true;
        if (severity == 1)
            return false;
        if (mediumUsesMajor)
            return true;
        if (isGcd)
            return false;
        if (bias != DamageKind.Unknown)
            return incoming == bias;
        return cooldownSeconds <= CheapCooldownSeconds;
    }

    /// <summary>命中前剩餘秒數是否落在這一招的時間窗內；窗口上限小於下限時恆為假。</summary>
    internal static bool InWindow(float secondsToHit, float durationSeconds, float castSeconds, float leadSeconds)
    {
        var cast = Math.Max(0f, castSeconds);
        var tmin = cast > 0f ? CastMinLeadSeconds + cast : MinLeadSeconds;
        var tmax = Math.Min(durationSeconds - 1f, leadSeconds) + cast;
        return secondsToHit >= tmin && secondsToHit <= tmax;
    }

    /// <summary>
    ///     判斷本體。<paramref name="severity" /> 或 <paramref name="secondsToHit" /> 為 <see langword="null" />＝沒有危險度資訊，
    ///     只看 <paramref name="legacyDue" />（現行行為）。
    /// </summary>
    internal static Verdict Decide(int? severity, float? secondsToHit, bool legacyDue,
        float cooldownSeconds, float durationSeconds, float castSeconds, bool isGcd,
        DamageKind bias, DamageKind incoming, float leadSeconds, bool mediumUsesMajor)
    {
        if (severity is not { } sev || secondsToHit is not { } t)
            return legacyDue ? Verdict.Use : Verdict.NotDue;
        if (!InWindow(t, durationSeconds, castSeconds, leadSeconds))
            return Verdict.NotDue;
        return SeverityAllows(sev, cooldownSeconds, isGcd, bias, incoming, mediumUsesMajor)
            ? Verdict.Use
            : Verdict.Skip;
    }

    /// <summary>與 BMR 的同波合併窗一致：下一次高危要晚於這一發這麼多秒才算另一發。</summary>
    internal const float SameHitSeconds = 0.5f;

    /// <summary>
    ///     保留冷卻：這一發不是高危、下一次高危（<paramref name="nextHighIn" />，<see langword="null" />＝不知道）落在這一發之後，
    ///     而且現在放下去最晚可放時機（命中前 <see cref="MinLeadSeconds" />）冷卻還沒轉好、手上也沒有第二層可用。
    /// </summary>
    internal static bool ShouldReserve(int severity, float secondsToHit, float? nextHighIn,
        float cooldownSeconds, uint chargesLeft)
    {
        if (severity == 3 || nextHighIn is not { } high || chargesLeft >= 2)
            return false;
        return high > secondsToHit + SameHitSeconds && cooldownSeconds > high - MinLeadSeconds;
    }

    /// <summary>
    ///     只減單一屬性的團減（<paramref name="only" /> 不是 <see cref="DamageKind.Unknown" />）：來源屬性對上才放，
    ///     判不出屬性時看 <paramref name="unknownAllows" />；<paramref name="only" /> 為 Unknown＝不限屬性、恆真。
    /// </summary>
    internal static bool KindAllows(DamageKind only, DamageKind incoming, bool unknownAllows) =>
        only == DamageKind.Unknown || incoming == only || incoming == DamageKind.Unknown && unknownAllows;

    /// <summary>
    ///     在 <see cref="Decide" />（或舊判斷）的結論上套屬性限制：只有「要放」會被改成 <see cref="Verdict.SkipKind" />，
    ///     其餘原樣（低危的「不放」仍記成危險度不夠）。
    /// </summary>
    internal static Verdict ApplyKind(Verdict verdict, DamageKind only, DamageKind incoming, bool unknownAllows) =>
        verdict == Verdict.Use && !KindAllows(only, incoming, unknownAllows) ? Verdict.SkipKind : verdict;

    /// <summary>
    ///     同一波的屬性：只看最早命中後 <see cref="SameHitSeconds" /> 內的詠唱，屬性全一致才算數，
    ///     不一致、沒有或 <paramref name="count" /> 不合法＝不知道。
    /// </summary>
    internal static DamageKind SameHitKind(float[] remaining, DamageKind[] kinds, int count)
    {
        if (count <= 0 || count > remaining.Length || count > kinds.Length)
            return DamageKind.Unknown;

        var first = float.PositiveInfinity;
        for (var i = 0; i < count; i++)
            first = Math.Min(first, remaining[i]);

        var kind = DamageKind.Unknown;
        var seen = false;
        for (var i = 0; i < count; i++)
        {
            if (remaining[i] > first + SameHitSeconds)
                continue;
            if (!seen)
            {
                kind = kinds[i];
                seen = true;
            }
            else if (kinds[i] != kind)
                return DamageKind.Unknown;
        }

        return kind;
    }

    /// <summary>Action 表 AttackType：1～4 斬突打射＝物理、5＝魔法，其餘（0、吐息、音波…）不知道。</summary>
    internal static DamageKind KindOfAttackType(uint attackTypeRowId) => attackTypeRowId switch
    {
        1 or 2 or 3 or 4 => DamageKind.Physical,
        5 => DamageKind.Magic,
        _ => DamageKind.Unknown,
    };

    /// <summary>技能 id 的傷害屬性（0 或查不到＝不知道）；Action 表是建好的字典，每幀查不配置。</summary>
    internal static DamageKind KindOfAction(uint actionId) =>
        actionId != 0 && ActionWatching.ActionSheet.TryGetValue(actionId, out var row)
            ? KindOfAttackType(row.AttackType.RowId)
            : DamageKind.Unknown;

    internal static string KindName(DamageKind kind) => kind switch
    {
        DamageKind.Physical => "物理",
        DamageKind.Magic => "魔法",
        _ => "屬性不明",
    };

    internal static string SeverityName(int severity) => severity switch
    {
        1 => "低",
        2 => "中",
        3 => "高",
        _ => "未知（照中）",
    };

    #endregion

    #region 每幀快照

    private readonly record struct Snapshot(bool Active, int Severity, float SecondsToHit, uint SourceAction, DamageKind Incoming, float? NextHighIn);

    private static readonly PerFrameGate FrameGate = new();
    private static Snapshot _cached;

    private static Snapshot Current()
    {
        if (!Svc.Framework.IsInFrameworkUpdateThread)
            return default;

        if (!FrameGate.IsNewFrame())
            return _cached;

        _cached = Build();
        return _cached;
    }

    private static Snapshot Build()
    {
        if (!Service.Configuration.BossModRaidwideSeverity)
            return default;

        if (RaidwideForecast.NextRaidwideIn() is not { } seconds)
            return default;

        var source = ConflictingPluginsChecks.PreferredBossMod;

        if (source?.NextRaidwideSeverity() is not { } severity)
            return default;

        var sourceAction = source.NextRaidwideSourceAction() ?? 0;

        // 新版 BMR 給得出「下一筆值得減傷的」就改看那筆：上面那組會被排在前面的低危散開擋住，要等散開結算才看得到後面的全體傷害。
        // 是否接管仍由上面那組決定，讓舊版 BMR 與「只剩已過時預告」時行為照舊。
        if (source.NextMitigableRaidwide() is { } next)
            (seconds, severity, sourceAction) = next;

        var incoming = KindOfAction(sourceAction);
        // 只有非高危才用得到；舊版 BMR 沒有這個端點＝null＝不保留。
        var nextHigh = severity != 3 && Service.Configuration.BossModRaidwideReserveForHigh
            ? source.NextHighRaidwideIn()
            : null;
        return new Snapshot(true, severity, seconds, sourceAction, incoming, nextHigh);
    }

    #endregion

    /// <summary>這一幀是否由危險度排程接管（否＝呼叫端照舊判斷）。</summary>
    internal static bool Active => Current().Active;

    /// <summary>全體傷害提前量：設定值夾在 1～15 秒（只有手改設定檔才會超出滑桿範圍）。</summary>
    internal static float LeadSeconds => Math.Clamp(Service.Configuration.BossModRaidwideLeadSeconds, 1f, 15f);

    /// <summary>
    ///     取代 <c>RaidWideCasting()</c> 的團減時機判斷；放在條件鏈最後（跳過時會寫 log）。
    /// </summary>
    /// <param name="action">實際要放的技能（冷卻與 GCD 與否從 Action 表讀）。</param>
    /// <param name="durationSeconds">效果持續秒數（各等級最短值）。</param>
    /// <param name="legacy">沒有危險度資訊時的舊判斷；<see langword="null" />＝<c>RaidWideCasting()</c>。</param>
    /// <param name="only">只減這一種屬性的傷害（抗死＝魔法）；沒有預告時看敵方全體範圍技詠唱的屬性。</param>
    /// <param name="unknownAllowsOnly">判不出屬性時，<paramref name="only" /> 的團減照樣放。</param>
    internal static bool Due(uint action, float durationSeconds, DamageKind bias = DamageKind.Unknown,
        float castSeconds = 0f, Func<bool>? legacy = null, float? leadSeconds = null,
        DamageKind only = DamageKind.Unknown, bool unknownAllowsOnly = false)
    {
        var snap = Current();
        if (!snap.Active)
        {
            var legacyDue = legacy?.Invoke() ?? RaidWideCasting();
            if (legacyDue && SkipForFixedPercent(action))
                return false;
            if (!legacyDue || only == DamageKind.Unknown)
                return legacyDue;

            var castKind = RaidWideCastKind();
            if (KindAllows(only, castKind, unknownAllowsOnly))
                return true;
            LogLegacyKindSkip(action, castKind, only);
            return false;
        }

        var recast = RecastSeconds(action);
        var verdict = ApplyKind(Decide(snap.Severity, snap.SecondsToHit, false,
                recast, durationSeconds, castSeconds, IsGcd(action),
                bias, snap.Incoming, leadSeconds ?? LeadSeconds,
                Service.Configuration.BossModRaidwideMediumUsesMajor),
            only, snap.Incoming, unknownAllowsOnly);
        if (verdict == Verdict.Use && FixedPercentHits.SkipsMitigation(Service.Configuration.FixedPercentSkipMitigation, snap.SourceAction))
            verdict = Verdict.SkipFixed;

        var reserved = verdict == Verdict.Use &&
                       ShouldReserve(snap.Severity, snap.SecondsToHit, snap.NextHighIn, recast, GetRemainingCharges(action));
        if (reserved)
            verdict = Verdict.Skip;

        if (verdict != Verdict.NotDue)
            Log(action, verdict, snap, reserved ? recast : null, only);
        return verdict == Verdict.Use;
    }

    /// <summary>屬性對不上而不放時的說明，例：「只減魔法傷害」「判不出屬性、只減魔法傷害」。</summary>
    internal static string KindSkipReason(DamageKind only, DamageKind incoming) =>
        incoming == DamageKind.Unknown ? $"判不出屬性、只減{KindName(only)}傷害" : $"只減{KindName(only)}傷害";

    // 查不到的技能當成大招（冷卻無限長），中危時寧可不放。
    private static float RecastSeconds(uint action) =>
        ActionWatching.ActionSheet.TryGetValue(action, out var row) ? row.Recast100ms * 0.1f : float.MaxValue;

    private static bool IsGcd(uint action) =>
        ActionWatching.GetAttackType(action) != ActionWatching.ActionAttackType.Ability;

    // 連段每幀問好幾次；同一招同一種結論 15 秒內只記一行。
    private static readonly Dictionary<uint, (Verdict Verdict, bool Reserved, long At)> LoggedAt = [];

    private static bool LogThrottled(uint action, Verdict verdict, bool reserved)
    {
        var now = Environment.TickCount64;
        if (LoggedAt.TryGetValue(action, out var last) && last.Verdict == verdict && last.Reserved == reserved && now - last.At < 15_000)
            return true;
        LoggedAt[action] = (verdict, reserved, now);
        return false;
    }

    /// <summary>
    ///     沒有危險度排程的路徑（舊判斷、赤魔自己的預告判斷）用：BMR 預告快到的那一發是固定比例大招就不放，並記一行。
    /// </summary>
    internal static bool SkipForFixedPercent(uint action)
    {
        if (!Service.Configuration.FixedPercentSkipMitigation)
            return false;
        var seconds = RaidwideForecast.NextRaidwideIn();
        var source = RaidwideForecast.NextRaidwideSourceAction();
        if (!FixedPercentHits.Imminent(seconds) || !FixedPercentHits.SkipsMitigation(true, source))
            return false;
        LogFixedPercent(action, source, seconds!.Value);
        return true;
    }

    private static void LogFixedPercent(uint action, uint source, float seconds)
    {
        if (LogThrottled(action, Verdict.SkipFixed, false))
            return;

        PluginLog.Information(
            $"[MitPolicy] 固定比例傷害（扣 {FixedPercentHits.FractionOf(source) * 100f:0}%，BMR 預告 {seconds:0.0} 秒後，來源 {source}），減傷無效，不開{action.ActionName()}");
    }

    private static void Log(uint action, Verdict verdict, Snapshot snap, float? reservedRecast, DamageKind only)
    {
        if (verdict == Verdict.SkipFixed)
        {
            LogFixedPercent(action, snap.SourceAction, snap.SecondsToHit);
            return;
        }

        if (LogThrottled(action, verdict, reservedRecast.HasValue))
            return;

        var why = reservedRecast is { } recast
            ? $"；{snap.NextHighIn:0.0} 秒後還有一次高危、冷卻 {recast:0} 秒轉不回來，保留"
            : verdict == Verdict.SkipKind
                ? $"；{KindSkipReason(only, snap.Incoming)}"
                : "";
        PluginLog.Information(
            $"[MitPolicy] 下一發全體傷害判成{SeverityName(snap.Severity)}（BMR 預告 {snap.SecondsToHit:0.0} 秒後，" +
            $"來源 {snap.SourceAction}，{KindName(snap.Incoming)}{why}），{(verdict == Verdict.Use ? "開" : "不開")}{action.ActionName()}");
    }

    private static void LogLegacyKindSkip(uint action, DamageKind castKind, DamageKind only)
    {
        if (LogThrottled(action, Verdict.SkipKind, false))
            return;

        PluginLog.Information(
            $"[MitPolicy] 沒有 BMR 危險度預告，敵方全體範圍技詠唱是{KindName(castKind)}（{KindSkipReason(only, castKind)}），不開{action.ActionName()}");
    }
}
