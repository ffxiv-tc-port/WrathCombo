#region

using System;
using System.Linq;
using ECommons.DalamudServices;
using ECommons.Logging;
using WrathCombo.AutoRotation;
using WrathCombo.Core;
using WrathCombo.Extensions;
using WrathCombo.Services.IPC_Subscriber;
using EZ = ECommons.Throttlers.EzThrottler;
using TS = System.TimeSpan;

#endregion

namespace WrathCombo.Data.Conflicts;

public static class ConflictingPluginsChecks
{
    private static bool _cancelConflictChecks;

    private static readonly Action RunChecks = () =>
    {
        if (_cancelConflictChecks)
            return;

        PluginLog.Verbose(
            "[ConflictingPlugins] Periodic check for conflicting plugins");

        BossMod.CheckForConflict();
        BossModReborn.CheckForConflict();
        Redirect.CheckForConflict();
        ReAction.CheckForConflict();
        ReActionEx.CheckForConflict();
        MOAction.CheckForConflict();

        Svc.Framework.RunOnTick(RunChecks!, TS.FromSeconds(4.11));
    };

    internal static BossModCheck BossMod { get; } = new();
    internal static BossModCheck BossModReborn { get; } = new(true);

    /// <summary> BossModReborn 優先、它的 IPC 不可用才退回原版 BossMod；兩者都不可用回 <see langword="null" />。 </summary>
    /// <remarks> 兩個實例訂的是同一組 IPC 標籤（全名＋applyPrefix: false），所以呼叫端不必分辨是哪一個。 </remarks>
    internal static BossModCheck? PreferredBossMod =>
        BossModReborn.IpcAvailable ? BossModReborn : BossMod.IpcAvailable ? BossMod : null;

    internal static RedirectCheck Redirect { get; } = new();
    internal static ReActionCheck ReAction { get; } = new();
    internal static ReActionCheck ReActionEx { get; } = new(true);
    internal static MOActionCheck MOAction { get; } = new();

    public static void Begin()
    {
        // ReSharper disable once RedundantAssignment
        var ts = TS.FromMinutes(1); // 1m initial delay after plugin launch
#if DEBUG
        ts = TS.FromSeconds(10); // 10s for debug mode
#endif

        Svc.Framework.RunOnTick(RunChecks, ts);
    }

    public static void Dispose()
    {
        _cancelConflictChecks = true;
        BossMod.Dispose();
        BossModReborn.Dispose();
        Redirect.Dispose();
        ReAction.Dispose();
        ReActionEx.Dispose();
        MOAction.Dispose();
    }

