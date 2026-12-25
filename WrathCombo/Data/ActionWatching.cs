using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Hooking;
using ECommons;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using ECommons.Logging;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using Lumina.Excel.Sheets;
using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using WrathCombo.AutoRotation;
using WrathCombo.Combos;
using WrathCombo.Combos.PvE;
using WrathCombo.Core;
using WrathCombo.Data.Conflicts;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Extensions;
using WrathCombo.Services;
using static FFXIVClientStructs.FFXIV.Client.Game.Character.ActionEffectHandler;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
using Action = Lumina.Excel.Sheets.Action;

namespace WrathCombo.Data;

public static class ActionWatching
{
    // Dictionaries
    internal static readonly FrozenDictionary<uint, BNpcBase> BNPCSheet =
        Svc.Data.GetExcelSheet<BNpcBase>()!
            .ToFrozenDictionary(i => i.RowId);

    internal static readonly FrozenDictionary<uint, Action> ActionSheet =
        Svc.Data.GetExcelSheet<Action>()!
            .ToFrozenDictionary(i => i.RowId);

    internal static readonly FrozenDictionary<uint, Trait> TraitSheet =
        Svc.Data.GetExcelSheet<Trait>()!
            .ToFrozenDictionary(i => i.RowId);

    internal static readonly Dictionary<uint, long> ActionTimestamps = [];
    internal static readonly Dictionary<uint, long> LastSuccessfulUseTime = [];
    internal static readonly Dictionary<(uint, ulong), long> UsedOnDict = [];

    // Lists
    internal readonly static List<uint> WeaveActions = [];
    internal readonly static List<uint> CombatActions = [];

    // Delegates
    public delegate void LastActionChangeDelegate();
    public static event LastActionChangeDelegate? OnLastActionChange;

    public delegate void ActionSendDelegate();
    public static event ActionSendDelegate? OnActionSend;

    private unsafe delegate void ReceiveActionEffectDelegate(uint casterEntityId, Character* casterPtr, Vector3* targetPos, Header* header, TargetEffects* effects, GameObjectId* targetEntityIds);
    private readonly static Hook<ReceiveActionEffectDelegate>? ReceiveActionEffectHook;

    private unsafe delegate bool UseActionDelegate(ActionManager* actionManager, ActionType actionType, uint actionId, ulong targetId, uint extraParam, ActionManager.UseActionMode mode, uint comboRouteId, bool* outOptAreaTargeted);
    private readonly static Hook<UseActionDelegate>? UseActionHook;

    private delegate void SendActionDelegate(ulong targetObjectId, byte actionType, uint actionId, ushort sequence, long a5, long a6, long a7, long a8, long a9);
    private static readonly Hook<SendActionDelegate>? SendActionHook;

    /// <summary> 同 id 有多筆時取第一筆。 </summary>
    private static bool TryFindPartyMember(List<WrathPartyMember> members, ulong gameObjectId, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out WrathPartyMember? member)
    {
        for (var i = 0; i < members.Count; i++)
            if (members[i].GameObjectId == gameObjectId)
            {
                member = members[i];
                return true;
            }

        member = null;
        return false;
    }

