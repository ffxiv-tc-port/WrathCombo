#region

using System;
using Dalamud.Plugin.Ipc.Exceptions;
using ECommons;
using ECommons.DalamudServices;
using ECommons.Logging;
using WrathCombo.AutoRotation;
using WrathCombo.Core;
using WrathCombo.Data.Conflicts;

#endregion

namespace WrathCombo.Data;

/// <summary>
///     BossMod(Reborn) 的詠唱上限（<c>Hints.MaxCastTime</c>）：還能站著唸多久才必須動身。自動循環用它把唸不完的詠唱先擋下，
///     赤魔用它改挑瞬發、快要動身時不開近戰連段。
/// </summary>
/// <remarks>
///     只在框架執行緒問、同一幀只問一次。BMR 在 <c>UiBuilder.Draw</c> 建提示、下一次 Draw 才清，框架更新讀到的是上一個 Draw 的值。
///     設定關閉、BMR 沒載入／沒有端點／型別不合／擲例外、或讀值被判成釘在 0（<see cref="CastWindowPinTracker" />）＝不限制
///     （<see langword="null" />），與沒有這個功能時相同；失敗時退避（缺端點 5 秒、其他 60 秒）。
/// </remarks>
internal static class CastWindow
{
    private const long MissingBackoffMs = 5_000;
    private const long FailedBackoffMs = 60_000;
    private const long MissingLogIntervalMs = 600_000;
    private const long FailedLogIntervalMs = 60_000;
    private const long PinLogIntervalMs = 60_000;
    private const long PinChatIntervalMs = 1_800_000;
    private const long SummaryIntervalMs = 60_000;
    private const long BlockEpisodeGapMs = 500;

    private static readonly PerFrameGate FrameGate = new();
    private static readonly CastWindowPinTracker Pin = new();
    private static float? _cached;
    private static long _queryBlockedUntil;
    private static long _missingLogNextAt;
    private static long _failedLogNextAt;
    private static long _pinLogNextAt;
    private static long _pinChatNextAt;
    private static bool _pinLogged;

    /// <summary> 這一幀的詠唱上限（秒）；<see langword="null" />＝不限制或不知道。 </summary>
    internal static float? Seconds()
    {
        if (!Svc.Framework.IsInFrameworkUpdateThread)
            return null;
        if (!FrameGate.IsNewFrame())
            return _cached;
        _cached = null;
        if (AutoRotationController.cfg?.BossModCastWindow != true)
            return null;

        var now = Environment.TickCount64;
        if (now < _queryBlockedUntil)
            return null;
        var source = ConflictingPluginsChecks.PreferredBossMod;
        if (source is null)
            return null;

        float raw;
        try
        {
            raw = source.MaxCastTimeQuery();
        }
        catch (IpcNotReadyError)
        {
            _queryBlockedUntil = now + MissingBackoffMs;
            if (now >= _missingLogNextAt)
            {
                _missingLogNextAt = now + MissingLogIntervalMs;
                PluginLog.Information("[AutoRotation][詠唱上限] BossMod(Reborn) 沒有 BossMod.Hints.MaxCastTime（版本較舊或尚未就緒），詠唱照舊送出。");
            }
            return null;
        }
        catch (Exception e)
        {
            _queryBlockedUntil = now + FailedBackoffMs;
            if (now >= _failedLogNextAt)
            {
                _failedLogNextAt = now + FailedLogIntervalMs;
                PluginLog.Information(
                    $"[AutoRotation][詠唱上限] 呼叫 BossMod.Hints.MaxCastTime 失敗，{FailedBackoffMs / 1000} 秒內詠唱照舊送出：{e.ToStringFull()}");
            }
            return null;
        }

        var value = CastWindowPolicy.Normalize(raw);
        var zones = 0;
        if (value is < CastWindowPinTracker.PinFloor)
            zones = ForbiddenZones(source);
        var trusted = Pin.Update(now, value ?? float.MaxValue, zones, out var ev);
        if (ev != CastWindowPinEvent.None)
            ReportPin(ev, now);
        _cached = trusted ? value : null;
        return _cached;
    }

    /// <summary> 這個詠唱（毫秒）唸不完、要先擋下；擋下的次數記進每分鐘的摘要。 </summary>
    internal static bool Blocks(int castMs)
    {
        if (castMs <= 0)
            return false;
        var window = Seconds();
        if (!CastWindowPolicy.Blocks(window, castMs))
            return false;
        NoteBlocked(window!.Value);
        return true;
    }

