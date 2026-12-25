#region

using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.ExcelServices;
using ECommons.GameFunctions;
using ECommons.GameHelpers;
using ECommons.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using WrathCombo.Attributes;
using WrathCombo.AutoRotation;
using WrathCombo.Combos;
using WrathCombo.Combos.PvE;
using WrathCombo.Combos.PvE.Content;
using WrathCombo.Core;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using WrathCombo.Services;
using static WrathCombo.Data.ActionWatching;
using EZ = ECommons.Throttlers.EzThrottler;
using TS = System.TimeSpan;

// ReSharper disable CheckNamespace
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable InconsistentNaming
// ReSharper disable UnusedMember.Global

#endregion

namespace WrathCombo.CustomComboNS;

internal static class SimpleTarget
{
    #region Common Target Stacks

    /// <summary>
    ///     A collection of common targeting "stacks", used when you want a number of
    ///     different target options, with fallback values.<br />
    ///     (and overriding values)
    /// </summary>
    internal static class Stack
    {
        /// A stack of Mouse Over targets (including model mouseover).
        public static IGameObject? MouseOver =>
            UIMouseOverTarget ?? ModelMouseOverTarget;

        /// A very common stack that targets an ally or self, if there are no manual
        /// overrides targeted.
        /// <remarks>
        ///     "Overrides" include MouseOver at the top of the stack and the
        ///     Hard Target near the bottom.
        /// </remarks>
        public static IGameObject? OverridesAllies =>
            UIMouseOverTarget ?? FocusTarget.IfFriendly() ??
            SoftTarget.IfFriendly() ?? HardTarget.IfFriendly() ??
            Self;

        /// A very common stack that targets the player, if there are no manual
        /// overrides targeted.
        /// <remarks>
        ///     "Overrides" include MouseOver at the top of the stack and the
        ///     Hard Target near the bottom.
        /// </remarks>
        public static IGameObject? OverridesSelf =>
            UIMouseOverTarget ?? HardTarget ?? Self;

        /// A very common stack that targets an ally or self.
        public static IGameObject? Allies =>
            FocusTarget.IfFriendly() ?? SoftTarget.IfFriendly() ??
            HardTarget.IfFriendly() ?? Self;

        /// A little mask for Plugin Configuration to make the string a bit shorter.
        private static PluginConfiguration cfg =>
            Service.Configuration;

        /// <summary>
        ///     A very common stack to pick a heal target, whether the user is
        ///     using the Default or Custom Heal Stack.
        /// </summary>
        /// <seealso cref="DefaultHealStack"/>
        /// <seealso cref="CustomHealStack"/>
        public static IGameObject? AllyToHeal => GetStack();

        /// <summary>
        ///     The Default Heal Stack, with customization options.
        /// </summary>
        /// <remarks>
        ///     LowestHPPAlly and FocusTarget are the only ones with a range check,
        ///     as the others are "intentional" at the time they are grabbed.
        /// </remarks>
        internal static IGameObject? DefaultHealStack =>
            GetStack(StackOption.DefaultHealStack);

        /// <summary>
        ///     The Custom Heal Stack, fully user-made.
        /// </summary>
        /// <seealso cref="PluginConfiguration.CustomHealStack"/>
        /// <seealso cref="GetStack"/>
        internal static IGameObject? CustomHealStack =>
            GetStack(StackOption.CustomHealStack);

        /// <summary>
        ///     The <see cref="AllyToHeal">Heal Stack</see>, but filtered to
        ///     those with a cleansable status effect.
        /// </summary>
        public static IGameObject? AllyToEsuna =>
            GetStack(logicForEachEntryInStack:
                (target) => target.IfHasCleansable());

        /// <summary>
        ///     The Customizable Raise Stack.
        /// </summary>
        public static IGameObject? AllyToRaise =>
            GetStack(StackOption.RaiseStack);

        #region Custom Stack Resolving

