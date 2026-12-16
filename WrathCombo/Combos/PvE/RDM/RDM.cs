using System;
using WrathCombo.Combos.PvE.Enums;
using WrathCombo.Core;
using WrathCombo.CustomComboNS;
using WrathCombo.Data;
using WrathCombo.Extensions;

namespace WrathCombo.Combos.PvE;

internal partial class RDM : Caster
{
    #region Simple Modes
    internal class RDM_ST_SimpleMode : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.RDM_ST_SimpleMode;
        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (Jolt or Jolt2 or Jolt3))
                return actionID;

            var burst = BurstContextFor(OptionalTarget);
            var b = BurstViewOf(burst, true);
            int manaLevel = ManaLevel(b);
            
            #region Special Content
            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();
                
            if (Variant.CanCure(CustomComboPreset.RDM_Variant_Cure, VariantCurePolicy.Health(Config.RDM_VariantCure)))
                return Variant.Cure;

            if (Variant.CanRampart(CustomComboPreset.RDM_Variant_Rampart))
                return Variant.Rampart;

            #endregion

            // 一鍵模式連段中途不衝回去；放在能力技區之前，插能力技的幀也續約。
            NoteMidComboApproach(OptionalTarget, false);
            
            #region OGCDs
            if (CanWeave())
            {
                if (ActionReady(Manafication) && BurstRules.GateOpen(burst, GateKind.AlignmentWait, EmboldenCD <= 5 || HasEmbolden) &&
                    !CanPrefulgence && !ManaficationWouldBreakCombo && !b.HoldManafication) 
                    return Manafication;
                
                if (ActionReady(Embolden) && !HasEmbolden && !b.HoldEmbolden) 
                    return Embolden;
                
                if (ActionReady(ContreSixte)) 
                    return ContreSixte;
                
                if (ActionReady(Fleche)) 
                    return Fleche;
                
                if (CanEngagement && BurstRules.GateOpen(burst, GateKind.AlignmentWait, PoolEngagement))  
                    return Engagement;
                
                if (CanCorps && InMeleeRange() && !IsMoving() && DashAllowed(Corpsacorps))
                    return Corpsacorps;
                
                if (CanPrefulgence)
                    return Prefulgence;
               
                if (CanViceOfThorns)
                    return ViceOfThorns;
               
                if (Role.CanLucidDream(8000))
                    return Role.LucidDreaming;
               
                if (CanAcceleration || CanAccelerationMovement) 
                    return Acceleration;
               
                if (CanSwiftcast || CanSwiftcastMovement)
                    return Role.Swiftcast;
            }
            #endregion
            
            #region Melee Combo and Finishers 
            if (ComboAction is Scorch && LevelChecked(Resolution) || ComboAction is Verholy or Verflare && LevelChecked(Scorch)) 
                return actionID;
            
            if (HasManaStacks) 
                return UseHolyFlare(actionID);
            
            if (InMeleeRange() && (HasEnoughManaForCombo || CanMagickedSwordplay))
            {
                if (ComboAction is Zwerchhau or EnchantedZwerchhau && LevelChecked(Redoublement)) 
                    return EnchantedRedoublement;
                
                if (ComboAction is Riposte or EnchantedRiposte && LevelChecked(Zwerchhau))
                    return EnchantedZwerchhau;
                
                if (ActionReady(EnchantedRiposte) && InMeleeRange() && !HasDualcast && !HasAccelerate && !HasSwiftcast &&
                    (HasEnoughManaToStartAt(manaLevel) || CanMagickedSwordplay)) 
                    return EnchantedRiposte;
            }
            #endregion
            
            #region GCD Casts
            if (CanInstantCast)
                return UseInstantCastST(actionID);
            
            if (CanGrandImpact)  
                return GrandImpact;
            
            if (UseVerStone())
                return Verstone;
            
            if (UseVerFire())
                return Verfire;

            return actionID;
            #endregion
        }
    }
    
    internal class RDM_AoE_SimpleMode : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.RDM_AoE_SimpleMode;
        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (Scatter or Impact))
                return actionID;

            var burst = BurstContextFor(OptionalTarget);
            var b = BurstViewOf(burst, true);
            int manaLevel = ManaLevel(b);
            
            #region Special Content
            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();
                
            if (Variant.CanCure(CustomComboPreset.RDM_Variant_Cure, VariantCurePolicy.Health(Config.RDM_VariantCure)))
                return Variant.Cure;

            if (Variant.CanRampart(CustomComboPreset.RDM_Variant_Rampart))
                return Variant.Rampart;
            #endregion
            
            #region OGCDs
            if (CanWeave())
            {
                if (ActionReady(Manafication) && BurstRules.GateOpen(burst, GateKind.AlignmentWait, EmboldenCD <= 5 || HasEmbolden) &&
                    !CanPrefulgence && !ManaficationWouldBreakCombo && !b.HoldManafication) 
                    return Manafication;
                
                if (ActionReady(Embolden) && !HasEmbolden && !b.HoldEmbolden) 
                    return Embolden;
                
                if (ActionReady(ContreSixte)) 
                    return ContreSixte;
                
                if (ActionReady(Fleche)) 
                    return Fleche;
                
                if (CanEngagement && BurstRules.GateOpen(burst, GateKind.AlignmentWait, PoolEngagement))  
                    return Engagement;
                
                if (CanCorps && InMeleeRange() && !IsMoving() && DashAllowed(Corpsacorps))
                    return Corpsacorps;
                
                if (CanPrefulgence)
                    return Prefulgence;
                
                if (CanViceOfThorns)
                    return ViceOfThorns;
                
                if (Role.CanLucidDream(8000))
                    return Role.LucidDreaming;
                
                if (CanAcceleration && PoolAllows(Acceleration, 1) || CanAccelerationMovement) 
                    return Acceleration;
                
                if (CanSwiftcast || CanSwiftcastMovement)
                    return Role.Swiftcast;
            }
            #endregion
            
            #region Melee Combo and Finishers 
            if (ComboAction is Scorch && LevelChecked(Resolution) || ComboAction is Verholy or Verflare && LevelChecked(Scorch)) 
                return actionID;
            
            if (HasManaStacks) 
                return UseHolyFlare(actionID);
            
            if (IsEnabled(CustomComboPreset.RDM_AoE_MeleeCombo))
            {
                if (ActionReady(Moulinet) && HasBattleTarget() && GetTargetDistance() < 8 &&
                    ((CanMagickedSwordplay || HasEnoughManaToStartAt(manaLevel)) && !HoldMoulinetForInstant ||
                     ComboAction is EnchantedMoulinet or Moulinet or EnchantedMoulinetDeux && HasEnoughManaForCombo))
                    return OriginalHook(Moulinet);
                
                if (!ActionReady(Moulinet) && InMeleeRange() && HasEnoughManaForCombo)
                {
                    if (ComboAction is Zwerchhau or EnchantedZwerchhau && LevelChecked(Redoublement))  
                        return EnchantedRedoublement;
                    if (ComboAction is Riposte or EnchantedRiposte && LevelChecked(Zwerchhau))
                        return EnchantedZwerchhau;
                    if (ActionReady(EnchantedRiposte) && !HasDualcast && !HasAccelerate && !HasSwiftcast && HasEnoughManaToStartAt(manaLevel)) 
                        return EnchantedRiposte; 
                }
            }
            #endregion
            
            #region GCD Casts
            if (CanGrandImpact)  
                return GrandImpact;
            
            if (!CanInstantCast)
                return UseThunderAeroAoE(actionID);
            
            return !LevelChecked(Scatter) ? UseInstantCastST(OriginalHook(Jolt)) : actionID;
            #endregion
        }
    }
    #endregion
    
    #region Advanced Modes
    internal class RDM_ST_DPS : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.RDM_ST_DPS;
        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (Jolt or Jolt2 or Jolt3))
                return actionID;

            var burst = BurstContextFor(OptionalTarget);
            var b = BurstViewOf(burst, false);
            int manaLevel = ManaLevel(b);

            // 起手走到第 2 步以後不插：接戰動作會吃掉起手排定的步驟。
            if (!(Opener().CurrentState == OpenerState.OpenerReady && Opener().OpenerStep > 1) &&
                TryEngage(OptionalTarget, false, out var engage))
                return engage;

            #region Opener
            // 起手只會因逾時失敗，插一個赤療傷後從同一步接著走；起手期間不放行的話整段起手都不會自補。
            if (IsEnabled(CustomComboPreset.RDM_ST_VerCure) && IsEnabled(CustomComboPreset.RDM_Balance_Opener) &&
                Opener().CurrentState == OpenerState.OpenerReady && !CanWeave() &&
                ShouldSelfVercure(Config.RDM_ST_VerCureThreshold, Config.RDM_ST_VerCureHardcastThreshold))
                return Vercure.Retarget([Jolt, Jolt2, Jolt3], VercureSelfResolver);

            if (IsEnabled(CustomComboPreset.RDM_Balance_Opener) && HasBattleTarget() &&
                Opener().FullOpener(ref actionID)) 
                return actionID;
            #endregion

            // 放在能力技區之前：插能力技的幀也要續約，否則要求會在兩個 GCD 之間過期。
            if (IsEnabled(CustomComboPreset.RDM_ST_MeleeCombo))
                NoteMidComboApproach(OptionalTarget, IsEnabled(CustomComboPreset.RDM_ST_MeleeCombo_MidComboGapCloser));
            
            #region Special Content
            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();
                
            if (Variant.CanCure(CustomComboPreset.RDM_Variant_Cure, VariantCurePolicy.Health(Config.RDM_VariantCure)))
                return Variant.Cure;

            if (Variant.CanRampart(CustomComboPreset.RDM_Variant_Rampart))
                return Variant.Rampart;
            #endregion

            #region OGCDs
            if (CanWeave())
            {
                // 減傷有時效，排在輸出能力技前面：提前 5 秒只有一兩個插入視窗。
                if (IsEnabled(CustomComboPreset.RDM_ST_Addle) && ShouldRaidwideAddle())
                    return Role.Addle;

                if (IsEnabled(CustomComboPreset.RDM_ST_MagickBarrier) && ShouldRaidwideMagickBarrier())
                    return MagickBarrier;

                if (IsEnabled(CustomComboPreset.RDM_ST_MeleeCombo_GapCloser) && !InMeleeRange() &&
                    ActionReady(Corpsacorps) && TimeStoodStill >= TimeSpan.FromSeconds(Config.RDM_ST_GapCloseCorpsacorps_Time) &&
                    (HasEnoughManaToStartAt(manaLevel) || CanMagickedSwordplay) && DashAllowed(Corpsacorps))
                    return Corpsacorps;
                 
                if (IsEnabled(CustomComboPreset.RDM_ST_Manafication) && ActionReady(Manafication) && BurstRules.GateOpen(burst, GateKind.AlignmentWait, EmboldenCD <= 5 || HasEmbolden) &&
                    BurstRules.GateOpen(burst, GateKind.TargetHpCutoff, BuffTrashGateOpen(Config.RDM_ST_ManaficationTrashFloor, OptionalTarget)) &&
                    !CanPrefulgence && !ManaficationWouldBreakCombo && !b.HoldManafication) 
                    return Manafication;
                
                if (IsEnabled(CustomComboPreset.RDM_ST_Embolden) && ActionReady(Embolden) && !HasEmbolden && !b.HoldEmbolden &&
                    BurstRules.GateOpen(burst, GateKind.TargetHpCutoff, BuffTrashGateOpen(Config.RDM_ST_EmboldenTrashFloor, OptionalTarget))) 
                    return Embolden;
                
                if (IsEnabled(CustomComboPreset.RDM_ST_ContreSixte) && ActionReady(ContreSixte)) 
                    return ContreSixte;
                
                if (IsEnabled(CustomComboPreset.RDM_ST_Fleche) && ActionReady(Fleche)) 
                    return Fleche;
                
                if (IsEnabled(CustomComboPreset.RDM_ST_Engagement) && CanEngagement && (IsNotEnabled(CustomComboPreset.RDM_ST_Engagement_Pooling) || BurstRules.GateOpen(burst, GateKind.AlignmentWait, PoolEngagement)))  
                    return Engagement;
                
                if (IsEnabled(CustomComboPreset.RDM_ST_Corpsacorps) && CanCorps && 
                    GetTargetDistance()<= Config.RDM_ST_Corpsacorps_Distance &&
                    TimeStoodStill >= TimeSpan.FromSeconds(Config.RDM_ST_Corpsacorps_Time) &&
                    DashAllowed(Corpsacorps))
                    return Corpsacorps;
                
                if (IsEnabled(CustomComboPreset.RDM_ST_Prefulgence) && CanPrefulgence)
                    return Prefulgence;
                
                if (IsEnabled(CustomComboPreset.RDM_ST_ViceOfThorns) && CanViceOfThorns)
                    return ViceOfThorns;
                
                if (IsEnabled(CustomComboPreset.RDM_ST_Lucid) && Role.CanLucidDream(Config.RDM_ST_Lucid_Threshold))
                    return Role.LucidDreaming;
                
                if (IsEnabled(CustomComboPreset.RDM_ST_Acceleration) && 
                    (CanAcceleration && PoolAllows(Acceleration, Config.RDM_ST_Acceleration_Charges) || 
                    CanAccelerationMovement && IsEnabled(CustomComboPreset.RDM_ST_Acceleration_Movement))) 
                    return Acceleration;
                
                if (IsEnabled(CustomComboPreset.RDM_ST_Swiftcast) && 
                    (!IsEnabled(CustomComboPreset.RDM_ST_SwiftcastMovement) && CanSwiftcast || CanSwiftcastMovement))
                    return Role.Swiftcast;
            }
            #endregion
            
            #region Melee Combo and Finishers 
            if (ComboAction is Scorch && LevelChecked(Resolution) || ComboAction is Verholy or Verflare && LevelChecked(Scorch)) 
                return actionID;

            if (IsEnabled(CustomComboPreset.RDM_ST_HolyFlare) && HasManaStacks) 
                return UseHolyFlare(actionID);
            
            if (IsEnabled(CustomComboPreset.RDM_ST_VerCure) &&
                ShouldSelfVercure(Config.RDM_ST_VerCureThreshold, Config.RDM_ST_VerCureHardcastThreshold))
                return Vercure.Retarget([Jolt, Jolt2, Jolt3], VercureSelfResolver);

            if (IsEnabled(CustomComboPreset.RDM_ST_MeleeCombo) )
            {
                if (IsEnabled(CustomComboPreset.RDM_ST_MeleeCombo_MidComboGapCloser) && ShouldGapCloseMidCombo(OptionalTarget))
                    return Corpsacorps;

                if ((InMeleeRange() || IsEnabled(CustomComboPreset.RDM_ST_MeleeCombo_MeleeCheck)) && (HasEnoughManaForCombo || CanMagickedSwordplay))
                {
                    if (ComboAction is Zwerchhau or EnchantedZwerchhau && LevelChecked(Redoublement)) 
                        return EnchantedRedoublement;
                    if (ComboAction is Riposte or EnchantedRiposte && LevelChecked(Zwerchhau))
                        return EnchantedZwerchhau;
                }
                
                if (IsEnabled(CustomComboPreset.RDM_ST_MeleeCombo_IncludeRiposte) && ActionReady(EnchantedRiposte) && 
                    InMeleeRange() && !HasDualcast && !HasAccelerate && !HasSwiftcast &&
                    (HasEnoughManaToStartAt(manaLevel) || CanMagickedSwordplay) &&
                    (CanMagickedSwordplay || MeleeStartOk(RdmPolicy.StMeleeComboSeconds))) 
                    return EnchantedRiposte;
            }
            #endregion
            
            #region GCD Casts
            if (IsEnabled(CustomComboPreset.RDM_ST_ThunderAero) && CanInstantCast)
                return UseInstantCastST(actionID);
            
            if (CanGrandImpact) 
                return GrandImpact;

            // 近戰外魔元快滿：在硬詠唱前用魔續斬，接下來的詠唱就不會溢出。
            var repriseOvercap = IsEnabled(CustomComboPreset.RDM_ST_Reprise_Overcap) && ShouldRepriseForOvercap(manaLevel);

            if (TightWindowInstantSetup(false, OptionalTarget, allowMoving: !repriseOvercap) is var stSetup and not 0)
                return stSetup;

            if (repriseOvercap)
                return EnchantedReprise;

            if (IsEnabled(CustomComboPreset.RDM_ST_FireStone))
            {
                if (UseVerStone())
                    return Verstone;
                if (UseVerFire())
                    return Verfire;
            }

            return actionID;
            #endregion
        }
    }
   
    internal class RDM_AoE_DPS : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.RDM_AoE_DPS;
        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (Scatter or Impact))
                return actionID;

            var burst = BurstContextFor(OptionalTarget);
            var b = BurstViewOf(burst, false);
            int manaLevel = ManaLevel(b);

            if (TryEngage(OptionalTarget, true, out var engage))
                return engage;

            #region Special Content
            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();
                
            if (Variant.CanCure(CustomComboPreset.RDM_Variant_Cure, VariantCurePolicy.Health(Config.RDM_VariantCure)))
                return Variant.Cure;

            if (Variant.CanRampart(CustomComboPreset.RDM_Variant_Rampart))
                return Variant.Rampart;
            #endregion

            #region OGCDs
            if (CanWeave())
            {
                if (IsEnabled(CustomComboPreset.RDM_AoE_Addle) && ShouldRaidwideAddle())
                    return Role.Addle;

                if (IsEnabled(CustomComboPreset.RDM_AoE_MagickBarrier) && ShouldRaidwideMagickBarrier())
                    return MagickBarrier;

                if (IsEnabled(CustomComboPreset.RDM_AoE_MeleeCombo_GapCloser) &&
                    (LevelChecked(Moulinet) && GetTargetDistance() > 8 || !LevelChecked(Moulinet) && !InMeleeRange()) &&
                    ActionReady(Corpsacorps) && TimeStoodStill >= TimeSpan.FromSeconds(Config.RDM_AoE_GapCloseCorpsacorps_Time) &&
                    (HasEnoughManaToStartAt(manaLevel) || CanMagickedSwordplay) && DashAllowed(Corpsacorps))
                    return Corpsacorps;
                 
                if (IsEnabled(CustomComboPreset.RDM_AoE_Manafication) && ActionReady(Manafication) && BurstRules.GateOpen(burst, GateKind.AlignmentWait, EmboldenCD <= 5 || HasEmbolden) &&
                    BurstRules.GateOpen(burst, GateKind.TargetHpCutoff, BuffTrashGateOpen(Config.RDM_AoE_ManaficationTrashFloor, OptionalTarget)) &&
                    !CanPrefulgence && !ManaficationWouldBreakCombo && !b.HoldManafication) 
                    return Manafication;
                
                if (IsEnabled(CustomComboPreset.RDM_AoE_Embolden) && ActionReady(Embolden) && !HasEmbolden && !b.HoldEmbolden &&
                    BurstRules.GateOpen(burst, GateKind.TargetHpCutoff, BuffTrashGateOpen(Config.RDM_AoE_EmboldenTrashFloor, OptionalTarget))) 
                    return Embolden;
                
                if (IsEnabled(CustomComboPreset.RDM_AoE_ContreSixte) && ActionReady(ContreSixte)) 
                    return ContreSixte;
                
                if (IsEnabled(CustomComboPreset.RDM_AoE_Fleche) && ActionReady(Fleche)) 
                    return Fleche;
                
                if (IsEnabled(CustomComboPreset.RDM_AoE_Engagement) && CanEngagement && (IsNotEnabled(CustomComboPreset.RDM_AoE_Engagement_Pooling) || BurstRules.GateOpen(burst, GateKind.AlignmentWait, PoolEngagement)))  
                    return Engagement;

                if (IsEnabled(CustomComboPreset.RDM_AoE_Corpsacorps) && CanCorps &&
                    GetTargetDistance() <= Config.RDM_AoE_Corpsacorps_Distance &&
                    TimeStoodStill >= TimeSpan.FromSeconds(Config.RDM_AoE_Corpsacorps_Time) &&
                    DashAllowed(Corpsacorps))
                    return Corpsacorps;
                    
                if (IsEnabled(CustomComboPreset.RDM_AoE_Prefulgence) && CanPrefulgence)
                    return Prefulgence;
                
                if (IsEnabled(CustomComboPreset.RDM_AoE_ViceOfThorns) && CanViceOfThorns)
                    return ViceOfThorns;
                
                if (IsEnabled(CustomComboPreset.RDM_AoE_Lucid) && Role.CanLucidDream(Config.RDM_AoE_Lucid_Threshold))
                    return Role.LucidDreaming;
                
                if (IsEnabled(CustomComboPreset.RDM_AoE_Acceleration) && 
                    (CanAcceleration && PoolAllows(Acceleration, Config.RDM_AoE_Acceleration_Charges) || 
                    CanAccelerationMovement && IsEnabled(CustomComboPreset.RDM_AoE_Acceleration_Movement))) 
                    return Acceleration;
                
                if (IsEnabled(CustomComboPreset.RDM_AoE_Swiftcast) && 
                    (!IsEnabled(CustomComboPreset.RDM_AoE_SwiftcastMovement) && CanSwiftcast || CanSwiftcastMovement))
                    return Role.Swiftcast;
            }
            #endregion
            
            #region Melee Combo and Finishers 
            if (ComboAction is Scorch && LevelChecked(Resolution) || ComboAction is Verholy or Verflare && LevelChecked(Scorch)) 
                return actionID;
            
            if (IsEnabled(CustomComboPreset.RDM_AoE_HolyFlare) && HasManaStacks) 
                return UseHolyFlare(actionID);   

            if (IsEnabled(CustomComboPreset.RDM_AoE_VerCure) &&
                ShouldSelfVercure(Config.RDM_AoE_VerCureThreshold, Config.RDM_AoE_VerCureHardcastThreshold))
                return Vercure.Retarget([Scatter, Impact], VercureSelfResolver);

            if (IsEnabled(CustomComboPreset.RDM_AoE_MeleeCombo))
            {
                if (ActionReady(Moulinet) && 
                    (IsNotEnabled(CustomComboPreset.RDM_AoE_MeleeCombo_Target) && !HasBattleTarget() || HasBattleTarget() && GetTargetDistance() < 8) &&
                    ((CanMagickedSwordplay || HasEnoughManaToStartAt(manaLevel)) && !HoldMoulinetForInstant &&
                     (CanMagickedSwordplay || MeleeStartOk(RdmPolicy.AoeMeleeComboSeconds)) ||
                     ComboAction is EnchantedMoulinet or Moulinet or EnchantedMoulinetDeux && HasEnoughManaForCombo))
                    return OriginalHook(Moulinet);
                
                if (!ActionReady(Moulinet) && InMeleeRange() && HasEnoughManaForCombo)
                {
                    if (ComboAction is Zwerchhau or EnchantedZwerchhau && LevelChecked(Redoublement)) 
                        return EnchantedRedoublement;
                    if (ComboAction is Riposte or EnchantedRiposte && LevelChecked(Zwerchhau))
                        return EnchantedZwerchhau;
                    if (ActionReady(EnchantedRiposte) && !HasDualcast && !HasAccelerate && !HasSwiftcast && HasEnoughManaToStartAt(manaLevel) &&
                        MeleeStartOk(RdmPolicy.StMeleeComboSeconds)) 
                        return EnchantedRiposte; 
                }
            }
            #endregion
            
            #region GCD Casts
            if (CanGrandImpact) 
                return GrandImpact;

            if (TightWindowInstantSetup(true, OptionalTarget) is var aoeSetup and not 0)
                return aoeSetup;
            
            // 沒有瞬發時一律退回 2 秒招，不管「赤中雷電／勁風」選項：回散碎／衝擊原 ID＝硬唱 5 秒。
            if (!CanInstantCast)
                return UseThunderAeroAoE(actionID);

            return !LevelChecked(Scatter) ? UseInstantCastST(OriginalHook(Jolt)) : actionID;
            #endregion
        }
    }
    #endregion
    
    #region Standalone Features
    internal class RDM_VariantVerCure : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.RDM_Variant_Cure2;

        protected override uint Invoke(uint actionID) =>
            actionID is Vercure && Variant.CanCure(Preset, 100)
                ? Variant.Cure
                : actionID;
    }
    
    internal class RDM_Verraise : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.RDM_Raise;
        protected override uint Invoke(uint actionID)
        {
            /*
            RDM_Verraise
            Swiftcast combos to Verraise when:
            - Swiftcast is on cooldown.
            - Swiftcast is available, but we have Dualcast (Dualcasting Verraise)
            Using this variation other than the alternate feature style, as Verraise is level 63
            and swiftcast is unlocked way earlier and in theory, on a hotbar somewhere
            */
            
            if (actionID != Role.Swiftcast)
                return actionID;

            if (Variant.CanRaise(CustomComboPreset.RDM_Variant_Raise))
                return IsEnabled(CustomComboPreset.RDM_Raise_Retarget)
                    ? Variant.Raise.Retarget(Role.Swiftcast,
                        SimpleTarget.Stack.AllyToRaise)
                    : Variant.Raise;

            if (LevelChecked(Verraise))
            {
                bool schwifty = HasStatusEffect(Role.Buffs.Swiftcast);
                if (schwifty || HasStatusEffect(Buffs.Dualcast))
                    return IsEnabled(CustomComboPreset.RDM_Raise_Retarget)
                        ? Verraise.Retarget(Role.Swiftcast,
                            SimpleTarget.Stack.AllyToRaise)
                        : Verraise;
                if (IsEnabled(CustomComboPreset.RDM_Raise_Vercure) &&
                    !schwifty &&
                    ActionReady(Vercure) &&
                    IsOnCooldown(Role.Swiftcast))
                    // 赤療傷只為了觸發連續詠唱：治療集合挑到屍體（例如正選著要復活的人）就改放自己，放屍體上必失敗。
                    return IsEnabled(CustomComboPreset.RDM_Raise_Retarget)
                        ? Vercure.Retarget(Role.Swiftcast,
                            SimpleTarget.Stack.AllyToHeal.IfAlive() ?? SimpleTarget.Self)
                        : Vercure;
            }

            // Else we just exit normally and return Swiftcast
            return actionID;
        }
    }
    
    internal class RDM_VerAero : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.RDM_VerAero;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (Veraero or Veraero3))
                return actionID;

            if (ComboAction is Scorch or Verholy or Verflare)
                return OriginalHook(Jolt);

            if (HasManaStacks)
                return UseHolyFlare(actionID);

            // 有瞬發（連續魔法／促進／即刻詠唱）時按鈕本身就是要的招，不換成詠唱技。
            if (IsEnabled(CustomComboPreset.RDM_VerAero_Stone) && CanVerStone && !CanInstantCast)
                return Verstone;

            if (!CanInstantCast)
                return OriginalHook(Jolt);

            return actionID;
        }
    }

    internal class RDM_VerThunder : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.RDM_VerThunder;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (Verthunder or Verthunder3))
                return actionID;

            if (ComboAction is Scorch or Verholy or Verflare) 
                return OriginalHook(Jolt);

            if (HasManaStacks) 
                return UseHolyFlare(actionID);

            if (IsEnabled(CustomComboPreset.RDM_VerThunder_Fire) && CanVerFire && !CanInstantCast) 
                return Verfire;
        
            if (!CanInstantCast)
                return OriginalHook(Jolt);
        
            return actionID;
        }
    }
    
    internal class RDM_ST_Melee_Combo : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.RDM_Riposte;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not Riposte)
                return actionID;
            
            if (IsEnabled(CustomComboPreset.RDM_Riposte_GapCloser) && ActionReady(Corpsacorps) && 
                (HasEnoughManaToStartStandalone || CanMagickedSwordplay) && !InMeleeRange()) 
                return Corpsacorps;
            
            if (IsEnabled(CustomComboPreset.RDM_Riposte_Finisher))
            {
                if (ComboAction is Scorch && LevelChecked(Resolution) || ComboAction is Verholy or Verflare && LevelChecked(Scorch)) 
                    return OriginalHook(Jolt);
                            
                if (HasManaStacks) 
                    return UseHolyFlare(actionID);
            }

            if (HasEnoughManaForCombo || CanMagickedSwordplay)
            {
                if (ComboAction is Zwerchhau or EnchantedZwerchhau && LevelChecked(Redoublement))  
                    return EnchantedRedoublement;
                                               
                if (ComboAction is Riposte or EnchantedRiposte && LevelChecked(Zwerchhau))
                    return EnchantedZwerchhau;
            }
            
            if (IsEnabled(CustomComboPreset.RDM_Riposte_NoWaste) && !HasEnoughManaToStartStandalone && !CanMagickedSwordplay)
                return All.SavageBlade;

            return actionID;
        }
    }
    
    internal class RDM_AOE_Melee_Combo : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.RDM_Moulinet;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not Moulinet)
                return actionID;
            
            if (IsEnabled(CustomComboPreset.RDM_Moulinet_GapCloser) && ActionReady(Corpsacorps) && 
                (HasEnoughManaToStartStandalone || CanMagickedSwordplay) && !InMeleeRange()) 
                return Corpsacorps;
            
            if (IsEnabled(CustomComboPreset.RDM_Moulinet_Finisher))
            {
                if (ComboAction is Scorch && LevelChecked(Resolution) || ComboAction is Verholy or Verflare && LevelChecked(Scorch)) 
                    return OriginalHook(Jolt);
                            
                if (HasManaStacks) 
                    return UseHolyFlare(actionID);
            }
            
            if (IsEnabled(CustomComboPreset.RDM_Moulinet_NoWaste) && 
                ComboAction is not (Moulinet or EnchantedMoulinet or EnchantedMoulinetDeux) && !HasEnoughManaToStartStandalone && !CanMagickedSwordplay)
                return All.SavageBlade;
            
            return actionID;
        }
    }

    internal class RDM_CorpsDisplacement : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.RDM_CorpsDisplacement;
        protected override uint Invoke(uint actionID) =>
            actionID is Displacement
            && LevelChecked(Displacement)
            && HasTarget()
            && GetTargetDistance() >= 5 ? Corpsacorps : actionID;
    }

    internal class RDM_EmboldenProtection: CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.RDM_EmboldenProtection;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not Embolden)
                return actionID;

            if (CanViceOfThorns)
                return ViceOfThorns;
            
            if (IsEnabled(CustomComboPreset.RDM_EmboldenManafication) && ActionReady(Manafication) &&
                (IsOnCooldown(Embolden) || HasStatusEffect(Buffs.Embolden, SimpleTarget.Self, true)))
                return Manafication;

            return ActionReady(Embolden) &&
                   HasStatusEffect(Buffs.EmboldenOthers, anyOwner: true)
                ? All.SavageBlade
                : actionID;
        }
    }

    internal class RDM_MagickProtection : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.RDM_MagickProtection;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not MagickBarrier)
                return actionID;
            
            if (IsEnabled(CustomComboPreset.RDM_MagickBarrierAddle))
            {
                if (Role.CanAddle() && CanNotMagickBarrier || 
                    GetCooldownRemainingTime(Role.Addle) < GetCooldownRemainingTime(MagickBarrier))
                    return HasStatusEffect(Debuffs.Addle, CurrentTarget, anyOwner: true) ? All.SavageBlade : Role.Addle;
            }
            
            if (ActionReady(MagickBarrier) && HasStatusEffect(Buffs.MagickBarrier, anyOwner: true))
                return All.SavageBlade;
            
            if (IsEnabled(CustomComboPreset.RDM_MagickBarrierAddle) && GetCooldownRemainingTime(Role.Addle) < GetCooldownRemainingTime(MagickBarrier))
                return Role.Addle;
            
            return actionID;
        }
    }
    
    internal class RDM_OGCDs : CustomCombo
    {
        protected internal override CustomComboPreset Preset { get; } = CustomComboPreset.RDM_OGCDs;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not Fleche)
                return actionID;

            if (ActionReady(Fleche))
                return Fleche;
            
            if (ActionReady(ContreSixte)) 
                return ContreSixte;
            
            if (HasStatusEffect(Buffs.ThornedFlourish))
                return ViceOfThorns;
            
            if (CanPrefulgence)
                return Prefulgence;
                
            if (GetRemainingCharges(Engagement) == 2 || 
                (HasEmbolden || !LevelChecked(Embolden) || IsNotEnabled(CustomComboPreset.RDM_OGCDs_EngagementPool)) & HasCharges(Engagement) ||
                GetRemainingCharges(Engagement) == 1 && GetCooldownChargeRemainingTime(Engagement) < EmboldenCD)
                return Engagement;
                
            if (GetRemainingCharges(Corpsacorps) == 2 && (InMeleeRange() || IsNotEnabled(CustomComboPreset.RDM_OGCDs_CorpsMelee)))
                return Corpsacorps;

            return GetCooldownRemainingTime(ContreSixte) < GetCooldownRemainingTime(Fleche) ? ContreSixte : actionID;
        }
    }
    #endregion 
}