    /// <summary> Handles logic when an action causes an effect. </summary>
    private unsafe static void ReceiveActionEffectDetour(uint casterEntityId, Character* casterPtr, Vector3* targetPos, Header* header, TargetEffects* effects, GameObjectId* targetEntityIds)
    {
        ReceiveActionEffectHook!.OriginalDisposeSafe(casterEntityId, casterPtr, targetPos, header, effects, targetEntityIds);

        try
        {
            if (!FrameworkThreadGate.Check("ReceiveActionEffect"))
                return;

            // Cache Data
            var dateNow = DateTime.Now;
            var actionId = header->ActionId;
            var actionType = header->ActionType;
            var currentTick = Environment.TickCount64;
            var playerObjectId = LocalPlayer.GameObjectId;
            // 每筆技能效果都會進來：直接用快取的隊伍清單線性找（最多 8 人），不每次建字典。
            var partyMembers = GetPartyMembers();
#if DEBUG
            var debugObjectTable = Svc.Objects;
            var debugActionName = actionId.ActionName();
#endif

            // Process Effects
            int numTargets = header->NumTargets;
            var effectBlocks = (ActionEffects*)effects;

            // Process Targets
            for (int i = 0; i < numTargets; ++i)
            {
                // Cache Data
                ulong targetId = targetEntityIds[i];
                var targetEffects = effectBlocks[i];
#if DEBUG
                var debugTargetName = debugObjectTable.FirstOrDefault(x => x.GameObjectId == targetId)?.Name ?? "Unknown";
#endif

                foreach (var eff in targetEffects)
                {
                    // Cache Data
                    var effType = eff.Type;
                    var effValue = eff.Value;
                    var effObjectId = eff.AtSource ? casterEntityId : targetId;

#if DEBUG
                    Svc.Log.Verbose(
                        $"[ReceiveActionEffectDetour] " +
                        $"Type: {effType} | " +
                        $"Value: {effValue} | " +
                        $"Params: [{eff.Param0}, {eff.Param1}, {eff.Param2}, {eff.Param3}, {eff.Param4}] | " +
                        $"Action: {debugActionName} (ID: {actionId}) → " +
                        $"Target: {debugTargetName} | " +
                        $"Flags: [AtSource: {eff.AtSource}, FromTarget: {eff.FromTarget}]"
                    );
#endif

                    // Event: Heal or Damage
                    if (effType is ActionEffectType.Heal or ActionEffectType.Damage)
                    {
                        if (TryFindPartyMember(partyMembers, targetId, out var member))
                        {
                            member.CurrentHP = effType == ActionEffectType.Damage
                                ? Math.Min(member.BattleChara.MaxHp, member.CurrentHP - effValue)
                                : Math.Min(member.BattleChara.MaxHp, member.CurrentHP + effValue);

                            member.HPUpdatePending = true;
                            Svc.Framework.RunOnTick(() => member.HPUpdatePending = false, TimeSpan.FromSeconds(1.5));
                        }
                    }

                    // Event: MP Gain or MP Loss
                    if (effType is ActionEffectType.MpGain or ActionEffectType.MpLoss)
                    {
                        if (TryFindPartyMember(partyMembers, effObjectId, out var member))
                        {
                            member.CurrentMP = effType == ActionEffectType.MpLoss
                                ? Math.Min(member.BattleChara.MaxMp, member.CurrentMP - effValue)
                                : Math.Min(member.BattleChara.MaxMp, member.CurrentMP + effValue);

                            member.MPUpdatePending = true;
                            Svc.Framework.RunOnTick(() => member.MPUpdatePending = false, TimeSpan.FromSeconds(1.5));
                        }
                    }

                    // Event: Status Gain (Source)
                    if (effType is ActionEffectType.ApplyStatusEffectSource)
                    {
                        if (TryFindPartyMember(partyMembers, effObjectId, out var member))
                        {
                            member.BuffsGainedAt[effValue] = currentTick;
                        }
                    }

                    // Event: Status Gain (Target)
                    if (effType is ActionEffectType.ApplyStatusEffectTarget)
                    {
                        ICDTracker.RecordApplied(effValue, effObjectId, dateNow, TimeSpan.FromSeconds(60));
                    }
                }
            }

            // 以下的紀錄以 Action 表 ID 為鍵；坐騎、道具、重要道具的 ID 屬於別的表（重要道具在戰鬥中也會用到）。
            if (actionType is ActionType.Mount or ActionType.Item or ActionType.EventItem)
                return;

            // Event: Cast By Player (Excl. Auto-Attacks)
            if (casterEntityId == playerObjectId && actionId is not (7 or 8))
            {
                // Update Trackers
                LastAction = actionId;
                TimeLastActionUsed = dateNow;

                // Update Counter
                if (actionId != CombatActions.LastOrDefault())
                    LastActionUseCount = 1;
                else
                    LastActionUseCount++;

                // Update Lists
                CombatActions.Add(actionId);
                LastSuccessfulUseTime[actionId] = currentTick;
                if (ActionSheet.TryGetValue(actionId, out var actionSheet))
                {
                    switch (actionSheet.ActionCategory.Value.RowId)
                    {
                        case 2: // Spell
                            LastSpell = actionId;
                            WeaveActions.Clear();
                            break;

                        case 3: // Weaponskill
                            LastWeaponskill = actionId;
                            WeaveActions.Clear();
                            break;

                        case 4: // Ability
                            LastAbility = actionId;
                            WeaveActions.Add(actionId);
                            break;
                    }

                    if (actionSheet.TargetArea)
                        WrathOpener.CurrentOpener?.ProgressOpener(actionId);
                }

                if (Service.Configuration.EnabledOutputLog)
                    OutputLog();
            }
        }
        catch (Exception ex)
        {
            Svc.Log.Error(ex, "ReceiveActionEffectDetour");
        }
    }