        /// <summary>
        ///     Gets the desired Stack, and applies any custom logic to each entry in
        ///     the stack.
        /// </summary>
        /// <param name="stack">
        ///     Which <see cref="StackOption">Stack</see> to get.<br />
        ///     Defaults to <see cref="StackOption.UserChosenHealStack" />.
        /// </param>
        /// <param name="logicForEachEntryInStack">
        ///     A short method, probably of <see cref="GameObjectExtensions" />,
        ///     to apply to each entry in the stack.<br />
        ///     <see cref="AllyToEsuna"/> for an example.
        /// </param>
        /// <returns>
        ///     The first matching target in the stack, or <see langword="null" />.
        /// </returns>
        private static IGameObject? GetStack
            (StackOption stack = StackOption.UserChosenHealStack,
                Func<IGameObject?, IGameObject?>? logicForEachEntryInStack = null)
        {
            // 兩個治療集合的每一項都跳過屍體（補不到），照原優先序往下找；復活集合（RaiseStack）不經過這裡、照舊挑屍體。
            #region Default Heal Stack
            if (stack is StackOption.DefaultHealStack ||
                (stack is StackOption.UserChosenHealStack &&
                 !cfg.UseCustomHealStack))
                return
                    (cfg.UseUIMouseoverOverridesInDefaultHealStack
                        ? CustomLogic(UIMouseOverTarget.IfAlive().IfFriendly())
                        : null) ??
                    (cfg.UseFieldMouseoverOverridesInDefaultHealStack
                        ? CustomLogic(ModelMouseOverTarget.IfAlive().IfFriendly())
                        : null) ??
                    CustomLogic(SoftTarget.IfAlive().IfFriendly()) ??
                    CustomLogic(HardTarget.IfAlive().IfFriendly()) ??
                    (cfg.UseFocusTargetOverrideInDefaultHealStack
                        ? CustomLogic(FocusTarget.IfAlive().IfFriendly().IfWithinRange())
                        : null) ??
                    (cfg.UseLowestHPOverrideInDefaultHealStack
                        ? CustomLogic(LowestHPPAlly.IfAlive().IfWithinRange().IfMissingHP())
                        : null) ??
                    Self;
            #endregion

            #region Custom Heal Stack
            if (stack is StackOption.CustomHealStack ||
                (stack is StackOption.UserChosenHealStack &&
                 cfg.UseCustomHealStack))
            {
                var logging = EZ.Throttle("customHealStackLog", TS.FromSeconds(10));

                foreach (var name in Service.Configuration.CustomHealStack)
                {
                    var resolved = GetSimpleTargetValueFromName(name);
                    var target =
                        CustomLogic(resolved.IfAlive().IfFriendly().IfTargetable().IfWithinRange());

                    // Only include Missing-HP options if they are missing HP
                    if (name.Contains("Missing"))
                        target = target.IfMissingHP();

                    if (logging)
                        PluginLog.Verbose(
                            $"[Custom Heal Stack] {name,-25} => " +
                            $"{resolved?.Name ?? "null",-30}" +
                            $" (friendly: {resolved.IsFriendly(),5}, " +
                            $"within range: {resolved.IsWithinRange(),5}, " +
                            $"missing HP: {resolved.IsMissingHP(),5})"
                        );

                    if (target != null) return target;
                }

                // Fall back to Self, if the stack is small and returned nothing
                if (Service.Configuration.CustomHealStack.Length <= 3)
                    return Self;
            }
            #endregion

            #region Raise Stack
            if (stack is StackOption.RaiseStack)
            {
                var logging = EZ.Throttle("raiseStackLog", TS.FromSeconds(10));
                var rdmReserve = RdmReserveLastShot();

                foreach (var name in Service.Configuration.RaiseStack)
                {
                    var resolved = ResolveRaiseEntry(name);
                    var target =
                        CustomLogic(resolved.IfCanUseOn(WHM.Raise).IfTargetable()
                            .IfDead().IfWithinRange(30));

                    if (logging)
                        PluginLog.Verbose(
                            $"[Custom Raise Stack] {name,-25} => " +
                            $"{resolved?.Name ?? "null",-30}" +
                            $" (Can pop rez on: {resolved.IfCanUseOn(WHM.Raise),5}, " +
                            $"within range: {resolved.IsWithinRange(),5}, " +
                            $"is dead: {resolved.IsDead(),5})"
                        );

                    if (target != null && SkipLimitedRaiseAutoPick(name, target)) target = null;
                    if (target != null && rdmReserve && !ManualRaisePicks.Contains(name) && IsDpsRole(target)) target = null;
                    if (target != null) return target;
                }

                // Fall back to Hard Target, if the stack is small and returned nothing
                if (Service.Configuration.RaiseStack.Length <= 4)
                {
                    var hard = HardTarget.IfCanUseOn(WHM.Raise).IfDead();
                    if (hard != null) return hard;
                    return rdmReserve
                        ? FirstDeadPartyMember(nameof(AnyDeadPartyMember), skipDps: true)
                        : ResolveRaiseEntry(nameof(AnyDeadPartyMember));
                }
            }
            #endregion

            return null;

            IGameObject? CustomLogic(IGameObject? target)
            {
                if (target is null) return null;
                if (logicForEachEntryInStack is null) return target;

                return logicForEachEntryInStack(target);
            }
        }

