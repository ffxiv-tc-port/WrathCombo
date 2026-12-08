using WrathCombo.CustomComboNS;
using WrathCombo.Data;
using static WrathCombo.Combos.PvE.RPR.Config;
namespace WrathCombo.Combos.PvE;

internal partial class RPR : Melee
{
    internal class RPR_ST_BasicCombo : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.RPR_ST_BasicCombo;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not InfernalSlice)
                return actionID;

            if (ComboTimer > 0)
            {
                if (ComboAction is Slice && LevelChecked(WaxingSlice))
                    return WaxingSlice;

                if (ComboAction is WaxingSlice && LevelChecked(InfernalSlice))
                    return InfernalSlice;
            }

            return Slice;
        }
    }

    internal class RPR_ST_SimpleMode : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.RPR_ST_SimpleMode;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not Slice)
                return actionID;

            var burst = BurstCtx(OptionalTarget);
            var hold = BurstHold(simple: true);
            bool arcaneHeld = ArcaneHeld(burst, hold);
            bool gluttonyHeld = GluttonyHeld(burst, hold);

            //Soulsow
            if (LevelChecked(Soulsow) &&
                !HasStatusEffect(Buffs.Soulsow) &&
                !PartyInCombat())
                return Soulsow;

            //Variant Cure
            if (Variant.CanCure(CustomComboPreset.RPR_Variant_Cure, RPR_VariantCure))
                return Variant.Cure;

            //Variant Rampart
            if (Variant.CanRampart(CustomComboPreset.RPR_Variant_Rampart))
                return Variant.Rampart;

            if (Role.CanLegSweepMarkedCast())
                return Role.LegSweep;

            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();

            //All Weaves
            if (CanWeave())
            {
                //Arcane Cirlce
                if (ActionReady(ArcaneCircle) &&
                    BurstRules.GateOpen(burst, GateKind.AlignmentWait,
                        RprPolicy.ArcaneCircleAlignedOk(LevelChecked(PlentifulHarvest), JustUsed(ShadowOfDeath))) &&
                    !arcaneHeld)
                    return ArcaneCircle;

                //Enshroud
                if (UseEnshroud(!gluttonyHeld, true, arcaneHeld, burst.Mode == BurstMode.Burst) && !EnshroudHeld(burst, hold))
                    return Enshroud;

                //Gluttony/Bloodstalk
                if (Soul >= 50 &&
                    !HasStatusEffect(Buffs.Enshrouded) && !HasStatusEffect(Buffs.SoulReaver) &&
                    !HasStatusEffect(Buffs.Executioner) && !HasStatusEffect(Buffs.ImmortalSacrifice) &&
                    !HasStatusEffect(Buffs.IdealHost) && !HasStatusEffect(Buffs.PerfectioParata) &&
                    !IsComboExpiring(3))
                {
                    if (GetCooldownRemainingTime(Gluttony) <= GCD && Role.CanTrueNorth() && !gluttonyHeld)
                        return Role.TrueNorth;

                    //Gluttony
                    if (LevelChecked(Gluttony) &&
                        ActionReady(Gluttony) && !gluttonyHeld)
                        return Gluttony;

                    //Bloodstalk
                    if (LevelChecked(BloodStalk) &&
                        RprPolicy.SpendSoulForSlice(
                            !RprBurstPolicy.GluttonyPlanned(LevelChecked(Gluttony), gluttonyHeld) ||
                            LevelChecked(Gluttony) && IsOnCooldown(Gluttony) &&
                            (Soul is 100 || GetCooldownRemainingTime(Gluttony) > GCD * 4),
                            Soul, SoulSliceCapping) &&
                        !SoulSpenderHeld(burst, hold, BloodStalk, SoulSliceCapping))
                        return OriginalHook(BloodStalk);
                }

                //Enshroud Weaves
                if (HasStatusEffect(Buffs.Enshrouded))
                {
                    //Sacrificium
                    if (Lemure <= 4 && HasStatusEffect(Buffs.Oblatio))
                        return OriginalHook(Gluttony);

                    //Lemure's Slice
                    if (Void >= 2 && LevelChecked(LemuresSlice))
                        return OriginalHook(BloodStalk);
                }

                //Healing
                if (Role.CanSecondWind(25))
                    return Role.SecondWind;

                if (Role.CanBloodBath(40))
                    return Role.Bloodbath;
            }

            //Ranged Attacks
            if (!InMeleeRange() && ActionReady(Harpe) && HasBattleTarget() &&
                !HasStatusEffect(Buffs.Executioner) && !HasStatusEffect(Buffs.SoulReaver))
            {
                //Communio
                if (HasStatusEffect(Buffs.Enshrouded) && Lemure is 1 &&
                    LevelChecked(Communio))
                    return Communio;

                return HasStatusEffect(Buffs.Soulsow) && !HarvestMoonHeld(burst, hold)
                    ? HarvestMoon
                    : Harpe;
            }

            //Shadow Of Death
            if (UseShadowOfDeath(arcaneHeld))
                return ShadowOfDeath;

            //Perfectio
            if (HasStatusEffect(Buffs.PerfectioParata) && !IsComboExpiring(1))
                return OriginalHook(Communio);

            //Gibbet/Gallows
            if (LevelChecked(Gibbet) && !HasStatusEffect(Buffs.Enshrouded) &&
                (HasStatusEffect(Buffs.SoulReaver) || HasStatusEffect(Buffs.Executioner)))
            {
                //Gibbet
                if (HasStatusEffect(Buffs.EnhancedGibbet))
                    return Role.CanTrueNorth() && !OnTargetsFlank()
                        ? Role.TrueNorth
                        : OriginalHook(Gibbet);

                //Gallows
                if (HasStatusEffect(Buffs.EnhancedGallows) ||
                    (!HasStatusEffect(Buffs.EnhancedGibbet) && !HasStatusEffect(Buffs.EnhancedGallows)))
                    return Role.CanTrueNorth() && !OnTargetsRear()
                        ? Role.TrueNorth
                        : OriginalHook(Gallows);
            }

            //Plentiful Harvest
            if (!HasStatusEffect(Buffs.Enshrouded) && !HasStatusEffect(Buffs.SoulReaver) &&
                !HasStatusEffect(Buffs.Executioner) && HasStatusEffect(Buffs.ImmortalSacrifice) &&
                (GetStatusEffectRemainingTime(Buffs.BloodsownCircle) <= 1 || JustUsed(Communio)))
                return PlentifulHarvest;

            //Enshroud Combo
            if (HasStatusEffect(Buffs.Enshrouded))
            {
                //Communio
                if (Lemure is 1 && LevelChecked(Communio))
                    return Communio;

                //Void Reaping
                if (HasStatusEffect(Buffs.EnhancedVoidReaping))
                    return OriginalHook(Gibbet);

                //Cross Reaping
                if (HasStatusEffect(Buffs.EnhancedCrossReaping) ||
                    !HasStatusEffect(Buffs.EnhancedCrossReaping) && !HasStatusEffect(Buffs.EnhancedVoidReaping))
                    return OriginalHook(Gallows);
            }

            //Soul Slice
            if (Soul <= 50 && ActionReady(SoulSlice) &&
                !IsComboExpiring(3) &&
                !HasStatusEffect(Buffs.Enshrouded) && !HasStatusEffect(Buffs.SoulReaver) &&
                !HasStatusEffect(Buffs.IdealHost) && !HasStatusEffect(Buffs.Executioner) &&
                !HasStatusEffect(Buffs.PerfectioParata) && !HasStatusEffect(Buffs.ImmortalSacrifice) &&
                !SoulSliceHeld(burst, hold, SoulSlice))
                return SoulSlice;

            //1-2-3 Combo
            if (ComboTimer > 0)
            {
                if (ComboAction == OriginalHook(Slice) && LevelChecked(WaxingSlice))
                    return OriginalHook(WaxingSlice);

                if (ComboAction == OriginalHook(WaxingSlice) && LevelChecked(InfernalSlice))
                    return OriginalHook(InfernalSlice);
            }

            return actionID;
        }
    }

    internal class RPR_ST_AdvancedMode : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.RPR_ST_AdvancedMode;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not Slice)
                return actionID;

            int positionalChoice = RPR_Positional;

            var burst = BurstCtx(OptionalTarget);
            var hold = BurstHold(simple: false);
            bool arcaneHeld = ArcaneHeld(burst, hold);
            bool gluttonyHeld = GluttonyHeld(burst, hold);

            //RPR Opener
            if (IsEnabled(CustomComboPreset.RPR_ST_Opener) &&
                Opener().FullOpener(ref actionID))
                return actionID;

            //Soulsow
            if (IsEnabled(CustomComboPreset.RPR_ST_SoulSow) &&
                LevelChecked(Soulsow) &&
                !HasStatusEffect(Buffs.Soulsow) && !PartyInCombat())
                return Soulsow;

            //Variant Cure
            if (Variant.CanCure(CustomComboPreset.RPR_Variant_Cure, RPR_VariantCure))
                return Variant.Cure;

            //Variant Rampart
            if (Variant.CanRampart(CustomComboPreset.RPR_Variant_Rampart))
                return Variant.Rampart;

            if (Role.CanLegSweepMarkedCast())
                return Role.LegSweep;

            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();

            //All Weaves
            if (CanWeave())
            {
                //Arcane Cirlce
                if (IsEnabled(CustomComboPreset.RPR_ST_ArcaneCircle) &&
                    ActionReady(ArcaneCircle) &&
                    BurstRules.GateOpen(burst, GateKind.AlignmentWait,
                        RprPolicy.ArcaneCircleAlignedOk(LevelChecked(PlentifulHarvest), JustUsed(ShadowOfDeath))) &&
                    BurstRules.GateOpen(burst, GateKind.BossOnly, RPR_ST_ArcaneCircle_SubOption == 0 || InBossEncounter()) &&
                    !arcaneHeld)
                    return ArcaneCircle;

                //Enshroud
                if (IsEnabled(CustomComboPreset.RPR_ST_Enshroud) &&
                    UseEnshroud(RprBurstPolicy.GluttonyPlanned(IsEnabled(CustomComboPreset.RPR_ST_Gluttony), gluttonyHeld),
                        IsEnabled(CustomComboPreset.RPR_ST_SoulSlice), arcaneHeld, burst.Mode == BurstMode.Burst) &&
                    !EnshroudHeld(burst, hold))
                    return Enshroud;

                //Gluttony/Bloodstalk
                if (Soul >= 50 &&
                    !HasStatusEffect(Buffs.Enshrouded) && !HasStatusEffect(Buffs.SoulReaver) &&
                    !HasStatusEffect(Buffs.Executioner) && !HasStatusEffect(Buffs.ImmortalSacrifice) &&
                    !HasStatusEffect(Buffs.IdealHost) && !HasStatusEffect(Buffs.PerfectioParata) &&
                    !IsComboExpiring(3))
                {
                    bool gluttonyAuto = RprBurstPolicy.GluttonyPlanned(
                        IsEnabled(CustomComboPreset.RPR_ST_Gluttony) && LevelChecked(Gluttony), gluttonyHeld);

                    // 暴食不會被自動放時，冷卻恆 0＝「快好了」，不為它交真北。
                    if (IsEnabled(CustomComboPreset.RPR_ST_TrueNorthDynamic) && gluttonyAuto &&
                        GetCooldownRemainingTime(Gluttony) <= GCD && Role.CanTrueNorth())
                        return Role.TrueNorth;

                    //Gluttony
                    if (gluttonyAuto &&
                        ActionReady(Gluttony))
                        return Gluttony;

                    //Bloodstalk
                    bool sliceCapping = IsEnabled(CustomComboPreset.RPR_ST_SoulSlice) && SoulSliceCapping;
                    if (IsEnabled(CustomComboPreset.RPR_ST_Bloodstalk) &&
                        LevelChecked(BloodStalk) &&
                        RprPolicy.SpendSoulForSlice(
                            RprPolicy.SoulFreeFromGluttony(gluttonyAuto, true, IsOnCooldown(Gluttony),
                                Soul, GetCooldownRemainingTime(Gluttony), GCD, 4),
                            Soul, sliceCapping) &&
                        !SoulSpenderHeld(burst, hold, BloodStalk, sliceCapping))
                        return OriginalHook(BloodStalk);
                }

                //Enshroud Weaves
                if (HasStatusEffect(Buffs.Enshrouded))
                {
                    //Sacrificium
                    if (IsEnabled(CustomComboPreset.RPR_ST_Sacrificium) &&
                        Lemure <= 4 && HasStatusEffect(Buffs.Oblatio) &&
                        BurstRules.GateOpen(burst, GateKind.AlignmentWait,
                            (GetCooldownRemainingTime(ArcaneCircle) > GCD * 3 && !JustUsed(ArcaneCircle, 2) &&
                             (RPR_ST_ArcaneCircle_SubOption == 0 ||
                              InBossEncounter() ||
                              RPR_ST_ArcaneCircle_SubOption == 1 && !InBossEncounter() && IsOffCooldown(ArcaneCircle))) ||
                            IsNotEnabled(CustomComboPreset.RPR_ST_ArcaneCircle) || arcaneHeld))
                        return OriginalHook(Gluttony);

                    //Lemure's Slice
                    if (IsEnabled(CustomComboPreset.RPR_ST_Lemure) &&
                        Void >= 2 && LevelChecked(LemuresSlice))
                        return OriginalHook(BloodStalk);
                }

                //Healing
                if (IsEnabled(CustomComboPreset.RPR_ST_ComboHeals))
                {
                    if (Role.CanSecondWind(RPR_STSecondWindThreshold))
                        return Role.SecondWind;

                    if (Role.CanBloodBath(RPR_STBloodbathThreshold))
                        return Role.Bloodbath;
                }
            }

            //Ranged Attacks
            if (IsEnabled(CustomComboPreset.RPR_ST_RangedFiller) &&
                ActionReady(Harpe) && !InMeleeRange() && HasBattleTarget() &&
                !HasStatusEffect(Buffs.Executioner) && !HasStatusEffect(Buffs.SoulReaver))
            {
                //Communio
                if (HasStatusEffect(Buffs.Enshrouded) && Lemure is 1 &&
                    LevelChecked(Communio))
                    return Communio;

                return RPR_ST_RangedFillerHarvestMoon &&
                       HasStatusEffect(Buffs.Soulsow) && !HarvestMoonHeld(burst, hold)
                    ? HarvestMoon
                    : Harpe;
            }

            //Shadow Of Death
            if (IsEnabled(CustomComboPreset.RPR_ST_SoD) &&
                UseShadowOfDeath(arcaneHeld) && GetTargetHPPercent() > RPR_SoDThreshold)
                return ShadowOfDeath;

            //Perfectio
            if (IsEnabled(CustomComboPreset.RPR_ST_Perfectio) &&
                HasStatusEffect(Buffs.PerfectioParata) && !IsComboExpiring(1))
                return OriginalHook(Communio);

            //Gibbet/Gallows
            if (IsEnabled(CustomComboPreset.RPR_ST_GibbetGallows) &&
                LevelChecked(Gibbet) && !HasStatusEffect(Buffs.Enshrouded) &&
                (HasStatusEffect(Buffs.SoulReaver) || HasStatusEffect(Buffs.Executioner)))
            {
                //Gibbet
                if (HasStatusEffect(Buffs.EnhancedGibbet) ||
                    (positionalChoice is 1 && !HasStatusEffect(Buffs.EnhancedGibbet) &&
                     !HasStatusEffect(Buffs.EnhancedGallows)))
                {
                    return IsEnabled(CustomComboPreset.RPR_ST_TrueNorthDynamic) &&
                           RprPolicy.TrueNorthChargeOk(RPR_ST_TrueNorthDynamic_HoldCharge,
                               GetRemainingCharges(Role.TrueNorth)) &&
                           Role.CanTrueNorth() && !OnTargetsFlank()
                        ? Role.TrueNorth
                        : OriginalHook(Gibbet);
                }

                //Gallows
                if (HasStatusEffect(Buffs.EnhancedGallows) ||
                    (positionalChoice is 0 && !HasStatusEffect(Buffs.EnhancedGibbet) &&
                     !HasStatusEffect(Buffs.EnhancedGallows)))
                {
                    return IsEnabled(CustomComboPreset.RPR_ST_TrueNorthDynamic) &&
                           RprPolicy.TrueNorthChargeOk(RPR_ST_TrueNorthDynamic_HoldCharge,
                               GetRemainingCharges(Role.TrueNorth)) &&
                           Role.CanTrueNorth() && !OnTargetsRear()
                        ? Role.TrueNorth
                        : OriginalHook(Gallows);
                }
            }

            //Plentiful Harvest
            if (IsEnabled(CustomComboPreset.RPR_ST_PlentifulHarvest) &&
                !HasStatusEffect(Buffs.Enshrouded) && !HasStatusEffect(Buffs.SoulReaver) &&
                !HasStatusEffect(Buffs.Executioner) && HasStatusEffect(Buffs.ImmortalSacrifice) &&
                (GetStatusEffectRemainingTime(Buffs.BloodsownCircle) <= 1 || JustUsed(Communio)))
                return PlentifulHarvest;

            //Enshroud Combo
            if (HasStatusEffect(Buffs.Enshrouded))
            {
                //Communio
                if (IsEnabled(CustomComboPreset.RPR_ST_Communio) &&
                    Lemure is 1 && LevelChecked(Communio))
                    return Communio;

                //Void Reaping
                if (IsEnabled(CustomComboPreset.RPR_ST_Reaping) &&
                    HasStatusEffect(Buffs.EnhancedVoidReaping))
                    return OriginalHook(Gibbet);

                //Cross Reaping
                if (IsEnabled(CustomComboPreset.RPR_ST_Reaping) &&
                    (HasStatusEffect(Buffs.EnhancedCrossReaping) ||
                     !HasStatusEffect(Buffs.EnhancedCrossReaping) && !HasStatusEffect(Buffs.EnhancedVoidReaping)))
                    return OriginalHook(Gallows);
            }

            //Soul Slice
            if (IsEnabled(CustomComboPreset.RPR_ST_SoulSlice) &&
                Soul <= 50 && ActionReady(SoulSlice) &&
                !IsComboExpiring(3) &&
                !HasStatusEffect(Buffs.Enshrouded) && !HasStatusEffect(Buffs.SoulReaver) &&
                !HasStatusEffect(Buffs.IdealHost) && !HasStatusEffect(Buffs.Executioner) &&
                !HasStatusEffect(Buffs.PerfectioParata) && !HasStatusEffect(Buffs.ImmortalSacrifice) &&
                !SoulSliceHeld(burst, hold, SoulSlice))
                return SoulSlice;

            //1-2-3 Combo
            if (ComboTimer > 0)
            {
                if (ComboAction == OriginalHook(Slice) && LevelChecked(WaxingSlice))
                    return OriginalHook(WaxingSlice);

                if (ComboAction == OriginalHook(WaxingSlice) && LevelChecked(InfernalSlice))
                    return OriginalHook(InfernalSlice);
            }
            return actionID;
        }
    }

    internal class RPR_AoE_SimpleMode : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.RPR_AoE_SimpleMode;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not SpinningScythe)
                return actionID;

            var burst = BurstCtx(OptionalTarget);
            var hold = BurstHold(simple: true);
            bool gluttonyHeld = GluttonyHeld(burst, hold);

            //Soulsow
            if (LevelChecked(Soulsow) &&
                !HasStatusEffect(Buffs.Soulsow) && !PartyInCombat())
                return Soulsow;

            if (Variant.CanCure(CustomComboPreset.RPR_Variant_Cure, RPR_VariantCure))
                return Variant.Cure;

            if (Variant.CanRampart(CustomComboPreset.RPR_Variant_Rampart))
                return Variant.Rampart;

            if (Role.CanLegSweepMarkedCast())
                return Role.LegSweep;

            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();

            if (CanWeave())
            {
                if (ActionReady(ArcaneCircle) && !ArcaneHeld(burst, hold))
                    return ArcaneCircle;

                if (!HasStatusEffect(Buffs.SoulReaver) &&
                    !HasStatusEffect(Buffs.Enshrouded) &&
                    !HasStatusEffect(Buffs.Executioner) &&
                    ActionReady(Enshroud) &&
                    !IsComboExpiring(6) &&
                    (Shroud >= 50 || HasStatusEffect(Buffs.IdealHost)) && !EnshroudHeld(burst, hold))
                    return Enshroud;

                if (LevelChecked(Gluttony) && Soul >= 50 && !HasStatusEffect(Buffs.Enshrouded) &&
                    !HasStatusEffect(Buffs.SoulReaver) && !HasStatusEffect(Buffs.ImmortalSacrifice) &&
                    ActionReady(Gluttony) && !gluttonyHeld)
                    return Gluttony;

                if (LevelChecked(GrimSwathe) && !HasStatusEffect(Buffs.Enshrouded) &&
                    !HasStatusEffect(Buffs.SoulReaver) && !HasStatusEffect(Buffs.ImmortalSacrifice) &&
                    !HasStatusEffect(Buffs.Executioner) && Soul >= 50 &&
                    RprPolicy.SpendSoulForSlice(
                        !RprBurstPolicy.GluttonyPlanned(LevelChecked(Gluttony), gluttonyHeld) || LevelChecked(Gluttony) &&
                        (Soul is 100 || GetCooldownRemainingTime(Gluttony) > GCD * 5),
                        Soul, SoulSliceCapping) &&
                    !SoulSpenderHeld(burst, hold, GrimSwathe, SoulSliceCapping))
                    return GrimSwathe;

                if (!LevelChecked(GrimSwathe) && ActionReady(BloodStalk) &&
                    !HasStatusEffect(Buffs.Enshrouded) && !HasStatusEffect(Buffs.SoulReaver) &&
                    Soul >= 50 && !SoulSpenderHeld(burst, hold, BloodStalk, SoulSliceCapping))
                    return BloodStalk;

                if (HasStatusEffect(Buffs.Enshrouded))
                {
                    if (Lemure is 2 && Void is 1 && HasStatusEffect(Buffs.Oblatio))
                        return OriginalHook(Gluttony);

                    if (Void >= 2 && LevelChecked(LemuresScythe))
                        return OriginalHook(GrimSwathe);
                }

                if (Role.CanSecondWind(25))
                    return Role.SecondWind;

                if (Role.CanBloodBath(40))
                    return Role.Bloodbath;
            }

            if (LevelChecked(WhorlOfDeath) &&
                CanApplyStatus(CurrentTarget, Debuffs.DeathsDesign) &&
                GetStatusEffectRemainingTime(Debuffs.DeathsDesign, CurrentTarget) < 6 &&
                !HasStatusEffect(Buffs.SoulReaver) && !HasStatusEffect(Buffs.Executioner))
                return WhorlOfDeath;

            if (HasStatusEffect(Buffs.PerfectioParata))
                return OriginalHook(Communio);

            if (HasStatusEffect(Buffs.ImmortalSacrifice) && !HasStatusEffect(Buffs.SoulReaver) &&
                !HasStatusEffect(Buffs.Enshrouded) && !HasStatusEffect(Buffs.Executioner) &&
                (GetStatusEffectRemainingTime(Buffs.BloodsownCircle) <= 1 || JustUsed(Communio)))
                return PlentifulHarvest;

            if (HasStatusEffect(Buffs.SoulReaver) || HasStatusEffect(Buffs.Executioner) &&
                !HasStatusEffect(Buffs.Enshrouded) && LevelChecked(Guillotine))
                return OriginalHook(Guillotine);

            if (HasStatusEffect(Buffs.Enshrouded))
            {
                if (LevelChecked(Communio) &&
                    Lemure is 1 && Void is 0)
                    return Communio;

                if (Lemure > 0)
                    return OriginalHook(Guillotine);
            }

            if (!HasStatusEffect(Buffs.Enshrouded) && !HasStatusEffect(Buffs.SoulReaver) &&
                !HasStatusEffect(Buffs.Executioner) && !HasStatusEffect(Buffs.PerfectioParata) &&
                ActionReady(SoulScythe) && Soul <= 50 && !SoulSliceHeld(burst, hold, SoulScythe))
                return SoulScythe;

            return ComboTimer > 0 && ComboAction == OriginalHook(SpinningScythe) && LevelChecked(NightmareScythe)
                ? OriginalHook(NightmareScythe)
                : actionID;
        }
    }

    internal class RPR_AoE_AdvancedMode : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.RPR_AoE_AdvancedMode;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not SpinningScythe)
                return actionID;

            var burst = BurstCtx(OptionalTarget);
            var hold = BurstHold(simple: false);
            bool gluttonyHeld = GluttonyHeld(burst, hold);

            //Soulsow
            if (IsEnabled(CustomComboPreset.RPR_AoE_SoulSow) &&
                LevelChecked(Soulsow) &&
                !HasStatusEffect(Buffs.Soulsow) && !PartyInCombat())
                return Soulsow;

            if (Variant.CanCure(CustomComboPreset.RPR_Variant_Cure, RPR_VariantCure))
                return Variant.Cure;

            if (Variant.CanRampart(CustomComboPreset.RPR_Variant_Rampart))
                return Variant.Rampart;

            if (Role.CanLegSweepMarkedCast())
                return Role.LegSweep;

            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();

            if (CanWeave())
            {
                if (IsEnabled(CustomComboPreset.RPR_AoE_ArcaneCircle) &&
                    ActionReady(ArcaneCircle) && !ArcaneHeld(burst, hold))
                    return ArcaneCircle;

                if (IsEnabled(CustomComboPreset.RPR_AoE_Enshroud) &&
                    !HasStatusEffect(Buffs.SoulReaver) &&
                    !HasStatusEffect(Buffs.Enshrouded) &&
                    !HasStatusEffect(Buffs.Executioner) &&
                    !IsComboExpiring(6) &&
                    ActionReady(Enshroud) &&
                    (Shroud >= 50 || HasStatusEffect(Buffs.IdealHost)) && !EnshroudHeld(burst, hold))
                    return Enshroud;

                if (IsEnabled(CustomComboPreset.RPR_AoE_Gluttony) &&
                    LevelChecked(Gluttony) && Soul >= 50 && !HasStatusEffect(Buffs.Enshrouded) &&
                    !HasStatusEffect(Buffs.SoulReaver) && !HasStatusEffect(Buffs.ImmortalSacrifice) &&
                    ActionReady(Gluttony) && !gluttonyHeld)
                    return Gluttony;

                if (IsEnabled(CustomComboPreset.RPR_AoE_GrimSwathe) &&
                    LevelChecked(GrimSwathe) && !HasStatusEffect(Buffs.Enshrouded) &&
                    !HasStatusEffect(Buffs.SoulReaver) && !HasStatusEffect(Buffs.ImmortalSacrifice) &&
                    Soul >= 50 &&
                    RprPolicy.SpendSoulForSlice(
                        RprPolicy.SoulFreeFromGluttony(
                            RprBurstPolicy.GluttonyPlanned(IsEnabled(CustomComboPreset.RPR_AoE_Gluttony) && LevelChecked(Gluttony),
                                gluttonyHeld), false, false,
                            Soul, GetCooldownRemainingTime(Gluttony), GCD, 5),
                        Soul, IsEnabled(CustomComboPreset.RPR_AoE_SoulScythe) && SoulSliceCapping) &&
                    !SoulSpenderHeld(burst, hold, GrimSwathe, IsEnabled(CustomComboPreset.RPR_AoE_SoulScythe) && SoulSliceCapping))
                    return GrimSwathe;

                if (IsEnabled(CustomComboPreset.RPR_AoE_GrimSwathe) &&
                    !LevelChecked(GrimSwathe) && ActionReady(BloodStalk) &&
                    !HasStatusEffect(Buffs.Enshrouded) && !HasStatusEffect(Buffs.SoulReaver) &&
                    Soul >= 50 && !SoulSpenderHeld(burst, hold, BloodStalk, IsEnabled(CustomComboPreset.RPR_AoE_SoulScythe) && SoulSliceCapping))
                    return BloodStalk;

                if (HasStatusEffect(Buffs.Enshrouded))
                {
                    if (IsEnabled(CustomComboPreset.RPR_AoE_Sacrificium) &&
                        Lemure is 2 && Void is 1 && HasStatusEffect(Buffs.Oblatio))
                        return OriginalHook(Gluttony);

                    if (IsEnabled(CustomComboPreset.RPR_AoE_Lemure) &&
                        Void >= 2 && LevelChecked(LemuresScythe))
                        return OriginalHook(GrimSwathe);
                }

                if (IsEnabled(CustomComboPreset.RPR_AoE_ComboHeals))
                {
                    if (Role.CanSecondWind(RPR_AoESecondWindThreshold))
                        return Role.SecondWind;

                    if (Role.CanBloodBath(RPR_AoEBloodbathThreshold))
                        return Role.Bloodbath;
                }
            }

            if (IsEnabled(CustomComboPreset.RPR_AoE_WoD) &&
                ActionReady(WhorlOfDeath) &&
                CanApplyStatus(CurrentTarget, Debuffs.DeathsDesign) &&
                GetStatusEffectRemainingTime(Debuffs.DeathsDesign, CurrentTarget) < 6 &&
                !HasStatusEffect(Buffs.SoulReaver) && !HasStatusEffect(Buffs.Executioner) &&
                GetTargetHPPercent() > RPR_WoDThreshold)
                return WhorlOfDeath;

            if (IsEnabled(CustomComboPreset.RPR_AoE_Perfectio) &&
                HasStatusEffect(Buffs.PerfectioParata))
                return OriginalHook(Communio);

            if (IsEnabled(CustomComboPreset.RPR_AoE_PlentifulHarvest) &&
                HasStatusEffect(Buffs.ImmortalSacrifice) &&
                !HasStatusEffect(Buffs.SoulReaver) && !HasStatusEffect(Buffs.Enshrouded) &&
                (GetStatusEffectRemainingTime(Buffs.BloodsownCircle) <= 1 || JustUsed(Communio)))
                return PlentifulHarvest;

            if (IsEnabled(CustomComboPreset.RPR_AoE_Guillotine) &&
                (HasStatusEffect(Buffs.SoulReaver) || HasStatusEffect(Buffs.Executioner)) &&
                !HasStatusEffect(Buffs.Enshrouded) && LevelChecked(Guillotine))
                return OriginalHook(Guillotine);

            if (HasStatusEffect(Buffs.Enshrouded))
            {
                if (IsEnabled(CustomComboPreset.RPR_AoE_Communio) &&
                    LevelChecked(Communio) &&
                    Lemure is 1 && Void is 0)
                    return Communio;

                if (IsEnabled(CustomComboPreset.RPR_AoE_Reaping) &&
                    Lemure > 0)
                    return OriginalHook(Guillotine);
            }

            if (IsEnabled(CustomComboPreset.RPR_AoE_SoulScythe) &&
                !HasStatusEffect(Buffs.Enshrouded) && !HasStatusEffect(Buffs.SoulReaver) &&
                !HasStatusEffect(Buffs.Executioner) && !HasStatusEffect(Buffs.PerfectioParata) &&
                ActionReady(SoulScythe) && Soul <= 50 && !SoulSliceHeld(burst, hold, SoulScythe))
                return SoulScythe;

            return ComboTimer > 0 && ComboAction == OriginalHook(SpinningScythe) && LevelChecked(NightmareScythe)
                ? OriginalHook(NightmareScythe)
                : actionID;
        }
    }

    internal class RPR_GluttonyBloodSwathe : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.RPR_GluttonyBloodSwathe;

        protected override uint Invoke(uint actionID)
        {
            switch (actionID)
            {
                case GrimSwathe:
                {
                    if (IsEnabled(CustomComboPreset.RPR_GluttonyBloodSwathe_OGCD))
                    {
                        if (Shroud >= 50 || HasStatusEffect(Buffs.IdealHost))
                            return Enshroud;

                        if (HasStatusEffect(Buffs.Enshrouded))
                        {
                            //Sacrificium
                            if (Lemure is 2 && HasStatusEffect(Buffs.Oblatio))
                                return OriginalHook(Gluttony);

                            //Lemure's Slice
                            if (Void >= 2 && LevelChecked(LemuresScythe))
                                return OriginalHook(GrimSwathe);
                        }
                    }

                    if (IsEnabled(CustomComboPreset.RPR_GluttonyBloodSwathe_Enshroud))
                    {
                        if (HasStatusEffect(Buffs.PerfectioParata))
                            return OriginalHook(Communio);

                        if (HasStatusEffect(Buffs.Enshrouded))
                        {
                            switch (Lemure)
                            {
                                case 1 when Void == 0 && LevelChecked(Communio):
                                    return Communio;

                                case 2 when Void is 1 && HasStatusEffect(Buffs.Oblatio):
                                    return OriginalHook(Gluttony);
                            }

                            if (Void >= 2 && LevelChecked(LemuresScythe))
                                return OriginalHook(GrimSwathe);

                            if (Lemure > 1)
                                return OriginalHook(Guillotine);
                        }
                    }

                    if (ActionReady(Gluttony) && !HasStatusEffect(Buffs.Enshrouded) && !HasStatusEffect(Buffs.SoulReaver))
                        return Gluttony;

                    if (IsEnabled(CustomComboPreset.RPR_GluttonyBloodSwathe_Sacrificium) &&
                        HasStatusEffect(Buffs.Enshrouded) && HasStatusEffect(Buffs.Oblatio))
                        return OriginalHook(Gluttony);

                    if (IsEnabled(CustomComboPreset.RPR_GluttonyBloodSwathe_BloodSwatheCombo) &&
                        (HasStatusEffect(Buffs.SoulReaver) || HasStatusEffect(Buffs.Executioner)) && LevelChecked(Guillotine))
                        return Guillotine;

                    break;
                }


                case BloodStalk:
                {
                    if (IsEnabled(CustomComboPreset.RPR_TrueNorthGluttony) && Role.CanTrueNorth() &&
                        (GetStatusEffectStacks(Buffs.SoulReaver) is 2 || HasStatusEffect(Buffs.Executioner)))
                        return Role.TrueNorth;

                    if (IsEnabled(CustomComboPreset.RPR_GluttonyBloodSwathe_OGCD))
                    {
                        if (Shroud >= 50 || HasStatusEffect(Buffs.IdealHost))
                            return Enshroud;

                        if (HasStatusEffect(Buffs.Enshrouded))
                        {
                            //Sacrificium
                            if (Lemure is 2 && HasStatusEffect(Buffs.Oblatio))
                                return OriginalHook(Gluttony);

                            //Lemure's Slice
                            if (Void >= 2 && LevelChecked(LemuresSlice))
                                return OriginalHook(BloodStalk);
                        }
                    }

                    if (IsEnabled(CustomComboPreset.RPR_GluttonyBloodSwathe_Enshroud))
                    {
                        if (HasStatusEffect(Buffs.PerfectioParata))
                            return OriginalHook(Communio);

                        if (HasStatusEffect(Buffs.Enshrouded))
                        {
                            switch (Lemure)
                            {
                                case 1 when Void == 0 && LevelChecked(Communio):
                                    return Communio;

                                case 2 when Void is 1 && HasStatusEffect(Buffs.Oblatio):
                                    return OriginalHook(Gluttony);
                            }

                            if (Void >= 2 && LevelChecked(LemuresSlice))
                                return OriginalHook(BloodStalk);

                            if (HasStatusEffect(Buffs.EnhancedVoidReaping))
                                return OriginalHook(Gibbet);

                            if (HasStatusEffect(Buffs.EnhancedCrossReaping) ||
                                !HasStatusEffect(Buffs.EnhancedCrossReaping) && !HasStatusEffect(Buffs.EnhancedVoidReaping))
                                return OriginalHook(Gallows);
                        }
                    }

                    if (ActionReady(Gluttony) && !HasStatusEffect(Buffs.Enshrouded) && !HasStatusEffect(Buffs.SoulReaver))
                        return Gluttony;

                    if (IsEnabled(CustomComboPreset.RPR_GluttonyBloodSwathe_Sacrificium) &&
                        HasStatusEffect(Buffs.Enshrouded) && HasStatusEffect(Buffs.Oblatio))
                        return OriginalHook(Gluttony);

                    if (IsEnabled(CustomComboPreset.RPR_GluttonyBloodSwathe_BloodSwatheCombo) &&
                        (HasStatusEffect(Buffs.SoulReaver) || HasStatusEffect(Buffs.Executioner)))
                    {
                        if (HasStatusEffect(Buffs.EnhancedGibbet))
                            return OriginalHook(Gibbet);

                        if (HasStatusEffect(Buffs.EnhancedGallows) ||
                            !HasStatusEffect(Buffs.EnhancedGibbet) && !HasStatusEffect(Buffs.EnhancedGallows))
                            return OriginalHook(Gallows);
                    }

                    break;
                }
            }

            return actionID;
        }
    }

    internal class RPR_ArcaneCirclePlentifulHarvest : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.RPR_ArcaneCirclePlentifulHarvest;

        protected override uint Invoke(uint actionID) =>
            actionID is ArcaneCircle &&
            HasStatusEffect(Buffs.ImmortalSacrifice) &&
            LevelChecked(PlentifulHarvest)
                ? PlentifulHarvest
                : actionID;
    }

    internal class RPR_Regress : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.RPR_Regress;

        protected override uint Invoke(uint actionID) =>
            actionID is HellsEgress or HellsIngress &&
            GetStatusEffect(Buffs.Threshold)?.RemainingTime <= 9
                ? Regress
                : actionID;
    }

    internal class RPR_Soulsow : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.RPR_Soulsow;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (Harpe or Slice or SpinningScythe) &&
                actionID is not (ShadowOfDeath or BloodStalk))
                return actionID;

            bool[] soulSowOptions = RPR_SoulsowOptions;
            bool soulsowReady = ActionReady(Soulsow) && !HasStatusEffect(Buffs.Soulsow);

            // 設定陣列的長度來自使用者的設定檔,可能比這裡要求的 5 格短
            // (例如舊版設定檔的選項數較少),而 Length > 0 這個守衛擋不住
            // 索引 [1]~[4],長度 1~4 時會擲 IndexOutOfRangeException。
            // 越界一律當成「沒勾選」——與設定畫面補齊長度時填進去的值相同,
            // 所以長度足夠的情況下行為完全不變。
            bool SoulsowOption(int index) =>
                index < soulSowOptions.Length && soulSowOptions[index];

            return soulSowOptions.Length > 0 &&
                   (actionID is Harpe && SoulsowOption(0) ||
                    actionID is Slice && SoulsowOption(1) ||
                    actionID is SpinningScythe && SoulsowOption(2) ||
                    actionID is ShadowOfDeath && SoulsowOption(3) ||
                    actionID is BloodStalk && SoulsowOption(4)) && soulsowReady && !InCombat() ||
                   IsEnabled(CustomComboPreset.RPR_Soulsow_Combat) && actionID is Harpe && !HasBattleTarget()
                ? Soulsow
                : actionID;
        }
    }

    internal class RPR_EnshroudProtection : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.RPR_EnshroudProtection;

        protected override uint Invoke(uint actionID)
        {
            switch (actionID)
            {
                case Enshroud when IsEnabled(CustomComboPreset.RPR_TrueNorthEnshroud) &&
                                   (GetStatusEffectStacks(Buffs.SoulReaver) is 2 || HasStatusEffect(Buffs.Executioner)) &&
                                   Role.CanTrueNorth():
                    return Role.TrueNorth;

                case Enshroud:
                {
                    if (HasStatusEffect(Buffs.SoulReaver) || HasStatusEffect(Buffs.Executioner))
                    {
                        if (HasStatusEffect(Buffs.EnhancedGibbet))
                            return OriginalHook(Gibbet);

                        if (HasStatusEffect(Buffs.EnhancedGallows) ||
                            !HasStatusEffect(Buffs.EnhancedGibbet) && !HasStatusEffect(Buffs.EnhancedGallows))
                            return OriginalHook(Gallows);
                    }

                    break;
                }
            }

            return actionID;
        }
    }

    internal class RPR_CommunioOnGGG : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.RPR_CommunioOnGGG;

        protected override uint Invoke(uint actionID)
        {
            switch (actionID)
            {
                case Gibbet or Gallows when HasStatusEffect(Buffs.Enshrouded):
                {
                    if (Gauge is { LemureShroud: 1, VoidShroud: 0 } && LevelChecked(Communio))
                        return Communio;

                    if (IsEnabled(CustomComboPreset.RPR_LemureOnGGG) &&
                        Void >= 2 && LevelChecked(LemuresSlice) && CanWeave())
                        return OriginalHook(BloodStalk);

                    break;
                }

                case Guillotine when HasStatusEffect(Buffs.Enshrouded):
                {
                    if (Gauge is { LemureShroud: 1, VoidShroud: 0 } && LevelChecked(Communio))
                        return Communio;

                    if (IsEnabled(CustomComboPreset.RPR_LemureOnGGG) &&
                        Void >= 2 && LevelChecked(LemuresScythe) && CanWeave())
                        return OriginalHook(GrimSwathe);

                    break;
                }
            }

            return actionID;
        }
    }

    internal class RPR_EnshroudCommunio : CustomCombo
    {
        protected internal override CustomComboPreset Preset => CustomComboPreset.RPR_EnshroudCommunio;

        protected override uint Invoke(uint actionID)
        {
            switch (actionID)
            {
                case Enshroud when HasStatusEffect(Buffs.PerfectioParata):
                    return OriginalHook(Communio);

                case Enshroud when HasStatusEffect(Buffs.Enshrouded):
                    return Communio;

                default:
                    return actionID;
            }
        }
    }
}