    /// <summary> Handles logic when an action is sent. </summary>
    private unsafe static void SendActionDetour(ulong targetObjectId, byte actionType, uint actionId, ushort sequence, long a5, long a6, long a7, long a8, long a9)
    {
        try
        {
            OnActionSend?.Invoke();

            // Cache Data
            var dateNow = DateTime.Now;
            var currentTick = Environment.TickCount64;

            if (!InCombat())
            {
                CombatActions.Clear();
                WeaveActions.Clear();
            }

            // Update Lists
            if (actionType == 1)
            {
                ActionTimestamps[actionId] = currentTick;
                UsedOnDict[(actionId, targetObjectId)] = currentTick;
                if (BmrManualPushGuard.HasPending && ActionSheet.TryGetValue(actionId, out var sentRow))
                    BmrManualPushGuard.NoteSent(sentRow.CooldownGroup);
            }
            CastWindow.NoteActionSent(actionType, actionId);

            // Update Trackers
            LastAction = actionId;
            LastActionType = actionType;
            TimeLastActionUsed = dateNow + TimeSpan.FromMilliseconds(ActionManager.GetAdjustedCastTime((ActionType)actionType, actionId));

            // Update Helpers
            NIN.InMudra = NIN.MudraSigns.Contains(actionId);
            WrathOpener.CurrentOpener?.ProgressOpener(actionId);

#if DEBUG
            Svc.Log.Verbose(
                $"[SendActionDetour] " +
                $"Action: {actionId.ActionName()} (ID: {actionId}) | " +
                $"Type: {actionType} | " +
                $"Sequence: {sequence} | " +
                $"Target: {Svc.Objects.FirstOrDefault(x => x.GameObjectId == targetObjectId)?.Name ?? "Unknown"} | " +
                $"Params: [{a5}, {a6}, {a7}, {a8}, {a9}]"
            );
#endif
        }
        catch (Exception ex)
        {
            Svc.Log.Error(ex, "SendActionDetour");
        }

        // fail-closed：Original 刻意放在 try 外面、只出現一次：寫在 try 裡又在 catch 重複的話，
        // Original 自己（或 catch 裡的 log）擲例外時動作會被送第二次。我們自己的記帳失敗絕不可以改變遊戲做的事。
        SendActionHook!.OriginalDisposeSafe(targetObjectId, actionType, actionId, sequence, a5, a6, a7, a8, a9);
    }

    /// <summary> Checks if at least two abilities were used between GCDs. </summary>
    [Obsolete("CanWeave now includes a weave limiter by default. This method will be removed in a future update.")]
    public static bool HasDoubleWeaved() => WeaveActions.Count > 1;

    /// <summary> Gets the amount of GCDs used since combat started. </summary>
    public static int NumberOfGcdsUsed => CombatActions.Count(x => x.ActionAttackType() is ActionAttackType.Spell or ActionAttackType.Weaponskill);

    private static uint _lastAction = 0;
    public static uint LastAction
    {
        get => _lastAction;
        set
        {
            if (_lastAction != value)
            {
                OnLastActionChange?.Invoke();
                _lastAction = value;
            }
        }
    }
    public static int LastActionUseCount { get; set; } = 0;
    public static int LastActionType { get; set; } = 0;
    public static uint LastWeaponskill { get; set; } = 0;
    public static uint LastAbility { get; set; } = 0;
    public static uint LastSpell { get; set; } = 0;