        // 玩家自己指的目標：「自動復活跳過有『限制復活』的隊友」開著也照選（那就是「改人工」）。
        private static readonly HashSet<string> ManualRaisePicks = new(StringComparer.Ordinal)
            { nameof(HardTarget), nameof(SoftTarget), nameof(FocusTarget), nameof(UIMouseOverTarget), nameof(ModelMouseOverTarget) };

        internal static bool SkipLimitedRaiseAutoPick(string stackEntry, IGameObject target) =>
            Service.Configuration.RotationConfig.HealerSettings.AutoRezSkipLimitedRaise &&
            !ManualRaisePicks.Contains(stackEntry) &&
            RezThrottle.SkipLimitedRaise(target, "復活重定向");

        // 赤魔「最後一發只給坦克與治療職業」（判準同 RdmRaisePolicy.IsLastShot）：復活集合自動挑的條目跳過 DPS，玩家自己指的目標照選。
        // 刻意不管復活集合的順序：那是玩家自己排的；變異復活不吃 MP，所以那時不保留。
        private static bool RdmReserveLastShot()
        {
            if (Player.Job is not Job.RDM || Player.Object is null ||
                !Service.Configuration.RotationConfig.HealerSettings.AutoRezRDMReserveLastForTankHealer ||
                Variant.CanRaise(CustomComboPreset.RDM_Variant_Raise) ||
                !RdmRaisePolicy.IsLastShot(Player.Object.CurrentMp, CustomComboFunctions.GetResourceCost(RDM.Verraise)))
                return false;
            foreach (var m in CustomComboFunctions.GetPartyMembers())
                if (m.BattleChara.IsNotThePlayer() && m.GetRole() is CombatRole.Tank or CombatRole.Healer)
                    return true;
            return false;
        }

        private static bool IsDpsRole(IGameObject target) =>
            target is not ICharacter c || c.GetRole() is not (CombatRole.Tank or CombatRole.Healer);

        // 「挑第一個死者」的條目在選項開著時跳過有限制復活的、改挑同一條件下的下一位；選項關著時與屬性本身相同。
        private static IGameObject? ResolveRaiseEntry(string name) => name switch
        {
            nameof(AnyDeadPartyMember) => FirstDeadPartyMember(name),
            nameof(AnyDeadNonPartyMember) => FirstDeadNonPartyMember(name),
            nameof(AnyDeadTankIfNoneAlive) => DeadIfNoneAlive(TankGroup, name),
            nameof(AnyDeadHealerIfNoneAlive) => DeadIfNoneAlive(HealerGroup, name),
            nameof(AnyDeadRaiserIfNoneAlive) => DeadIfNoneAlive(RaiserGroup, name),
            nameof(AnyDeadRaiserDPSIfNoneAlive) => DeadIfNoneAlive(RaiserDPSGroup, name),
            _ => GetSimpleTargetValueFromName(name),
        };

        private static IGameObject? GetSimpleTargetValueFromName(string name)
        {
            try
            {
                var property = typeof(SimpleTarget).GetProperty(name);
                if (property == null) return null;
                var value = property.GetValue(null);
                return value as IGameObject;
            }
            catch (Exception e)
            {
                PluginLog.Warning($"Error getting target value from name: '{name}'. " +
                                  $"Edited value?\n{e}");
                return null;
            }
        }

        private enum StackOption
        {
            UserChosenHealStack,
            DefaultHealStack,
            CustomHealStack,
            RaiseStack,
        }

        #endregion
    }

    #endregion

    #region Core Targets

    public static IGameObject? Self =>
        Player.Available ? Player.Object : null;

    public static IGameObject? HardTarget =>
        Svc.Targets.Target;

