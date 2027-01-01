using Dalamud.Game.ClientState.Statuses;
using WrathCombo.CustomComboNS;
using WrathCombo.Data;
using static WrathCombo.Combos.PvE.MCH.Config;
namespace WrathCombo.Combos.PvE;

internal partial class MCH : PhysicalRanged
{
    internal class MCH_ST_BasicCombo : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.MCH_ST_BasicCombo;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (CleanShot or HeatedCleanShot))
                return actionID;

            if (ComboTimer > 0)
            {
                if (ComboAction is SplitShot && LevelChecked(SlugShot))
                    return OriginalHook(SlugShot);

                if (ComboAction is SlugShot && LevelChecked(CleanShot))
                    return OriginalHook(CleanShot);
            }

            return OriginalHook(SplitShot);
        }
    }

    internal class MCH_ST_SimpleMode : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.MCH_ST_SimpleMode;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (SplitShot or HeatedSplitShot))
                return actionID;

            //Reassemble to start before combat
            if (!HasStatusEffect(Buffs.Reassembled) && ActionReady(Reassemble) &&
                !InCombat() && HasBattleTarget() &&
                (ActionReady(Excavator) ||
                 ActionReady(Chainsaw) ||
                 LevelChecked(AirAnchor) && IsOffCooldown(AirAnchor) ||
                 ActionReady(Drill)))
                return Reassemble;

            // Interrupt
            if (Role.CanHeadGraze(CustomComboPreset.MCH_ST_SimpleMode, WeaveTypes.DelayWeave))
                return Role.HeadGraze;

            if (Variant.CanCure(CustomComboPreset.MCH_Variant_Cure, MCH_VariantCure))
                return Variant.Cure;

            if (Variant.CanRampart(CustomComboPreset.MCH_Variant_Rampart))
                return Variant.Rampart;

            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();

            // All weaves
            if (CanWeave())
            {
                // Wildfire
                if (JustUsed(Hypercharge) &&
                    ActionReady(Wildfire) &&
                    !HasStatusEffect(Buffs.Wildfire) && TargetIsBoss() &&
                    CanApplyStatus(CurrentTarget, Debuffs.Wildfire))
                    return Wildfire;

                if (!IsOverheated)
                {
                    // BarrelStabilizer
                    if (ActionReady(BarrelStabilizer) && TargetIsBoss() &&
                        !HasStatusEffect(Buffs.FullMetalMachinist))
                        return BarrelStabilizer;

                    // Hypercharge；整備還在時不開，免得過熱中的熱衝擊把它吃掉
                    if ((Heat >= 50 || HasStatusEffect(Buffs.Hypercharged)) &&
                        !IsComboExpiring(6) && ActionReady(Hypercharge) &&
                        !HasStatusEffect(Buffs.Reassembled))
                    {
                        // Ensures Hypercharge is double weaved with WF
                        if (LevelChecked(FullMetalField) && JustUsed(FullMetalField) &&
                            GetCooldownRemainingTime(Wildfire) < GCD ||
                            !LevelChecked(FullMetalField) && ActionReady(Wildfire) ||
                            !LevelChecked(Wildfire))
                            return Hypercharge;

                        // Only Hypercharge when tools are on cooldown
                        if (DrillCD && AnchorCD && SawCD &&
                            (!LevelChecked(Wildfire) ||
                             LevelChecked(Wildfire) &&
                             (GetCooldownRemainingTime(Wildfire) > 40 ||
                              IsOffCooldown(Wildfire) && !HasStatusEffect(Buffs.FullMetalMachinist) ||
                              MchPolicy.HyperchargeAtHeatCap(Heat, true, GetCooldownRemainingTime(Wildfire)) &&
                              !HasStatusEffect(Buffs.FullMetalMachinist))))
                            return Hypercharge;
                    }

                    //Queen
                    if (UseQueen())
                        return OriginalHook(RookAutoturret);

                    // Reassemble
                    if (Reassembled())
                        return Reassemble;

                    // Gauss Round and Ricochet outside HC；工具技窗以外，快溢出的那一招也放。
                    bool toolWindow = JustUsed(OriginalHook(AirAnchor), 2f) ||
                                      JustUsed(Chainsaw, 2f) ||
                                      JustUsed(Drill, 2f) ||
                                      JustUsed(Excavator, 2f);
                    bool gaussCap = GaussNearCap(OriginalHook(GaussRound));
                    bool ricoCap = GaussNearCap(OriginalHook(Ricochet));
                    if (toolWindow || gaussCap || ricoCap)
                    {
                        if (ActionReady(GaussRound) && GaussSplashSafe && (toolWindow || gaussCap) &&
                            !JustUsed(OriginalHook(GaussRound), 2f))
                            return OriginalHook(GaussRound);

                        if (ActionReady(Ricochet) && RicochetSplashSafe && (toolWindow || ricoCap) &&
                            !JustUsed(OriginalHook(Ricochet), 2f))
                            return OriginalHook(Ricochet);
                    }

                    // Healing
                    if (SecondWindDue(5))
                        return Role.SecondWind;
                }


                // Gauss Round and Ricochet during HC
                if (JustUsed(OriginalHook(Heatblast), 1f) && HasNotWeaved)
                {
                    if (ActionReady(GaussRound) && GaussSplashSafe &&
                        (UseGaussRound || !LevelChecked(Ricochet)))
                        return OriginalHook(GaussRound);

                    if (ActionReady(Ricochet) && RicochetSplashSafe && UseRicochet)
                        return OriginalHook(Ricochet);
                }
            }

            // Full Metal Field
            if (HasStatusEffect(Buffs.FullMetalMachinist, out Status? fullMetal) &&
                TargetIsBoss() && !JustUsed(BarrelStabilizer) &&
                (GetCooldownRemainingTime(Wildfire) <= GCD || fullMetal.RemainingTime <= 6))
                return FullMetalField;

            // Heatblast
            if (OverheatGcdDue)
                return OriginalHook(Heatblast);

            //Tools
            if (Tools(ref actionID))
                return actionID;

            // 1-2-3 Combo
            if (ComboTimer > 0)
            {
                if (ComboAction is SplitShot && LevelChecked(SlugShot))
                    return OriginalHook(SlugShot);

                if (MchPolicy.ReassembleForCleanShot(ComboAction is SlugShot, LevelChecked(Drill), LevelChecked(CleanShot)) &&
                    !HasStatusEffect(Buffs.Reassembled) && ActionReady(Reassemble))
                    return Reassemble;

                if (ComboAction is SlugShot && LevelChecked(CleanShot))
                    return OriginalHook(CleanShot);
            }
            return actionID;
        }
    }

    internal class MCH_ST_AdvancedMode : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.MCH_ST_AdvancedMode;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (SplitShot or HeatedSplitShot))
                return actionID;

            // 首領血量窗：保留＝扣住勾選的技能；爆發＝蓋過血量門檻、首領限定、手動保留層數等閘門。
            BossHpState win = StBossPhase(OptionalTarget);
            BossHpPhase phase = win.Phase;
            bool burst = phase == BossHpPhase.Burst;

            // Opener
            if (IsEnabled(CustomComboPreset.MCH_ST_Adv_Opener) &&
                HasBattleTarget() &&
                Opener().FullOpener(ref actionID))
                return actionID;

            //Reassemble to start before combat
            if (IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) &&
                !HasStatusEffect(Buffs.Reassembled) && ActionReady(Reassemble) &&
                !InCombat() && HasBattleTarget() &&
                (ActionReady(Excavator) && MCH_ST_Reassembled[0] ||
                 ActionReady(Chainsaw) && MCH_ST_Reassembled[1] ||
                 LevelChecked(AirAnchor) && IsOffCooldown(AirAnchor) && MCH_ST_Reassembled[2] ||
                 ActionReady(Drill) && MCH_ST_Reassembled[3]) &&
                StHpAllows(MCH_ST_ReassembleHPOption, MCH_ST_ReassembleHPBossOption, TargetIsBossCheck) &&
                StHpAllows(MCH_ST_ToolsHPOption, MCH_ST_ToolsHPBossOption, TargetIsBossCheck))
                return Reassemble;

            // Interrupt
            if (Role.CanHeadGraze(CustomComboPreset.MCH_ST_Adv_Interrupt, WeaveTypes.DelayWeave))
                return Role.HeadGraze;

            if (Variant.CanCure(CustomComboPreset.MCH_Variant_Cure, MCH_VariantCure))
                return Variant.Cure;

            if (Variant.CanRampart(CustomComboPreset.MCH_Variant_Rampart))
                return Variant.Rampart;

            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();

            // 爆發前閘門：等資源時只放保命的內丹，其餘不出招（All.SavageBlade＝WC 的「這次不出招」）。
            if (PreBurstGateWaiting(win))
                return HoldFire();

            // 閘門放行後：壓血、等首領讀條、整備＋鑽頭推過門檻。鑽頭送出後不等傷害結算就照爆發走。
            switch (Dd180PushNow(win))
            {
                case Dd180PushStep.Filler:
                    return HoldSecondWindDue() ? Role.SecondWind : NextComboAction(actionID);
                case Dd180PushStep.Wait:
                    return HoldFire();
                case Dd180PushStep.Reassemble:
                    return Reassemble;
                case Dd180PushStep.Drill:
                    return Drill;
                case Dd180PushStep.Pushed:
                    win = win with { Phase = BossHpPhase.Burst };
                    phase = win.Phase;
                    burst = true;
                    break;
            }

            // 爆發中超荷／整備（配鑽頭）此刻要不要佔織入空檔；野火排在超荷前、砲塔讓它們先。
            bool hcDue = burst && IsEnabled(CustomComboPreset.MCH_ST_Adv_Hypercharge) && !IsOverheated &&
                         MchPolicy.BurstHyperchargeDue(phase, MCH_DD180_BurstOrderV2,
                             Heat >= 50 || HasStatusEffect(Buffs.Hypercharged), ActionReady(Hypercharge),
                             LevelChecked(Drill), ActionReady(Drill));
            bool reaDue = burst && IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && !IsOverheated &&
                          LevelChecked(Drill) && ActionReady(Reassemble) && !HasStatusEffect(Buffs.Reassembled) &&
                          GetCooldownRemainingTime(Drill) <= GCD;

            // All weaves
            if (CanWeave())
            {
                // 180 層首領：隕石前後該放的內丹排在所有能力技之前（過熱中也放）。
                if (IsEnabled(CustomComboPreset.MCH_ST_Adv_SecondWind) && Dd180SecondWindNow(Dd180SecondWindPlan()))
                    return Role.SecondWind;

                if (IsEnabled(CustomComboPreset.MCH_ST_Adv_QueenOverdrive) &&
                    RobotActive && !QueenOverdriveDeferredByBossWindow(win) && ActionReady(RookOverdrive) &&
                    GetTargetHPPercent() <= MCH_ST_QueenOverDrive)
                    return OriginalHook(RookOverdrive);

                // Wildfire
                if (IsEnabled(CustomComboPreset.MCH_ST_Adv_WildFire) &&
                    MchPolicy.GateOpen(phase, MCH_ST_Adv_Wildfire_SubOption == 0 || TargetIsBoss()) &&
                    CanApplyStatus(CurrentTarget, Debuffs.Wildfire) &&
                    MchPolicy.WildfireTiming(phase, JustUsed(Hypercharge), IsOverheated, hcDue) && ActionReady(Wildfire) &&
                    !HasStatusEffect(Buffs.Wildfire) &&
                    !HeldByBossWindow(win, MchPolicy.HoldSlot.Wildfire) &&
                    MchPolicy.GateOpen(phase, StHpAllows(MCH_ST_WildfireHPOption, MCH_ST_WildfireHPBossOption, TargetIsBossCheck)))
                    return Wildfire;

                if (burst && Dd180TacticianDue(win, hcDue || reaDue))
                    return Tactician;

                // 爆發中的砲塔也可織在高熱衝擊波之間（一般循環的砲塔只在非過熱時判斷）。
                if (burst && IsEnabled(CustomComboPreset.MCH_ST_Adv_TurretQueen) &&
                    MchPolicy.BurstQueenNow(ActionReady(RookAutoturret), RobotActive, Battery, hcDue || reaDue))
                    return OriginalHook(RookAutoturret);

                if (!IsOverheated)
                {
                    // BarrelStabilizer
                    if (IsEnabled(CustomComboPreset.MCH_ST_Adv_Stabilizer) &&
                        MchPolicy.GateOpen(phase, MCH_ST_Adv_BarrelStabiliser_SubOption == 0 || TargetIsBoss()) &&
                        ActionReady(BarrelStabilizer) && !HasStatusEffect(Buffs.FullMetalMachinist) &&
                        !HeldByBossWindow(win, MchPolicy.HoldSlot.BarrelStabilizer) &&
                        MchPolicy.GateOpen(phase, StHpAllows(MCH_ST_BarrelStabilizerHPOption, MCH_ST_BarrelStabilizerHPBossOption, TargetIsBossCheck)))
                        return BarrelStabilizer;

                    // 爆發時不看工具技與野火的對齊（含「野火剩 0～40 秒不開」）、也不看連擊快斷，只看選的爆發順序。
                    if (hcDue)
                        return Hypercharge;

                    // Hypercharge
                    if (!burst && IsEnabled(CustomComboPreset.MCH_ST_Adv_Hypercharge) &&
                        (Heat >= 50 || HasStatusEffect(Buffs.Hypercharged)) &&
                        !IsComboExpiring(6) && ActionReady(Hypercharge) &&
                        !HasStatusEffect(Buffs.Reassembled) &&
                        !HyperchargeHeldByBossWindow(win) &&
                        StHpAllows(MCH_ST_HyperchargeHPOption, MCH_ST_HyperchargeHPBossOption, TargetIsBossCheck))
                    {
                        // Ensures Hypercharge is double weaved with WF
                        if (LevelChecked(FullMetalField) && JustUsed(FullMetalField) &&
                            GetCooldownRemainingTime(Wildfire) < GCD ||
                            !LevelChecked(FullMetalField) && ActionReady(Wildfire) ||
                            !LevelChecked(Wildfire))
                            return Hypercharge;

                        // Only Hypercharge when tools are on cooldown
                        if (DrillCD && AnchorCD && SawCD &&
                            (!LevelChecked(Wildfire) ||
                             LevelChecked(Wildfire) &&
                             (GetCooldownRemainingTime(Wildfire) > 40 ||
                              IsOffCooldown(Wildfire) && !HasStatusEffect(Buffs.FullMetalMachinist) ||
                              MchPolicy.HyperchargeAtHeatCap(Heat, true, GetCooldownRemainingTime(Wildfire)) &&
                              !HasStatusEffect(Buffs.FullMetalMachinist))))
                            return Hypercharge;
                    }

                    // Queen
                    if (!burst && IsEnabled(CustomComboPreset.MCH_ST_Adv_TurretQueen) &&
                        !HeldByBossWindow(win, MchPolicy.HoldSlot.Queen) &&
                        UseQueen(HeldByBossWindow(win, MchPolicy.HoldSlot.Wildfire)) &&
                        StHpAllows(MCH_ST_QueenHPOption, MCH_ST_QueenHPBossOption, InBossEncounterCheck))
                        return OriginalHook(RookAutoturret);

                    // Reassemble
                    if (IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) &&
                        PoolAllows(Reassemble, MchPolicy.ChargePool(phase, MCH_ST_ReassemblePool)) &&
                        !ReassembleHeldByBossWindow(win) &&
                        Reassembled(win) &&
                        MchPolicy.GateOpen(phase,
                         StHpAllows(MCH_ST_ReassembleHPOption, MCH_ST_ReassembleHPBossOption, TargetIsBossCheck) &&
                         // 這裡的整備是為工具技而放：工具被血量門檻擋下時，整備會落到普通連擊上。
                         StHpAllows(MCH_ST_ToolsHPOption, MCH_ST_ToolsHPBossOption, TargetIsBossCheck)))
                        return Reassemble;

                    // Gauss Round and Ricochet outside HC；爆發時不等工具技，有層數就放；工具技窗以外，快溢出的那一招也放。
                    if (IsEnabled(CustomComboPreset.MCH_ST_Adv_GaussRicochet))
                    {
                        bool toolWindow = MchPolicy.GateOpen(phase,
                            JustUsed(OriginalHook(AirAnchor), 2f) ||
                            JustUsed(Chainsaw, 2f) ||
                            JustUsed(Drill, 2f) ||
                            JustUsed(Excavator, 2f));
                        int pool = MchPolicy.ChargePool(phase, MCH_ST_GaussRicoPool);

                        if (ActionReady(GaussRound) && GaussSplashSafe &&
                            (toolWindow || GaussNearCap(OriginalHook(GaussRound))) &&
                            !GaussHeldByBossWindow(win, OriginalHook(GaussRound)) &&
                            PoolAllows(OriginalHook(GaussRound), pool) &&
                            !JustUsed(OriginalHook(GaussRound), 2f))
                            return OriginalHook(GaussRound);

                        if (ActionReady(Ricochet) && RicochetSplashSafe &&
                            (toolWindow || GaussNearCap(OriginalHook(Ricochet))) &&
                            !GaussHeldByBossWindow(win, OriginalHook(Ricochet)) &&
                            PoolAllows(OriginalHook(Ricochet), pool) &&
                            !JustUsed(OriginalHook(Ricochet), 2f))
                            return OriginalHook(Ricochet);
                    }

                    // Healing
                    if (IsEnabled(CustomComboPreset.MCH_ST_Adv_SecondWind) &&
                        SecondWindDue(MCH_ST_SecondWindThreshold))
                        return Role.SecondWind;
                }


                // Gauss Round and Ricochet during HC
                if (IsEnabled(CustomComboPreset.MCH_ST_Adv_GaussRicochet) &&
                    JustUsed(OriginalHook(Heatblast), 1f) && HasNotWeaved)
                {
                    int pool = MchPolicy.ChargePool(phase, MCH_ST_GaussRicoPool);

                    if (ActionReady(GaussRound) && GaussSplashSafe &&
                        !GaussHeldByBossWindow(win, OriginalHook(GaussRound)) &&
                        PoolAllows(OriginalHook(GaussRound), pool) &&
                        (UseGaussRound || !LevelChecked(Ricochet)))
                        return OriginalHook(GaussRound);

                    if (ActionReady(Ricochet) && RicochetSplashSafe &&
                        !GaussHeldByBossWindow(win, OriginalHook(Ricochet)) &&
                        PoolAllows(OriginalHook(Ricochet), pool) &&
                        UseRicochet)
                        return OriginalHook(Ricochet);
                }
            }

            // Full Metal Field
            if (IsEnabled(CustomComboPreset.MCH_ST_Adv_Stabilizer_FullMetalField) &&
                MchPolicy.GateOpen(phase, MCH_ST_Adv_FullMetalMachinist_SubOption == 0 || TargetIsBoss()) &&
                HasStatusEffect(Buffs.FullMetalMachinist, out Status? fullMetal) &&
                !JustUsed(BarrelStabilizer) &&
                (fullMetal.RemainingTime <= 6 ||
                 GetCooldownRemainingTime(Wildfire) <= GCD ||
                 ActionReady(Wildfire)))
                return FullMetalField;

            // Heatblast
            if (IsEnabled(CustomComboPreset.MCH_ST_Adv_Heatblast) && OverheatGcdDue)
                return OriginalHook(Heatblast);

            //Tools
            if (MchPolicy.GateOpen(phase, StHpAllows(MCH_ST_ToolsHPOption, MCH_ST_ToolsHPBossOption, TargetIsBossCheck)) &&
                Tools(ref actionID, win))
                return actionID;

            // 1-2-3 Combo
            if (ComboTimer > 0)
            {
                if (ComboAction is SplitShot && LevelChecked(SlugShot))
                    return OriginalHook(SlugShot);

                if (IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[4] &&
                    MchPolicy.ReassembleForCleanShot(ComboAction is SlugShot, LevelChecked(Drill), LevelChecked(CleanShot)) &&
                    !HasStatusEffect(Buffs.Reassembled) && ActionReady(Reassemble) &&
                    !ReassembleHeldByBossWindow(win) &&
                    MchPolicy.GateOpen(phase, StHpAllows(MCH_ST_ReassembleHPOption, MCH_ST_ReassembleHPBossOption, TargetIsBossCheck)))
                    return Reassemble;

                if (ComboAction is SlugShot && LevelChecked(CleanShot))
                    return OriginalHook(CleanShot);
            }
            return actionID;
        }

        // 停手中 GCD 是空轉的，CanWeave 恆假，所以另外放行「GCD 已轉好」。
        private static bool HoldSecondWindDue() =>
            IsEnabled(CustomComboPreset.MCH_ST_Adv_SecondWind) && (CanWeave() || RemainingGCD <= 0f) &&
            SecondWindDue(MCH_ST_SecondWindThreshold);

        private static uint HoldFire() => HoldSecondWindDue() ? Role.SecondWind : All.SavageBlade;
    }

    internal class MCH_AoE_SimpleMode : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.MCH_AoE_SimpleMode;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (SpreadShot or Scattergun))
                return actionID;

            if (HasStatusEffect(Buffs.Flamethrower) || JustUsed(Flamethrower, GCD))
                return All.SavageBlade;

            // Interrupt
            if (Role.CanHeadGraze(CustomComboPreset.MCH_AoE_SimpleMode, WeaveTypes.DelayWeave))
                return Role.HeadGraze;

            if (Variant.CanCure(CustomComboPreset.MCH_Variant_Cure, MCH_VariantCure))
                return Variant.Cure;

            if (Variant.CanRampart(CustomComboPreset.MCH_Variant_Rampart))
                return Variant.Rampart;

            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();

            // All weaves
            if (CanWeave())
            {
                if (!IsOverheated)
                {
                    // BarrelStabilizer
                    if (ActionReady(BarrelStabilizer) &&
                        !HasStatusEffect(Buffs.FullMetalMachinist))
                        return BarrelStabilizer;

                    if (Battery is 100 && ActionReady(RookAutoturret) && !Gauge.IsRobotActive)
                        return OriginalHook(RookAutoturret);

                    // Hypercharge
                    if ((Heat >= 50 || HasStatusEffect(Buffs.Hypercharged)) && LevelChecked(Hypercharge) &&
                        LevelChecked(AutoCrossbow) &&
                        (LevelChecked(BioBlaster) && GetCooldownRemainingTime(BioBlaster) > 10 ||
                         !LevelChecked(BioBlaster)) &&
                        (LevelChecked(Flamethrower) && GetCooldownRemainingTime(Flamethrower) > 10 ||
                         !LevelChecked(Flamethrower)))
                        return Hypercharge;

                    if (ActionReady(Reassemble) &&
                        !HasStatusEffect(Buffs.Wildfire) &&
                        !HasStatusEffect(Buffs.Reassembled) &&
                        !JustUsed(Flamethrower, 10f) &&
                        (HasStatusEffect(Buffs.ExcavatorReady) && LevelChecked(Excavator) ||
                         GetCooldownRemainingTime(Chainsaw) < 1 && LevelChecked(Chainsaw) ||
                         GetCooldownRemainingTime(AirAnchor) < 1 && LevelChecked(AirAnchor) ||
                         LevelChecked(Scattergun)))
                        return Reassemble;

                    if (SecondWindDue(25))
                        return Role.SecondWind;
                }

                //AutoCrossbow, Gauss, Rico
                if ((JustUsed(OriginalHook(AutoCrossbow), 1f) ||
                     JustUsed(OriginalHook(Heatblast), 1f)) && HasNotWeaved)
                {
                    if (ActionReady(GaussRound) && GaussSplashSafe &&
                        (UseGaussRound || !LevelChecked(Ricochet)))
                        return OriginalHook(GaussRound);

                    if (ActionReady(Ricochet) && RicochetSplashSafe && UseRicochet)
                        return OriginalHook(Ricochet);
                }
            }

            if (!IsOverheated)
            {
                //Full Metal Field
                if (HasStatusEffect(Buffs.FullMetalMachinist) &&
                    LevelChecked(FullMetalField))
                    return FullMetalField;

                if (ActionReady(BioBlaster) &&
                    !HasStatusEffect(Debuffs.Bioblaster, CurrentTarget) &&
                    !IsOverheated && !HasStatusEffect(Buffs.Reassembled) &&
                    CanApplyStatus(CurrentTarget, Debuffs.Bioblaster))
                    return OriginalHook(BioBlaster);

                if (ActionReady(Flamethrower) && !IsMoving())
                    return OriginalHook(Flamethrower);

                if (LevelChecked(Excavator) && HasStatusEffect(Buffs.ExcavatorReady))
                    return Excavator;

                if (ActionReady(Chainsaw) && !HasStatusEffect(Buffs.ExcavatorReady))
                    return Chainsaw;

                if (LevelChecked(AirAnchor) && IsOffCooldown(AirAnchor))
                    return AirAnchor;
            }

            if (ActionReady(BlazingShot) && IsOverheated)
                return MchPolicy.AoeOverheatUsesAutoCrossbow(LevelChecked(AutoCrossbow), HasBattleTarget(),
                    LevelChecked(CheckMate), LevelChecked(CheckMate) ? NumberOfEnemiesInRange(AutoCrossbow, CurrentTarget) : 0, 5)
                    ? AutoCrossbow
                    : OriginalHook(Heatblast);

            return actionID;
        }
    }

    internal class MCH_AoE_AdvancedMode : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.MCH_AoE_AdvancedMode;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (SpreadShot or Scattergun))
                return actionID;

            bool reassembledScattergunAoE = IsEnabled(CustomComboPreset.MCH_AoE_Adv_Reassemble) &&
                                            MCH_AoE_Reassembled[0] && HasStatusEffect(Buffs.Reassembled);

            bool reassembledChainsawAoE =
                IsEnabled(CustomComboPreset.MCH_AoE_Adv_Reassemble) && MCH_AoE_Reassembled[2] && HasStatusEffect(Buffs.Reassembled) ||
                IsEnabled(CustomComboPreset.MCH_AoE_Adv_Reassemble) && !MCH_AoE_Reassembled[2] && !HasStatusEffect(Buffs.Reassembled) ||
                !HasStatusEffect(Buffs.Reassembled) && !PoolAllows(Reassemble, MCH_AoE_ReassemblePool) ||
                !IsEnabled(CustomComboPreset.MCH_AoE_Adv_Reassemble);

            bool reassembledExcavatorAoE =
                IsEnabled(CustomComboPreset.MCH_AoE_Adv_Reassemble) && MCH_AoE_Reassembled[3] && HasStatusEffect(Buffs.Reassembled) ||
                IsEnabled(CustomComboPreset.MCH_AoE_Adv_Reassemble) && !MCH_AoE_Reassembled[3] && !HasStatusEffect(Buffs.Reassembled) ||
                !HasStatusEffect(Buffs.Reassembled) && !PoolAllows(Reassemble, MCH_AoE_ReassemblePool) ||
                !IsEnabled(CustomComboPreset.MCH_AoE_Adv_Reassemble);

            bool reassembledAirAnchorAoE =
                IsEnabled(CustomComboPreset.MCH_AoE_Adv_Reassemble) && MCH_AoE_Reassembled[1] && HasStatusEffect(Buffs.Reassembled) ||
                IsEnabled(CustomComboPreset.MCH_AoE_Adv_Reassemble) && !MCH_AoE_Reassembled[1] && !HasStatusEffect(Buffs.Reassembled) ||
                !HasStatusEffect(Buffs.Reassembled) && !PoolAllows(Reassemble, MCH_AoE_ReassemblePool) ||
                !IsEnabled(CustomComboPreset.MCH_AoE_Adv_Reassemble);

            if (HasStatusEffect(Buffs.Flamethrower) || JustUsed(Flamethrower, GCD))
                return All.SavageBlade;

            // Interrupt
            if (Role.CanHeadGraze(CustomComboPreset.MCH_AoE_Adv_Interrupt, WeaveTypes.DelayWeave))
                return Role.HeadGraze;

            if (Variant.CanCure(CustomComboPreset.MCH_Variant_Cure, MCH_VariantCure))
                return Variant.Cure;

            if (Variant.CanRampart(CustomComboPreset.MCH_Variant_Rampart))
                return Variant.Rampart;

            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();

            // All weaves
            if (CanWeave())
            {
                if (!IsOverheated)
                {
                    if (IsEnabled(CustomComboPreset.MCH_AoE_Adv_QueenOverdrive) &&
                        Gauge.IsRobotActive && ActionReady(RookOverdrive) &&
                        GetTargetHPPercent() <= MCH_AoE_QueenOverDrive)
                        return OriginalHook(RookOverdrive);

                    // BarrelStabilizer
                    if (IsEnabled(CustomComboPreset.MCH_AoE_Adv_Stabilizer) &&
                        ActionReady(BarrelStabilizer) && !HasStatusEffect(Buffs.FullMetalMachinist))
                        return BarrelStabilizer;

                    if (IsEnabled(CustomComboPreset.MCH_AoE_Adv_Queen) &&
                        Battery >= MCH_AoE_TurretUsage &&
                        ActionReady(RookAutoturret) && !Gauge.IsRobotActive)
                        return OriginalHook(RookAutoturret);

                    // Hypercharge
                    if (IsEnabled(CustomComboPreset.MCH_AoE_Adv_Hypercharge) &&
                        (Heat >= 50 || HasStatusEffect(Buffs.Hypercharged)) && LevelChecked(Hypercharge) &&
                        LevelChecked(AutoCrossbow) &&
                        (LevelChecked(BioBlaster) && GetCooldownRemainingTime(BioBlaster) > 10 ||
                         !LevelChecked(BioBlaster) || IsNotEnabled(CustomComboPreset.MCH_AoE_Adv_Bioblaster)) &&
                        (LevelChecked(Flamethrower) && GetCooldownRemainingTime(Flamethrower) > 10 ||
                         !LevelChecked(Flamethrower) || IsNotEnabled(CustomComboPreset.MCH_AoE_Adv_FlameThrower)) &&
                        AoEHpAllows(MCH_AoE_HyperchargeHPThreshold))
                        return Hypercharge;

                    if (IsEnabled(CustomComboPreset.MCH_AoE_Adv_Reassemble) &&
                        ActionReady(Reassemble) && !HasStatusEffect(Buffs.Wildfire) &&
                        !HasStatusEffect(Buffs.Reassembled) && !JustUsed(Flamethrower, 10f) &&
                        PoolAllows(Reassemble, MCH_AoE_ReassemblePool) &&
                        (MCH_AoE_Reassembled[0] && LevelChecked(SpreadShot) ||
                         GetCooldownRemainingTime(AirAnchor) < 1 && MCH_AoE_Reassembled[1] && LevelChecked(AirAnchor) ||
                         GetCooldownRemainingTime(Chainsaw) < 1 && MCH_AoE_Reassembled[2] && LevelChecked(Chainsaw) ||
                         GetCooldownRemainingTime(OriginalHook(Chainsaw)) < 1 && MCH_AoE_Reassembled[3] &&
                         LevelChecked(Excavator)) &&
                        AoEHpAllows(MCH_AoE_ReassembleHPThreshold))
                        return Reassemble;

                    //gauss and ricochet outside HC
                    if (IsEnabled(CustomComboPreset.MCH_AoE_Adv_GaussRicochet) &&
                        Config.MCH_AoE_GaussOptions[0])
                    {
                        if (ActionReady(GaussRound) && GaussSplashSafe &&
                            !JustUsed(OriginalHook(GaussRound), 2.5f))
                            return OriginalHook(GaussRound);

                        if (ActionReady(Ricochet) && RicochetSplashSafe &&
                            !JustUsed(OriginalHook(Ricochet), 2.5f))
                            return OriginalHook(Ricochet);
                    }

                    if (IsEnabled(CustomComboPreset.MCH_AoE_Adv_SecondWind) &&
                        SecondWindDue(MCH_AoE_SecondWindThreshold))
                        return Role.SecondWind;
                }

                //AutoCrossbow, Gauss, Rico
                if (IsEnabled(CustomComboPreset.MCH_AoE_Adv_GaussRicochet) &&
                    Config.MCH_AoE_GaussOptions[1] &&
                    (JustUsed(OriginalHook(AutoCrossbow), 1f) ||
                     JustUsed(OriginalHook(Heatblast), 1f)) && HasNotWeaved)
                {
                    if (ActionReady(GaussRound) && GaussSplashSafe &&
                        (UseGaussRound || !LevelChecked(Ricochet)))
                        return OriginalHook(GaussRound);

                    if (ActionReady(Ricochet) && RicochetSplashSafe && UseRicochet)
                        return OriginalHook(Ricochet);
                }
            }

            if (!IsOverheated)
            {
                //Full Metal Field
                if (IsEnabled(CustomComboPreset.MCH_AoE_Adv_Stabilizer_FullMetalField) &&
                    HasStatusEffect(Buffs.FullMetalMachinist) && LevelChecked(FullMetalField))
                    return FullMetalField;

                if (IsEnabled(CustomComboPreset.MCH_AoE_Adv_Bioblaster) &&
                    ActionReady(BioBlaster) && !HasStatusEffect(Debuffs.Bioblaster, CurrentTarget) &&
                    !IsOverheated && !HasStatusEffect(Buffs.Reassembled) &&
                    CanApplyStatus(CurrentTarget, Debuffs.Bioblaster))
                    return OriginalHook(BioBlaster);

                if (IsEnabled(CustomComboPreset.MCH_AoE_Adv_FlameThrower) &&
                    ActionReady(Flamethrower) && !IsMoving() &&
                    AoEHpAllows(MCH_AoE_FlamethrowerHPOption))
                    return OriginalHook(Flamethrower);

                if (IsEnabled(CustomComboPreset.MCH_AoE_Adv_Excavator) &&
                    reassembledExcavatorAoE &&
                    LevelChecked(Excavator) && HasStatusEffect(Buffs.ExcavatorReady))
                    return Excavator;

                if (IsEnabled(CustomComboPreset.MCH_AoE_Adv_Chainsaw) &&
                    reassembledChainsawAoE &&
                    ActionReady(Chainsaw) && !HasStatusEffect(Buffs.ExcavatorReady))
                    return Chainsaw;

                if (IsEnabled(CustomComboPreset.MCH_AoE_Adv_AirAnchor) &&
                    reassembledAirAnchorAoE &&
                    LevelChecked(AirAnchor) && IsOffCooldown(AirAnchor))
                    return AirAnchor;

                // 毒化衝擊在上面先放；它在冷卻或對象已帶毒時才輪到鑽頭（94 級起兩者共用層數）。
                if (MCH_AoE_DrillHotShot && ActionReady(Drill))
                    return Drill;

                if (MCH_AoE_DrillHotShot && !LevelChecked(AirAnchor) && ActionReady(HotShot))
                    return HotShot;

                // 82 級前霰彈槍還沒學會；回傳它＝範圍鎖住、單體也不跑，整備時間內整個循環停住。
                if (reassembledScattergunAoE)
                    return OriginalHook(SpreadShot);
            }

            if (ActionReady(BlazingShot) && IsOverheated)
                return MchPolicy.AoeOverheatUsesAutoCrossbow(LevelChecked(AutoCrossbow), HasBattleTarget(),
                    LevelChecked(CheckMate), LevelChecked(CheckMate) ? NumberOfEnemiesInRange(AutoCrossbow, CurrentTarget) : 0,
                    MCH_AoE_AutoCrossbowTargets)
                    ? AutoCrossbow
                    : OriginalHook(Heatblast);

            return actionID;
        }
    }

    internal class MCH_HeatblastGaussRicochet : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.MCH_Heatblast;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (Heatblast or BlazingShot))
                return actionID;

            if (IsEnabled(CustomComboPreset.MCH_Heatblast_AutoBarrel) &&
                ActionReady(BarrelStabilizer) && !IsOverheated &&
                !HasStatusEffect(Buffs.FullMetalMachinist))
                return BarrelStabilizer;

            if (IsEnabled(CustomComboPreset.MCH_Heatblast_Wildfire) &&
                ActionReady(Wildfire) && JustUsed(Hypercharge) &&
                !HasStatusEffect(Buffs.Wildfire) &&
                CanApplyStatus(CurrentTarget, Debuffs.Wildfire))
                return Wildfire;

            if (!IsOverheated && LevelChecked(Hypercharge) &&
                (Heat >= 50 || HasStatusEffect(Buffs.Hypercharged)))
                return Hypercharge;

            if (IsEnabled(CustomComboPreset.MCH_Heatblast_GaussRound) &&
                CanWeave() &&
                JustUsed(OriginalHook(Heatblast), 1f) &&
                HasNotWeaved)
            {
                if (ActionReady(GaussRound) &&
                    (UseGaussRound || !LevelChecked(Ricochet)))
                    return OriginalHook(GaussRound);

                if (ActionReady(Ricochet) && UseRicochet)
                    return OriginalHook(Ricochet);
            }

            if (IsOverheated && LevelChecked(OriginalHook(Heatblast)))
                return OriginalHook(Heatblast);

            return actionID;
        }
    }

    internal class MCH_AutoCrossbowGaussRicochet : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.MCH_AutoCrossbow;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not AutoCrossbow)
                return actionID;

            if (IsEnabled(CustomComboPreset.MCH_AutoCrossbow_AutoBarrel) &&
                ActionReady(BarrelStabilizer) && !IsOverheated &&
                !HasStatusEffect(Buffs.FullMetalMachinist))
                return BarrelStabilizer;

            if (!IsOverheated && LevelChecked(Hypercharge) &&
                (Heat >= 50 || HasStatusEffect(Buffs.Hypercharged)))
                return Hypercharge;

            if (IsEnabled(CustomComboPreset.MCH_AutoCrossbow_GaussRound) &&
                CanWeave() && JustUsed(OriginalHook(AutoCrossbow), 1f) && HasNotWeaved)
            {
                if (ActionReady(GaussRound) &&
                    UseGaussRound || !LevelChecked(Ricochet))
                    return OriginalHook(GaussRound);

                if (ActionReady(Ricochet) && UseRicochet)
                    return OriginalHook(Ricochet);
            }

            if (IsOverheated && ActionReady(AutoCrossbow))
                return OriginalHook(AutoCrossbow);

            return actionID;
        }
    }

    internal class MCH_GaussRoundRicochet : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.MCH_GaussRoundRicochet;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (GaussRound or Ricochet or CheckMate or DoubleCheck))
                return actionID;

            if (ActionReady(GaussRound) &&
                (UseGaussRound || !LevelChecked(Ricochet)))
                return OriginalHook(GaussRound);

            if (ActionReady(Ricochet) && UseRicochet)
                return OriginalHook(Ricochet);

            return actionID;
        }
    }

    internal class MCH_Overdrive : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.MCH_Overdrive;

        protected override uint Invoke(uint actionID) =>
            actionID is RookAutoturret or AutomatonQueen && RobotActive
                ? OriginalHook(QueenOverdrive)
                : actionID;
    }

    internal class MCH_HotShotDrillChainsawExcavator : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.MCH_HotShotDrillChainsawExcavator;

        protected override uint Invoke(uint actionID) =>
            actionID is not (Drill or HotShot or AirAnchor or Chainsaw)
                ? actionID
                : LevelChecked(Excavator) && HasStatusEffect(Buffs.ExcavatorReady)
                    ? CalcBestAction(actionID, Excavator, Chainsaw, AirAnchor, Drill)
                    : LevelChecked(Chainsaw)
                        ? CalcBestAction(actionID, Chainsaw, AirAnchor, Drill)
                        : LevelChecked(AirAnchor)
                            ? CalcBestAction(actionID, AirAnchor, Drill)
                            : LevelChecked(Drill)
                                ? CalcBestAction(actionID, Drill, HotShot)
                                : !LevelChecked(Drill)
                                    ? HotShot
                                    : actionID;
    }

    internal class MCH_DismantleTactician : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.MCH_DismantleTactician;

        protected override uint Invoke(uint actionID) =>
            actionID is Dismantle &&
            (IsOnCooldown(Dismantle) || !LevelChecked(Dismantle) || !HasBattleTarget()) &&
            ActionReady(Tactician) && !HasStatusEffect(Buffs.Tactician)
                ? Tactician
                : actionID;
    }

    internal class MCH_DismantleProtection : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.MCH_DismantleProtection;

        protected override uint Invoke(uint actionID) =>
            actionID is Dismantle && HasStatusEffect(Debuffs.Dismantled, CurrentTarget, true) && IsOffCooldown(Dismantle)
                ? All.SavageBlade
                : actionID;
    }
}
