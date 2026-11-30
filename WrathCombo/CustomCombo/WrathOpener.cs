using Dalamud.Game.ClientState.Conditions;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using ECommons.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using WrathCombo.Combos.PvE;
using WrathCombo.Combos.PvE.Enums;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using WrathCombo.Services;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;

namespace WrathCombo.CustomComboNS
{
    public abstract class WrathOpener
    {
        private OpenerState currentState = OpenerState.OpenerNotReady;
        private int openerStep;
        private static WrathOpener? currentOpener;

        private void UpdateOpener(Dalamud.Plugin.Services.IFramework framework)
        {
            if (Service.Configuration.PerformanceMode)
            {
                CurrentOpener = this;
                uint _ = 0;
                CurrentOpener.FullOpener(ref _);
            }

            
        }

        public void ProgressOpener(uint actionId)
        {
            if (actionId == CurrentOpenerAction || (AllowUpgradeSteps.Any(x => x == OpenerStep) && OriginalHook(CurrentOpenerAction) == actionId))
            {
                OpenerStep++;
                if (OpenerStep > OpenerActions.Count)
                {
                    CurrentState = OpenerState.OpenerFinished;
                    return;
                }

                PreviousOpenerAction = CurrentOpenerAction;
                CurrentOpenerAction = OpenerActions[OpenerStep - 1];
            }
        }

        public virtual OpenerState CurrentState
        {
            get => currentState;
            set
            {
                if (value != currentState)
                {
                    currentState = value;

                    if (value == OpenerState.OpenerNotReady)
                        Svc.Log.Debug($"Opener Not Ready");

                    if (value == OpenerState.OpenerReady)
                    {
                        if (Service.Configuration.OutputOpenerLogs)
                            DuoLog.Information("Opener Now Ready");
                        else
                            Svc.Log.Debug($"Opener Now Ready");
                    }

                    if (value == OpenerState.FailedOpener)
                    {
                        if (Service.Configuration.OutputOpenerLogs)
                            DuoLog.Error($"Opener Failed at step {OpenerStep}, {CurrentOpenerAction.ActionName()}");
                        else
                            Svc.Log.Information($"Opener Failed at step {OpenerStep}, {CurrentOpenerAction.ActionName()}");

                        if (AllowReopener || !InCombat())
                            ResetOpener();
                    }

                    if (value == OpenerState.OpenerFinished)
                    {
                        if (Service.Configuration.OutputOpenerLogs)
                            DuoLog.Information("Opener Finished");
                        else
                            Svc.Log.Debug($"Opener Finished");

                        if (AllowReopener)
                            ResetOpener();
                    }
                }
            }
        }

        public virtual int OpenerStep
        {
            get => openerStep;
            set
            {
                if (value != openerStep)
                {
                    Svc.Log.Debug($"Opener Step {value}");
                    openerStep = value;
                }
            }
        }

        public abstract List<uint> OpenerActions { get; set; }

        public virtual List<int> DelayedWeaveSteps { get; set; } = new List<int>();
        public virtual List<int> VeryDelayedWeaveSteps { get; set; } = new List<int>(); //for very late-weaving

        public virtual List<(int[] Steps, uint NewAction, Func<bool> Condition)> SubstitutionSteps { get; set; } = new();

        public virtual List<(int[] Steps, Func<int> HoldDelay)> PrepullDelays { get; set; } = new();

        public virtual List<(int[] Steps, Func<bool> Condition)> SkipSteps { get; set; } = new();

        public virtual List<int> AllowUpgradeSteps { get; set; } = new();

        private int DelayedStep = 0;
        private DateTime DelayedAt;

        private const int SkipStallLimitSeconds = 20;
        private int SkippingStep = 0;
        // null = cap not armed; armed only on the one path with no timeout at all (see FullOpener).
        internal DateTime? StopSkippingAt { get; private set; }

        public uint CurrentOpenerAction
        {
            get;
            set
            {
                if (value != All.SavageBlade)
                    field = value;
            }
        }
        public uint PreviousOpenerAction { get; set; }

        public abstract int MinOpenerLevel { get; }

        public abstract int MaxOpenerLevel { get; }

        public virtual bool AllowReopener { get; set; } = false;

        internal abstract UserData? ContentCheckConfig { get; }

        public bool LevelChecked => Player.Level >= MinOpenerLevel && Player.Level <= MaxOpenerLevel;

        public abstract bool HasCooldowns();

        /// <summary>
        ///     起手進行中（第 2 步起）每次判逾時前問一次；非 <see langword="null" />＝這一步已確定走不下去，
        ///     立刻判起手失敗，回傳值是寫進 log 的原因。預設 <see langword="null" />＝照舊只靠逾時判失敗。
        /// </summary>
        protected virtual string? AbortReason() => null;