    public static IGameObject? SoftTarget =>
        Svc.Targets.SoftTarget;

    public static IGameObject? SoftTargetIfMissingHP =>
        Svc.Targets.SoftTarget.IfMissingHP();

    public static IGameObject? FocusTarget =>
        Svc.Targets.FocusTarget;

    public static IGameObject? FocusTargetIfMissingHP =>
        Svc.Targets.FocusTarget.IfMissingHP();

    public static IGameObject? TargetsTarget =>
        Svc.Targets.Target is { TargetObjectId: not 0xE0000000 }
            ? Svc.Targets.Target.TargetObject
            : null;

    public static IGameObject? UIMouseOverTarget
    {
        get
        {
            unsafe
            {
                // 直接判 Module 本身,不要靠 PronounsReady 當前置條件 ——
                // 兩者各自重新解析,拿 Module 才是真正要解參考的那個指標。
                var module = PronounService.Module;
                if (module == null) return null;

                return GameObjectExtensions.GetObjectFrom(
                    module->UiMouseOverTarget);
            }
        }
    }

    public static IGameObject? ModelMouseOverTarget =>
        Svc.Targets.MouseOverNameplateTarget ?? Svc.Targets.MouseOverTarget;

    public static IGameObject? Chocobo =>
        Svc.Buddies.CompanionBuddy?.GameObject;

    public static IGameObject? AnyEnemy =>
        Svc.Objects
            .OfType<IBattleChara>()
            .FirstOrDefault(x => x.IsHostile() && x.IsTargetable &&
                                 x.IsWithinRange());

    #region Enemies

    public static IGameObject? LowestHPEnemy =>
        Svc.Objects
            .OfType<IBattleChara>()
            .Where(x => x.IsHostile() && x.IsTargetable && x.IsWithinRange())
            .OrderBy(x => x.CurrentHp)
            .FirstOrDefault();

    public static IGameObject? LowestHPEnemyIfNotInvuln =>
        Svc.Objects
            .OfType<IBattleChara>()
            .Where(x => x.IsHostile() && x.IsTargetable &&
                        x.IsWithinRange() && x.IsNotInvincible())
            .OrderBy(x => x.CurrentHp)
            .FirstOrDefault();

    public static IGameObject? LowestHPPEnemy =>
        Svc.Objects
            .OfType<IBattleChara>()
            .Where(x => x.IsHostile() && x.IsTargetable && x.IsWithinRange() &&
                        x.MaxHp > 0)
            .OrderBy(x => (double)x.CurrentHp / x.MaxHp)
            .FirstOrDefault();

    public static IGameObject? LowestHPPEnemyIfNotInvuln =>
        Svc.Objects
            .OfType<IBattleChara>()
            .Where(x => x.IsHostile() && x.IsTargetable &&
                        x.IsWithinRange() && x.IsNotInvincible() &&
                        x.MaxHp > 0)
            .OrderBy(x => (double)x.CurrentHp / x.MaxHp)
            .FirstOrDefault();

    public static IGameObject? InterruptableEnemy =>
        PickEnemy(
            Svc.Objects
                .OfType<IBattleChara>()
                .Where(x => x.IsHostile() && x.IsTargetable &&
                            x.IsWithinRange(3) && x.IsCastInterruptible &&
                            !MechanicHints.InterruptHeldByReservation(x)),
            MechanicHints.HintKind.Interrupt);

    public static IGameObject? StunnableEnemy(int reStunCheck = 3) =>
        PickEnemy(
            Svc.Objects
                .OfType<IBattleChara>()
                .Where(x => x.IsHostile() && x.IsTargetable &&
                            (!x.IsBoss() || MechanicHints.StunOverridesBossCheck(x)) &&
                            x.IsWithinRange(3) && !MechanicHints.StunHeldByReservation(x) &&
                            !CustomComboFunctions.HasStatusEffect(All.Debuffs.Stun, x) &&
                            (ICDTracker.StatusIsExpired(All.Debuffs.Stun, x.GameObjectId) ||
                             ICDTracker.Trackers.FirstOrDefault(y =>
                                 y.StatusID == All.Debuffs.Stun &&
                                 x.GameObjectId == y.GameObjectId)?
                                 .TimesApplied < reStunCheck) &&
                            // MonsterDex 明確說「不吃暈眩」才排除；
                            // 功能關閉／沒安裝／查無資料、或 BMR 標記該眩暈的一律放行。
                            (MonsterVulnerability.CanBeStunned(x) || MechanicHints.StunOverridesBossCheck(x))),
            MechanicHints.HintKind.Stun);

