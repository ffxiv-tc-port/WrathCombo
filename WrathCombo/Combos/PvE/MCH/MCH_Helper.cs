using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using FFXIVClientStructs.FFXIV.Client.Game;
using System;
using System.Collections.Generic;
using System.Linq;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using static WrathCombo.Combos.PvE.MCH.Config;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
using static WrathCombo.Data.ActionWatching;
using WrathCombo.Extensions;
using WrathCombo.Services;
using EZ = ECommons.Throttlers.EzThrottler;
using ObjectKind = Dalamud.Game.ClientState.Objects.Enums.ObjectKind;
namespace WrathCombo.Combos.PvE;

internal partial class MCH
{
    internal static int BSUsed =>
        CombatActions.Count(x => x == BarrelStabilizer);

    internal static bool UseGaussRound =>
        GetRemainingCharges(OriginalHook(GaussRound)) >= GetRemainingCharges(OriginalHook(Ricochet));

    internal static bool UseRicochet =>
        GetRemainingCharges(OriginalHook(Ricochet)) > GetRemainingCharges(OriginalHook(GaussRound));

    internal static bool HasNotWeaved =>
        GetAttackType(LastAction) != ActionAttackType.Ability;

    #region Queen

    /// <param name="wildfireHeld"> 野火被首領血量窗扣住時不讓路，否則砲塔會等一個不會來的野火。 </param>
    internal static bool UseQueen(bool wildfireHeld = false)
    {
        if (!HasStatusEffect(Buffs.Wildfire) &&
            !JustUsed(OriginalHook(Heatblast)) && ActionReady(RookAutoturret) &&
            !RobotActive && Battery >= 50)
        {
            if ((MCH_ST_Adv_Turret_SubOption == 0 || InBossEncounter() ||
                 IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) && InBossEncounter()) &&
                (wildfireHeld ||
                 !MchPolicy.QueenHeldForWildfire(LevelChecked(Wildfire), GetCooldownRemainingTime(Wildfire), GCD,
                     WildfireGateAllowsCheck)))
            {
                if (LevelChecked(BarrelStabilizer))
                {
                    //1min
                    if (BSUsed == 1 && Battery >= 90)
                        return true;

                    //even mins
                    if (BSUsed >= 2 && Battery == 100)
                        return true;

                    //odd mins 1st queen
                    if (BSUsed >= 2 && Battery is 50 && LastSummonBattery is 100)
                        return true;

                    //odd mins 2nd queen
                    if ((BSUsed % 3 is 2 && Battery >= 60 ||
                         BSUsed % 3 is 0 && Battery >= 70 ||
                         BSUsed % 3 is 1 && Battery >= 80) && LastSummonBattery is 50)
                        return true;
                }

                if (!LevelChecked(BarrelStabilizer))
                    return true;
            }

            if (IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) && !InBossEncounter() && Battery is 100 ||
                MCH_ST_Adv_Turret_SubOption == 1 && !InBossEncounter() && Battery >= MCH_ST_TurretUsage)
                return true;
        }

        return false;
    }

    #endregion

    #region HP cutoff

    private static readonly Func<bool> TargetIsBossCheck = static () => TargetIsBoss();
    private static readonly Func<bool> InBossEncounterCheck = static () => InBossEncounter();
    private static readonly Func<float> TargetHpCheck = static () => GetTargetHPPercent();

    // UseQueen 簡易／進階共用：任一邊的野火閘門會放行就讓路（寧可多等，不漏掉真的會放的野火）。
    private static readonly Func<bool> WildfireGateAllowsCheck = static () =>
        IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) && TargetIsBoss() ||
        IsEnabled(CustomComboPreset.MCH_ST_Adv_WildFire) &&
        (MCH_ST_Adv_Wildfire_SubOption == 0 || TargetIsBoss()) &&
        StHpAllows(MCH_ST_WildfireHPOption, MCH_ST_WildfireHPBossOption, TargetIsBossCheck);

    // 門檻 0 時只讀一次設定就放行，不讀範圍選項、不碰目標。
    internal static bool StHpAllows(int hpCutoff, UserInt bossScope, Func<bool> isBoss) =>
        hpCutoff <= 0 || HpCutoffAllows(hpCutoff, bossScope, isBoss, TargetHpCheck);

    internal static bool AoEHpAllows(int hpCutoff) =>
        hpCutoff <= 0 || HpCutoffAllows(hpCutoff, 1, TargetIsBossCheck, TargetHpCheck);

    #endregion

    #region Reassembled

    internal static bool ReassembledExcavatorST =>
        IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[0] && (HasStatusEffect(Buffs.Reassembled) || !HasStatusEffect(Buffs.Reassembled)) ||
        IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && !MCH_ST_Reassembled[0] && !HasStatusEffect(Buffs.Reassembled) ||
        !HasStatusEffect(Buffs.Reassembled) && GetRemainingCharges(Reassemble) <= MCH_ST_ReassemblePool ||
        !IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble);

    internal static bool ReassembledChainsawST =>
        IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[1] && (HasStatusEffect(Buffs.Reassembled) || !HasStatusEffect(Buffs.Reassembled)) ||
        IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && !MCH_ST_Reassembled[1] && !HasStatusEffect(Buffs.Reassembled) ||
        !HasStatusEffect(Buffs.Reassembled) && GetRemainingCharges(Reassemble) <= MCH_ST_ReassemblePool ||
        !IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble);

    internal static bool ReassembledAnchorST =>
        IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[2] && (HasStatusEffect(Buffs.Reassembled) || !HasStatusEffect(Buffs.Reassembled)) ||
        IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && !MCH_ST_Reassembled[2] && !HasStatusEffect(Buffs.Reassembled) ||
        !HasStatusEffect(Buffs.Reassembled) && GetRemainingCharges(Reassemble) <= MCH_ST_ReassemblePool ||
        !IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble);

    internal static bool ReassembledDrillST =>
        IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[3] && (HasStatusEffect(Buffs.Reassembled) || !HasStatusEffect(Buffs.Reassembled)) ||
        IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && !MCH_ST_Reassembled[3] && !HasStatusEffect(Buffs.Reassembled) ||
        !HasStatusEffect(Buffs.Reassembled) && GetRemainingCharges(Reassemble) <= MCH_ST_ReassemblePool ||
        !IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble);

    internal static bool Reassembled(BossHpPhase phase = BossHpPhase.None)
    {
        if (!JustUsed(OriginalHook(Heatblast)) && !HasStatusEffect(Buffs.Reassembled) &&
            ActionReady(Reassemble) && !JustUsed(OriginalHook(Heatblast)))
        {
            if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) && !InBossEncounter() ||
                 IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[0] &&
                 (MCH_ST_Adv_Excavator_SubOption == 1 && !InBossEncounter() ||
                  IsNotEnabled(CustomComboPreset.MCH_ST_Adv_TurretQueen))) &&
                LevelChecked(Excavator) && HasStatusEffect(Buffs.ExcavatorReady) &&
                !HeldByBossWindow(phase, MchPolicy.HoldSlot.ChainsawExcavator))
                return true;

            if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) && InBossEncounter() ||
                 IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[0] &&
                 IsEnabled(CustomComboPreset.MCH_ST_Adv_TurretQueen) &&
                 (MCH_ST_Adv_Excavator_SubOption == 0 ||
                  MCH_ST_Adv_Excavator_SubOption == 1 && InBossEncounter())) &&
                LevelChecked(Excavator) && HasStatusEffect(Buffs.ExcavatorReady) &&
                (BSUsed is 1 ||
                 BSUsed % 3 is 2 && Battery <= 40 ||
                 BSUsed % 3 is 0 && Battery <= 50 ||
                 BSUsed % 3 is 1 && Battery <= 60 ||
                 GetStatusEffectRemainingTime(Buffs.ExcavatorReady) <= 6) &&
                !HeldByBossWindow(phase, MchPolicy.HoldSlot.ChainsawExcavator))
                return true;

            if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) ||
                 IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[1]) &&
                !LevelChecked(Excavator) && MchPolicy.GateOpen(phase, !MaxBattery) && LevelChecked(Chainsaw) &&
                GetCooldownRemainingTime(Chainsaw) <= GCD &&
                !HeldByBossWindow(phase, MchPolicy.HoldSlot.ChainsawExcavator))
                return true;

            if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) ||
                 IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[2]) &&
                MchPolicy.GateOpen(phase, !MaxBattery) && LevelChecked(AirAnchor) &&
                GetCooldownRemainingTime(AirAnchor) <= GCD &&
                !HeldByBossWindow(phase, MchPolicy.HoldSlot.HotShotAirAnchor))
                return true;

            if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) ||
                 IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[3]) &&
                LevelChecked(Drill) &&
                (!LevelChecked(AirAnchor) && MCH_ST_Reassembled[2] || !MCH_ST_Reassembled[2]) &&
                ActionReady(Drill) &&
                // 與 Tools 的鑽頭同一道野火保留；不然整備放了、鑽頭卻被扣住，整備落到連擊上。
                MchPolicy.GateOpen(phase, !MchPolicy.DrillHeldForWildfire(GetCooldownRemainingTime(Wildfire), RemainingGCD, 0.5f)) &&
                !HeldByBossWindow(phase, MchPolicy.HoldSlot.Drill))
                return true;
        }

        return false;
    }

    #endregion

    #region 首領血量窗（死者宮殿 180 層）

    // 先判階段再讀設定與遊戲狀態：不在保留窗時每次呼叫只多一個比較。
    private static bool HoldOption(MchPolicy.HoldSlot slot) => MCH_DD180_Hold[(int)slot];

    internal static bool HeldByBossWindow(BossHpPhase phase, MchPolicy.HoldSlot slot) =>
        phase == BossHpPhase.Hold && MchPolicy.Holds(phase, HoldOption(slot));

    internal static bool HyperchargeHeldByBossWindow(BossHpPhase phase) =>
        phase == BossHpPhase.Hold &&
        MchPolicy.HyperchargeHeld(phase, HoldOption(MchPolicy.HoldSlot.Hypercharge), HasStatusEffect(Buffs.Hypercharged));

    internal static bool ReassembleHeldByBossWindow(BossHpPhase phase) =>
        phase == BossHpPhase.Hold &&
        MchPolicy.ReassembleHeld(phase, HoldOption(MchPolicy.HoldSlot.Reassemble), GetRemainingCharges(Reassemble));

    internal static bool GaussHeldByBossWindow(BossHpPhase phase) =>
        phase == BossHpPhase.Hold &&
        MchPolicy.GaussHeld(phase, HoldOption(MchPolicy.HoldSlot.GaussRicochet), IsOverheated);

    internal static bool QueenOverdriveDeferredByBossWindow(BossHpPhase phase) =>
        phase == BossHpPhase.Burst && MchPolicy.QueenOverdriveDeferred(phase, MCH_DD180_NoEarlyOverdrive);

    private static BossHpPhase _lastBossPhase;

    /// <summary> 目前目標落在哪個血量窗；每次呼叫都重查目標，不保存物件。階段改變時記一行 Information。 </summary>
    internal static BossHpPhase StBossPhase()
    {
        BossHpPhase phase = BossHpPhase.None;
        float hp = 0f;
        if (MCH_DD180_Enabled && CurrentTarget is IBattleChara target && BossHpWindow.IsListedBoss(target.BaseId))
        {
            hp = GetTargetHPPercent(target);
            phase = BossHpWindow.Classify(true, hp, MCH_DD180_HoldFrom, MCH_DD180_BurstAt);
        }

        if (phase != _lastBossPhase)
        {
            BossHpPhase from = _lastBossPhase;
            _lastBossPhase = phase;
            Svc.Log.Information(
                $"[MCH][死者宮殿180] {PhaseName(from)}→{PhaseName(phase)}｜首領 HP {(hp > 0f ? $"{hp:F1}%" : "?（目標不是該首領或已倒）")}｜" +
                $"野火冷卻 {GetCooldownRemainingTime(Wildfire):F1} 秒｜熱量 {Heat}｜電能 {Battery}｜" +
                $"整備 {GetRemainingCharges(Reassemble)} 層｜鑽頭冷卻 {GetCooldownRemainingTime(Drill):F1} 秒｜" +
                $"虹吸彈 {GetRemainingCharges(OriginalHook(GaussRound))}／跳彈射擊 {GetRemainingCharges(OriginalHook(Ricochet))} 層｜" +
                $"砲塔{(RobotActive ? "在場" : "未叫")}");
        }

        return phase;
    }

    private static string PhaseName(BossHpPhase phase) => phase switch
    {
        BossHpPhase.Hold => "保留",
        BossHpPhase.Burst => "爆發",
        _ => "一般",
    };

    #endregion

    #region Cooldowns

    internal static bool DrillCD =>
        !LevelChecked(Drill) ||
        !TraitLevelChecked(Traits.EnhancedMultiWeapon) && GetCooldownRemainingTime(Drill) >= 9 ||
        TraitLevelChecked(Traits.EnhancedMultiWeapon) && GetRemainingCharges(Drill) < GetMaxCharges(Drill) && GetCooldownRemainingTime(Drill) >= 9;

    internal static bool AnchorCD =>
        !LevelChecked(AirAnchor) ||
        LevelChecked(AirAnchor) && GetCooldownRemainingTime(AirAnchor) >= 9;

    internal static bool SawCD =>
        !LevelChecked(Chainsaw) ||
        LevelChecked(Chainsaw) && GetCooldownRemainingTime(Chainsaw) >= 9;

    /// <summary> <paramref name="phase" /> 只有進階單體循環會傳；簡易模式用預設值＝行為不變。 </summary>
    internal static bool Tools(ref uint actionID, BossHpPhase phase = BossHpPhase.None)
    {
        if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) && !InBossEncounter() ||
             IsEnabled(CustomComboPreset.MCH_ST_Adv_Excavator) && ReassembledExcavatorST &&
             (MCH_ST_Adv_Excavator_SubOption == 1 && !InBossEncounter() ||
              IsNotEnabled(CustomComboPreset.MCH_ST_Adv_TurretQueen))) &&
            LevelChecked(Excavator) && HasStatusEffect(Buffs.ExcavatorReady) &&
            !HeldByBossWindow(phase, MchPolicy.HoldSlot.ChainsawExcavator))
        {
            actionID = Excavator;

            return true;
        }

        if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) && InBossEncounter() ||
             IsEnabled(CustomComboPreset.MCH_ST_Adv_Excavator) && ReassembledExcavatorST &&
             IsEnabled(CustomComboPreset.MCH_ST_Adv_TurretQueen) &&
             (MCH_ST_Adv_Excavator_SubOption == 0 || InBossEncounter())) &&
            LevelChecked(Excavator) && HasStatusEffect(Buffs.ExcavatorReady) &&
            (BSUsed is 1 ||
             BSUsed % 3 is 2 && Battery <= 40 ||
             BSUsed % 3 is 0 && Battery <= 50 ||
             BSUsed % 3 is 1 && Battery <= 60 ||
             GetStatusEffectRemainingTime(Buffs.ExcavatorReady) <= 6) &&
            !HeldByBossWindow(phase, MchPolicy.HoldSlot.ChainsawExcavator))
        {
            actionID = Excavator;

            return true;
        }

        if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) ||
             IsEnabled(CustomComboPreset.MCH_ST_Adv_Chainsaw) && ReassembledChainsawST) &&
            MchPolicy.GateOpen(phase, !MaxBattery) && !HasStatusEffect(Buffs.ExcavatorReady) && LevelChecked(Chainsaw) &&
            GetCooldownRemainingTime(Chainsaw) <= GCD / 2 &&
            !HeldByBossWindow(phase, MchPolicy.HoldSlot.ChainsawExcavator))
        {
            actionID = Chainsaw;

            return true;
        }

        if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) ||
             IsEnabled(CustomComboPreset.MCH_ST_Adv_AirAnchor) && ReassembledAnchorST) &&
            MchPolicy.GateOpen(phase, !MaxBattery) && LevelChecked(AirAnchor) &&
            GetCooldownRemainingTime(AirAnchor) <= GCD / 2 &&
            !HeldByBossWindow(phase, MchPolicy.HoldSlot.HotShotAirAnchor))
        {
            actionID = AirAnchor;

            return true;
        }

        if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) ||
             IsEnabled(CustomComboPreset.MCH_ST_Adv_Drill) && ReassembledDrillST) &&
            !JustUsed(Drill) &&
            ActionReady(Drill) && MchPolicy.GateOpen(phase, !MchPolicy.DrillHeldForWildfire(GetCooldownRemainingTime(Wildfire))) &&
            !HeldByBossWindow(phase, MchPolicy.HoldSlot.Drill))
        {
            actionID = Drill;

            return true;
        }

        if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) ||
             IsEnabled(CustomComboPreset.MCH_ST_Adv_AirAnchor)) &&
            LevelChecked(HotShot) && !LevelChecked(AirAnchor) && MchPolicy.GateOpen(phase, !MaxBattery) &&
            GetCooldownRemainingTime(HotShot) <= GCD / 2 &&
            !HeldByBossWindow(phase, MchPolicy.HoldSlot.HotShotAirAnchor))
        {
            actionID = HotShot;

            return true;
        }

        return false;
    }

    #endregion

    #region Combos

    internal static float GCD => GetCooldown(OriginalHook(SplitShot)).CooldownTotal;

    internal static unsafe bool IsComboExpiring(float times)
    {
        float gcd = GCD * times;

        return ActionManager.Instance()->Combo.Timer != 0 && ActionManager.Instance()->Combo.Timer < gcd;
    }

  #endregion

    #region Openers

    internal static WrathOpener Opener()
    {
        if (Lvl90EarlyTools.LevelChecked)
            return Lvl90EarlyTools;

        if (StandardOpener.LevelChecked)
            return StandardOpener;

        return WrathOpener.Dummy;
    }

    internal static MCHStandardOpener StandardOpener = new();
    internal static MCHLvl90EarlyToolsOpener Lvl90EarlyTools = new();

    internal class MCHStandardOpener : WrathOpener
    {
        public override int MinOpenerLevel => 100;

        public override int MaxOpenerLevel => 109;
        public override List<uint> OpenerActions { get; set; } =
        [
            Reassemble,
            AirAnchor,
            CheckMate,
            DoubleCheck,
            Drill,
            BarrelStabilizer,
            Chainsaw,
            Excavator,
            AutomatonQueen,
            Reassemble,
            Drill,
            CheckMate,
            Wildfire,
            FullMetalField,
            DoubleCheck,
            Hypercharge,
            BlazingShot,
            CheckMate,
            BlazingShot,
            DoubleCheck,
            BlazingShot,
            CheckMate,
            BlazingShot,
            DoubleCheck,
            BlazingShot,
            CheckMate,
            Drill,
            DoubleCheck,
            CheckMate,
            HeatedSplitShot,
            DoubleCheck,
            HeatedSlugShot,
            HeatedCleanShot
        ];

        internal override UserData ContentCheckConfig => MCH_Balance_Content;

        public override List<(int[] Steps, Func<int> HoldDelay)> PrepullDelays { get; set; } =
        [
            ([2], () => 4)
        ];

        public override bool HasCooldowns() =>
            GetRemainingCharges(Reassemble) is 2 &&
            GetRemainingCharges(OriginalHook(GaussRound)) is 3 &&
            GetRemainingCharges(OriginalHook(Ricochet)) is 3 &&
            IsOffCooldown(Chainsaw) &&
            IsOffCooldown(Wildfire) &&
            IsOffCooldown(BarrelStabilizer) &&
            IsOffCooldown(Excavator) &&
            IsOffCooldown(FullMetalField);
    }

    internal class MCHLvl90EarlyToolsOpener : WrathOpener
    {
        public override int MinOpenerLevel => 90;

        public override int MaxOpenerLevel => 99;
        public override List<uint> OpenerActions { get; set; } =
        [
            Reassemble,
            AirAnchor,
            GaussRound,
            Ricochet,
            Drill,
            BarrelStabilizer,
            Chainsaw,
            GaussRound,
            Ricochet,
            HeatedSplitShot,
            GaussRound,
            Ricochet,
            HeatedSlugShot,
            Wildfire,
            HeatedCleanShot,
            AutomatonQueen,
            Hypercharge,
            BlazingShot,
            Ricochet,
            BlazingShot,
            GaussRound,
            BlazingShot,
            Ricochet,
            BlazingShot,
            GaussRound,
            BlazingShot,
            Reassemble,
            Drill
        ];

        internal override UserData ContentCheckConfig => MCH_Balance_Content;

        public override List<(int[] Steps, Func<int> HoldDelay)> PrepullDelays { get; set; } =
        [
            ([2], () => 4)
        ];

        public override List<int> DelayedWeaveSteps { get; set; } =
        [
            14
        ];

        public override List<int> AllowUpgradeSteps { get; set; } =
        [
            3, 4,
            8, 9,
            11, 12,
            19, 21, 23, 25
        ];

        public override bool HasCooldowns() =>
            GetRemainingCharges(Reassemble) is 2 &&
            GetRemainingCharges(OriginalHook(GaussRound)) is 3 &&
            GetRemainingCharges(OriginalHook(Ricochet)) is 3 &&
            IsOffCooldown(Chainsaw) &&
            IsOffCooldown(Wildfire) &&
            IsOffCooldown(BarrelStabilizer);
    }

    #endregion

    #region Gauge

    internal static MCHGauge Gauge = GetJobGauge<MCHGauge>();

    internal static bool IsOverheated => Gauge.IsOverheated;

    internal static bool RobotActive => Gauge.IsRobotActive;

    internal static byte LastSummonBattery => Gauge.LastSummonBatteryPower;

    internal static byte Heat => Gauge.Heat;

    internal static byte Battery => Gauge.Battery;

    internal static bool MaxBattery => Battery >= 100;

    internal static bool OverheatGcdDue
    {
        get
        {
            bool gauge = IsOverheated;
            bool status = HasStatusEffect(Buffs.Overheated);
            return (gauge || status) &&
                   MchPolicy.OverheatGcdDue(gauge, gauge && ActionReady(Heatblast), LevelChecked(Heatblast), status);
        }
    }

    #endregion

    #region 濺射誤拉防護（跳彈射擊／將死／雙將）

    /// <summary>
    ///     跳彈射擊(2890)、將死(36980)、雙將(36979) 在 Action 表裡都是
    ///     <c>CastType == 2</c>、<c>EffectRange == 5</c>——以「目標」為圓心的濺射，
    ///     不是單體。圈內只要站著一隻還沒進戰鬥的敵人就會被一起打到、直接拉進來。
    /// </summary>
    /// <remarks>
    ///     半徑一律從 <see cref="ActionWatching.ActionSheet" /> 的 EffectRange 讀，不寫死；
    ///     90 級以下的虹吸彈(2874) 是 <c>CastType == 1 / EffectRange == 0</c>，
    ///     會在第一個判斷就回 false（＝安全），所以低等級時「擋跳彈、退回虹吸炮」仍然成立。
    ///     92 級之後 <b>虹吸彈也會被換成雙將(36979)，而雙將同樣是 5y 濺射</b>，所以這個閘門必須同時套在 Gauss 與 Ricochet 兩條線上。
    ///     只在當幀走訪 <c>Svc.Objects</c>，不保存任何 IGameObject／IBattleChara；最貴的 <c>IsHostile()</c>（原生 nameplate 呼叫）排在距離與交戰狀態之後。
    /// </remarks>
    /// <param name="actionId">已經過 OriginalHook 解析的實際技能 ID。</param>
    /// <returns>true = 這一發會掃到未交戰的敵人，不該放。</returns>
    internal static unsafe bool SplashWouldPullIdleEnemy(uint actionId)
    {
        if (!MCH_GaussRico_NoIdlePull)
            return false;

        if (!ActionSheet.TryGetValue(actionId, out var sheet))
            return false;

        // CastType 1＝純單體；CanTargetSelf＝以自己為圓心（本家族沒有），兩者都不會誤拉目標周圍的怪
        if (sheet.CastType != 2 || sheet.EffectRange <= 0 || sheet.CanTargetSelf)
            return false;

        if (CurrentTarget is not IBattleChara centre)
            return false;

        float radius = sheet.EffectRange;
        int idle = 0;

        foreach (var o in Svc.Objects)
        {
            if (o is not IBattleChara chara || o.ObjectKind != ObjectKind.BattleNpc)
                continue;

            // 距離用 hitbox 修正，與 CustomComboFunctions.NumberOfObjectsInRange<Circle> 同一套算法
            float reach = radius + o.HitboxRadius;
            if ((o.Position - centre.Position).LengthSquared() > reach * reach)
                continue;

            if (chara.IsDead || !o.IsTargetable)
                continue;

            // 已經在戰鬥中的怪不算「誤拉」
            if (chara.Struct()->InCombat)
                continue;

            // 使用者自己標記要忽略的 NPC 不列入考慮
            if (Service.Configuration.IgnoredNPCs.ContainsKey(o.BaseId))
                continue;

            if (!o.IsHostile())
                continue;

            idle++;
        }

        if (idle == 0)
            return false;

        // 要使用者回報的診斷；10 秒最多一次，避免洗版
        if (EZ.Throttle($"MCH_IdleSplashBlocked_{actionId}", 10000))
            Svc.Log.Information(
                $"[MCH] {actionId.ActionName()} 被擋：以目標為圓心半徑 {radius}y 內有 {idle} 隻未交戰的敵人（避免誤拉）。");

        return true;
    }

    /// <summary> 這一發虹吸彈／雙將不會掃到未交戰的敵人。 </summary>
    internal static bool GaussSplashSafe => !SplashWouldPullIdleEnemy(OriginalHook(GaussRound));

    /// <summary> 這一發跳彈射擊／將死不會掃到未交戰的敵人。 </summary>
    internal static bool RicochetSplashSafe => !SplashWouldPullIdleEnemy(OriginalHook(Ricochet));

    #endregion

    #region ID's

    public const byte JobID = 31;

    public const uint
        CleanShot = 2873,
        HeatedCleanShot = 7413,
        SplitShot = 2866,
        HeatedSplitShot = 7411,
        SlugShot = 2868,
        HeatedSlugShot = 7412,
        GaussRound = 2874,
        Ricochet = 2890,
        Reassemble = 2876,
        Drill = 16498,
        HotShot = 2872,
        AirAnchor = 16500,
        Hypercharge = 17209,
        Heatblast = 7410,
        SpreadShot = 2870,
        Scattergun = 25786,
        AutoCrossbow = 16497,
        RookAutoturret = 2864,
        RookOverdrive = 7415,
        AutomatonQueen = 16501,
        QueenOverdrive = 16502,
        Tactician = 16889,
        Chainsaw = 25788,
        BioBlaster = 16499,
        BarrelStabilizer = 7414,
        Wildfire = 2878,
        Dismantle = 2887,
        Flamethrower = 7418,
        BlazingShot = 36978,
        DoubleCheck = 36979,
        CheckMate = 36980,
        Excavator = 36981,
        FullMetalField = 36982;

    public static class Buffs
    {
        public const ushort
            Reassembled = 851,
            Tactician = 1951,
            Wildfire = 1946,
            Overheated = 2688,
            Flamethrower = 1205,
            Hypercharged = 3864,
            ExcavatorReady = 3865,
            FullMetalMachinist = 3866;
    }

    public static class Debuffs
    {
        public const ushort
            Dismantled = 860,
            Wildfire = 861,
            Bioblaster = 1866;
    }

    public static class Traits
    {
        public const ushort
            EnhancedMultiWeapon = 605;
    }

    #endregion
}
