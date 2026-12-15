#region

using System;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Ipc.Exceptions;
using ECommons;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using ECommons.Logging;
using WrathCombo.AutoRotation;
using WrathCombo.Data.Conflicts;
using WrathCombo.Extensions;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;

#endregion

namespace WrathCombo.Data;

/// <summary>
///     自動循環送招因目標超出射程或不在視線內而失敗時，請 BossMod(Reborn) 的 AI 帶到可以施放的位置
///     （<c>BossMod.AI.RequestApproach</c>；只是請它走位，不改射程、不穿牆）。
/// </summary>
/// <remarks>
///     只在框架執行緒呼叫；目標只存 GameObjectId。自動循環執行中（任何目標選擇模式，含手動）、玩家與目標都在戰鬥中、非 PvP 才送。
///     BMR 沒載入／沒有端點／型別不合／擲例外／拒收 ⇒ 不送並退避（缺端點與拒收 5 秒、其他 60 秒），與沒有這個功能時相同；
///     BMR 端的租約不續約最多 <see cref="ApproachTracker.TtlSeconds" /> 秒自己失效，所以退避與卸載時不必補送釋放。
/// </remarks>
internal static class BossModApproach
{
    private const long MissingBackoffMs = 5_000;
    private const long RejectedBackoffMs = 5_000;
    private const long FailedBackoffMs = 60_000;
    private const long MissingLogIntervalMs = 600_000;
    private const long FailedLogIntervalMs = 60_000;
    private const long StatePollMs = 300;

    private static readonly ApproachTracker Tracker = new();
    private static long _blockedUntil;
    private static long _missingLogNextAt;
    private static long _failedLogNextAt;
    private static long _rejectedLogNextAt;
    private static long _statePollAt;
    private static int _lastState = -1;

    private static string Owner => Svc.PluginInterface.InternalName;

    internal static bool Enabled => AutoRotationController.cfg is { BossModApproach: true };

    /// <summary> 自動循環（DPS 模式）這一招因射程或視線放不出去；呼叫端已確認送出去不會多拉怪、不會波及不可波及的敵人。 </summary>
    /// <remarks> 還沒開打的目標不送（自動選到下一群時不把它拉進來）。射程算法同 <c>InActionRange</c>。 </remarks>
    internal static void NoteOutOfReach(IGameObject target, uint actionId, bool lineOfSight) =>
        Note(target, actionId, lineOfSight, false);

    /// <summary>
    ///     近戰連段中途離開近戰、這個 GCD 不衝回去（呼叫端照舊出遠程）：請 BMR 帶回下一段 <paramref name="nextStep" /> 的射程內（BMR 另加目標體型）。
    ///     只在自動循環這一輪呼叫；拉怪／不可波及檢查同控制器送招前的那兩道。
    /// </summary>
    internal static void NoteMeleeComboOutOfReach(IGameObject target, uint nextStep)
    {
        if (!Enabled || !AutoRotationController.InRotation || !DeepDungeonPullSafety.AllowsAction(nextStep, target, true) ||
            !BossModAoeAvoid.AllowsAction(nextStep, target, true, exemptTarget: true))
            return;
        Note(target, nextStep, true, true);
    }

    private static void Note(IGameObject target, uint actionId, bool lineOfSight, bool meleeCombo)
    {
        if (!Enabled || target is not IBattleNpc || !DeepDungeonPullSafety.IsEngaged(target))
            return;
        var range = GetActionRange(actionId);
        if (!(range > 0f))
            range = GetActionEffectRange(actionId);
        Tracker.NoteOutOfReach(Environment.TickCount64, target.GameObjectId, range, actionId, !lineOfSight, meleeCombo);
    }

    /// <summary> 自動循環對 <paramref name="targetId" /> 出招、遊戲收下了。 </summary>
    internal static void NoteHit(ulong targetId) => Tracker.NoteHit(targetId);

    /// <summary> 每幀呼叫一次（自動循環本輪有沒有跑都要呼叫，停掉時才放得掉）。沒有要求時立即返回。 </summary>
    internal static void Update()
    {
        if (!Tracker.HasWork)
            return;
        var now = Environment.TickCount64;
        var source = ConflictingPluginsChecks.PreferredBossMod;
        if (source is null || now < _blockedUntil)
        {
            if (Tracker.SentTarget != 0)
                PluginLog.Information("[AutoRotation][接近目標] BossMod(Reborn) 已不可用，放掉接近要求（BMR 端最多 2 秒自己失效）。");
            Tracker.Reset();
            _lastState = -1;
            return;
        }

        var cfg = AutoRotationController.cfg;
        var allowed = cfg is { Enabled: true, BossModApproach: true } &&
                      Player.Available && !Player.Object.IsDead && !Player.Mounted && !GenericHelpers.IsOccupied() &&
                      InCombat() && !InPvP();
        var casting = allowed && Player.Object.IsCasting;
        var cmd = Tracker.Next(now, allowed, casting);
        if (cmd.Kind == ApproachCommandKind.Request)
            SendRequest(source, cmd, now);
        else if (cmd.Kind == ApproachCommandKind.Release)
            SendRelease(source, cmd, now);

        if (Tracker.SentTarget != 0 && !casting && now >= _statePollAt)
            PollState(source, now);
    }

