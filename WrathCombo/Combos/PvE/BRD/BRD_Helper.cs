#region Dependencies

using Dalamud.Game.ClientState.JobGauge.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Statuses;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using System;
using System.Collections.Generic;
using System.Linq;
using WrathCombo.Core;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;


#endregion

namespace WrathCombo.Combos.PvE;

internal partial class BRD
{
    #region Variables

    // Gauge Stuff
    internal static BRDGauge? gauge = GetJobGauge<BRDGauge>();
    internal static int SongTimerInSeconds => gauge.SongTimer / 1000;
    internal static bool SongNone => gauge.Song == Song.None;
    internal static bool SongWanderer => gauge.Song == Song.Wanderer;
    internal static bool SongMage => gauge.Song == Song.Mage;
    internal static bool SongArmy => gauge.Song == Song.Army;
    //Dot Management
    internal static Status? Purple => GetStatusEffect(Debuffs.CausticBite, CurrentTarget) ?? GetStatusEffect(Debuffs.VenomousBite, CurrentTarget);
    internal static Status? Blue => GetStatusEffect(Debuffs.Stormbite, CurrentTarget) ?? GetStatusEffect(Debuffs.Windbite, CurrentTarget);
    internal static float PurpleRemaining => Purple?.RemainingTime ?? 0;
    internal static float BlueRemaining => Blue?.RemainingTime ?? 0;
    internal static bool DebuffCapCanPurple => CanApplyStatus(CurrentTarget, Debuffs.CausticBite) || CanApplyStatus(CurrentTarget, Debuffs.VenomousBite);
    internal static bool DebuffCapCanBlue => CanApplyStatus(CurrentTarget, Debuffs.Stormbite) || CanApplyStatus(CurrentTarget, Debuffs.Windbite);

    //Useful Bools
    internal static bool BardHasTarget => HasBattleTarget();
    internal static bool CanBardWeave => CanWeave();
    internal static bool CanWeaveDelayed => CanDelayedWeave();
    internal static bool CanIronJaws => LevelChecked(IronJaws);
    internal static bool BuffTime => GetCooldownRemainingTime(RagingStrikes) < 2.7;

    /// <summary> 進階能力技閘門用；見 <see cref="BrdPolicy.RagingStrikesImminent" />。 </summary>
    internal static bool RagingImminent(bool ragingPresetOn) =>
        BrdPolicy.RagingStrikesImminent(ragingPresetOn, LevelChecked(RagingStrikes), RagingCD, ActionReady(RagingStrikes));
    internal static bool BuffWindow => HasStatusEffect(Buffs.RagingStrikes) && 
                                       (HasStatusEffect(Buffs.BattleVoice) || !LevelChecked(BattleVoice)) &&
                                       (HasStatusEffect(Buffs.RadiantFinale) || !LevelChecked(RadiantFinale));

    //Buff Tracking
    internal static float RagingCD => GetCooldownRemainingTime(RagingStrikes);
    internal static float BattleVoiceCD => GetCooldownRemainingTime(BattleVoice);
    internal static float EmpyrealCD => GetCooldownRemainingTime(EmpyrealArrow);
    internal static float RadiantCD => GetCooldownRemainingTime(RadiantFinale);
    internal static float RagingStrikesDuration => GetStatusEffectRemainingTime(Buffs.RagingStrikes);
    internal static float RadiantFinaleDuration => GetStatusEffectRemainingTime(Buffs.RadiantFinale);

    // Charge Tracking
    internal static uint RainOfDeathCharges => LevelChecked(RainOfDeath) ? GetRemainingCharges(RainOfDeath) : 0;
    internal static uint BloodletterCharges => GetRemainingCharges(Bloodletter);

    #endregion

    #region Functions

        #region Pooling
        // Pooled Apex Logic
        internal static bool UsePooledApex() =>
            BrdPolicy.PooledApex(gauge.SoulVoice, BuffWindow, RagingStrikesDuration, RagingCD,
                GetCooldown(HeavyShot).CooldownTotal);
    

        // Pitch Perfect Logic
        internal static bool PitchPerfected()
        {
           if (LevelChecked(PitchPerfect) && SongWanderer &&
                (gauge.Repertoire == 3 || LevelChecked(EmpyrealArrow) && gauge.Repertoire == 2 && EmpyrealCD < 2))
                return true;
        
           return false;
        }