    /// <summary>
    ///     從已經過濾好的候選敵人裡挑一個，並套用「機制感知」偏好。
    /// </summary>
    /// <param name="candidates">
    ///     <b>已經</b>通過所有既有條件（敵對／可選取／距離／可打斷／ICD…）的候選。
    /// </param>
    /// <param name="kind">要問 BossMod(Reborn) 哪一份提示清單。</param>
    /// <returns>
    ///     功能關閉時 ＝ 現有硬目標優先，其餘取第一個。<br />
    ///     功能開啟、非嚴格：BMR 標記過的排前面，沒有標記時退化成上面那條。<br />
    ///     功能開啟、嚴格：候選先與 BMR 標記<b>取交集</b>，交集為空就回
    ///     <see langword="null" />（＝不出手）。
    /// </returns>
    /// <remarks>
    ///     🔴 BMR 回的是模組原始標記，不含 InCombat／詠唱中之類的策略過濾 ——
    ///     所以這裡永遠是「既有過濾 ∩ 標記」，標記從來不會放寬既有條件。
    /// </remarks>
    private static IGameObject? PickEnemy
        (IEnumerable<IBattleChara> candidates, MechanicHints.HintKind kind)
    {
        // 功能關閉時完全不碰 IPC。
        if (!MechanicHints.Enabled)
            return candidates
                .OrderByDescending(x =>
                    Svc.Targets.Target?.GameObjectId == x.GameObjectId)
                .FirstOrDefault();

        var hints = MechanicHints.Hints(kind);

        if (MechanicHints.StrictOnly)
            candidates = candidates.Where(x => MechanicHints.IsFlagged(hints, x));

        return candidates
            .OrderByDescending(x => MechanicHints.IsFlagged(hints, x))
            .ThenByDescending(x =>
                Svc.Targets.Target?.GameObjectId == x.GameObjectId)
            .FirstOrDefault();
    }

    public static IGameObject? DottableEnemy
    (uint dotAction,
        ushort dotDebuff,
        int minHPPercent = 10,
        float reapplyThreshold = 1,
        int maxNumberOfEnemiesInRange = 3)
    {
        var action = ActionSheet[dotAction];
        // 擴散只挑已開打的怪（換目標發生在送出那一刻，不經過深宮開怪檢查）；目前目標照舊算，它已由自動循環的開怪檢查問過。
        ulong mainId = CustomComboFunctions.CurrentTarget?.GameObjectId ?? 0;
        // 治療職業的範圍輸出連段每一輪都會走到：不用 LINQ（OfType／Where／OrderBy 與捕獲參數的閉包每次都配置）。
        // 挑法同 OrderBy(剩餘秒數).ThenByDescending(血量比例).FirstOrDefault()：同值取物件表中較前面的，
        // 第二鍵只在第一鍵相同時才比。
        var numberOfEnemiesInRange = 0;
        foreach (var o in Svc.Objects)
            if (o is IBattleChara x && x.IsHostile() && x.IsTargetable && x.IsWithinRange(15f) &&
                (x.GameObjectId == mainId || DeepDungeonPullSafety.IsEngaged(x)))
                numberOfEnemiesInRange++;

        if (numberOfEnemiesInRange > maxNumberOfEnemiesInRange)
            return null;

        IBattleChara? best = null;
        float bestRemaining = 0;
        double bestHpRatio = 0;
        foreach (var o in Svc.Objects)
        {
            if (o is not IBattleChara x ||
                !(x.IsHostile() && x.IsTargetable &&
                  (x.GameObjectId == mainId || DeepDungeonPullSafety.IsEngaged(x)) &&
                  x.CanUseOn(dotAction) &&
                  x.MaxHp > 0 && x.CurrentHp * 100f / x.MaxHp > minHPPercent &&
                  !CustomComboFunctions.JustUsedOn(dotAction, x) &&
                  CustomComboFunctions.GetStatusEffectRemainingTime
                      (dotDebuff, x) <= reapplyThreshold &&
                  CustomComboFunctions.CanApplyStatus(x, dotDebuff) &&
                  x.IsWithinRange(action.Range)))
                continue;

            var remaining = CustomComboFunctions.GetStatusEffectRemainingTime(dotDebuff, x);
            if (best is null)
            {
                best = x;
                bestRemaining = remaining;
                bestHpRatio = (double)x.CurrentHp / x.MaxHp;
                continue;
            }

            var cmp = remaining.CompareTo(bestRemaining);
            if (cmp == 0)
            {
                var hpRatio = (double)x.CurrentHp / x.MaxHp;
                if (bestHpRatio.CompareTo(hpRatio) < 0)
                {
                    best = x;
                    bestHpRatio = hpRatio;
                }
            }
            else if (cmp < 0)
            {
                best = x;
                bestRemaining = remaining;
                bestHpRatio = (double)x.CurrentHp / x.MaxHp;
            }
        }

        return best;
    }

