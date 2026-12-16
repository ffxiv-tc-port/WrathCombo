#region

using System;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Ipc.Exceptions;
using ECommons;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using ECommons.Logging;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Fate;
using WrathCombo.AutoRotation;
using WrathCombo.Core;
using WrathCombo.Data.Conflicts;
using WrathCombo.Extensions;
using WrathCombo.Services;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
using GameObjectStruct = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;

#endregion

namespace WrathCombo.Data;

/// <summary>
///     自動循環（單體預設、輸出模式）對活不過這一發的目標起詠唱時，這一發改送給附近正在打我方、活得比較久、自動循環本來就會選、
///     BossMod(Reborn) 沒標「不要打」的敵人；判斷見 <see cref="CastRetargetPolicy" />。
/// </summary>
/// <remarks>
///     只在框架執行緒、設定開啟時生效；跨幀只存 EntityId 與數值，不保存遊戲物件。
///     「不要打」清單每幀最多問一次 IPC；BMR 沒載入／沒有端點／型別不合／擲例外／回 null ＝不換目標，失敗時退避。
/// </remarks>
internal static class CastRetarget
{
    internal const long MissingBackoffMs = 5_000;
    internal const long FailedBackoffMs = 60_000;
    private const long SentLogIntervalMs = 10_000;
    private const long MissingLogIntervalMs = 600_000;
    private const long FailedLogIntervalMs = 60_000;
    private const int MaxCandidates = 32;

    private static readonly CastRetargetPolicy.Candidate[] Candidates = new CastRetargetPolicy.Candidate[MaxCandidates];
    private static readonly PerFrameGate FrameGate = new();
    private static ulong[]? _forbidden;
    private static long _queryBlockedUntil;
    private static long _missingLogNextAt;
    private static long _failedLogNextAt;
    private static long _sentLogNextAt;
    private static float _lastTargetTtk;
    private static float _lastCastSeconds;
    private static float _lastRadius;

    /// <summary> 自動循環送 <paramref name="actionId" /> 給 <paramref name="target" /> 之前問：要改打的敵人；不換＝null。 </summary>
    /// <remarks> 回傳的是共用包裝，只可在同一幀內當場使用。 </remarks>
    internal static unsafe IBattleChara? ActionTargetOverride(uint actionId, IGameObject? target)
    {
        if (AutoRotationController.cfg?.CastRetargetDying != true || target is not IBattleNpc ||
            !Svc.Framework.IsInFrameworkUpdateThread ||
            !ActionWatching.ActionSheet.TryGetValue(actionId, out var row))
            return null;

        var single = row.CastType == 1 && row.CanTargetHostile;
        var castSeconds = ActionManager.GetAdjustedCastTime(ActionType.Action, actionId) / 1000f;
        if (!TimeToKill.TryGetSeconds(target, out var targetTtk) ||
            !CastRetargetPolicy.TargetDiesFirst(single, castSeconds, true, targetTtk) ||
            Forbidden() is not { } forbidden)
            return null;

        if (Svc.Objects.LocalPlayer is not { } me)
            return null;
        Span<ulong> party = stackalloc ulong[8];
        var partyCount = 0;
        foreach (var m in GetPartyMembers())
            if (partyCount < party.Length)
                party[partyCount++] = m.GameObjectId;
        var radius = CastRetargetPolicy.RadiusFor(AutoRotationController.cfg.DPSSettings.MaxDistance);
        var scope = new CastRetargetPolicy.Scope(radius, MyFateId(), me.GameObjectId, party[..partyCount]);

        // 便宜的條件先過，才算視線與射程（每隻一次射線）。
        bool? anyPriority = null;
        var n = 0;
        foreach (var o in Svc.Objects)
        {
            if (n >= MaxCandidates)
                break;
            if (o is not IBattleNpc c || c.EntityId == target.EntityId || c.IsDead)
                continue;
            var known = TimeToKill.TryGetSeconds(c, out var ttk);
            var cand = new CastRetargetPolicy.Candidate(c.EntityId, DeepDungeonPullSafety.IsEngaged(c), known, ttk,
                GetTargetDistance(c), c.Struct()->FateId, c.TargetObjectId, false);
            if (!CastRetargetPolicy.CandidateOk(cand, castSeconds, forbidden, scope))
                continue;
            anyPriority ??= AutoRotationController.DPSTargeting.AnyPriority();
            if (!AutoRotationController.DPSTargeting.InBaseSelection(c, anyPriority.Value) || !InActionRange(actionId, c) ||
                !ActionManager.CanUseActionOnTarget(actionId, (GameObjectStruct*)c.Address))
                continue;
            Candidates[n++] = cand with { Attackable = true };
        }

        var pick = CastRetargetPolicy.Pick(single, castSeconds, true, targetTtk, forbidden, Candidates.AsSpan(0, n), scope);
        if (pick == 0)
            return null;
        _lastTargetTtk = targetTtk;
        _lastCastSeconds = castSeconds;
        _lastRadius = radius;
        return Svc.Objects.SearchByEntityId(pick) as IBattleChara;
    }