        //Sidewinder Logic
        /// <param name="alignOpen"> 爆發控制放行「等猛者強擊」（<see cref="BrdBurstPolicy.AlignOpen" />）；預設照現行。 </param>
        internal static bool UsePooledSidewinder(bool alignOpen = false) =>
            BrdBurstPolicy.SidewinderWindow(BuffWindow, RagingStrikesDuration, RagingCD, alignOpen);

        //Bloodletter & Rain of Death Logic
        /// <param name="alignOpen"> 同 <see cref="UsePooledSidewinder" />。 </param>
        internal static bool UsePooledBloodRain(bool alignOpen = false)
        {
            if ((!WasLastAbility(Bloodletter) || !WasLastAbility(RainOfDeath) || !WasLastAbility(HeartbreakShot)) && 
               (EmpyrealCD > 2 || !LevelChecked(EmpyrealArrow)))
            {
                if (BloodletterCharges == 3 && TraitLevelChecked(Traits.EnhancedBloodletter) || 
                    BloodletterCharges == 2 && !TraitLevelChecked(Traits.EnhancedBloodletter) ||
                    BloodletterCharges > 0 && BrdBurstPolicy.BloodletterWindow(BuffWindow, RagingCD, alignOpen))
                    return true; 
            }
            return false;
        }
        #endregion

        #region Dot Management

        //Iron Jaws dot refreshing
        internal static bool UseIronJaws()
        {
            if (ActionReady(IronJaws) && Purple is not null && Blue is not null &&
                    (PurpleRemaining < 4 || BlueRemaining < 4))
                return true;
            return false;
        }

        //Blue dot application and low level refresh
        internal static bool ApplyBlueDot()
        {
            if (ActionReady(Windbite) && DebuffCapCanBlue && (Blue is null || !CanIronJaws && BlueRemaining < 4))
                return true;
            return false;
        }

        //Purple dot application and low level refresh
        internal static bool ApplyPurpleDot()
        {
            if (ActionReady(VenomousBite) && DebuffCapCanPurple && (Purple is null || !CanIronJaws && PurpleRemaining < 4))
                return true;
            return false;
        }

        //Raging jaws option dot refresh for snapshot
        internal static bool RagingJawsRefresh()
        {
            if (ActionReady(IronJaws) && HasStatusEffect(Buffs.RagingStrikes) && PurpleRemaining < 35 && BlueRemaining < 35)
                return true;
            return false;
        }

        /// <summary> 簡易模式的持續傷害血量閘門（門檻是簡易單體設定頁的三個值）。 </summary>
        internal static bool SimpleDotsAllowed() =>
            BrdPolicy.DotHpGate(GetTargetHPPercent(), InBossEncounter(), TargetIsBoss(),
                Config.BRD_ST_DPS_DotBossOption, Config.BRD_ST_DPS_DotBossAddsOption, Config.BRD_ST_DPS_DotTrashOption);

        /// <summary> 進階單體的持續傷害血量閘門（範圍進階 18 級前的單體退路也用這一份）。 </summary>
        internal static bool AdvDotsAllowed() =>
            GetTargetHPPercent() > BrdPolicy.AdvancedDotHpThreshold(InBossEncounter(), TargetIsBoss(),
                Config.BRD_Adv_DoT_SubOption, Config.BRD_Adv_DoT_Threshold, Config.BRD_Adv_DoT_BossAddsThreshold);

        /// <summary>
        ///     連珠箭（18 級）學會前範圍預設的 GCD 退路：照單體循環打，不回傳還沒學會的範圍技。
        ///     放在範圍預設最後，前面的增益與能力技照常。
        /// </summary>
        internal static uint LowLevelSTGcd(bool dotsAllowed)
        {
            if (HasStatusEffect(Buffs.HawksEye) || HasStatusEffect(Buffs.Barrage))
                return OriginalHook(StraightShot);

            if (dotsAllowed && ApplyBlueDot())
                return OriginalHook(Windbite);

            if (dotsAllowed && ApplyPurpleDot())
                return OriginalHook(VenomousBite);

            return OriginalHook(HeavyShot);
        }
        #endregion

        #region Buff Timing
        //RadiantFinale Buff
        internal static bool UseRadiantBuff(bool alignOpen = false)
        {
            if (ActionReady(RadiantFinale) && (RagingCD < 2.2 || alignOpen) && CanWeaveDelayed && !HasStatusEffect(Buffs.RadiantEncoreReady))
                return true;
            return false;
        } 

        //BattleVoice Buff
        internal static bool UseBattleVoiceBuff(bool alignOpen = false)
        {
            if (ActionReady(BattleVoice) && (HasStatusEffect(Buffs.RadiantFinale) || !LevelChecked(RadiantFinale) || alignOpen))
                return true;
            return false;
        }
    