    public static TimeSpan TimeSinceLastAction => DateTime.Now - TimeLastActionUsed;
    public static DateTime TimeLastActionUsed { get; set; } = DateTime.Now;

    public static void OutputLog()
    {
        DuoLog.Information($"You just used: {CombatActions.LastOrDefault().ActionName()} x{LastActionUseCount}");
    }

    public static void Dispose()
    {
        Disable();
        ReceiveActionEffectHook?.Dispose();
        SendActionHook?.Dispose();
        UseActionHook?.Dispose();
    }

    // 型別初始化不可以擲（擲了之後每次碰到這個型別都是 TypeInitializationException）：
    // 三個 hook 各自解不到就留 null、只停掉該項。detour 只在自己的 hook 建立並啟用後才會被呼叫。
    static unsafe ActionWatching()
    {
        ReceiveActionEffectHook ??= GameFunctionGuard.HookFromAddress<ReceiveActionEffectDelegate>((nint)Addresses.Receive.Value, ReceiveActionEffectDetour,
            "ActionEffectHandler.Receive", "技能命中的追蹤（上一個技能、連段與插入計數、隊員血量預估）；循環判斷會失準");
        SendActionHook ??= GameFunctionGuard.HookFromSignature<SendActionDelegate>("48 89 5C 24 ?? 48 89 6C 24 ?? 48 89 74 24 ?? 57 48 81 EC ?? ?? ?? ?? 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 84 24 ?? ?? ?? ?? 48 8B E9 41 0F B7 D9", SendActionDetour,
            "SendAction", "技能送出的追蹤（技能使用時間、開場循環進度、忍者結印狀態）；循環判斷會失準");
        UseActionHook ??= GameFunctionGuard.HookFromAddress<UseActionDelegate>((nint)ActionManager.Addresses.UseAction.Value, UseActionDetour,
            "ActionManager.UseAction", "效能模式的技能替換與技能目標重導");
    }

