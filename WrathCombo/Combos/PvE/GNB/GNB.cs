#region Dependencies
using System.Linq;
using ECommons.Logging;
using WrathCombo.Core;
using WrathCombo.CustomComboNS;
using WrathCombo.Data;
using WrathCombo.Extensions;

#endregion

namespace WrathCombo.Combos.PvE;

internal partial class GNB : Tank
{
    #region Simple Mode - Single Target
    internal class GNB_ST_Simple : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.GNB_ST_Simple;
        protected override uint Invoke(uint actionID)
        {
            if (actionID != KeenEdge)
                return actionID;
            var burst = BurstCtx(OptionalTarget);
            var hold = BurstHold(simple: true);

            #region Non-Rotation
            #region Stuns
            if (Role.CanInterject())
                return Role.Interject;
            if (Role.CanLowBlow()
                && !JustUsed(Role.Interject)
                && RoleActions.Tank.StunBossGuardPasses())
                return Role.LowBlow;
            #endregion

            if (ShouldUseOther)
                return OtherAction;
            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();


            #region Mitigations
            if (Config.GNB_ST_MitsOptions != 1)
            {
                if (InCombat() && !MitUsed)
                {
                    if (ActionReady(Superbolide) && HPP < 30)
                        return Superbolide;
                    if (TankbusterForecast.PreMitigationDue() && ActionReady(OriginalHook(HeartOfStone)))
                        return TankbusterForecast.Use(OriginalHook(HeartOfStone));
                    // 其餘減傷等能力技窗，不把 GCD 往後推
                    if (CanWeave())
                    {
                        if (IsPlayerTargeted())
                        {
                            if (ActionReady(OriginalHook(Nebula)) && HPP < 60)
                                return OriginalHook(Nebula);
                            if (ActionReady(Role.Rampart) && HPP < 80)
                                return Role.Rampart;
                            if (RoleActions.Tank.CanReprisalBossAware(90, out var reprisalPartyBoss) &&
                                RoleActions.Tank.ReprisalTimingAllows(reprisalPartyBoss))
                                return Role.Reprisal;
                        }
                        if (ActionReady(Camouflage) && HPP < 70)
                            return Camouflage;
                        if (ActionReady(OriginalHook(HeartOfStone)) && HPP < 90)
                            return OriginalHook(HeartOfStone);
                        if (ActionReady(Aurora) && !(HasStatusEffect(Buffs.Aurora) || HasStatusEffect(Buffs.Aurora, CurrentTarget, true)) && HPP < 85)
                            return Aurora;
                    }
                }
            }
            #endregion

            #endregion

            #region Rotation
            //Priority hack for increasing Continuation priority when inside late weave window
            if (CanDelayedWeave())
            {
                if (ShouldUseContinuation)
                    return OriginalHook(Continuation);
            }
            if (ShouldUseLightningShot)
                return LightningShot;
            if (BloodfestFor(burst, hold))
                return Bloodfest;
            if (NoMercyFor(burst, hold) &&
                GnbPolicy.SimpleNoMercyOk(GetTargetDistance(), InBossEncounter(), GetTargetHPPercent(),
                    BurstJobKit.HpCutoffOrZero(burst, Config.GNB_ST_Simple_NMTrashFloor)))
                return NoMercy;
            if (JustUsed(BurstStrike, 5f) && LevelChecked(Hypervelocity) && HasStatusEffect(Buffs.ReadyToBlast))
            {
                if (NMcd is > 1.5f || //hold if No Mercy is imminent
                    CanDelayedWeave(0.6f, 0f)) //send asap if about to lose due to GCD
                    return Hypervelocity;
            }
            //with SKS, we want Zone first because it can drift really bad while Bow usually remains static
            //without SKS, we don't really care since both usually remain static
            if (SlowGNB ? BowShockFor(burst, hold) : ZoneFor(burst, hold))
                return SlowGNB ? BowShock : OriginalHook(DangerZone);
            if (SlowGNB ? ZoneFor(burst, hold) : BowShockFor(burst, hold))
                return SlowGNB ? OriginalHook(DangerZone) : BowShock;
            if (ShouldUseContinuation &&
                (CanWeave() || //normal
                CanDelayedWeave(0.6f, 0f))) //send asap if about to lose due to GCD
                return OriginalHook(Continuation);
            if (LevelChecked(DoubleDown) && JustUsed(NoMercy, 5f) && GunStep == 0 && ComboAction is BrutalShell && Ammo == 1)
                return SolidBarrel;
            if (GnashingFangFor(burst, hold))
                return GnashingFang;
            if (DoubleDownFor(burst, hold))
                return DoubleDown;
            if (ShouldUseSonicBreak)
                return SonicBreak;
            if (ShouldUseReignOfBeasts)
                return ReignOfBeasts;
            if (BurstStrikeFor(burst, hold) ||
                LevelChecked(DoubleDown) &&
                NMcd < 1 && Ammo == 3 && !InOdd)
                return BurstStrike;
            if (GunStep is 1 or 2)
                return OriginalHook(GnashingFang);
            if (GunStep is 3 or 4)
                return OriginalHook(ReignOfBeasts);
            if (ComboTimer > 0)
            {
                if (LevelChecked(BrutalShell) && ComboAction == KeenEdge)
                    return BrutalShell;
                if (LevelChecked(SolidBarrel) && ComboAction == BrutalShell)
                {
                    if (Ammo == MaxCartridges() && LevelChecked(BurstStrike))
                        return BurstStrike;
                    return SolidBarrel;
                }
            }
            return STCombo;
            #endregion
        }
    }

    #endregion

    #region Advanced Mode - Single Target
    internal class GNB_ST_Advanced : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.GNB_ST_Advanced;
        protected override uint Invoke(uint actionID)
        {
            if (actionID != KeenEdge)
                return actionID;
            var burst = BurstCtx(OptionalTarget);
            var hold = BurstHold(simple: false);

            #region Non-Rotation
            #region Stuns
            if (IsEnabled(CustomComboPreset.GNB_ST_Interrupt) && Role.CanInterject())
                return Role.Interject;
            if (IsEnabled(CustomComboPreset.GNB_ST_Stun)
                && Role.CanLowBlow()
                && !JustUsed(Role.Interject)
                && RoleActions.Tank.StunBossGuardPasses())
                return Role.LowBlow;
            #endregion

            if (ShouldUseOther)
                return OtherAction;
            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();

            #region Mitigations
            if (IsEnabled(CustomComboPreset.GNB_ST_Mitigation) && InCombat() && !MitUsed)
            {
                if (IsEnabled(CustomComboPreset.GNB_ST_Superbolide) && ActionReady(Superbolide) && HPP < Config.GNB_ST_Superbolide_Health &&
                    (Config.GNB_ST_Superbolide_SubOption == 0 || TargetIsBoss() && Config.GNB_ST_Superbolide_SubOption == 1))
                    return Superbolide;
                if (IsEnabled(CustomComboPreset.GNB_ST_Corundum) && TankbusterForecast.PreMitigationDue() &&
                    ActionReady(OriginalHook(HeartOfStone)))
                    return TankbusterForecast.Use(OriginalHook(HeartOfStone));
                // 其餘減傷等能力技窗，不把 GCD 往後推
                if (CanWeave())
                {
                    if (IsPlayerTargeted())
                    {
                        if (IsEnabled(CustomComboPreset.GNB_ST_Nebula) && ActionReady(OriginalHook(Nebula)) && HPP < Config.GNB_ST_Nebula_Health &&
                            (Config.GNB_ST_Nebula_SubOption == 0 || TargetIsBoss() && Config.GNB_ST_Nebula_SubOption == 1))
                            return OriginalHook(Nebula);
                        if (IsEnabled(CustomComboPreset.GNB_ST_Rampart) && Role.CanRampart(Config.GNB_ST_Rampart_Health) &&
                            (Config.GNB_ST_Rampart_SubOption == 0 || TargetIsBoss() && Config.GNB_ST_Rampart_SubOption == 1))
                            return Role.Rampart;
                        if (IsEnabled(CustomComboPreset.GNB_ST_Reprisal) &&
                            RoleActions.Tank.CanReprisalBossAware(GnbPolicy.ReprisalHealth(Config.GNB_ST_Reprisal_Health), out var reprisalPartyBoss) &&
                            (Config.GNB_ST_Reprisal_SubOption == 0 || TargetIsBoss() && Config.GNB_ST_Reprisal_SubOption == 1) &&
                            RoleActions.Tank.ReprisalTimingAllows(reprisalPartyBoss))
                            return Role.Reprisal;
                        if (IsEnabled(CustomComboPreset.GNB_ST_ArmsLength) &&
                            HPP < GnbPolicy.ArmsLengthHealth(Config.GNB_ST_ArmsLength_Health) &&
                            Role.CanArmsLength())
                            return Role.ArmsLength;
                    }
                    if (IsEnabled(CustomComboPreset.GNB_ST_Camouflage) && ActionReady(Camouflage) && HPP < Config.GNB_ST_Camouflage_Health &&
                        (Config.GNB_ST_Camouflage_SubOption == 0 || TargetIsBoss() && Config.GNB_ST_Camouflage_SubOption == 1))
                        return Camouflage;
                    if (IsEnabled(CustomComboPreset.GNB_ST_Corundum) && ActionReady(OriginalHook(HeartOfStone)) && HPP < Config.GNB_ST_Corundum_Health &&
                        (Config.GNB_ST_Corundum_SubOption == 0 || TargetIsBoss() && Config.GNB_ST_Corundum_SubOption == 1))
                        return OriginalHook(HeartOfStone);
                    if (IsEnabled(CustomComboPreset.GNB_ST_Aurora) && ActionReady(Aurora) && !(HasStatusEffect(Buffs.Aurora) || HasStatusEffect(Buffs.Aurora, CurrentTarget, true)) && PoolAllows(Aurora, Config.GNB_ST_Aurora_Charges) && HPP < Config.GNB_ST_Aurora_Health &&
                        (Config.GNB_ST_Aurora_SubOption == 0 || TargetIsBoss() && Config.GNB_ST_Aurora_SubOption == 1))
                        return Aurora;
                }
            }

            #endregion

            #endregion

            #region Rotation
            if (IsEnabled(CustomComboPreset.GNB_ST_Opener) &&
                Opener().FullOpener(ref actionID))
                return actionID;
            
            //Priority hack for ensuring Continuation is used on late weave at the very latest
            if (CanDelayedWeave())
            {
                if (IsEnabled(CustomComboPreset.GNB_ST_Continuation) &&
                    ShouldUseContinuation)
                    return OriginalHook(Continuation);
            }
            if (IsEnabled(CustomComboPreset.GNB_ST_RangedUptime) && ShouldUseLightningShot)
                return LightningShot;
            if (IsEnabled(CustomComboPreset.GNB_ST_Advanced))
            {
                if (IsEnabled(CustomComboPreset.GNB_ST_Bloodfest) && BloodfestFor(burst, hold))
                    return Bloodfest;
                if (IsEnabled(CustomComboPreset.GNB_ST_NoMercy) && NoMercyFor(burst, hold) &&
                    GnbPolicy.AdvancedNoMercyHpOk(Config.GNB_ST_NoMercy_SubOption, InBossEncounter(), GetTargetHPPercent(),
                        BurstJobKit.HpCutoffOrZero(burst, STStopNM)) &&
                    GnbPolicy.AdvancedNoMercyRangeOk(Config.GNB_ST_NoMercy_RangeCheck, GetTargetDistance()))
                    return NoMercy;
                if (IsEnabled(CustomComboPreset.GNB_ST_Continuation) && IsEnabled(CustomComboPreset.GNB_ST_NoMercy) &&
                    JustUsed(BurstStrike, 5f) && LevelChecked(Hypervelocity) && HasStatusEffect(Buffs.ReadyToBlast))
                {
                    if (NMcd is > 1.5f || //hold if No Mercy is imminent
                        CanDelayedWeave(0.6f, 0f)) //send asap if about to lose due to GCD
                        return Hypervelocity;
                }
            }
            if (IsEnabled(CustomComboPreset.GNB_ST_Scuffed) &&
                LevelChecked(DoubleDown) && JustUsed(NoMercy, 5f) && GunStep == 0 && ComboAction is BrutalShell && Ammo == 1)
                return SolidBarrel;
            if (IsEnabled(CustomComboPreset.GNB_ST_Advanced))
            {
                //with SKS, we want Zone first because it can drift really bad while Bow usually remains static
                //without SKS, we don't really care since both usually remain static
                if (SlowGNB ? IsEnabled(CustomComboPreset.GNB_ST_BowShock) && BowShockFor(burst, hold) : IsEnabled(CustomComboPreset.GNB_ST_Zone) && ZoneFor(burst, hold))
                    return SlowGNB ? BowShock : OriginalHook(DangerZone);
                if (SlowGNB ? IsEnabled(CustomComboPreset.GNB_ST_Zone) && ZoneFor(burst, hold) : IsEnabled(CustomComboPreset.GNB_ST_BowShock) && BowShockFor(burst, hold))
                    return SlowGNB ? OriginalHook(DangerZone) : BowShock;
                if (IsEnabled(CustomComboPreset.GNB_ST_Continuation) && ShouldUseContinuation &&
                    (CanWeave() || //normal
                    CanDelayedWeave(0.6f, 0f))) //send asap if about to lose due to GCD
                    return OriginalHook(Continuation);
                if (IsEnabled(CustomComboPreset.GNB_ST_GnashingFang) && GnashingFangFor(burst, hold))
                    return GnashingFang;
                if (IsEnabled(CustomComboPreset.GNB_ST_DoubleDown) && DoubleDownFor(burst, hold))
                    return DoubleDown;
                if (IsEnabled(CustomComboPreset.GNB_ST_SonicBreak) && ShouldUseSonicBreak)
                    return SonicBreak;
                if (IsEnabled(CustomComboPreset.GNB_ST_Reign) && ShouldUseReignOfBeasts)
                    return OriginalHook(ReignOfBeasts);
                if (IsEnabled(CustomComboPreset.GNB_ST_BurstStrike))
                {
                    if (BurstStrikeFor(burst, hold) ||
                        IsEnabled(CustomComboPreset.GNB_ST_NoMercy) &&
                        LevelChecked(DoubleDown) && NMcd < 1 && Ammo == 3 && !InOdd)
                        return BurstStrike;
                }
            }
            if (IsEnabled(CustomComboPreset.GNB_ST_GnashingFang) && GunStep is 1 or 2)
                return OriginalHook(GnashingFang);
            if (IsEnabled(CustomComboPreset.GNB_ST_Reign) && GunStep is 3 or 4)
                return OriginalHook(ReignOfBeasts);
            return STCombo;
            #endregion
        }
    }
    #endregion

    #region Simple Mode - AoE
    internal class GNB_AoE_Simple : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.GNB_AoE_Simple;
        protected override uint Invoke(uint actionID)
        {
            if (actionID != DemonSlice)
                return actionID;
            var burst = BurstCtx(OptionalTarget);
            var hold = BurstHold(simple: true);

            #region Non-Rotation
            if (Role.CanInterject())
                return Role.Interject;
            if (Role.CanLowBlow() && !JustUsed(Role.Interject) &&
                CanWeave() && RoleActions.Tank.StunBossGuardPasses())
                return Role.LowBlow;
            if (ShouldUseOther)
                return OtherAction;
            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();

            #region Mitigations
            if (Config.GNB_AoE_MitsOptions != 1)
            {
                if (InCombat() && !MitUsed)
                {
                    if (ActionReady(Superbolide) && HPP < 30)
                        return Superbolide;
                    if (TankbusterForecast.PreMitigationDue() && ActionReady(OriginalHook(HeartOfStone)))
                        return TankbusterForecast.Use(OriginalHook(HeartOfStone));
                    // 其餘減傷等能力技窗，不把 GCD 往後推
                    if (CanWeave())
                    {
                        if (IsPlayerTargeted())
                        {
                            if (ActionReady(OriginalHook(Nebula)) && HPP < 60)
                                return OriginalHook(Nebula);
                            if (Role.CanRampart(80))
                                return Role.Rampart;
                            if (RoleActions.Tank.CanReprisalBossAware(90, out var reprisalPartyBoss, checkTargetForDebuff: false) &&
                                RoleActions.Tank.ReprisalTimingAllows(reprisalPartyBoss))
                                return Role.Reprisal;
                        }
                        if (ActionReady(Camouflage) && HPP < 70)
                            return Camouflage;
                        if (ActionReady(OriginalHook(HeartOfStone)) && HPP < 90)
                            return OriginalHook(HeartOfStone);
                        if (ActionReady(Aurora) && !(HasStatusEffect(Buffs.Aurora) || HasStatusEffect(Buffs.Aurora, CurrentTarget, true)) && HPP < 85)
                            return Aurora;
                    }
                }
            }
            #endregion

            #endregion

            #region Rotation
            if (InCombat())
            {
                if (CanWeave())
                {
                    if (ActionReady(NoMercy) && GetTargetHPPercent() > BurstJobKit.HpCutoffOrZero(burst, 10) &&
                        !BurstHeld(burst, hold, GnbBurstPolicy.Slot.NoMercy))
                        return NoMercy;
                    if (LevelChecked(FatedBrand) && HasStatusEffect(Buffs.ReadyToRaze))
                        return FatedBrand;
                    if (ShouldUseContinuation)
                        return OriginalHook(Continuation);
                }
                if (BowShockFor(burst, hold))
                    return BowShock;
                if (ZoneFor(burst, hold))
                    return OriginalHook(DangerZone);
                if (BloodfestFor(burst, hold))
                    return Bloodfest;
                if (CanSB && HasNM && !HasStatusEffect(Buffs.ReadyToRaze))
                    return SonicBreak;
                if (CanDD && InNoMercyFor(burst, hold, GnbBurstPolicy.Slot.DoubleDown))
                    return DoubleDown;
                if (CanGF && InNoMercyFor(burst, hold, GnbBurstPolicy.Slot.GnashingFang) &&
                    GnbPolicy.AoEGnashingFangTargets(NumberOfEnemiesInRange(DemonSlice, null)))
                    return GnashingFang;
                if (GunStep is 1 or 2)
                    return OriginalHook(GnashingFang);
                if (CanReign || GunStep is 3 or 4)
                    return OriginalHook(ReignOfBeasts);
                if (CanBS && GnbPolicy.AoESpendCartridge(LevelChecked(FatedCircle), LevelChecked(Bloodfest),
                        InNoMercyFor(burst, hold, GnbBurstPolicy.Slot.Cartridges) && (IsOnCooldown(DoubleDown) || !LevelChecked(DoubleDown)) && GunStep == 0,
                        BFcd, ComboAction == DemonSlice && Ammo == MaxCartridges()) &&
                    !BurstHeld(burst, hold, GnbBurstPolicy.Slot.Cartridges))
                    return LevelChecked(FatedCircle) ? FatedCircle : BurstStrike;
            }
            return AOECombo;
            #endregion
        }
    }
    #endregion

    #region Advanced Mode - AoE
    internal class GNB_AoE_Advanced : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.GNB_AoE_Advanced;
        protected override uint Invoke(uint actionID)
        {
            if (actionID != DemonSlice)
                return actionID;
            var burst = BurstCtx(OptionalTarget);
            var hold = BurstHold(simple: false);

            #region Non-Rotation

            if (IsEnabled(CustomComboPreset.GNB_AoE_Interrupt) && Role.CanInterject())
                return Role.Interject;
            if (IsEnabled(CustomComboPreset.GNB_AoE_Stun) && Role.CanLowBlow() && !JustUsed(Role.Interject) &&
                CanWeave() && RoleActions.Tank.StunBossGuardPasses())
                return Role.LowBlow;
            if (ShouldUseOther)
                return OtherAction;
            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();

            #region Mitigations
            if (IsEnabled(CustomComboPreset.GNB_AoE_Mitigation) && InCombat() && !MitUsed)
            {
                if (IsEnabled(CustomComboPreset.GNB_AoE_Superbolide) && ActionReady(Superbolide) && HPP < Config.GNB_AoE_Superbolide_Health &&
                    (Config.GNB_AoE_Superbolide_SubOption == 0 || TargetIsBoss() && Config.GNB_AoE_Superbolide_SubOption == 1))
                    return Superbolide;
                if (IsEnabled(CustomComboPreset.GNB_AoE_Corundum) && TankbusterForecast.PreMitigationDue() &&
                    ActionReady(OriginalHook(HeartOfStone)))
                    return TankbusterForecast.Use(OriginalHook(HeartOfStone));
                // 其餘減傷等能力技窗，不把 GCD 往後推
                if (CanWeave())
                {
                    if (IsPlayerTargeted())
                    {
                        if (IsEnabled(CustomComboPreset.GNB_AoE_Nebula) && ActionReady(OriginalHook(Nebula)) && HPP < Config.GNB_AoE_Nebula_Health &&
                            (Config.GNB_AoE_Nebula_SubOption == 0 || TargetIsBoss() && Config.GNB_AoE_Nebula_SubOption == 1))
                            return OriginalHook(Nebula);
                        if (IsEnabled(CustomComboPreset.GNB_AoE_Rampart) && Role.CanRampart(Config.GNB_AoE_Rampart_Health) &&
                            GnbPolicy.BossOnlyOptionAllows(Config.GNB_AoE_Rampart_SubOption, TargetIsBoss()))
                            return Role.Rampart;
                        if (IsEnabled(CustomComboPreset.GNB_AoE_Reprisal) &&
                            RoleActions.Tank.CanReprisalBossAware(GnbPolicy.ReprisalHealth(Config.GNB_AoE_Reprisal_Health), out var reprisalPartyBoss, checkTargetForDebuff: false) &&
                            (Config.GNB_AoE_Reprisal_SubOption == 0 || TargetIsBoss() && Config.GNB_AoE_Reprisal_SubOption == 1) &&
                            RoleActions.Tank.ReprisalTimingAllows(reprisalPartyBoss))
                            return Role.Reprisal;
                        if (IsEnabled(CustomComboPreset.GNB_AoE_ArmsLength) &&
                            HPP < GnbPolicy.ArmsLengthHealth(Config.GNB_AoE_ArmsLength_Health) &&
                            Role.CanArmsLength())
                            return Role.ArmsLength;
                    }

                    if (IsEnabled(CustomComboPreset.GNB_AoE_Camouflage) && ActionReady(Camouflage) && HPP < Config.GNB_AoE_Camouflage_Health &&
                        (Config.GNB_AoE_Camouflage_SubOption == 0 || TargetIsBoss() && Config.GNB_AoE_Camouflage_SubOption == 1))
                        return Camouflage;
                    if (IsEnabled(CustomComboPreset.GNB_AoE_Corundum) && ActionReady(OriginalHook(HeartOfStone)) && HPP < Config.GNB_AoE_Corundum_Health &&
                        (Config.GNB_AoE_Corundum_SubOption == 0 || TargetIsBoss() && Config.GNB_AoE_Corundum_SubOption == 1))
                        return OriginalHook(HeartOfStone);
                    if (IsEnabled(CustomComboPreset.GNB_AoE_Aurora) && ActionReady(Aurora) && PoolAllows(Aurora, Config.GNB_AoE_Aurora_Charges) &&
                        !(HasStatusEffect(Buffs.Aurora) || HasStatusEffect(Buffs.Aurora, CurrentTarget, true)) && HPP < Config.GNB_AoE_Aurora_Health &&
                        (Config.GNB_AoE_Aurora_SubOption == 0 || TargetIsBoss() && Config.GNB_AoE_Aurora_SubOption == 1))
                        return Aurora;
                }
            }

            #endregion

            #endregion

            #region Rotation
            if (InCombat())
            {
                if (CanWeave())
                {
                    if (IsEnabled(CustomComboPreset.GNB_AoE_NoMercy) &&
                        (Config.GNB_AoE_NoMercy_Immediate
                            ? GnbPolicy.AoENoMercyReadyNow(ActionReady(NoMercy), BurstHeld(burst, hold, GnbBurstPolicy.Slot.NoMercy))
                            : NoMercyFor(burst, hold)) &&
                        GetTargetHPPercent() > BurstJobKit.HpCutoffOrZero(burst, AoEStopNM))
                        return NoMercy;
                    if (IsEnabled(CustomComboPreset.GNB_AoE_BowShock) && BowShockFor(burst, hold))
                        return BowShock;
                    if (IsEnabled(CustomComboPreset.GNB_AoE_Zone) && ZoneFor(burst, hold))
                        return OriginalHook(DangerZone);
                    if (IsEnabled(CustomComboPreset.GNB_AoE_Bloodfest) && BloodfestFor(burst, hold))
                        return Bloodfest;
                    if (LevelChecked(FatedBrand) && HasStatusEffect(Buffs.ReadyToRaze))
                        return FatedBrand;
                    if (Config.GNB_AoE_Adv_GnashingFang && ShouldUseContinuation)
                        return OriginalHook(Continuation);
                }
                if (IsEnabled(CustomComboPreset.GNB_AoE_SonicBreak) && CanSB && HasNM && !HasStatusEffect(Buffs.ReadyToRaze))
                    return SonicBreak;
                if (IsEnabled(CustomComboPreset.GNB_AoE_DoubleDown) && CanDD &&
                    InNoMercyFor(burst, hold, GnbBurstPolicy.Slot.DoubleDown))
                    return DoubleDown;
                if (Config.GNB_AoE_Adv_GnashingFang)
                {
                    if (CanGF && InNoMercyFor(burst, hold, GnbBurstPolicy.Slot.GnashingFang) &&
                        GnbPolicy.AoEGnashingFangTargets(NumberOfEnemiesInRange(DemonSlice, null)))
                        return GnashingFang;
                    if (GunStep is 1 or 2)
                        return OriginalHook(GnashingFang);
                }
                if (IsEnabled(CustomComboPreset.GNB_AoE_Reign) && (CanReign || GunStep is 3 or 4))
                    return OriginalHook(ReignOfBeasts);
                if (IsEnabled(CustomComboPreset.GNB_AoE_FatedCircle) && CanBS && !BurstHeld(burst, hold, GnbBurstPolicy.Slot.Cartridges))
                {
                    if (GnbPolicy.AoEPreFatedCircleOvercapBurstStrike(Config.GNB_AoE_Adv_PreFCOvercapBS, Config.GNB_AoE_Overcap_Choice == 0,
                            LevelChecked(FatedCircle), ComboAction == DemonSlice && Ammo == MaxCartridges()))
                        return BurstStrike;
                    if ((InNoMercyFor(burst, hold, GnbBurstPolicy.Slot.Cartridges) && (IsOnCooldown(DoubleDown) || !LevelChecked(DoubleDown) || !IsEnabled(CustomComboPreset.GNB_AoE_DoubleDown)) && GunStep == 0) || //burst
                        (LevelChecked(Bloodfest) && IsEnabled(CustomComboPreset.GNB_AoE_Bloodfest) && BFcd < 6) || //Bloodfest prep
                        (Config.GNB_AoE_Overcap_Choice == 0 && ComboAction == DemonSlice && Ammo == MaxCartridges()))
                        return LevelChecked(FatedCircle) ? FatedCircle : Config.GNB_AoE_FatedCircle_BurstStrike == 0 ? BurstStrike : ComboAction == DemonSlice ? DemonSlaughter : DemonSlice;
                }
            }
            return AOECombo;
            #endregion
        }
    }
    #endregion

    #region Gnashing Fang Features
    internal class GNB_GF_Features : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.GNB_GF_Features;
        protected override uint Invoke(uint actionID)
        {
            bool GFchoice = Config.GNB_GF_Features_Choice == 0; //Gnashing Fang as button
            bool NMchoice = Config.GNB_GF_Features_Choice == 1; //No Mercy as button
            if ((GFchoice && actionID != GnashingFang) || (NMchoice && actionID != NoMercy))
                return actionID;
            if (IsEnabled(CustomComboPreset.GNB_GF_Features))
            {
                //Priority hack for ensuring Continuation is used on late weave at the very latest
                if (CanDelayedWeave())
                {
                    if (IsEnabled(CustomComboPreset.GNB_GF_Continuation) &&
                        ShouldUseContinuation)
                        return OriginalHook(Continuation);
                }
                if (IsEnabled(CustomComboPreset.GNB_GF_Bloodfest) && ShouldUseBloodfest)
                    return Bloodfest;
                if (IsEnabled(CustomComboPreset.GNB_GF_NoMercy) && ShouldUseNoMercy)
                    return NoMercy;
                if (IsEnabled(CustomComboPreset.GNB_GF_Continuation) && JustUsed(BurstStrike, 5f) && LevelChecked(Hypervelocity) && HasStatusEffect(Buffs.ReadyToBlast))
                {
                    if (NMcd is > 1.5f || //hold if No Mercy is imminent
                        CanDelayedWeave(0.6f, 0f)) //send asap if about to lose due to GCD
                        return Hypervelocity;
                }
                if (IsEnabled(CustomComboPreset.GNB_GF_Continuation) && ShouldUseContinuation &&
                    (CanWeave() || //normal
                    CanDelayedWeave(0.6f, 0f))) //send asap if about to lose due to GCD
                    return OriginalHook(Continuation);
                //with SKS, we want Zone first because it can drift really bad while Bow usually remains static
                //without SKS, we don't really care since both usually remain static
                if (SlowGNB ? IsEnabled(CustomComboPreset.GNB_GF_BowShock) && ShouldUseBowShock : IsEnabled(CustomComboPreset.GNB_GF_Zone) && ShouldUseZone)
                    return SlowGNB ? BowShock : OriginalHook(DangerZone);
                if (SlowGNB ? IsEnabled(CustomComboPreset.GNB_GF_Zone) && ShouldUseZone : IsEnabled(CustomComboPreset.GNB_GF_BowShock) && ShouldUseBowShock)
                    return SlowGNB ? OriginalHook(DangerZone) : BowShock;
                if (ShouldUseGnashingFang)
                    return GnashingFang;
                if (IsEnabled(CustomComboPreset.GNB_GF_DoubleDown) && ShouldUseDoubleDown)
                    return DoubleDown;
                if (IsEnabled(CustomComboPreset.GNB_GF_SonicBreak) && ShouldUseSonicBreak)
                    return SonicBreak;
                if (IsEnabled(CustomComboPreset.GNB_GF_Reign) && ShouldUseReignOfBeasts)
                    return OriginalHook(ReignOfBeasts);
                if (IsEnabled(CustomComboPreset.GNB_GF_Features) &&
                    IsEnabled(CustomComboPreset.GNB_GF_BurstStrike))
                {
                    if (ShouldUseBurstStrike ||
                        IsEnabled(CustomComboPreset.GNB_GF_NoMercy) &&
                        LevelChecked(DoubleDown) && NMcd < 1 && Ammo == 3 && !InOdd)
                        return BurstStrike;
                }
                if (IsEnabled(CustomComboPreset.GNB_GF_Features) && GunStep is 1 or 2)
                    return OriginalHook(GnashingFang);
                if (IsEnabled(CustomComboPreset.GNB_GF_Reign) && GunStep is 3 or 4)
                    return OriginalHook(ReignOfBeasts);
            }
            return actionID;
        }
    }
    #endregion

    #region Burst Strike Features
    internal class GNB_BS_Features : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.GNB_BS_Features;
        protected override uint Invoke(uint actionID)
        {
            var useDD = IsEnabled(CustomComboPreset.GNB_BS_DoubleDown) && CanDD;
            if (actionID != BurstStrike)
                return actionID;
            if (IsEnabled(CustomComboPreset.GNB_BS_Continuation))
            {
                if (IsEnabled(CustomComboPreset.GNB_BS_Hypervelocity) && LevelChecked(Hypervelocity) && (JustUsed(BurstStrike, 1) || HasStatusEffect(Buffs.ReadyToBlast)))
                    return Hypervelocity;
                if (!IsEnabled(CustomComboPreset.GNB_BS_Hypervelocity) && CanContinue && (HasStatusEffect(Buffs.ReadyToRip) || HasStatusEffect(Buffs.ReadyToTear) || HasStatusEffect(Buffs.ReadyToGouge) || LevelChecked(Hypervelocity) && HasStatusEffect(Buffs.ReadyToBlast)))
                    return OriginalHook(Continuation);
            }
            if (IsEnabled(CustomComboPreset.GNB_BS_Bloodfest) && ShouldUseBloodfest)
                return Bloodfest;
            if (useDD && Ammo == 1)
                return DoubleDown;
            if (IsEnabled(CustomComboPreset.GNB_BS_GnashingFang) && (CanGF || GunStep is 1 or 2))
                return OriginalHook(GnashingFang);
            if (useDD && Ammo > 1)
                return DoubleDown;
            if (IsEnabled(CustomComboPreset.GNB_BS_Reign) && (CanReign || GunStep is 3 or 4))
                return OriginalHook(ReignOfBeasts);
            return actionID;
        }
    }
    #endregion

    #region Fated Circle Features
    internal class GNB_FC_Features : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.GNB_FC_Features;
        protected override uint Invoke(uint actionID)
        {
            if (actionID != FatedCircle)
                return actionID;
            if (IsEnabled(CustomComboPreset.GNB_FC_Continuation) && HasStatusEffect(Buffs.ReadyToRaze) && LevelChecked(FatedBrand))
                return FatedBrand;
            if (IsEnabled(CustomComboPreset.GNB_FC_DoubleDown) && IsEnabled(CustomComboPreset.GNB_FC_DoubleDown_NM) && CanDD && HasNM)
                return DoubleDown;
            if (IsEnabled(CustomComboPreset.GNB_FC_Bloodfest) && ShouldUseBloodfest)
                return Bloodfest;
            if (IsEnabled(CustomComboPreset.GNB_FC_BowShock) && CanBow)
                return BowShock;
            if (IsEnabled(CustomComboPreset.GNB_FC_DoubleDown) && !IsEnabled(CustomComboPreset.GNB_FC_DoubleDown_NM) && CanDD)
                return DoubleDown;
            if (IsEnabled(CustomComboPreset.GNB_FC_Reign) && (CanReign || GunStep is 3 or 4))
                return OriginalHook(ReignOfBeasts);
            return actionID;
        }
    }
    #endregion

    #region No Mercy Features
    internal class GNB_NM_Features : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.GNB_NM_Features;
        protected override uint Invoke(uint actionID)
        {
            if (actionID != NoMercy)
                return actionID;
            if (Config.GNB_NM_Features_Weave == 0 && CanWeave() || Config.GNB_NM_Features_Weave == 1)
            {
                var useZone = IsEnabled(CustomComboPreset.GNB_NM_Zone) && CanZone && NMcd is < 57.5f and > 17f;
                var useBow = IsEnabled(CustomComboPreset.GNB_NM_BowShock) && CanBow && NMcd is < 57.5f and >= 40;
                if (IsEnabled(CustomComboPreset.GNB_NM_Continuation) && CanContinue && 
                    (HasStatusEffect(Buffs.ReadyToRip) || HasStatusEffect(Buffs.ReadyToTear) || HasStatusEffect(Buffs.ReadyToGouge) || (LevelChecked(Hypervelocity) && HasStatusEffect(Buffs.ReadyToBlast) || (LevelChecked(FatedBrand) && HasStatusEffect(Buffs.ReadyToRaze)))))
                    return OriginalHook(Continuation);
                if (IsEnabled(CustomComboPreset.GNB_NM_Bloodfest) && HasBattleTarget() && CanBF && Ammo == 0)
                    return Bloodfest;
                //with SKS, we want Zone first because it can drift really bad while Bow usually remains static
                //without SKS, we don't really care since both usually remain static
                if (SlowGNB ? useBow : useZone)
                    return SlowGNB ? BowShock : OriginalHook(DangerZone);
                if (SlowGNB ? useZone : useBow)
                    return SlowGNB ? OriginalHook(DangerZone) : BowShock;
            }
            return actionID;
        }
    }

    #endregion

    #region One-Button Mitigation
    internal class GNB_Mit_OneButton : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.GNB_Mit_OneButton;
        protected override uint Invoke(uint actionID)
        {
            if (actionID != Camouflage)
                return actionID;
            if (IsEnabled(CustomComboPreset.GNB_Mit_Superbolide_Max) && ActionReady(Superbolide) &&
                HPP <= Config.GNB_Mit_Superbolide_Health &&
                ContentCheck.IsInConfiguredContent(Config.GNB_Mit_Superbolide_Difficulty, Config.GNB_Mit_Superbolide_DifficultyListSet))
                return Superbolide;
            foreach(int priority in Config.GNB_Mit_Priorities.SortedItems(stackalloc int[16]))
            {
                int index = Config.GNB_Mit_Priorities.IndexOf(priority);
                if (CheckMitigationConfigMeetsRequirements(index, out uint action))
                    return action;
            }
            return actionID;
        }
    }
    #endregion

    #region Reprisal -> Heart of Light
    internal class GNB_Mit_Party : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.GNB_Mit_Party;
        protected override uint Invoke(uint action) => action != HeartOfLight ? action : ActionReady(Role.Reprisal) ? Role.Reprisal : action;
    }
    #endregion

    #region Aurora Protection and Retargetting
    internal class GNB_AuroraProtection : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.GNB_AuroraProtection;
        protected override uint Invoke(uint actionID)
        {
            if (actionID != Aurora)
                return actionID;

            var target =
                //Mouseover retarget option
                (IsEnabled(CustomComboPreset.GNB_RetargetAurora_MO)
                    ? SimpleTarget.UIMouseOverTarget.IfFriendly()
                    : null) ??

                //Hard target
                SimpleTarget.HardTarget.IfFriendly() ??

                //Partner Tank
                (IsEnabled(CustomComboPreset.GNB_RetargetAurora_TT) && !PlayerHasAggro && InCombat()
                    ? SimpleTarget.TargetsTarget.IfFriendly()
                    : null);

            if (target != null && CanApplyStatus(target, Buffs.Aurora))
            {
                return !HasStatusEffect(Buffs.Aurora, target, true)
                    ? actionID.Retarget(target)
                    : All.SavageBlade;
            }

            return !HasStatusEffect(Buffs.Aurora, SimpleTarget.Self, true)
                ? actionID
                : All.SavageBlade;
        }
    }
    #endregion
    
    #region Heart of Corundum Retarget

    internal class GNB_RetargetHeartofStone : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.GNB_RetargetHeartofStone;
        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (HeartOfStone or HeartOfCorundum))
                return actionID;

            var target =
                SimpleTarget.UIMouseOverTarget.IfNotThePlayer().IfInParty() ??
                SimpleTarget.HardTarget.IfNotThePlayer().IfInParty() ??
                (IsEnabled(CustomComboPreset.GNB_RetargetHeartofStone_TT) && !PlayerHasAggro
                    ? SimpleTarget.TargetsTarget.IfNotThePlayer().IfInParty()
                    : null);

            if (target is not null && CanApplyStatus(target, Buffs.HeartOfStone))
                return OriginalHook(actionID).Retarget([HeartOfStone,HeartOfCorundum], target);

            return actionID;

        }
    }

    #endregion

    #region Basic Combo
    internal class GNB_ST_BasicCombo : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.GNB_ST_BasicCombo;
        protected override uint Invoke(uint actionID) => actionID != SolidBarrel ? actionID :
            ComboTimer > 0 && ComboAction is KeenEdge && LevelChecked(BrutalShell) ? BrutalShell :
            ComboTimer > 0 && ComboAction is BrutalShell && LevelChecked(SolidBarrel) ? SolidBarrel : KeenEdge;
    }
    #endregion
}