        public unsafe bool FullOpener(ref uint actionID)
        {
            bool inContent = ContentCheckConfig is UserBoolArray ? ContentCheck.IsInConfiguredContent((UserBoolArray)ContentCheckConfig, ContentCheck.ListSet.BossOnly) : ContentCheckConfig is UserInt ? ContentCheck.IsInConfiguredContent((UserInt)ContentCheckConfig, ContentCheck.ListSet.BossOnly) : false;
            if (!LevelChecked || OpenerActions.Count == 0 || !inContent)
            {
                return false;
            }

            CurrentOpener = this;

            if (CurrentState == OpenerState.OpenerNotReady)
            {
                if (HasCooldowns() && !InCombat())
                {
                    CurrentState = OpenerState.OpenerReady;
                    OpenerStep = 1;
                    CurrentOpenerAction = OpenerActions.First();
                }
            }

            if (CurrentState == OpenerState.OpenerReady)
            {
                if (!HasCooldowns() && OpenerStep == 1)
                {
                    ResetOpener();
                    return false;
                }

                if (OpenerStep > 1)
                {
                    bool prevStepSkipping = SkipSteps.FindFirst(x => x.Steps.FindFirst(y => y == OpenerStep  - 1, out var t), out var p);
                    if (prevStepSkipping)
                        prevStepSkipping = p.Condition();

                    bool delay = PrepullDelays.FindFirst(x => x.Steps.Any(y => y == DelayedStep && y == OpenerStep), out var hold);

                    if (SkippingStep != OpenerStep)
                    {
                        SkippingStep = OpenerStep;
                        StopSkippingAt = null;
                    }

                    // A skipped previous step suppresses the idle timeout below; without a cap a step whose action
                    // never becomes usable pins the rotation for the rest of the fight. Out of combat this state is
                    // the normal wait for the pull when step 1 is skipped by config, so the cap only runs in combat.
                    if (prevStepSkipping && !delay && InCombat())
                    {
                        StopSkippingAt ??= DateTime.Now.AddSeconds(SkipStallLimitSeconds);
                        if (DateTime.Now > StopSkippingAt)
                        {
                            Svc.Log.Information($"[Opener] Step {OpenerStep}: previous step's skip condition held for {SkipStallLimitSeconds}s in combat without progress, failing opener");
                            StopSkippingAt = null;
                            CurrentState = OpenerState.FailedOpener;
                            return false;
                        }
                    }

                    if (AbortReason() is { } abortReason)
                    {
                        Svc.Log.Information($"[Opener] 第 {OpenerStep} 步（{OpenerActions[Math.Min(OpenerStep, OpenerActions.Count) - 1].ActionName()}）：{abortReason}，不等逾時，起手直接判失敗");
                        CurrentState = OpenerState.FailedOpener;
                        return false;
                    }

                    if ((!delay && !prevStepSkipping && ActionWatching.TimeSinceLastAction.TotalSeconds >= Service.Configuration.OpenerTimeout) || (delay && (DateTime.Now - DelayedAt).TotalSeconds > hold.HoldDelay() + Service.Configuration.OpenerTimeout))
                    {
                        CurrentState = OpenerState.FailedOpener;
                        return false;
                    }
                }

                if (OpenerStep <= OpenerActions.Count)
                {
                    foreach (var (Step, Condition) in SkipSteps.Where(x => x.Steps.Any(y => y == OpenerStep)))
                    {
                        if (Condition())
                            OpenerStep++;
                    }

                    actionID = CurrentOpenerAction = AllowUpgradeSteps.Any(x => x == OpenerStep) ? OriginalHook(OpenerActions[OpenerStep - 1]) : OpenerActions[OpenerStep - 1];

                    float startValue = (VeryDelayedWeaveSteps.Any(x => x == OpenerStep)) ? 1f : 1.25f;
                    if ((DelayedWeaveSteps.Any(x => x == OpenerStep) || VeryDelayedWeaveSteps.Any(x => x == OpenerStep)) && !CanDelayedWeave(startValue))
                    {
                        actionID = All.SavageBlade;
                        return true;
                    }

                    foreach (var (Steps, NewAction, Condition) in SubstitutionSteps.Where(x => x.Steps.Any(y => y == OpenerStep)))
                    {
                        if (Condition() && DashAllowed(NewAction))
                        {
                            CurrentOpenerAction = actionID = NewAction;
                            break;
                        }
                        else
                            CurrentOpenerAction = OpenerActions[OpenerStep - 1];
                    }

                    foreach (var (Steps, HoldDelay) in PrepullDelays.Where(x => x.Steps.Any(y => y == OpenerStep)))
                    {
                        if (DelayedStep != OpenerStep)
                        {
                            DelayedAt = DateTime.Now;
                            DelayedStep = OpenerStep;
                        }

                        if ((DateTime.Now - DelayedAt).TotalSeconds < HoldDelay() && !PartyInCombat())
                        {
                            ActionWatching.TimeLastActionUsed = DateTime.Now; //Hacky workaround for TN jobs
                            actionID = All.SavageBlade;
                            return true;
                        }
                    }

                    if (CurrentOpenerAction == RoleActions.Melee.TrueNorth && !TargetNeedsPositionals())
                    {
                        OpenerStep++;
                        CurrentOpenerAction = OpenerActions[OpenerStep - 1];
                    }

                    // 自動循環中 BossMod 判這一步的位移技落點危險：跳過這一步，這一幀不出招，下一幀照新步驟重算。
                    // 第 1 步與最後一步沒有「下一步」可接，原地等（最後一步會照既有逾時判起手失敗）。
                    // 刻意不用 SkipSteps：登記在 SkipSteps 的步驟會關掉下一步的「未就緒就跳過」並壓住逾時。
                    if (!DashAllowed(actionID))
                    {
                        if (OpenerStep > 1 && OpenerStep < OpenerActions.Count)
                        {
                            Svc.Log.Debug($"Skipping {actionID.ActionName()} (landing unsafe per BossMod)");
                            OpenerStep++;
                            CurrentOpenerAction = OpenerActions[OpenerStep - 1];
                        }

                        actionID = All.SavageBlade;
                        return true;
                    }

                    while (OpenerStep > 1 && !ActionReady(CurrentOpenerAction) &&
                           !SkipSteps.Any(x => x.Steps.Any(y => y == OpenerStep - 1)) &&
                           ActionWatching.TimeSinceLastAction.TotalSeconds > Math.Max(1.5, GCDTotal))
                    {
                        if (OpenerStep >= OpenerActions.Count)
                            break;

                        Svc.Log.Debug($"Skipping {CurrentOpenerAction.ActionName()}");
                        OpenerStep++;

                        CurrentOpenerAction = OpenerActions[OpenerStep - 1];
                    }


                    return true;
                }

            }

            return false;
        }