    #endregion

    #region Previous Targets

    public static IGameObject? LastHardTarget =>
        PronounService.GetIGameObjectFromPronounID(1006);

    public static IGameObject? LastHostileHardTarget =>
        PronounService.GetIGameObjectFromPronounID(1084);

    public static IGameObject? MostRecentAttacker =>
        PronounService.GetIGameObjectFromPronounID(1008);

    #endregion

    #endregion

    #region Party Targets

    public static IGameObject? KardionTarget =>
        Svc.Objects
            .OfType<IBattleChara>()
            .FirstOrDefault(x =>
                CustomComboFunctions.HasStatusEffect(SGE.Buffs.Kardion, x));

    public static IGameObject? AnyDeadPartyMember => FirstDeadPartyMember(null);

    public static IGameObject? AnyDeadNonPartyMember => FirstDeadNonPartyMember(null);

    // skipLimitedFor：null＝不跳過任何人；否則是復活堆疊的條目名，交給 Stack.SkipLimitedRaiseAutoPick 判要不要跳過。
    private static IGameObject? FirstDeadPartyMember(string? skipLimitedFor, bool skipDps = false)
    {
        foreach (var member in CustomComboFunctions.GetPartyMembers())
        {
            var x = member.BattleChara;
            if (skipDps && member.GetRole() is not (CombatRole.Tank or CombatRole.Healer))
                continue;
            if (x?.IsDead() == true && (skipLimitedFor is null || !Stack.SkipLimitedRaiseAutoPick(skipLimitedFor, x)))
                return x;
        }
        return null;
    }

    private static IGameObject? FirstDeadNonPartyMember(string? skipLimitedFor)
    {
        foreach (var x in Svc.Objects)
            if (x.IsAPlayer() && x.IsTargetable && !x.IsInParty() && x.IsDead() &&
                (skipLimitedFor is null || !Stack.SkipLimitedRaiseAutoPick(skipLimitedFor, x)))
                return x;
        return null;
    }

    #region HP-Based Targets

    public static IGameObject? LowestHPAlly => LowestAlly(byPercent: false);

    public static IGameObject? LowestHPAllyIfMissingHP =>
        LowestHPAlly?.IfMissingHP();

    public static IGameObject? LowestHPPAlly => LowestAlly(byPercent: true);

    public static IGameObject? LowestHPPAllyIfMissingHP =>
        LowestHPPAlly?.IfMissingHP();

    private static IBattleChara? LowestAlly(bool byPercent) =>
        LowestOf(CustomComboFunctions.GetPartyMembers(), static m => m.BattleChara, byPercent);

    // 補血對象的判死只看當下：倒地旗標或 HP 0 就跳過。
    // 刻意不用 IsDead()／IsDeadEvenIfUnraisable()：那是復活用的判死（死滿 2 秒、帶復活狀態或非玩家都不算死），
    // 剛倒地的人會被挑成血最少的活人。
    internal static bool IsDownForHealing(IBattleChara x) => x.IsDead || x.CurrentHp == 0;

