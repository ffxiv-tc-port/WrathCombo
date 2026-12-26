#region

using System.Linq;
using WrathCombo.Core;
using WrathCombo.CustomComboNS;
using WrathCombo.Data;
using WrathCombo.Extensions;
using Preset = WrathCombo.Combos.CustomComboPreset;
using EZ = ECommons.Throttlers.EzThrottler;
using TS = System.TimeSpan;

// ReSharper disable AccessToStaticMemberViaDerivedType
// ReSharper disable UnusedType.Global
// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable InconsistentNaming
// ReSharper disable CheckNamespace

#endregion

namespace WrathCombo.Combos.PvE;

internal partial class WHM : Healer
{
    #region Simple DPS

    internal class WHM_ST_Simple_DPS : CustomCombo
    {
        protected internal override Preset Preset => Preset.WHM_ST_Simple_DPS;

        protected override uint Invoke(uint actionID)
        {
            var actionFound = StoneGlareList.Contains(actionID);

            if (!actionFound)
                return actionID;

            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();

            if (!InCombat()) return actionID;

            var burst = BurstCtx(OptionalTarget);
            bool[] hold = BurstHold(true);

            #region Weaves

            if (CanWeave())
            {
                if (Variant.CanRampart(Preset.WHM_DPS_Variant_Rampart))
                    return Variant.Rampart;

                if (ActionReady(PresenceOfMind) &&
                    ActionWatching.NumberOfGcdsUsed >= 3 &&
                    !HasStatusEffect(Buffs.SacredSight) &&
                    !BurstHeld(burst, hold, WhmBurstPolicy.Slot.PresenceOfMind))
                    return PresenceOfMind;

                // 打不到人時不回傳法令，否則排在後面的醒夢、變體技能每個織入窗都被擋掉。
                if (ActionReady(Assize) && AssizeInReach &&
                    !BurstHeld(burst, hold, WhmBurstPolicy.Slot.Assize))
                    return Assize;

                if (Role.CanLucidDream(7500))
                    return Role.LucidDreaming;

                if (Variant.CanSpiritDart(
                        Preset.WHM_DPS_Variant_SpiritDart))
                    return Variant.SpiritDart;
            }

            #endregion

            #region GCDS and Casts

            // DoTs
            if (NeedsDoT())
                return OriginalHook(Aero);

            // Glare IV
            if (HasStatusEffect(Buffs.SacredSight))
                return Glare4;
            
            // Blood Lily Spend
            if (BloodLilyReady && !BurstHeld(burst, hold, WhmBurstPolicy.Slot.AfflatusMisery))
                return AfflatusMisery;

            // Lily Heal Overcap
            if (ActionReady(AfflatusRapture) &&
                (FullLily || AlmostFullLily) && LilyDumpAllowed(burst, hold))
                return AfflatusRapture;

            if ((FullLily || AlmostFullLily) && SolaceForLilyOvercap && LilyDumpAllowed(burst, hold))
                return AfflatusSolace.RetargetIfEnabled(null, StoneGlareList.ToArray());
            
            #region Movement Options

            if (IsMoving())
            {
                var dotAction = OriginalHook(Aero);
                AeroList.TryGetValue(dotAction, out var dotDebuffID);
                var target = SimpleTarget.DottableEnemy(
                    dotAction, dotDebuffID, 0, 20, 99);
                if (IsEnabled(Preset.WHM_ST_MainCombo_Move_DoT) &&
                    target is not null)
                    return dotAction.Retarget(StoneGlareList.ToArray(), target);
            }

            #endregion

            return actionID;

            #endregion
        }
    }

    internal class WHM_AoE_Simple_DPS : CustomCombo
    {
        protected internal override Preset Preset => Preset.WHM_AoE_Simple_DPS;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (Holy or Holy3))
                return actionID;

            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();

            var burst = BurstCtx(OptionalTarget);
            bool[] hold = BurstHold(true);

            #region Weaves

            // 移動中也只在可以織入時插能力技：GCD 就緒時硬插會把瞬發 GCD 往後推。
            if (CanWeave())
            {
                if (ActionReady(Assize) && AssizeInReach &&
                    !BurstHeld(burst, hold, WhmBurstPolicy.Slot.Assize))
                    return Assize;

                if (ActionReady(PresenceOfMind) &&
                    ActionWatching.NumberOfGcdsUsed >= 4 &&
                    !HasStatusEffect(Buffs.SacredSight) &&
                    !BurstHeld(burst, hold, WhmBurstPolicy.Slot.PresenceOfMind))
                    return PresenceOfMind;

                if (Role.CanLucidDream(7500))
                    return Role.LucidDreaming;

                if (Variant.CanRampart(Preset.WHM_DPS_Variant_Rampart))
                    return Variant.Rampart;

                if (Variant.CanSpiritDart(Preset
                        .WHM_DPS_Variant_SpiritDart))
                    return Variant.SpiritDart;
            }