    internal sealed class BossModCheck(bool reborn = false)
        // 注意：下面這個字串是 Dalamud 內部名（用來偵測外掛裝了沒、以及當 log 標籤），
        // 不是 IPC 前綴 —— BossModReborn 的 IPC 一律註冊在 "BossMod." 底下。
        // 訂閱端寫完整標籤名 + applyPrefix: false，見 BossModIPC 的類別註解。
        : ConflictCheck(!reborn
            ? new BossModIPC("BossMod", new Version(0, 3, 1, 0))
            : new BossModIPC("BossModReborn", new Version(7, 2, 5, 90)))
    {
        private DateTime? _conflictFirstSeen;
        private DateTime? _conflictRegistered;
        private int _conflictsInARow;
        private int _maxConflictsInARow = 4;

        public bool SettingConflicted;

        protected override BossModIPC IPC => (BossModIPC)_ipc;

        private bool _manualQueueTakeover;
        private long _manualQueueTakeoverCheckedAt;

        /// <summary>
        ///     對方的「手動動作佇列」接管是否啟用（最多每 2 秒問一次 IPC，其餘走快取）。
        /// </summary>
        /// <remarks>
        ///     給 <c>AutoRotationController</c> 判斷 <c>UseAction</c> 回傳 <c>false</c>
        ///     到底是「真的失敗」還是「已被 BossMod(Reborn) 收進佇列」用的。<br />
        ///     這裡刻意不用 <c>EzThrottler</c>：它的 key 是全域持久的、而且第一次呼叫必定
        ///     放行，在這種「每個自動循環週期都可能被問好幾次」的路徑上語意不好推。
        /// </remarks>
        public bool ManualQueueTakeover
        {
            get
            {
                var now = Environment.TickCount64;
                if (now - _manualQueueTakeoverCheckedAt >= 2000)
                {
                    _manualQueueTakeoverCheckedAt = now;
                    _manualQueueTakeover = IPC.IsManualQueueTakeoverEnabled();
                }

                return _manualQueueTakeover;
            }
        }

        private bool _ipcAvailable;

        // 初值 0＝第一次一定會查；不要用 long.MinValue 當「還沒查過」的哨兵：
        // now - long.MinValue 會溢位成負數，減法比較就永遠不成立、快取永不更新。
        private long _ipcAvailableCheckedAt;

        /// <summary>
        ///     這一份 BossMod(Reborn) 的 IPC 是否可用（版本夠新／有安裝）。
        ///     最多每 2 秒真的問一次，其餘走快取。
        /// </summary>
        /// <remarks>
        ///     🔴 <b>一定要快取</b>：<see cref="ReusableIPC.IsEnabled" /> 走
        ///     <c>DalamudReflector.TryGetDalamudPlugin(…, ignoreCache: true)</c>，
        ///     每次呼叫都用反射重掃一遍已安裝外掛清單。機制提示是逐幀路徑，
        ///     直接 60fps 打下去就是把「外掛裝了沒」的查詢做成主執行緒卡頓來源。
        /// </remarks>
        public bool IpcAvailable
        {
            get
            {
                var now = Environment.TickCount64;
                if (now - _ipcAvailableCheckedAt >= 2000)
                {
                    _ipcAvailableCheckedAt = now;
                    _ipcAvailable = IPC.IsEnabled;
                }

                return _ipcAvailable;
            }
        }

        /// <inheritdoc cref="BossModIPC.ShouldInterruptTargets" />
        public ulong[] InterruptHints() => IPC.ShouldInterruptTargets();

        /// <inheritdoc cref="BossModIPC.ShouldStunTargets" />
        public ulong[] StunHints() => IPC.ShouldStunTargets();

        /// <inheritdoc cref="BossModIPC.StunsReserved" />
        public bool StunsReserved() => IPC.StunsReserved();

        /// <inheritdoc cref="BossModIPC.InterruptsReserved" />
        public bool InterruptsReserved() => IPC.InterruptsReserved();

        /// <inheritdoc cref="BossModIPC.IsActionDashSafe" />
        internal Func<uint, ulong, int> DashSafeQuery => IPC.IsActionDashSafe;

        /// <inheritdoc cref="BossModIPC.IsPullSafe" />
        internal Func<ulong, bool> PullSafeQuery => IPC.IsPullSafe;

        /// <inheritdoc cref="BossModIPC.AoeAvoidTargets" />
        internal Func<ulong[]> AoeAvoidQuery => IPC.AoeAvoidTargets;

        /// <inheritdoc cref="BossModIPC.ForbiddenTargets" />
        internal Func<ulong[]> ForbiddenTargetsQuery => IPC.ForbiddenTargets;

        /// <inheritdoc cref="BossModIPC.ShouldInterruptTargetsQuery" />
        internal Func<ulong[]> InterruptQuery => IPC.ShouldInterruptTargetsQuery;

        /// <inheritdoc cref="BossModIPC.SelectiveInterruptActive" />
        internal Func<bool> SelectiveInterruptActiveQuery => IPC.SelectiveInterruptActive;

        /// <inheritdoc cref="BossModIPC.SpecialModeType" />
        internal Func<int> SpecialModeTypeQuery => IPC.SpecialModeType;

        /// <inheritdoc cref="BossModIPC.SpecialModeIn" />
        internal Func<float> SpecialModeInQuery => IPC.SpecialModeIn;

        /// <inheritdoc cref="BossModIPC.MaxCastTime" />
        internal Func<float> MaxCastTimeQuery => IPC.MaxCastTime;

        /// <inheritdoc cref="BossModIPC.MaxCastTimeSource" />
        internal Func<int> MaxCastTimeSourceQuery => IPC.MaxCastTimeSource;

        /// <inheritdoc cref="BossModIPC.RequestApproach" />
        internal Func<string, ulong, float, bool, float, bool> RequestApproachQuery => IPC.RequestApproach;

        /// <inheritdoc cref="BossModIPC.ReleaseApproach" />
        internal Func<string, bool> ReleaseApproachQuery => IPC.ReleaseApproach;

        /// <inheritdoc cref="BossModIPC.ApproachState" />
        internal Func<string, int> ApproachStateQuery => IPC.ApproachState;

        /// <inheritdoc cref="BossModIPC.AiIsNavigating" />
        internal Func<bool> AiIsNavigatingQuery => IPC.AiIsNavigating;

        /// <inheritdoc cref="BossModIPC.NextRaidwideDamageIn" />
        public float? NextRaidwideDamageIn() => IPC.NextRaidwideDamageIn();

        /// <inheritdoc cref="BossModIPC.NextTankbusterOnPlayerIn" />
        public float? NextTankbusterOnPlayerIn() => IPC.NextTankbusterOnPlayerIn();

        /// <inheritdoc cref="BossModIPC.NextRaidwideSeverity" />
        public int? NextRaidwideSeverity() => IPC.NextRaidwideSeverity();

        /// <inheritdoc cref="BossModIPC.NextRaidwideSourceAction" />
        public uint? NextRaidwideSourceAction() => IPC.NextRaidwideSourceAction();

        /// <inheritdoc cref="BossModIPC.NextMitigableRaidwide" />
        public (float Seconds, int Severity, uint SourceAction)? NextMitigableRaidwide() => IPC.NextMitigableRaidwide();

        /// <inheritdoc cref="BossModIPC.NextHighRaidwideIn" />
        public float? NextHighRaidwideIn() => IPC.NextHighRaidwideIn();

        public override void CheckForConflict()
        {
            if (!ThrottlePassed(8, false))
                return;
#if DEBUG
            _maxConflictsInARow = 1;
#endif

            // Reset the conflict timer, must exceed the threshold within 2 minutes
            if (_conflictFirstSeen is not null &&
                DateTime.Now - _conflictFirstSeen > TS.FromMinutes(2))
            {
                PluginLog.Verbose(
                    $"[ConflictingPlugins] [{Name}] Resetting Conflict Check");
                _conflictFirstSeen = null;
                _conflictsInARow = 0;
            }

            // Clear the conflict
            if (!IPC.IsEnabled || // disabled
                (_conflictRegistered is not null && // there is a conflict marked
                 IPC.LastModified() > _conflictRegistered)) // bm config changed
            {
                PluginLog.Verbose(
                    $"[ConflictingPlugins] [{Name}] IPC not enabled, " +
                    $"or config updated");
                Conflicted = false;
                _conflictsInARow = 0;
                return;
            }

            // Check for a targeting conflict
            SettingConflicted =
                IPC.IsAutoTargetingEnabled() &&
                AutoRotationController.cfg.DPSRotationMode != DPSRotationMode.Manual;

            // Check for a combo conflict
            if (IPC.HasAutomaticActionsQueued())
            {
                PluginLog.Verbose(
                    $"[ConflictingPlugins] [{Name}] Actions are Queued");
                _conflictFirstSeen ??= DateTime.Now; // Set the time seen if empty
                _conflictsInARow++;
            }

            // Save a complete conflict
            // ReSharper disable once InvertIf
            if (_conflictsInARow > _maxConflictsInARow)
            {
                _conflictRegistered = DateTime.Now;
                MarkConflict();
            }
        }
    }