    // 同 InFATE()（等級同步過）才算參加中；讀不到＝0。
    private static unsafe uint MyFateId()
    {
        if (!InFATE())
            return 0;
        var fm = FateManager.Instance();
        return fm == null || fm->CurrentFate == null ? 0u : fm->CurrentFate->FateId;
    }

    /// <summary> 換過目標的那一發真的送出後呼叫：記一行 Information（全域 10 秒一行）。 </summary>
    internal static void NoteSent(uint actionId, IGameObject from, IGameObject to)
    {
        var now = Environment.TickCount64;
        if (now < _sentLogNextAt)
            return;
        _sentLogNextAt = now + SentLogIntervalMs;
        PluginLog.Information(
            $"[AutoRotation][詠唱換目標] 「{from.Name.TextValue}」(0x{from.EntityId:X}) 估計只剩 {_lastTargetTtk:f1} 秒、" +
            $"{actionId.ActionName()} 要唸 {_lastCastSeconds:f1} 秒，這一發改打 {_lastRadius:f0} 米內正在打我方、" +
            $"活得比較久的「{to.Name.TextValue}」(0x{to.EntityId:X})；玩家選中的目標不變。{SentLogIntervalMs / 1000} 秒內不再記。");
    }

    private static ulong[]? Forbidden()
    {
        if (!FrameGate.IsNewFrame())
            return _forbidden;
        _forbidden = null;

        var now = Environment.TickCount64;
        if (now < _queryBlockedUntil)
            return null;
        if (ConflictingPluginsChecks.PreferredBossMod?.ForbiddenTargetsQuery is not { } query)
        {
            _queryBlockedUntil = now + MissingBackoffMs;
            LogMissing(now);
            return null;
        }

        try
        {
            _forbidden = query();
            if (_forbidden is null)
                LogMissing(now);
        }
        catch (IpcNotReadyError)
        {
            _queryBlockedUntil = now + MissingBackoffMs;
            LogMissing(now);
        }
        catch (Exception e)
        {
            // IpcTypeMismatchError、對方擲出的例外都走這裡；ECommons 的 TryInvoke 攔不到它們。
            _queryBlockedUntil = now + FailedBackoffMs;
            if (now >= _failedLogNextAt)
            {
                _failedLogNextAt = now + FailedLogIntervalMs;
                PluginLog.Information(
                    $"[AutoRotation][詠唱換目標] 呼叫 BossMod.Hints.ForbiddenTargets 失敗，{FailedBackoffMs / 1000} 秒內不換目標：{e.ToStringFull()}");
            }
        }

        return _forbidden;
    }

    private static void LogMissing(long now)
    {
        if (now < _missingLogNextAt)
            return;
        _missingLogNextAt = now + MissingLogIntervalMs;
        PluginLog.Information(
            "[AutoRotation][詠唱換目標] 讀不到 BossMod(Reborn) 的「不要打」清單（沒載入、版本較舊或尚未就緒），目標快死時照舊打原目標、不換。");
    }
}