        //RagingStrikes Buff
        internal static bool UseRagingStrikesBuff(bool alignOpen = false)
        {
            if (ActionReady(RagingStrikes) && (JustUsed(BattleVoice) || !LevelChecked(BattleVoice) || HasStatusEffect(Buffs.BattleVoice) || alignOpen))
                return true;
            return false;

        } 

        //Barrage Buff
        internal static bool UseBarrageBuff(bool alignOpen = false)
        {
            if (ActionReady(Barrage) && (HasStatusEffect(Buffs.RagingStrikes) || alignOpen) && !HasStatusEffect(Buffs.ResonantArrowReady))
                return true;
            return false;
        }
    #endregion

        #region Songs

    internal static bool WandererSong()
    {
        if (ActionReady(WanderersMinuet))
        {
            if (SongNone) // No song, use wanderer first
               return true;
                
            if (SongArmy && (CanWeaveDelayed || !BardHasTarget) && (SongTimerInSeconds <= 12 || gauge.Repertoire == 4)) //Transition to wanderer as soon as it is ready
                return true;
        }
        return false;
    }
    internal static bool MagesSong()
    {
        if (ActionReady(MagesBallad) && (CanBardWeave || !BardHasTarget))
        {
            if (SongNone && !ActionReady(WanderersMinuet)) //No song, Use Mages if wanderer is on cd or not aquaired yet
                return true;

            if (SongWanderer && SongTimerInSeconds <= 3 && gauge.Repertoire == 0) //Swap to mages after wanderer and no pitch perfect to spend
                return true;
        }
        return false;
    }

    internal static bool ArmySong()
    {
        if (ActionReady(ArmysPaeon) && (CanBardWeave || !BardHasTarget))
        {
            if (SongNone && !ActionReady(MagesBallad) && !ActionReady(WanderersMinuet)) //No song, Use army as last resort
                return true;

            if (SongMage && SongTimerInSeconds <= 3) //Transition to army after mages
                return true;
        }
        return false;
    }

    internal static bool SongChangeEmpyreal()
    {
        if (SongMage && SongTimerInSeconds <= 3 && ActionReady(ArmysPaeon) && ActionReady(EmpyrealArrow) && BardHasTarget && CanBardWeave) // Uses Empyreal before transiitoning to Army if possible
            return true;
        
        return false;
    }

    internal static bool SongChangePitchPerfect()
    {
        if (SongWanderer && SongTimerInSeconds <= 3 && gauge.Repertoire > 0 && BardHasTarget && CanBardWeave) // Dumps the Pitch perfect stacks before transition to mages
            return true;

        return false;
    }
    #endregion

        #region Warden Resolver
        [ActionRetargeting.TargetResolver]
        private static IGameObject? WardenResolver() =>
         GetPartyMembers()
              .Select(member => member.BattleChara)
              .Where(member => member.IsNotThePlayer() && !member.IsDead && member.IsCleansable() && InActionRange(TheWardensPaeon, member))          
              .FirstOrDefault();
        #endregion



    #endregion

    #region 爆發控制

    private static IBurstJob? _burstJob;
    private static bool[]? _simpleHold;

    /// <summary> 吟遊詩人接爆發控制的轉接物件（弓箭手也登記到這一份）。 </summary>
    internal static IBurstJob BurstJob => _burstJob ??= new BrdBurstJob();

    private sealed class BrdBurstJob : IBurstJob
    {
        public string JobName => "吟遊詩人";

        public BurstProfile Profile => BrdBurstPolicy.Profile;

        public bool TryGetRowSettings(in BossHpWindowRow row, out int holdFrom, out int burstAt) =>
            BurstJobRows.RowSettings(Config.BRD_Burst_Participate, row, Config.BRD_Burst_HoldFrom, Config.BRD_Burst_BurstAt,
                out holdFrom, out burstAt);

        public string DescribeResources() =>
            $"{RagingStrikes.ActionName()}冷卻 {RagingCD:F1} 秒｜" +
            $"{BattleVoice.ActionName()}冷卻 {(LevelChecked(BattleVoice) ? $"{BattleVoiceCD:F1} 秒" : "未學")}｜" +
            $"{OriginalHook(Bloodletter).ActionName()} {(LevelChecked(Bloodletter) ? $"{BloodletterCharges} 層" : "未學")}｜" +
            $"{Sidewinder.ActionName()}冷卻 {(LevelChecked(Sidewinder) ? $"{GetCooldownRemainingTime(Sidewinder):F1} 秒" : "未學")}｜" +
            $"靈魂之聲 {(LevelChecked(ApexArrow) ? gauge?.SoulVoice.ToString() ?? "?" : "未學")}";
    }