    internal sealed class MOActionCheck() : ConflictCheck(new MOActionIPC())
    {
        public uint[] ConflictingActions = [];
        protected override MOActionIPC IPC => (MOActionIPC)_ipc;

        public override void CheckForConflict()
        {
            if (!ThrottlePassed())
                return;

            var moActionRetargeted = IPC.GetRetargetedActions().ToHashSet();
            if (moActionRetargeted.Count != 0)
                PluginLog.Verbose(
                    $"[ConflictingPlugins] [{Name}] {moActionRetargeted.Count} Retargeted Actions Found");

            var wrathRetargeted = PresetStorage.AllRetargetedActions.ToHashSet();
            if (moActionRetargeted.Overlaps(wrathRetargeted))
            {
                ConflictingActions =
                    moActionRetargeted.Intersect(wrathRetargeted).ToArray();
                MarkConflict();
            }
            else
            {
                ConflictingActions = [];
                Conflicted = false;
            }
        }
    }

    internal sealed class RedirectCheck() : ConflictCheck(new RedirectIPC())
    {
        /// <summary>
        ///     The meta actions and actual actions that conflict with Wrath.
        /// </summary>
        /// <remarks>
        ///     <b>Key <c>0</c></b> is Ground Targeting enabled meta action,<br />
        ///     <b>Key <c>1</c></b> is Beneficial Actions enabled meta action,<br />
        ///     <b>Key <c>3</c>+</b> are all overlapping action retargets.
        /// </remarks>
        public uint[] ConflictingActions = [];

        protected override RedirectIPC IPC => (RedirectIPC)_ipc;