    private static void SendRequest(ConflictingPluginsChecks.BossModCheck source, ApproachCommand cmd, long now)
    {
        bool ok;
        try
        {
            ok = source.RequestApproachQuery(Owner, cmd.TargetId, cmd.Range, true, ApproachTracker.TtlSeconds);
        }
        catch (Exception e)
        {
            Fail("RequestApproach", e, now);
            return;
        }

        if (!ok)
        {
            Tracker.Reset();
            _blockedUntil = now + RejectedBackoffMs;
            if (now >= _rejectedLogNextAt)
            {
                _rejectedLogNextAt = now + FailedLogIntervalMs;
                PluginLog.Information($"[AutoRotation][接近目標] BossMod(Reborn) 拒收接近要求（目標 0x{cmd.TargetId:X}、{cmd.Range} 米），{RejectedBackoffMs / 1000} 秒內不再送。");
            }
            return;
        }

        if (!cmd.NewTarget)
            return;
        _lastState = -1;
        _statePollAt = now + StatePollMs;
        var name = Svc.Objects.SearchById(cmd.TargetId)?.Name.TextValue ?? "?";
        PluginLog.Information(
            $"[AutoRotation][接近目標] {(Tracker.WantMeleeCombo ? "近戰連段中離開近戰、沒有衝回去（這一招照舊放遠程）" : Tracker.WantNoLineOfSight ? "看不到目標" : "目標超出射程")}：" +
            $"{Tracker.WantAction.ActionName()}（{Tracker.WantAction}），" +
            $"請 BossMod(Reborn) 帶到「{name}」（0x{cmd.TargetId:X}）{cmd.Range} 米內且看得到的位置");
    }

    private static void SendRelease(ConflictingPluginsChecks.BossModCheck source, ApproachCommand cmd, long now)
    {
        _lastState = -1;
        try
        {
            source.ReleaseApproachQuery(Owner);
        }
        catch (Exception e)
        {
            Fail("ReleaseApproach", e, now);
            return;
        }

        var why = cmd.Reason switch
        {
            ApproachReleaseReason.Hit => "已對目標出招",
            ApproachReleaseReason.TargetUnavailable => "目標不在或已死",
            ApproachReleaseReason.NotAllowed => "自動循環停止、離開戰鬥或設定關閉",
            _ => $"{ApproachTracker.StaleMs / 1000f:f1} 秒內沒再因射程／視線放不出技能（或已回到近戰、連段結束）",
        };
        PluginLog.Information($"[AutoRotation][接近目標] 放掉接近要求（目標 0x{cmd.TargetId:X}）：{why}");
    }

    private static void PollState(ConflictingPluginsChecks.BossModCheck source, long now)
    {
        _statePollAt = now + StatePollMs;
        int state;
        try
        {
            state = source.ApproachStateQuery(Owner);
        }
        catch (Exception e)
        {
            Fail("ApproachState", e, now);
            return;
        }

        if (state == 3)
            Tracker.DropTarget(now);
        // 讀條中（6）每個詠唱都會出現一次，不記。
        if (state == _lastState || state is 0 or 6)
            return;
        _lastState = state;
        PluginLog.Information($"[AutoRotation][接近目標] BossMod(Reborn) 狀態：{StateText(state)}（{state}）");
    }

    private static string StateText(int state) => state switch
    {
        1 => "接近中",
        2 => "已到位",
        3 => "目標不在或已死",
        4 => "閃避優先（附近有危險區）",
        5 => "BossMod(Reborn) 的 AI 沒開，不會走位",
        6 => "讀條中，不起步",
        7 => "BossMod(Reborn) 設定關掉了接近要求",
        8 => "走位被擋（禁止移動、擊退未結算等）",
        9 => "別的插件的接近要求較早，正在服務它",
        _ => "未知",
    };

    private static void Fail(string endpoint, Exception e, long now)
    {
        Tracker.Reset();
        _lastState = -1;
        if (e is IpcNotReadyError)
        {
            _blockedUntil = now + MissingBackoffMs;
            if (now >= _missingLogNextAt)
            {
                _missingLogNextAt = now + MissingLogIntervalMs;
                PluginLog.Information($"[AutoRotation][接近目標] BossMod(Reborn) 沒有 BossMod.AI.{endpoint}（版本較舊或尚未就緒），不送接近要求。");
            }
            return;
        }

        _blockedUntil = now + FailedBackoffMs;
        if (now >= _failedLogNextAt)
        {
            _failedLogNextAt = now + FailedLogIntervalMs;
            PluginLog.Information($"[AutoRotation][接近目標] 呼叫 BossMod.AI.{endpoint} 失敗，{FailedBackoffMs / 1000} 秒內不送接近要求：{e.ToStringFull()}");
        }
    }
}