    /// <summary> 連段求值目標的爆發控制結論；<paramref name="target" />＝OptionalTarget，null 用目前目標。 </summary>
    internal static BurstContext BurstCtx(IGameObject? target) => BurstControl.Resolve(BurstJob, target ?? CurrentTarget);

    /// <summary> 保留勾選：簡易模式用預設、進階讀 <c>BRD_Burst_Hold</c>。 </summary>
    internal static bool[] BurstHold(bool simple) =>
        simple ? _simpleHold ??= BurstJobKit.DefaultMask(BrdBurstPolicy.Profile) : Config.BRD_Burst_Hold;

    /// <summary> 整段扣住的槽（猛者強擊、戰鬥之聲、紛亂箭、側風誘導箭、光明神的最終樂章）。 </summary>
    internal static bool BuffHeld(in BurstContext ctx, bool[] on, BrdBurstPolicy.Slot slot) =>
        ctx.Mode == BurstMode.Hold && BurstJobKit.Held(ctx, on, BrdBurstPolicy.Profile, (int)slot, default);

    internal static bool BloodletterHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstJobKit.Held(ctx, on, BrdBurstPolicy.Profile, (int)BrdBurstPolicy.Slot.Bloodletter,
            BrdBurstPolicy.BloodletterFacts(BloodletterCharges, TraitLevelChecked(Traits.EnhancedBloodletter)));

    internal static bool ApexHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstJobKit.Held(ctx, on, BrdBurstPolicy.Profile, (int)BrdBurstPolicy.Slot.ApexArrow,
            BrdBurstPolicy.ApexFacts(gauge?.SoulVoice ?? 0));

    /// <summary> 絕峰箭：<paramref name="legacy" />＝現行的放不放；見 <see cref="BrdBurstPolicy.ApexAllowed" />。 </summary>
    internal static bool ApexAllowed(bool legacy, bool alignOpen) =>
        BrdBurstPolicy.ApexAllowed(legacy, alignOpen, gauge?.SoulVoice ?? 0);

    #endregion

    #region ID's

    public const byte ClassID = 5;
    public const byte JobID = 23;

    public const uint
        HeavyShot = 97,
        StraightShot = 98,
        VenomousBite = 100,
        RagingStrikes = 101,
        QuickNock = 106,
        Barrage = 107,
        Bloodletter = 110,
        Windbite = 113,
        MagesBallad = 114,
        ArmysPaeon = 116,
        RainOfDeath = 117,
        BattleVoice = 118,
        EmpyrealArrow = 3558,
        WanderersMinuet = 3559,
        IronJaws = 3560,
        TheWardensPaeon = 3561,
        Sidewinder = 3562,
        PitchPerfect = 7404,
        Troubadour = 7405,
        CausticBite = 7406,
        Stormbite = 7407,
        RefulgentArrow = 7409,
        BurstShot = 16495,
        ApexArrow = 16496,
        Shadowbite = 16494,
        Ladonsbite = 25783,
        BlastArrow = 25784,
        RadiantFinale = 25785,
        WideVolley = 36974,
        HeartbreakShot = 36975,
        ResonantArrow = 36976,
        RadiantEncore = 36977;

    public static class Buffs
    {
        public const ushort
            RagingStrikes = 125,
            Barrage = 128,
            MagesBallad = 135,
            ArmysPaeon = 137,
            BattleVoice = 141,
            WanderersMinuet = 865,
            Troubadour = 1934,
            BlastArrowReady = 2692,
            RadiantFinale = 2722,
            ShadowbiteReady = 3002,
            HawksEye = 3861,
            ResonantArrowReady = 3862,
            RadiantEncoreReady = 3863;
    }

    public static class Debuffs
    {
        public const ushort
            VenomousBite = 124,
            Windbite = 129,
            CausticBite = 1200,
            Stormbite = 1201;
    }

    internal static class Traits
    {
        internal const ushort
            EnhancedBloodletter = 445;
    }

    #endregion

    #region Openers

    public static BRDStandard Opener1 = new();
    public static BRDAdjusted Opener2 = new();
    public static BRDComfy Opener3 = new();
    internal static WrathOpener Opener()
    {
        if (IsEnabled(CustomComboPreset.BRD_ST_AdvMode))
        {
            if (Config.BRD_Adv_Opener_Selection == 0 && Opener1.LevelChecked) return Opener1;
            if (Config.BRD_Adv_Opener_Selection == 1 && Opener2.LevelChecked) return Opener2;
            if (Config.BRD_Adv_Opener_Selection == 2 && Opener3.LevelChecked) return Opener3;
        }

        if (Opener1.LevelChecked) return Opener1;
        return WrathOpener.Dummy;
    }