            #endregion

            #region GCDS and Casts

            // Glare IV
            if (HasStatusEffect(Buffs.SacredSight))
                return OriginalHook(Glare4);
            
            if (BloodLilyReady &&
                HasBattleTarget() && !BurstHeld(burst, hold, WhmBurstPolicy.Slot.AfflatusMisery))
                return AfflatusMisery;

            if (ActionReady(AfflatusRapture) &&
                (FullLily || AlmostFullLily) && LilyDumpAllowed(burst, hold))
                return AfflatusRapture;

            if ((FullLily || AlmostFullLily) && SolaceForLilyOvercap && LilyDumpAllowed(burst, hold))
                return AfflatusSolace.RetargetIfEnabled(null, [Holy, Holy3]);

            var dotAction = OriginalHook(Aero);
            AeroList.TryGetValue(dotAction, out var dotDebuffID);
            var target =
                SimpleTarget.DottableEnemy(dotAction, dotDebuffID, 30, 3, 4);

            if (ActionReady(dotAction) && target != null)
                return OriginalHook(Aero).Retarget([Holy, Holy3], target);

            #endregion

            // 45 級前沒有神聖：退回單體，不回傳沒學會的技能（自動循環會卡在範圍鎖）。
            if (!LevelChecked(Holy))
                return OriginalHook(Stone1);