        public override void CheckForConflict()
        {
            if (!ThrottlePassed())
                return;

            ConflictingActions = [];

            var conflictedThisCheck = false;
            var wrathRetargeted = PresetStorage.AllRetargetedActions.ToHashSet();

            // Check if all Ground Targeted Actions are redirected
            if (IPC.AreGroundTargetedActionsRedirected() &&
                wrathRetargeted.Any(x => x.IsGroundTargeted()))
            {
                PluginLog.Verbose(
                    $"[ConflictingPlugins] [{Name}] Ground Targeted Actions are Redirected");
                ConflictingActions = [1];
                MarkConflict();
                conflictedThisCheck = true;
            }

            // Check if all Beneficial Actions are redirected
            if (IPC.AreBeneficialActionsRedirected() &&
                wrathRetargeted.Any(x => x.IsFriendlyTargetable()))
            {
                PluginLog.Verbose(
                    $"[ConflictingPlugins] [{Name}] Beneficial Actions are Redirected");
                if (ConflictingActions.Length == 0)
                    ConflictingActions = [0, 1];
                else
                    ConflictingActions = [1, 1];
                MarkConflict();
                conflictedThisCheck = true;
            }

            // Check for individual Actions Retargeted
            var redirectRetargeted = IPC.GetRetargetedActions().ToHashSet();
            if (redirectRetargeted.Count != 0)
                PluginLog.Verbose(
                    $"[ConflictingPlugins] [{Name}] {redirectRetargeted.Count} " +
                    "Retargeted Actions Found");
            if (redirectRetargeted.Overlaps(wrathRetargeted))
            {
                var intersection = redirectRetargeted.Intersect(wrathRetargeted)
                    .ToArray();
                PluginLog.Verbose(
                    $"[ConflictingPlugins] [{Name}] " +
                    $"{intersection.Length} Overlapping Retargeted Actions Found");
                ConflictingActions =
                    ConflictingActions.Concat(intersection).ToArray();
                MarkConflict();
                conflictedThisCheck = true;
            }

            // Remove conflict if none were found this check
            // ReSharper disable once InvertIf
            if (!conflictedThisCheck && Conflicted)
                Conflicted = false;
        }
    }