    // 同 members.Select(chara).Where(非 null 且沒倒地).OrderBy(鍵).FirstOrDefault()，不建迭代器：
    // 照名單順序走訪，鍵「嚴格小於」目前最小值才換人（OrderBy 是穩定排序，平手取先出現的）。
    // 百分比鍵用浮點；MaxHp 為 0 的人跳過（原式在那裡會除以零擲例外），不參與比較。
    internal static IBattleChara? LowestOf<T>(List<T> members, Func<T, IBattleChara?> chara, bool byPercent)
    {
        IBattleChara? best = null;
        double bestKey = 0;
        foreach (var member in members)
        {
            var x = chara(member);
            if (x is null || IsDownForHealing(x))
                continue;

            double key;
            if (byPercent)
            {
                var maxHp = x.MaxHp;
                if (maxHp == 0)
                    continue;
                key = (double)x.CurrentHp / maxHp;
            }
            else
                key = x.CurrentHp;
            if (best is null || key < bestKey)
            {
                best = x;
                bestKey = key;
            }
        }

        return best;
    }

    #endregion

    #region Party Slots

    public static IGameObject? PartyMember1 => GetPartyMemberInSlotSlot(1);
    public static IGameObject? PartyMember2 => GetPartyMemberInSlotSlot(2);
    public static IGameObject? PartyMember3 => GetPartyMemberInSlotSlot(3);
    public static IGameObject? PartyMember4 => GetPartyMemberInSlotSlot(4);
    public static IGameObject? PartyMember5 => GetPartyMemberInSlotSlot(5);
    public static IGameObject? PartyMember6 => GetPartyMemberInSlotSlot(6);
    public static IGameObject? PartyMember7 => GetPartyMemberInSlotSlot(7);
    public static IGameObject? PartyMember8 => GetPartyMemberInSlotSlot(8);

    /// <summary>
    ///     Tries to get a party member, by slot number (1–8).
    /// </summary>
    /// <param name="slot">
    ///     The party slot (1 for local player, 2–8 for party members).
    /// </param>
    /// <returns>
    ///     An <see cref="IGameObject" /> for the party member if found;
    /// </returns>
    /// <remarks>IDs start at 44 and go to 51</remarks>
    public static IGameObject? GetPartyMemberInSlotSlot(int slot) =>
        slot switch
        {
            < 1 or > 8 => null,
            1 => Self,
            _ => PronounService.GetIGameObjectFromPronounID(42 + slot),
        };

    #endregion

    #endregion

    #region Role Targets (that are not the current player)