    /// <summary> Handles logic when an action is used. </summary>
    // fail-closed：Original 只呼叫一次，而且在所有 try 之外。
    // Original 之後才擲的例外（最可能是落地目標那一行的 ActionManager.Instance()：特徵碼對不上時擲 InvalidOperationException）
    // 不可以讓 catch 把動作再送一次；Original 之前會擲的是 ActionSheet[replacedWith]（字典索引子，不認得的技能擲 KeyNotFoundException）。
    // 失敗時退回遊戲原本要求的技能與目標＝不替換連段、不重定向。
    private unsafe static bool UseActionDetour(ActionManager* actionManager, ActionType actionType, uint actionId, ulong targetId, uint extraParam, ActionManager.UseActionMode mode, uint comboRouteId, bool* outOptAreaTargeted)
    {
        var requestedActionId = actionId; //What the game asked for, used to roll back if our logic throws
        var requestedTargetId = targetId;
        var changed = false;
        ManualPressDiag.Press press = default;
        var onFramework = actionType is ActionType.Action or ActionType.Ability &&
                          FrameworkThreadGate.Check("UseAction");
        var ownBmrPush = false;
        uint ownBmrAction = 0;
        if (onFramework)
            LastSendHeldForManual = false;

        if (onFramework)
        {
            try
            {
                var original = actionId; //Save the original action, do not modify
                var originalTargetId = targetId; //Save the original target, do not modify
                CustomComboPreset? perfPreset = null;

                if (Service.Configuration.ActionChanging && Service.Configuration.PerformanceMode) //Performance mode only logic, to modify the actionId
                {
                    var result = actionId;
                    foreach (var combo in ActionReplacer.FilteredCombos)
                    {
                        if (combo.TryInvoke(actionId, out result))
                        {
                            actionId = Service.ActionReplacer.LastActionInvokeFor[actionId] = result; //Sets actionId and the LastActionInvokeFor dictionary entry to the result of the combo
                            perfPreset = combo.Preset;
                            break;
                        }
                    }
                }

                if (ManualPressDiag.Active)
                    press = ManualPressDiag.Begin(actionManager, mode, original, actionId, perfPreset);

                changed = CheckForChangedTarget(original, ref targetId,
                    out var replacedWith); //Passes the original action to the retargeting framework, outputs a targetId and a replaced action

                var areaTargeted = ActionSheet[replacedWith].TargetArea;

                if (changed && !areaTargeted) //Check if the action can be used on the target, and if not revert to original
                    if (!ActionManager.CanUseActionOnTarget(replacedWith,
                        Svc.Objects
                            .FirstOrDefault(x => x.GameObjectId == targetId)
                            .Struct()))
                        targetId = originalTargetId;
            }
            catch (Exception ex)
            {
                Svc.Log.Error(ex, "UseActionDetour");
                actionId = requestedActionId;
                targetId = requestedTargetId;
                changed = false;
            }
        }

        if (onFramework && actionType is ActionType.Action && mode == ActionManager.UseActionMode.None &&
            (AutoRotationController.InRotation || ManualPressDiag.OwnSendOutsideRotation))
        {
            try
            {
                if (ConflictingPluginsChecks.BossModReborn.ManualQueueTakeover)
                {
                    ownBmrAction = QueuedAsAction(actionId);
                    var now = Environment.TickCount64;
                    // 回 false＝與 BMR 收進佇列時相同；呼叫端照 ActionAccepted 當成已排入。
                    if (BmrManualPushGuard.HasPending && ActionSheet.TryGetValue(ownBmrAction, out var ownRow) &&
                        BmrManualPushGuard.ShouldHold(ownRow.CooldownGroup, now, out var manualAction, out var manualAge))
                    {
                        LastSendHeldForManual = true;
                        ManualPressDiag.NoteManualHold(manualAction, ownBmrAction, manualAge);
                        return false;
                    }
                    if (BmrOwnPushGuard.ShouldHold(ownBmrAction, targetId, now, ActionTimestamps))
                        return false;
                    ownBmrPush = true;
                }
            }
            catch (Exception ex)
            {
                ownBmrPush = false;
                ReportOwnPushGuardFailure(ex);
            }
        }

        //Important to pass actionId here and not replaced. Performance mode = result from earlier, which could be modified. Non-performance mode = original action, which gets modified by the hook. Same result.
        var hookResult = UseActionHook.OriginalDisposeSafe(actionManager, actionType, actionId, targetId, extraParam, mode, comboRouteId, outOptAreaTargeted);

        if (press.Valid)
            ManualPressDiag.End(in press, actionManager, hookResult);

        if (ownBmrPush && !hookResult)
        {
            try
            {
                BmrOwnPushGuard.NoteQueued(ownBmrAction, targetId, IsGcdForQueue(ownBmrAction), Environment.TickCount64);
            }
            catch (Exception ex)
            {
                ReportOwnPushGuardFailure(ex);
            }
        }
        else if (!hookResult && onFramework && actionType is ActionType.Action && mode == ActionManager.UseActionMode.None &&
                 !AutoRotationController.InRotation && !ManualPressDiag.OwnSendOutsideRotation)
        {
            try
            {
                // 玩家（或別的插件）按的、BMR 收進佇列：之後自己的送出不碰同一冷卻群組，免得把它換掉。
                if (ConflictingPluginsChecks.BossModReborn.ManualQueueTakeover)
                {
                    var manual = QueuedAsAction(actionId);
                    if (ActionSheet.TryGetValue(manual, out var row))
                        BmrManualPushGuard.NoteManual(manual, row.CooldownGroup, targetId, IsGcdForQueue(manual), Environment.TickCount64);
                }
            }
            catch (Exception ex)
            {
                ReportOwnPushGuardFailure(ex);
            }
        }

        // If the target was changed, support changing the target for ground actions, too
        if (changed)
        {
            try
            {
                ActionManager.Instance()->AreaTargetingExecuteAtObject =
                    targetId;
            }
            catch (Exception ex)
            {
                // The action has already been sent at this point; all we lose is the ground-target fixup.
                Svc.Log.Error(ex, "UseActionDetour (ground target)");
            }
        }

        return hookResult;
    }

    /// <summary> 上一次（框架執行緒上的）UseAction 是不是因為玩家手動排的同群組技能被擋下、沒有送進 BMR。 </summary>
    internal static bool LastSendHeldForManual;