    internal sealed class ReActionCheck(bool expanded = false)
        : ConflictCheck(!expanded
            ? new ReActionIPC("ReAction", new Version(1, 3, 4, 1))
            : new ReActionIPC("ReActionEx", new Version(1, 0, 0, 8)))
    {
        /// <summary>
        ///     The meta actions and actual actions that conflict with Wrath.
        /// </summary>
        /// <remarks>
        ///     <b>Key <c>0</c></b> is Auto Targeting enabled meta action,<br />
        ///     <b>Key <c>1</c></b> is All Actions enabled meta action,<br />
        ///     <b>Key <c>2</c></b> is Harmful Actions enabled meta action,<br />
        ///     <b>Key <c>3</c></b> is Beneficial Actions enabled meta action,<br />
        ///     <b>Key <c>4</c>+</b> are all overlapping action retargets.
        /// </remarks>
        public (uint Action, string stackName)[] ConflictingActions = [];

        protected override ReActionIPC IPC => (ReActionIPC)_ipc;

        public override void CheckForConflict()
        {
            if (!ThrottlePassed())
                return;

            ConflictingActions = [];
            var conflictedThisCheck = false;
            var wrathRetargeted = PresetStorage.AllRetargetedActions.ToHashSet();
            // ReSharper disable once InlineOutVariableDeclaration
            string stackName;

            #region Auto Targeting Enabled

            if (IPC.IsAutoTargetingEnabled() &&
                AutoRotationController.cfg.DPSRotationMode != DPSRotationMode.Manual)
            {
                PluginLog.Verbose(
                    $"[ConflictingPlugins] [{Name}] Auto Targeting is Enabled");
                ConflictingActions = [(1, "")];
                MarkConflict();
                conflictedThisCheck = true;
            }
            else
                ConflictingActions = [(0, "")];

            #endregion

            #region All Actions Retargeted

            if (IPC.AreAllActionsRetargeted(out stackName) &&
                wrathRetargeted.Count > 0)
            {
                PluginLog.Verbose(
                    $"[ConflictingPlugins] [{Name}] All Actions are Retargeted");
                ConflictingActions = ConflictingActions
                    .Concat([(1u, stackName)]).ToArray();
                MarkConflict();
                conflictedThisCheck = true;
            }
            else
                ConflictingActions = ConflictingActions.Concat([(0u, "")]).ToArray();

            #endregion

            #region All Harmful Actions Retargeted

            if (IPC.AreHarmfulActionsRetargeted(out stackName) &&
                wrathRetargeted.Any(x => x.IsEnemyTargetable()))
            {
                PluginLog.Verbose(
                    $"[ConflictingPlugins] [{Name}] Harmful Actions are Retargeted");
                ConflictingActions = ConflictingActions
                    .Concat([(1u, stackName)]).ToArray();
                MarkConflict();
                conflictedThisCheck = true;
            }
            else
                ConflictingActions = ConflictingActions.Concat([(0u, "")]).ToArray();

            #endregion

            #region All Beneficial Actions Retargeted

            if (IPC.AreBeneficialActionsRetargeted(out stackName) &&
                wrathRetargeted.Any(x => x.IsFriendlyTargetable()))
            {
                PluginLog.Verbose(
                    $"[ConflictingPlugins] [{Name}] " +
                    $"Beneficial Actions are Retargeted");
                ConflictingActions = ConflictingActions
                    .Concat([(1u, stackName)]).ToArray();
                MarkConflict();
                conflictedThisCheck = true;
            }
            else
                ConflictingActions = ConflictingActions.Concat([(0u, "")]).ToArray();

            #endregion

            #region Individual Retargeted Actions Overlap

            var reactionRetargeted = IPC.GetRetargetedActions();
            if (reactionRetargeted.Length > 0)
                PluginLog.Verbose(
                    $"[ConflictingPlugins] [{Name}] {reactionRetargeted.Length} " +
                    "Retargeted Actions Found");

            var intersection = reactionRetargeted
                .Where(x => wrathRetargeted.Contains(x.Action))
                .ToArray();

            if (intersection.Length > 0)
            {
                PluginLog.Verbose(
                    $"[ConflictingPlugins] [{Name}] " +
                    $"{intersection.Length} Overlapping Retargeted Actions Found");
                ConflictingActions =
                    ConflictingActions.Concat(intersection).ToArray();
                MarkConflict();
                conflictedThisCheck = true;
            }

            #endregion

            // Remove conflict if none were found this check
            // ReSharper disable once InvertIf
            if (!conflictedThisCheck && Conflicted)
                Conflicted = false;
        }
    }

    internal abstract class ConflictCheck : IDisposable
    {
        // ReSharper disable once InconsistentNaming
        protected readonly ReusableIPC _ipc;

        protected ConflictCheck(ReusableIPC ipc)
        {
            _ipc = ipc;
            if (_ipc.IsEnabled)
                PluginLog.Verbose(
                    $"[ConflictingPlugins] [{Name}] Setup for Checking " +
                    $"(v{ipc.InstalledVersion})");
        }

        // ReSharper disable once UnusedMemberInSuper.Global
        protected abstract ReusableIPC IPC { get; }

        public bool Conflicted { get; protected set; }

        protected string Name => _ipc.PluginName;

        // ReSharper disable once MemberHidesStaticFromOuterClass
        public virtual void Dispose() => _ipc.Dispose();

        // ReSharper disable once UnusedMemberInSuper.Global
        public abstract void CheckForConflict();

        /// <summary>
        ///     Checks if an EZ Throttle passes, and if the plugin is enabled.
        /// </summary>
        /// <param name="frequency">
        ///     The frequency - in seconds - that must have passed since the last
        ///     check.
        /// </param>
        /// <param name="enabledCheck">
        ///     Whether to check if the plugin is enabled as well.
        /// </param>
        /// <returns>
        ///     If the <see cref="CheckForConflict" /> should be run or not.
        /// </returns>
        protected bool ThrottlePassed(int frequency = 5, bool enabledCheck = true)
        {
            if (!EZ.Throttle($"conflictCheck{Name}",
                    TS.FromSeconds(frequency)))
                return false;
            if (enabledCheck && !_ipc.IsEnabled)
            {
                Conflicted = false;
                return false;
            }

            PluginLog.Verbose($"[ConflictingPlugins] [{Name}] Performing Check ...");

            return true;
        }

        /// <summary>
        ///     Marks the plugin as conflicted, and logs the event.
        /// </summary>
        protected void MarkConflict()
        {
            if (!Conflicted)
                PluginLog.Information($"[ConflictingPlugins] [{Name}] " +
                                      "Marked Conflict!");
            Conflicted = true;
        }
    }
}