        public void ResetOpener()
        {
            Svc.Log.Debug($"Opener Reset");
            DelayedStep = 0;
            SkippingStep = 0;
            StopSkippingAt = null;
            OpenerStep = 0;
            CurrentOpenerAction = 0;
            CurrentState = OpenerState.OpenerNotReady;
        }

        internal static void SelectOpener()
        {
            CurrentOpener = Player.JobId switch
            {
                AST.JobID => AST.Opener(),
                BLM.JobID => BLM.Opener(),
                BRD.JobID => BRD.Opener(),
                DRG.JobID => DRG.Opener(),
                DNC.JobID => DNC.Opener(),
                DRK.JobID => DRK.Opener(),
                GNB.JobID => GNB.Opener(),
                MCH.JobID => MCH.Opener(),
                MNK.JobID => MNK.Opener(),
                NIN.JobID => NIN.Opener(),
                PCT.JobID => PCT.Opener(),
                PLD.JobID => PLD.Opener(),
                RDM.JobID => RDM.Opener(),
                RPR.JobID => RPR.Opener(),
                SAM.JobID => SAM.Opener(),
                SMN.JobID => SMN.Opener(),
                SCH.JobID => SCH.Opener(),
                SGE.JobID => SGE.Opener(),
                VPR.JobID => VPR.Opener(),
                WAR.JobID => WAR.Opener(),
                WHM.JobID => WHM.Opener(),
                _ => Dummy
            };
        }

        public static WrathOpener? CurrentOpener
        {
            get => currentOpener;
            set
            {
                if (currentOpener != null && currentOpener != value)
                {
                    Svc.Framework.Update -= currentOpener.UpdateOpener;
                    OnCastInterrupted -= RevertInterruptedCasts;
                    Svc.Condition.ConditionChange -= ResetAfterCombat;
                    Svc.Log.Debug($"Removed update hook {value.GetType()} {currentOpener.GetType()}");
                }

                if (currentOpener != value)
                {
                    Svc.Log.Debug($"Setting CurrentOpener");
                    currentOpener = value;
                    Svc.Framework.Update += currentOpener.UpdateOpener;
                    OnCastInterrupted += RevertInterruptedCasts;
                    Svc.Condition.ConditionChange += ResetAfterCombat;
                }
            }
        }

        private static void ResetAfterCombat(ConditionFlag flag, bool value)
        {
            if (flag == ConditionFlag.InCombat && !value)
                CurrentOpener.ResetOpener();
        }

        private static void RevertInterruptedCasts(uint interruptedAction)
        {
            if (CurrentOpener?.CurrentState is OpenerState.OpenerReady)
            {
                if (CurrentOpener?.OpenerStep > 1 && interruptedAction == CurrentOpener.PreviousOpenerAction)
                    CurrentOpener.OpenerStep -= 1;
            }
        }

        public static WrathOpener Dummy = new DummyOpener();
    }

    public class DummyOpener : WrathOpener
    {
        public override List<uint> OpenerActions { get; set; } = [];
        public override int MinOpenerLevel => 1;
        public override int MaxOpenerLevel => 10000;

        internal override UserData? ContentCheckConfig => null;

        public override bool HasCooldowns() => false;
    }
}