    /// Gets any Tank or Healer that is not the player.
    public static IGameObject? AnySupport =>
        CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer())
            .FirstOrDefault(x => x.GetRole() is
                CombatRole.Tank or CombatRole.Healer)?.BattleChara;

    /// Gets any living Tank or Healer that is not the player.
    public static IGameObject? AnyLivingSupport =>
        CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer() && !x.BattleChara.IsDead)
            .FirstOrDefault(x => x.GetRole() is
                CombatRole.Tank or CombatRole.Healer)?.BattleChara;

    /// Gets any DPS that is not the player.
    public static IGameObject? AnyDPS =>
        CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer())
            .FirstOrDefault(x => x.GetRole() is CombatRole.DPS)?.BattleChara;

    #region Slightly More Specific Roles

    /// Gets any Tank that is not the player.
    public static IGameObject? AnyTank =>
        CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer())
            .FirstOrDefault(x => x.GetRole() is CombatRole.Tank)?.BattleChara;

    /// Gets any living Tank that is not the player.
    public static IGameObject? AnyLivingTank =>
        CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer() && !x.BattleChara.IsDead)
            .FirstOrDefault(x => x.GetRole() is CombatRole.Tank)?.BattleChara;

    /// Gets any Healer that is not the player.
    public static IGameObject? AnyHealer =>
        CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer())
            .FirstOrDefault(x => x.GetRole() is CombatRole.Healer)?.BattleChara;

    /// Gets any living Healer that is not the player.
    public static IGameObject? AnyLivingHealer =>
        CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer() && !x.BattleChara.IsDead)
            .FirstOrDefault(x => x.GetRole() is CombatRole.Healer)?.BattleChara;

    /// Gets any Raiser (Healer or DPS) that is not the player.
    public static IGameObject? AnyRaiser =>
        CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer())
            .FirstOrDefault(x => x.GetRole() is CombatRole.Healer ||
                x?.RealJob?.RowId is SMN.JobID or RDM.JobID)?.BattleChara;

    /// Gets any Raiser DPS that is not the player.
    public static IGameObject? AnyRaiserDPS =>
        CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer())
            .FirstOrDefault(x => x?.RealJob?.RowId is SMN.JobID or RDM.JobID)?.BattleChara;

    /// Gets any Melee DPS that is not the player.
    public static IGameObject? AnyMeleeDPS =>
        CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer())
            .FirstOrDefault(x => x?.RealJob?.RowId.Role() is 2)?.BattleChara;

    /// Gets any Physical Ranged DPS that is not the player.
    public static IGameObject? AnyRangedDPS =>
        CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer())
            .FirstOrDefault(x => x?.RealJob?.RowId.Role() is 3)?.BattleChara;

    /// Gets any Magical DPS that is not the player.
    public static IGameObject? AnyPhysRangeDPS =>
        CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer())
            .FirstOrDefault(x =>
                RoleAttribute.GetRoleFromJob(x?.RealJob?.RowId ?? 0) is
                    JobRole.RangedDPS)?.BattleChara;

    /// Gets any Magical DPS that is not the player.
    public static IGameObject? AnyMagicalDPS =>
        CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer())
            .FirstOrDefault(x =>
                RoleAttribute.GetRoleFromJob(x?.RealJob?.RowId ?? 0) is
                    JobRole.MagicalDPS)?.BattleChara;

    #endregion

    #region Slightly More Specific Roles, with Additions

    /// Gets any Tank that is dead (but only if all tanks are dead).
    public static IGameObject? AnyDeadTankIfNoneAlive => DeadIfNoneAlive(TankGroup, null);

    /// Gets any Healer that is dead (but only if all healers are dead).
    public static IGameObject? AnyDeadHealerIfNoneAlive => DeadIfNoneAlive(HealerGroup, null);

    /// Gets any Raiser (Healer or DPS) that is dead (but only if all Raisers are dead).
    public static IGameObject? AnyDeadRaiserIfNoneAlive => DeadIfNoneAlive(RaiserGroup, null);

    /// Gets any Raiser DPS that is dead (but only if all Raiser DPS are dead).
    public static IGameObject? AnyDeadRaiserDPSIfNoneAlive => DeadIfNoneAlive(RaiserDPSGroup, null);

    private static readonly Func<WrathPartyMember, bool>
        TankGroup = static x => x.GetRole() is CombatRole.Tank,
        HealerGroup = static x => x.GetRole() is CombatRole.Healer,
        RaiserGroup = static x => x.GetRole() is CombatRole.Healer || x.RealJob?.RowId is SMN.JobID or RDM.JobID,
        RaiserDPSGroup = static x => x.RealJob?.RowId is SMN.JobID or RDM.JobID;

    // 該組（不含自己）有人死且沒有人活著時回第一個死者；skipLimitedFor 同 FirstDeadPartyMember。
    private static IGameObject? DeadIfNoneAlive(Func<WrathPartyMember, bool> inGroup, string? skipLimitedFor)
    {
        var group = CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer() && inGroup(x))
            .ToArray();
        var dead =
            group.Where(x => x.BattleChara.IsDead()).ToArray();

        if (dead.Length == 0)
            return null;
        if (group.Any(x => !x.BattleChara.IsDeadEvenIfUnraisable()))
            return null;

        foreach (var x in dead)
            if (skipLimitedFor is null || !Stack.SkipLimitedRaiseAutoPick(skipLimitedFor, x.BattleChara!))
                return x.BattleChara;
        return null;
    }

    #endregion

    #region More Specific Roles

    /// Gets any Pure Healer that is not the player.
    public static IGameObject? AnyPureHealer =>
        CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer())
            .FirstOrDefault(x =>
                x?.RealJob?.RowId is WHM.JobID or AST.JobID)?.BattleChara;

    /// Gets any Shield Healer that is not the player.
    public static IGameObject? AnyShieldHealer =>
        CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer())
            .FirstOrDefault(x =>
                x?.RealJob?.RowId is SCH.JobID or SGE.JobID)?.BattleChara;

    /// Gets any Selfish DPS that is not the player.
    public static IGameObject? AnySelfishDPS =>
        CustomComboFunctions
            .GetPartyMembers()
            .Where(x => x.BattleChara.IsNotThePlayer())
            .FirstOrDefault(x => x?.RealJob?.RowId is
                SAM.JobID or BLM.JobID or MCH.JobID or VPR.JobID)?.BattleChara;

    #endregion

    #endregion
}