    // BMR 排的是遊戲換過之後的技能（它呼叫 GetAdjustedActionId，也就是我們的快捷列替換）；效能模式下 actionId 已經換過。
    private static uint QueuedAsAction(uint actionId) =>
        !Service.Configuration.PerformanceMode &&
        Service.ActionReplacer.LastActionInvokeFor.TryGetValue(actionId, out var adjusted) && adjusted != 0
            ? adjusted
            : actionId;

    // 與 BMR 判 GCD 的方式相同：主或額外冷卻群組是 58。查不到的當 GCD（期限短，保守）。
    private static bool IsGcdForQueue(uint actionId) =>
        !ActionSheet.TryGetValue(actionId, out var row) ||
        row.CooldownGroup == 58 || row.AdditionalCooldownGroup == 58;

    private static bool _ownPushGuardFailed;

    // 記帳失敗只會讓那一次退回「照舊送出」，不影響出招；只記一次。
    private static void ReportOwnPushGuardFailure(Exception ex)
    {
        if (_ownPushGuardFailed)
            return;
        _ownPushGuardFailed = true;
        Svc.Log.Warning($"[WrathCombo] BMR 佇列重送防護失敗，該次照舊送出（本次載入只記這一則）：{ex.GetType().Name}: {ex.Message}");
    }

    private static bool CheckForChangedTarget(uint actionId, ref ulong targetObjectId, out uint replacedWith)
    {
        replacedWith = actionId;
        if (AutoRotationController.IsRdmAutoRezTarget(actionId, targetObjectId))
            return false;
        if (!P.ActionRetargeting.TryGetTargetFor(actionId, out var target, out replacedWith) ||
            target is null)
            return false;

        if (actionId == OccultCrescent.Revive)
        {
            target = SimpleTarget.Stack.AllyToRaise;
            if (target is null) return false;
        }

        targetObjectId = target.GameObjectId;
        return true;
    }

    public static void Enable()
    {
        ReceiveActionEffectHook?.Enable();
        SendActionHook?.Enable();
        UseActionHook?.Enable();
        Svc.Condition.ConditionChange += ResetActions;
    }

    private static void ResetActions(ConditionFlag flag, bool value)
    {
        if (flag == ConditionFlag.InCombat && !value)
        {
            CombatActions.Clear();
            WeaveActions.Clear();
            ActionTimestamps.Clear();
            LastAbility = 0;
            LastAction = 0;
            LastWeaponskill = 0;
            LastSpell = 0;
            UsedOnDict.Clear();
        }
    }

    public static void Disable()
    {
        ReceiveActionEffectHook?.Disable();
        SendActionHook?.Disable();
        UseActionHook?.Disable();
        Svc.Condition.ConditionChange -= ResetActions;
    }

    [Obsolete("Use CustomComboFunctions.GetActionName instead. This method will be removed in a future update.")]
    public static string GetActionName(uint id) => CustomComboFunctions.GetActionName(id);

    public static unsafe bool OutOfRange(uint actionId, IGameObject source, IGameObject target)
    {
        return ActionManager.GetActionInRangeOrLoS(actionId, source.Struct(), target.Struct()) is 566;
    }

    public static string GetBLUIndex(uint id)
    {
        var aozKey = Svc.Data.GetExcelSheet<AozAction>()!.First(x => x.Action.RowId == id).RowId;
        var index = Svc.Data.GetExcelSheet<AozActionTransient>().GetRow(aozKey).Number;

        return $"#{index} ";
    }

    public static ActionAttackType GetAttackType(uint actionId)
    {
        if (!ActionSheet.TryGetValue(actionId, out var actionSheet))
            return ActionAttackType.Unknown;

        // 泛型多載不裝箱：ActionReady 每次都會走到這裡。
        return Enum.IsDefined((ActionAttackType)actionSheet.ActionCategory.RowId)
                ? (ActionAttackType)actionSheet.ActionCategory.RowId
                : ActionAttackType.Unknown;
    }

    public enum ActionAttackType : uint
    {
        Unknown = 0,
        Spell = 2,
        Weaponskill = 3,
        Ability = 4,
    }
}