            return actionID;
        }
    }

    #endregion

    #region DPS

    internal class WHM_ST_MainCombo : CustomCombo
    {
        protected internal override Preset Preset => Preset.WHM_ST_MainCombo;

        // 快捷列 hook 對每一格都呼叫 Invoke，所以按鈕清單共用、不每次新建。
        // 不變式：只拿來 Contains 與交給 Retarget（Register 會另複製一份），任何人都不可寫入。
        // 用 ??= 而不是欄位初始式：不替本類別加型別初始化，WHM 靜態欄位的初始化時機照舊。
        private static uint[]? _aeroButtons, _stone2Button, _stoneGlareButtons;

        protected override uint Invoke(uint actionID)
        {
            #region Button Selection
            
            var replacedAction = (int)Config.WHM_ST_MainCombo_Actions switch
            {
                1 => _aeroButtons ??= AeroList.Keys.ToArray(),
                2 => _stone2Button ??= [Stone2],
                _ => _stoneGlareButtons ??= StoneGlareList.ToArray(),
            };

            if (!replacedAction.Contains(actionID))
                return actionID;

            #endregion

            #region Opener

            if (IsEnabled(Preset.WHM_ST_MainCombo_Opener))
                if (Opener().FullOpener(ref actionID))
                    return actionID;

            #endregion

            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();

            if (!InCombat()) return actionID;

            var burst = BurstCtx(OptionalTarget);
            bool[] hold = BurstHold(false);

            #region Special Feature Raidwide

            if (RaidwideTemperance())
                return OriginalHook(Temperance);
            if (RaidwideAsylum())
                return Asylum.Retarget(actionID, SimpleTarget.Self);
            if (RaidwideLiturgyOfTheBell())
                return LiturgyOfTheBell.Retarget(actionID, SimpleTarget.Self);

            #endregion

            #region Weaves

            if (CanWeave())
            {
                if (Variant.CanRampart(Preset.WHM_DPS_Variant_Rampart))
                    return Variant.Rampart;

                if (IsEnabled(Preset.WHM_ST_MainCombo_PresenceOfMind) &&
                    ActionReady(PresenceOfMind) &&
                    ActionWatching.NumberOfGcdsUsed >= 3 &&
                    !HasStatusEffect(Buffs.SacredSight) &&
                    !BurstHeld(burst, hold, WhmBurstPolicy.Slot.PresenceOfMind))
                    return PresenceOfMind;

                if (IsEnabled(Preset.WHM_ST_MainCombo_Assize) &&
                    ActionReady(Assize) && AssizeInReach &&
                    !BurstHeld(burst, hold, WhmBurstPolicy.Slot.Assize))
                    return Assize;

                if (IsEnabled(Preset.WHM_ST_MainCombo_Lucid) &&
                    Role.CanLucidDream(Config.WHM_STDPS_Lucid))
                    return Role.LucidDreaming;

                if (Variant.CanSpiritDart(
                        Preset.WHM_DPS_Variant_SpiritDart))
                    return Variant.SpiritDart;
            }

            #endregion

            #region GCDS and Casts

            // DoTs
            if (IsEnabled(Preset.WHM_ST_MainCombo_DoT) && NeedsDoT())
                return OriginalHook(Aero);

            // Glare IV
            if (IsEnabled(Preset.WHM_ST_MainCombo_GlareIV) &&
                HasStatusEffect(Buffs.SacredSight))
                return Glare4;

            // Blood Lily Spend
            if (IsEnabled(Preset.WHM_ST_MainCombo_Misery_oGCD) &&
                BloodLilyReady && !BurstHeld(burst, hold, WhmBurstPolicy.Slot.AfflatusMisery))
                return AfflatusMisery;
            
            // Lily Heal Overcap
            if (IsEnabled(Preset.WHM_ST_MainCombo_LilyOvercap) &&
                ActionReady(AfflatusRapture) &&
                (FullLily || AlmostFullLily) && LilyDumpAllowed(burst, hold))
                return AfflatusRapture;

            if (IsEnabled(Preset.WHM_ST_MainCombo_LilyOvercap) &&
                (FullLily || AlmostFullLily) && SolaceForLilyOvercap && LilyDumpAllowed(burst, hold))
                return AfflatusSolace.RetargetIfEnabled(null, replacedAction);
            
            #region Movement Options

            if (IsMoving())
            {
                var dotAction = OriginalHook(Aero);
                AeroList.TryGetValue(dotAction, out var dotDebuffID);
                var target = SimpleTarget.DottableEnemy(
                    dotAction, dotDebuffID, 0, 30, 99);
                if (IsEnabled(Preset.WHM_ST_MainCombo_Move_DoT) &&
                    target is not null)
                    return dotAction.Retarget(replacedAction, target);
            }
            #endregion

            // Needed Because of Button Selection
            return OriginalHook(Stone1);

            #endregion
        }
    }

    internal class WHM_AoE_DPS : CustomCombo
    {
        protected internal override Preset Preset => Preset.WHM_AoE_DPS;

        private static int AssizeCount =>
            ActionWatching.CombatActions.Count(x => x == Assize);

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not (Holy or Holy3))
                return actionID;

            if (OccultCrescent.ShouldUsePhantomActions())
                return OccultCrescent.BestPhantomAction();

            var burst = BurstCtx(OptionalTarget);
            bool[] hold = BurstHold(false);

            #region Swiftcast Opener

            if (IsEnabled(Preset.WHM_AoE_DPS_SwiftHoly) &&
                ActionReady(Role.Swiftcast) &&
                AssizeCount == 0 && !IsMoving() && InCombat())
                return Role.Swiftcast;

            if (IsEnabled(Preset.WHM_AoE_DPS_SwiftHoly) &&
                WasLastAction(Role.Swiftcast))
                return actionID;

            #endregion

            #region Special Feature Raidwide

            if (RaidwideTemperance())
                return OriginalHook(Temperance);
            if (RaidwideAsylum())
                return Asylum.Retarget([Holy, Holy3], SimpleTarget.Self);
            if (RaidwideLiturgyOfTheBell())
                return LiturgyOfTheBell.Retarget([Holy, Holy3], SimpleTarget.Self);

            #endregion

            #region Weaves

            if (CanWeave())
            {
                if (IsEnabled(Preset.WHM_AoE_DPS_Assize) &&
                    ActionReady(Assize) && AssizeInReach &&
                    !BurstHeld(burst, hold, WhmBurstPolicy.Slot.Assize))
                    return Assize;

                if (IsEnabled(Preset.WHM_AoE_DPS_PresenceOfMind) &&
                    ActionReady(PresenceOfMind) &&
                    ActionWatching.NumberOfGcdsUsed >= 4 &&
                    !HasStatusEffect(Buffs.SacredSight) &&
                    !BurstHeld(burst, hold, WhmBurstPolicy.Slot.PresenceOfMind))
                    return PresenceOfMind;

                if (IsEnabled(Preset.WHM_AoE_DPS_Lucid) &&
                    Role.CanLucidDream(Config.WHM_AoEDPS_Lucid))
                    return Role.LucidDreaming;

                if (Variant.CanRampart(Preset.WHM_DPS_Variant_Rampart))
                    return Variant.Rampart;

                if (Variant.CanSpiritDart(Preset
                        .WHM_DPS_Variant_SpiritDart))
                    return Variant.SpiritDart;
            }

            #endregion

            #region GCDS and Casts

            // Glare IV
            if (IsEnabled(Preset.WHM_AoE_DPS_GlareIV) &&
                HasStatusEffect(Buffs.SacredSight))
                return OriginalHook(Glare4);
            
            if (IsEnabled(Preset.WHM_AoE_DPS_Misery) &&
                BloodLilyReady &&
                HasBattleTarget() && !BurstHeld(burst, hold, WhmBurstPolicy.Slot.AfflatusMisery))
                return AfflatusMisery;

            if (IsEnabled(Preset.WHM_AoE_DPS_LilyOvercap) &&
                ActionReady(AfflatusRapture) &&
                (FullLily || AlmostFullLily) && LilyDumpAllowed(burst, hold))
                return AfflatusRapture;

            if (IsEnabled(Preset.WHM_AoE_DPS_LilyOvercap) &&
                (FullLily || AlmostFullLily) && SolaceForLilyOvercap && LilyDumpAllowed(burst, hold))
                return AfflatusSolace.RetargetIfEnabled(null, [Holy, Holy3]);

            var dotAction = OriginalHook(Aero);
            AeroList.TryGetValue(dotAction, out var dotDebuffID);
            var target = SimpleTarget.DottableEnemy(dotAction, dotDebuffID,
                Config.WHM_AoE_MainCombo_DoT_HPThreshold,
                Config.WHM_AoE_MainCombo_DoT_Reapply,
                Config.WHM_AoE_MainCombo_DoT_MaxTargets);

            if (IsEnabled(Preset.WHM_AoE_MainCombo_DoT) &&
                ActionReady(dotAction) && target != null)
                return OriginalHook(Aero).Retarget([Holy, Holy3], target);

            #endregion

            if (!LevelChecked(Holy))
                return OriginalHook(Stone1);

            return actionID;
        }
    }

    #endregion

    #region Heals

    internal class WHM_ST_Heals : CustomCombo
    {
        protected internal override Preset Preset => Preset.WHM_STHeals;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not Cure)
                return actionID;

            #region Variables

            var healTarget = OptionalTarget ?? SimpleTarget.Stack.AllyToHeal;

            var canThinAir = LevelChecked(ThinAir) &&
                             !HasStatusEffect(Buffs.ThinAir) &&
                             GetRemainingCharges(ThinAir) >
                             Config.WHM_STHeals_ThinAir;

            #endregion

            #region Special Feature Raidwide

            if (RaidwideTemperance())
                return OriginalHook(Temperance);
            if (RaidwideAsylum())
                return Asylum.Retarget(Cure, SimpleTarget.Self);
            if (RaidwideLiturgyOfTheBell())
                return LiturgyOfTheBell.Retarget(Cure, SimpleTarget.Self);

            #endregion

            #region Priority Cleansing

            if (IsEnabled(Preset.WHM_STHeals_Esuna) &&
                ActionReady(Role.Esuna) &&
                HasCleansableDebuff(healTarget) &&
                EsunaAllowed(healTarget,
                    GetTargetHPPercent(
                        healTarget, Config.WHM_STHeals_IncludeShields) >=
                    Config.WHM_STHeals_Esuna,
                    Config.WHM_STHeals_EsunaCriticalHP,
                    Config.WHM_STHeals_IncludeShields))
                return Role.Esuna
                    .RetargetIfEnabled(OptionalTarget, Cure);

            #endregion

            if (IsEnabled(Preset.WHM_STHeals_Lucid) && CanWeave() &&
                Role.CanLucidDream(Config.WHM_STHeals_Lucid))
                return Role.LucidDreaming;

            // Divine Caress
            if (IsEnabled(Preset.WHM_STHeals_Temperance) &&
                HasStatusEffect(Buffs.DivineGrace) &&
                (!Config.WHM_STHeals_TemperanceOptions[1] || !InBossEncounter()) &&
                (!Config.WHM_STHeals_TemperanceOptions[0] || CanWeave()))
                return OriginalHook(Temperance);

            //Priority List
            for (var i = 0; i < Config.WHM_ST_Heals_Priority.Count; i++)
            {
                var index = Config.WHM_ST_Heals_Priority.IndexOf(i + 1);
                var config = GetMatchingConfigST(index, OptionalTarget,
                    out var spell, out var enabled);

                if (enabled)
                {
                    if (GetTargetHPPercent(healTarget,
                            Config.WHM_STHeals_IncludeShields) <= config &&
                        ActionReady(spell))
                        return spell.RetargetIfEnabled(OptionalTarget, Cure);
                }
            }

            if (LevelChecked(Cure2))
                return IsEnabled(Preset.WHM_STHeals_ThinAir) && canThinAir
                    ? ThinAir
                    : Cure2.RetargetIfEnabled(OptionalTarget, Cure);

            return Cure.RetargetIfEnabled(OptionalTarget);
        }
    }

    internal class WHM_AoEHeals : CustomCombo
    {
        protected internal override Preset Preset => Preset.WHM_AoEHeals;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not Medica1)
                return actionID;

            #region Variables

            var canThinAir = LevelChecked(ThinAir) &&
                             !HasStatusEffect(Buffs.ThinAir) &&
                             GetRemainingCharges(ThinAir) >
                             Config.WHM_AoEHeals_ThinAir;

            #endregion

            #region Special Feature Raidwide

            if (RaidwideTemperance())
                return OriginalHook(Temperance);
            if (RaidwideAsylum())
                return Asylum.Retarget(Medica1, SimpleTarget.Self);
            if (RaidwideLiturgyOfTheBell())
                return LiturgyOfTheBell.Retarget(Medica1, SimpleTarget.Self);

            #endregion

            if (IsEnabled(Preset.WHM_AoEHeals_Lucid) &&
                CanWeave() &&
                Role.CanLucidDream(Config.WHM_AoEHeals_Lucid))
                return Role.LucidDreaming;

            // Blood Overcap
            if (IsEnabled(Preset.WHM_AoEHeals_Misery) &&
                BloodLilyReady)
                return AfflatusMisery;

            //Priority List
            for (var i = 0; i < Config.WHM_AoE_Heals_Priority.Count; i++)
            {
                var index = Config.WHM_AoE_Heals_Priority.IndexOf(i + 1);
                var config = GetMatchingConfigAoE(index, OptionalTarget,
                    out var spell, out var enabled);

                if (enabled && GetPartyAvgHPPercent() <= config &&
                    ActionReady(spell))
                    return IsEnabled(Preset.WHM_AoEHeals_ThinAir) && canThinAir &&
                           spell is Cure3 or Medica2 or Medica3
                        ? ThinAir
                        : spell.RetargetIfEnabled(OptionalTarget, Medica1);
            }


            return actionID;
        }
    }

    #endregion

    #region Small Features

    internal class WHM_SolaceMisery : CustomCombo
    {
        protected internal override Preset Preset => Preset.WHM_SolaceMisery;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not AfflatusSolace)
                return actionID;

            if (BloodLilyReady)
                return AfflatusMisery;

            if (IsEnabled(Preset.WHM_Re_Solace))
                return AfflatusSolace.Retarget(SimpleTarget.Stack.AllyToHeal);

            return actionID;
        }
    }

    internal class WHM_RaptureMisery : CustomCombo
    {
        protected internal override Preset Preset => Preset.WHM_RaptureMisery;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not AfflatusRapture)
                return actionID;

            if (BloodLilyReady)
                return AfflatusMisery;

            return actionID;
        }
    }

    internal class WHM_CureSync : CustomCombo
    {
        protected internal override Preset Preset => Preset.WHM_CureSync;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not Cure)
                return actionID;

            if (!LevelChecked(Cure2))
                return IsEnabled(Preset.WHM_Re_Cure)
                    ? Cure.Retarget(Cure2, SimpleTarget.Stack.AllyToHeal)
                    : Cure;

            return IsEnabled(Preset.WHM_Re_Cure)
                ? Cure2.Retarget(SimpleTarget.Stack.AllyToHeal)
                : Cure2;
        }
    }

    internal class WHM_Raise : CustomCombo
    {
        protected internal override Preset Preset => Preset.WHM_Raise;

        protected override uint Invoke(uint actionID)
        {
            if (actionID != Role.Swiftcast)
                return actionID;

            var canThinAir = !HasStatusEffect(Buffs.ThinAir) && ActionReady
                (ThinAir);

            if (HasStatusEffect(Role.Buffs.Swiftcast))
                return IsEnabled(Preset.WHM_ThinAirRaise) && canThinAir ? ThinAir :
                    IsEnabled(Preset.WHM_Raise_Retarget) ? Raise.Retarget(
                        Role.Swiftcast,
                        SimpleTarget.Stack.AllyToRaise) : Raise;

            return actionID;
        }
    }

    internal class WHM_Mit_ST : CustomCombo
    {
        protected internal override Preset Preset => Preset.WHM_Mit_ST;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not Aquaveil)
                return actionID;

            var healTarget = SimpleTarget.Stack.AllyToHeal;
            var benisonShield = GetStatusEffect(Buffs.DivineBenison, healTarget);

            if (ActionReady(Aquaveil))
                return IsEnabled(Preset.WHM_Re_Aquaveil)
                    ? Aquaveil.Retarget(Aquaveil, SimpleTarget.Stack.AllyToHeal)
                    : Aquaveil;

            if (Config.WHM_AquaveilOptions[0] &&
                ActionReady(DivineBenison) &&
                benisonShield == null)
                return IsEnabled(Preset.WHM_Re_DivineBenison)
                    ? DivineBenison.Retarget(Aquaveil, SimpleTarget.Stack.AllyToHeal)
                    : DivineBenison;

            if (Config.WHM_AquaveilOptions[1] &&
                ActionReady(Tetragrammaton) &&
                GetTargetHPPercent(healTarget) < Config.WHM_Aquaveil_TetraThreshold)
                return IsEnabled(Preset.WHM_Re_Tetragrammaton)
                    ? Tetragrammaton.Retarget(Aquaveil, SimpleTarget.Stack
                        .AllyToHeal)
                    : Tetragrammaton;

            return actionID;
        }
    }

    internal class WHM_Mit_AoE : CustomCombo
    {
        protected internal override Preset Preset => Preset.WHM_Mit_AoE;

        protected override uint Invoke(uint actionID)
        {
            if (actionID is not Asylum)
                return actionID;

            var asylumTarget =
                (Config.WHM_AsylumOptions[0]
                    ? SimpleTarget.HardTarget.IfHostile()
                    : null) ??
                (Config.WHM_AsylumOptions[1]
                    ? SimpleTarget.HardTarget.IfFriendly()
                    : null) ??
                SimpleTarget.Self;

            if (ActionReady(OriginalHook(Temperance)) &&
                IsOnCooldown(Asylum))
                return OriginalHook(Temperance);

            return IsEnabled(Preset.WHM_Re_Asylum)
                ? Asylum.Retarget(Asylum, asylumTarget)
                : Asylum;
        }
    }

    internal class WHM_Retarget : CustomCombo
    {
        protected internal override Preset Preset => Preset.WHM_Retargets;

        protected override uint Invoke(uint actionID)
        {
            if (!EZ.Throttle("WHMRetargetingFeature", TS.FromSeconds(5)))
                return actionID;
            
            var healStack = SimpleTarget.Stack.AllyToHeal;

            if (IsEnabled(Preset.WHM_Re_Cure))
            {
                Cure.Retarget(healStack, dontCull: true);
                Cure2.Retarget(healStack, dontCull: true);
            }

            if (IsEnabled(Preset.WHM_Re_Solace))
                AfflatusSolace.Retarget(healStack, dontCull: true);

            if (IsEnabled(Preset.WHM_Re_Aquaveil))
                Aquaveil.Retarget(healStack, dontCull: true);

            if (IsEnabled(Preset.WHM_Re_LiturgyOfTheBell))
            {
                var bellTarget =
                    (Config.WHM_LiturgyOfTheBellOptions[0]
                        ? SimpleTarget.HardTarget.IfHostile()
                        : null) ??
                    (Config.WHM_LiturgyOfTheBellOptions[1]
                        ? SimpleTarget.HardTarget.IfFriendly()
                        : null) ??
                    SimpleTarget.Self;
                LiturgyOfTheBell.Retarget(bellTarget, dontCull: true);
            }

            if (IsEnabled(Preset.WHM_Re_Cure3))
                Cure3.Retarget(healStack, dontCull: true);

            if (IsEnabled(Preset.WHM_Re_Benediction))
                Benediction.Retarget(healStack, dontCull: true);

            if (IsEnabled(Preset.WHM_Re_Tetragrammaton))
                Tetragrammaton.Retarget(healStack, dontCull: true);

            if (IsEnabled(Preset.WHM_Re_Regen))
                Regen.Retarget(healStack, dontCull: true);

            if (IsEnabled(Preset.WHM_Re_DivineBenison))
                DivineBenison.Retarget(healStack, dontCull: true);

            return actionID;
        }
    }

    #endregion
}