    internal class BRDStandard : WrathOpener
    {
        public override List<uint> OpenerActions { get; set; } =
        [
            Stormbite,
            WanderersMinuet,
            EmpyrealArrow,
            CausticBite,
            BattleVoice,
            BurstShot,
            RadiantFinale,
            RagingStrikes,
            BurstShot,
            RadiantEncore,
            Barrage,
            RefulgentArrow,
            Sidewinder,
            ResonantArrow,
            EmpyrealArrow,
            BurstShot,
            BurstShot,
            IronJaws,
            BurstShot
        ];

        public override List<(int[], uint, Func<bool>)> SubstitutionSteps { get; set; } =
        [
            ([6, 9, 16, 17, 19], RefulgentArrow, () => HasStatusEffect(Buffs.HawksEye))
        ];

        public override List<int> DelayedWeaveSteps { get; set; } =
        [
            5
        ];
        public override int MinOpenerLevel => 100;
        public override int MaxOpenerLevel => 109;

        internal override UserData ContentCheckConfig => Config.BRD_Balance_Content;

        public override bool HasCooldowns() =>
            IsOffCooldown(WanderersMinuet) &&
            IsOffCooldown(BattleVoice) &&
            IsOffCooldown(RadiantFinale) &&
            IsOffCooldown(RagingStrikes) &&
            IsOffCooldown(Barrage) &&
            IsOffCooldown(Sidewinder);
    }

    internal class BRDAdjusted : WrathOpener
    {
        public override List<uint> OpenerActions { get; set; } =
        [
            HeartbreakShot,
            Stormbite,
            WanderersMinuet,
            EmpyrealArrow,
            CausticBite,
            BattleVoice,
            BurstShot,
            RadiantFinale,
            RagingStrikes,
            BurstShot,
            Barrage,
            RefulgentArrow,
            Sidewinder,
            RadiantEncore,
            ResonantArrow,
            EmpyrealArrow,
            BurstShot,
            BurstShot,
            IronJaws,
            BurstShot
        ];

        public override List<(int[], uint, Func<bool>)> SubstitutionSteps { get; set; } =
        [
            ([7, 10, 17, 18, 20], RefulgentArrow, () => HasStatusEffect(Buffs.HawksEye))
        ];

        public override List<int> DelayedWeaveSteps { get; set; } =
        [
            6
        ];

        public override int MinOpenerLevel => 100;
        public override int MaxOpenerLevel => 109;

        internal override UserData ContentCheckConfig => Config.BRD_Balance_Content;

        public override bool HasCooldowns() =>
            IsOffCooldown(WanderersMinuet) &&
            IsOffCooldown(BattleVoice) &&
            IsOffCooldown(RadiantFinale) &&
            IsOffCooldown(RagingStrikes) &&
            IsOffCooldown(Barrage) &&
            IsOffCooldown(Sidewinder);
    }

    internal class BRDComfy : WrathOpener
    {
        public override List<uint> OpenerActions { get; set; } =
        [
            Stormbite,
            HeartbreakShot,
            WanderersMinuet,
            CausticBite,
            EmpyrealArrow,
            RadiantFinale,
            BurstShot,
            BattleVoice,
            RagingStrikes,
            BurstShot,
            Barrage,
            RefulgentArrow,
            Sidewinder,
            RadiantEncore,
            ResonantArrow,
            BurstShot,
            EmpyrealArrow,
            BurstShot,
            IronJaws,
            BurstShot
        ];

        public override List<(int[], uint, Func<bool>)> SubstitutionSteps { get; set; } =
        [
            ([7, 10, 16, 18, 20], RefulgentArrow, () => HasStatusEffect(Buffs.HawksEye))
        ];

        public override int MinOpenerLevel => 100;
        public override int MaxOpenerLevel => 109;

        internal override UserData ContentCheckConfig => Config.BRD_Balance_Content;

        public override bool HasCooldowns() =>
            IsOffCooldown(WanderersMinuet) &&
            IsOffCooldown(BattleVoice) &&
            IsOffCooldown(RadiantFinale) &&
            IsOffCooldown(RagingStrikes) &&
            IsOffCooldown(Barrage) &&
            IsOffCooldown(Sidewinder);
    }

    #endregion
}
