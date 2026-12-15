#region

using System;
using Dalamud.Plugin.Ipc.Exceptions;
using ECommons;
using ECommons.DalamudServices;
using ECommons.Logging;
using WrathCombo.AutoRotation;
using WrathCombo.Core;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data.Conflicts;
using WrathCombo.Extensions;

#endregion

namespace WrathCombo.Data;

/// <summary>
///     BossMod(Reborn) 的詠唱上限（<c>Hints.MaxCastTime</c>）：還能站著唸多久才必須動身。自動循環用它把唸不完的詠唱先擋下，
///     擋下時重問一次連段、讓各職業的移動中分支挑瞬發；赤魔另用它改挑瞬發、快要動身時不開近戰連段。
/// </summary>
/// <remarks>
///     只在框架執行緒問、同一幀只問一次。BMR 在 <c>UiBuilder.Draw</c> 建提示、下一次 Draw 才清，框架更新讀到的是上一個 Draw 的值。
///     BMR 有 <c>Hints.MaxCastTimeSource</c> 時以它為準（只有預設策略寫入且 AI 沒在帶路＝不限制）；判不出來才用釘死偵測。
///     自動循環沒在跑、設定關閉、BMR 沒載入／沒有端點／型別不合／擲例外、或讀值被判成釘在 0（<see cref="CastWindowPinTracker" />）＝不限制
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
    private static long _sourceBlockedUntil;
    private static long _sourceMissingLogNextAt;
    private static long _sourceFailedLogNextAt;
    private static long _strategyLogNextAt;
    private static bool _strategyOnly;
    private static long _navBlockedUntil;
    private static long _navLogNextAt;

    /// <summary> 這一幀的詠唱上限（秒）；<see langword="null" />＝不限制或不知道。 </summary>
    internal static float? Seconds()
    {
        if (!Svc.Framework.IsInFrameworkUpdateThread)
            return null;
        if (!FrameGate.IsNewFrame())
            return _cached;
        _cached = null;
        // 只給自動循環用：手動按時不換掉按鍵的招（促進、即刻詠唱會被燒掉）。
        if (AutoRotationController.cfg is not { Enabled: true, BossModCastWindow: true })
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
        var limitSource = value is null ? null : Source(source, now);
        var navigating = limitSource == 2 ? Navigating(source, now) : null;
        if (CastWindowPolicy.ResolveBySource(value, limitSource, navigating, out var bySource))
        {
            NoteSource(bySource is null, now);
            _cached = bySource;
            return _cached;
        }

        var standingStill = CustomComboFunctions.TimeMoving.TotalMilliseconds <= 0;
        var trusted = Pin.Update(now, value ?? float.MaxValue, standingStill, out var ev);
        if (ev != CastWindowPinEvent.None)
            ReportPin(ev, now);
        _cached = trusted ? value : null;
        return _cached;
    }

    // 有上限時才問來源；端點不存在（舊版 BMR）＝null，交回釘死偵測。
    private static int? Source(ConflictingPluginsChecks.BossModCheck source, long now)
    {
        if (now < _sourceBlockedUntil)
            return null;
        try
        {
            return source.MaxCastTimeSourceQuery();
        }
        catch (IpcNotReadyError)
        {
            _sourceBlockedUntil = now + MissingBackoffMs;
            if (now >= _sourceMissingLogNextAt)
            {
                _sourceMissingLogNextAt = now + MissingLogIntervalMs;
                PluginLog.Information("[AutoRotation][詠唱上限] BossMod(Reborn) 沒有 BossMod.Hints.MaxCastTimeSource（版本較舊），改用「站著不動卻一直是 0」的偵測判斷上限可不可信。");
            }
            return null;
        }
        catch (Exception e)
        {
            _sourceBlockedUntil = now + FailedBackoffMs;
            if (now >= _sourceFailedLogNextAt)
            {
                _sourceFailedLogNextAt = now + FailedLogIntervalMs;
                PluginLog.Information(
                    $"[AutoRotation][詠唱上限] 呼叫 BossMod.Hints.MaxCastTimeSource 失敗，{FailedBackoffMs / 1000} 秒內改用釘死偵測：{e.ToStringFull()}");
            }
            return null;
        }
    }

    // 只在來源＝2 時問；端點不存在或失敗＝null（不知道），交回釘死偵測。
    private static bool? Navigating(ConflictingPluginsChecks.BossModCheck source, long now)
    {
        if (now < _navBlockedUntil)
            return null;
        try
        {
            return source.AiIsNavigatingQuery();
        }
        catch (Exception e)
        {
            _navBlockedUntil = now + (e is IpcNotReadyError ? MissingBackoffMs : FailedBackoffMs);
            if (now >= _navLogNextAt)
            {
                _navLogNextAt = now + MissingLogIntervalMs;
                PluginLog.Information($"[AutoRotation][詠唱上限] 問不到 BossMod.AI.IsNavigating（{e.GetType().Name}），預設策略的上限改用釘死偵測判斷。");
            }
            return null;
        }
    }

    // 「只有預設策略在限制」一段開始時記一行（每分鐘至多一行）；危險類限制不記（摘要行已涵蓋）。
    private static void NoteSource(bool strategyOnly, long now)
    {
        if (strategyOnly && !_strategyOnly && now >= _strategyLogNextAt)
        {
            _strategyLogNextAt = now + PinLogIntervalMs;
            PluginLog.Information("[AutoRotation][詠唱上限] BossMod(Reborn) 回報目前的上限只來自 AI 預設策略（例如只放瞬發）、沒有危險在限制 ⇒ 不限制，詠唱照舊送出。");
        }
        _strategyOnly = strategyOnly;
    }

    #region 唸不完時重問連段挑瞬發（CastWindowPolicy.Step）

    private const long SwapLogIntervalMs = 10_000;
    private static uint _retryBlockedAct;
    private static int _retryBlockedMs;
    private static readonly InstantSwapWatch SwapWatch = new();
    private static long _swapLogNextAt, _reboundLogNextAt, _mismatchLogNextAt, _lastReboundAt;
    private static int _swaps, _rebounds, _swapMismatches;

    /// <summary>
    ///     自動循環因唸不完擋下詠唱、正在重問同一個連段時為 true；這段期間 <c>IsMoving()</c> 回 true，各職業的「移動中」分支改挑瞬發。
    ///     只在框架執行緒、由控制器以 try/finally 包住設定與清除。
    /// </summary>
    internal static bool InstantRetryActive { get; private set; }

    internal static void BeginInstantRetry(uint blockedAct, int castMs)
    {
        InstantRetryActive = true;
        _retryBlockedAct = blockedAct;
        _retryBlockedMs = castMs;
    }

    internal static void EndInstantRetry() => InstantRetryActive = false;

    /// <summary> 重問出來的招被遊戲收下（呼叫端只在 <see cref="InstantRetryActive" /> 時呼叫）；之後送出的同群組技能由 <see cref="NoteActionSent" /> 比對。 </summary>
    internal static void NoteInstantSwap(uint picked)
    {
        _swaps++;
        var now = Environment.TickCount64;
        SwapWatch.Arm(now, picked, ActionWatching.ActionSheet.TryGetValue(picked, out var row) ? row.CooldownGroup : 0);
        if (now >= _swapLogNextAt)
        {
            _swapLogNextAt = now + SwapLogIntervalMs;
            PluginLog.Information(
                $"[AutoRotation][詠唱上限] 唸不完 {_retryBlockedAct.ActionName()}（{_retryBlockedMs / 1000f:f2} 秒 > 上限 {(_cached is { } w ? $"{w:f2}" : "?")} 秒），" +
                $"改放移動中會用的 {picked.ActionName()}（{picked}）；{SwapLogIntervalMs / 1000} 秒內不再記，次數見摘要行。");
        }
        MaybeSummarize(now);
    }

    /// <summary> 重問挑出的招放出時會被換成別招（<see cref="CastWindowPolicy.PickRebinds" />），這次不放。 </summary>
    internal static void NoteRebound(uint picked)
    {
        var now = Environment.TickCount64;
        // 擋下期間每幀都會問到：連續的算一段。
        if (now - _lastReboundAt > BlockEpisodeGapMs)
            _rebounds++;
        _lastReboundAt = now;
        if (now >= _reboundLogNextAt)
        {
            _reboundLogNextAt = now + SwapLogIntervalMs;
            PluginLog.Information(
                $"[AutoRotation][詠唱上限] 唸不完 {_retryBlockedAct.ActionName()}，移動中會用的 {picked.ActionName()}（{picked}）是連段按鈕或會被遊戲換掉、" +
                $"放出時可能又換回詠唱 ⇒ 這次不放；{SwapLogIntervalMs / 1000} 秒內不再記。");
        }
        MaybeSummarize(now);
    }

    /// <summary> 遊戲送出技能（SendAction，框架執行緒）時呼叫：改放的招實際被別的同群組技能取代就記一行（10 秒節流）。 </summary>
    internal static void NoteActionSent(byte actionType, uint actionId)
    {
        if (actionType != 1 || SwapWatch.Picked == 0 || !Svc.Framework.IsInFrameworkUpdateThread)
            return;
        var picked = SwapWatch.Picked;
        var now = Environment.TickCount64;
        var hasRow = ActionWatching.ActionSheet.TryGetValue(actionId, out var row);
        if (SwapWatch.OnSent(now, actionId, hasRow ? row.CooldownGroup : -1, hasRow ? row.AdditionalCooldownGroup : -1) != SwapCheck.Mismatch)
            return;
        _swapMismatches++;
        if (now >= _mismatchLogNextAt)
        {
            _mismatchLogNextAt = now + SwapLogIntervalMs;
            PluginLog.Information(
                $"[AutoRotation][詠唱上限] 改放的 {picked.ActionName()}（{picked}）實際放出的是 {actionId.ActionName()}（{actionId}）；{SwapLogIntervalMs / 1000} 秒內不再記，次數見摘要行。");
        }
        MaybeSummarize(now);
    }

    #endregion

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
                $"[AutoRotation][詠唱上限] 人站著不動，BossMod(Reborn) 的詠唱上限卻連續 {CastWindowPinTracker.PinMs / 1000} 秒低於 {CastWindowPinTracker.PinFloor} 秒，" +
                "視為被釘住（例如 AI 預設的施放策略設成只放瞬發）⇒ 改成不限制，詠唱照舊送出，直到它恢復正常。");
        }

        if (now >= _pinChatNextAt)
        {
            _pinChatNextAt = now + PinChatIntervalMs;
            Svc.Chat.Print("[WC] 人站著不動，BossMod(Reborn) 的「還能唸多久」卻一直是 0（多半是 AI 預設只放瞬發），判定不可信：自動循環改回不看它、詠唱照常施放（可在自動循環設定關閉這項功能）。");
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
            $"）；因唸不完擋下 {_blockEpisodes} 段（最長連續 {_longestBlockMs / 1000f:f1} 秒）；擋下後改放瞬發 {_swaps} 次" +
            $"（其中實際放出別招 {_swapMismatches} 次；挑到會被換掉的按鈕而不放 {_rebounds} 段）");
        _sent = _sentWithLimit = _blockEpisodes = _swaps = _swapMismatches = _rebounds = 0;
        _minLimitAtSend = float.MaxValue;
        _spareSum = 0;
        _minSpare = float.MaxValue;
        _longestBlockMs = 0;
    }

    #endregion
}