    private static int ForbiddenZones(ConflictingPluginsChecks.BossModCheck source)
    {
        try
        {
            return source.ForbiddenZonesCountQuery();
        }
        catch (Exception)
        {
            return -1;
        }
    }

    private static void ReportPin(CastWindowPinEvent ev, long now)
    {
        if (ev == CastWindowPinEvent.Recovered)
        {
            if (_pinLogged)
                PluginLog.Information(
                    $"[AutoRotation][詠唱上限] BossMod(Reborn) 的詠唱上限恢復正常（釘在 0 約 {(now - Pin.PinnedSince) / 1000f:f0} 秒），重新依它擋下唸不完的詠唱。");
            _pinLogged = false;
            return;
        }

        if (now >= _pinLogNextAt)
        {
            _pinLogNextAt = now + PinLogIntervalMs;
            _pinLogged = true;
            PluginLog.Information(
                $"[AutoRotation][詠唱上限] BossMod(Reborn) 的詠唱上限連續 {CastWindowPinTracker.PinMs / 1000} 秒低於 {CastWindowPinTracker.PinFloor} 秒、" +
                "身邊卻沒有危險區，視為被釘住（例如 AI 預設的施放策略設成只放瞬發）⇒ 改成不限制，詠唱照舊送出，直到它恢復正常。");
        }

        if (now >= _pinChatNextAt)
        {
            _pinChatNextAt = now + PinChatIntervalMs;
            Svc.Chat.Print("[WC] BossMod(Reborn) 的「還能唸多久」一直是 0、附近卻沒有危險區，判定不可信：自動循環改回不看它、詠唱照常施放（可在自動循環設定關閉這項功能）。");
        }
    }

    #region 摘要診斷（每分鐘至多一行，只在有詠唱送出或被擋下時寫）

    private static int _sent, _sentWithLimit, _blockEpisodes;
    private static float _minLimitAtSend = float.MaxValue;
    private static float _spareSum, _minSpare = float.MaxValue;
    private static long _blockEpisodeStart, _lastBlockAt, _longestBlockMs;
    private static long _summaryNextAt;

    /// <summary> 自動循環送出一個詠唱技（詠唱毫秒 &gt; 0）之後呼叫。 </summary>
    internal static void NoteCastSent(int castMs)
    {
        if (castMs <= 0 || AutoRotationController.cfg?.BossModCastWindow != true)
            return;
        _sent++;
        if (Seconds() is { } w)
        {
            _sentWithLimit++;
            _minLimitAtSend = Math.Min(_minLimitAtSend, w);
            // 唸完之後、必須動身之前還剩多少可移動的時間（只記錄，給之後「唸完再走位」的判斷參考）。
            var spare = w - castMs / 1000f;
            _spareSum += spare;
            _minSpare = Math.Min(_minSpare, spare);
        }
        MaybeSummarize(Environment.TickCount64);
    }

    private static void NoteBlocked(float window)
    {
        var now = Environment.TickCount64;
        if (now - _lastBlockAt > BlockEpisodeGapMs)
        {
            _blockEpisodes++;
            _blockEpisodeStart = now;
        }
        _lastBlockAt = now;
        _longestBlockMs = Math.Max(_longestBlockMs, now - _blockEpisodeStart);
        MaybeSummarize(now);
    }

    private static void MaybeSummarize(long now)
    {
        if (_summaryNextAt == 0)
            _summaryNextAt = now + SummaryIntervalMs;
        if (now < _summaryNextAt)
            return;
        _summaryNextAt = now + SummaryIntervalMs;
        PluginLog.Information(
            $"[AutoRotation][詠唱上限] 摘要：送出詠唱 {_sent} 次（送出當下讀到 BMR 有上限的 {_sentWithLimit} 次" +
            (_sentWithLimit > 0
                ? $"，最小 {_minLimitAtSend:f2} 秒；唸完後到必須動身還有 平均 {_spareSum / _sentWithLimit:f2}／最短 {_minSpare:f2} 秒可移動"
                : "") +
            $"）；因唸不完擋下 {_blockEpisodes} 段（最長連續 {_longestBlockMs / 1000f:f1} 秒）");
        _sent = _sentWithLimit = _blockEpisodes = 0;
        _minLimitAtSend = float.MaxValue;
        _spareSum = 0;
        _minSpare = float.MaxValue;
        _longestBlockMs = 0;
    }

    #endregion
}
