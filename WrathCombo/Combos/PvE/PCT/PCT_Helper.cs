#region Dependencies
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using System;
using System.Collections.Generic;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
using WrathCombo.Extensions;
#endregion

namespace WrathCombo.Combos.PvE;

internal partial class PCT
{
    #region Variables

    // Gauge Stuff
    internal static PCTGauge gauge = GetJobGauge<PCTGauge>();


    //Useful Bools
    internal static bool ScenicMuseReady => gauge.LandscapeMotifDrawn && ActionReady(ScenicMuse);
    internal static bool LivingMuseReady => ActionReady(LivingMuse) && gauge.CreatureMotifDrawn;
    internal static bool SteelMuseReady => ActionReady(SteelMuse) && !HasStatusEffect(Buffs.HammerTime) && gauge.WeaponMotifDrawn;
    internal static bool PortraitReady => ActionReady(MogoftheAges) && (gauge.MooglePortraitReady || gauge.MadeenPortraitReady);
    internal static bool CreatureMotifReady => !gauge.CreatureMotifDrawn && LevelChecked(CreatureMotif) && !HasStatusEffect(Buffs.StarryMuse);
    internal static bool WeaponMotifReady => !gauge.WeaponMotifDrawn && LevelChecked(WeaponMotif) && !HasStatusEffect(Buffs.StarryMuse) && !HasStatusEffect(Buffs.HammerTime);
    internal static bool LandscapeMotifReady => !gauge.LandscapeMotifDrawn && LevelChecked(LandscapeMotif) && !HasStatusEffect(Buffs.StarryMuse);
    internal static bool PaletteReady => PaletteReadyWith(ScenicCD, false);

    /// <param name="scenicCd"> 等星空構想用的冷卻（被爆發控制扣住時見 <see cref="PctBurstPolicy.ScenicCd" />）。 </param>
    /// <param name="alignOpen"> 爆發階段：調色值 ≥ 50 就放，不等星空構想。 </param>
    internal static bool PaletteReadyWith(float scenicCd, bool alignOpen) =>
        SubtractivePalette.LevelChecked() && !HasStatusEffect(Buffs.SubtractivePalette) && !HasStatusEffect(Buffs.MonochromeTones) &&
        (HasStatusEffect(Buffs.SubtractiveSpectrum) || gauge.PalleteGauge >= 50 && (alignOpen || scenicCd > 40) || gauge.PalleteGauge == 100);
    internal static bool HasPaint => gauge.Paint > 0;
    internal static bool BurstPhaseReady => LevelChecked(StarPrism) && InCombat() && (ScenicCD <= 5 || HasStatusEffect(Buffs.StarryMuse) && gauge.PalleteGauge >= 50);



    //Buff Tracking
    internal static float ScenicCD => GetCooldownRemainingTime(StarryMuse);
    internal static float SteelCD => GetCooldownRemainingTime(StrikingMuse);


    #endregion

    #region 爆發控制

    private static IBurstJob? _burstJob;
    private static bool[]? _simpleHold;

    /// <summary> 繪靈法師接爆發控制的轉接物件。 </summary>
    internal static IBurstJob BurstJob => _burstJob ??= new PctBurstJob();

    private sealed class PctBurstJob : IBurstJob
    {
        public string JobName => "繪靈法師";

        public BurstProfile Profile => PctBurstPolicy.Profile;

        public bool TryGetRowSettings(in BossHpWindowRow row, out int holdFrom, out int burstAt) =>
            BurstJobRows.RowSettings(Config.PCT_Burst_Participate, row, Config.PCT_Burst_HoldFrom, Config.PCT_Burst_BurstAt,
                out holdFrom, out burstAt);

        public string DescribeResources() =>
            $"調色值 {gauge.PalleteGauge}｜白色顏料 {gauge.Paint}｜" +
            $"動物構想 {(LevelChecked(LivingMuse) ? $"{GetRemainingCharges(LivingMuse)}/{GetMaxCharges(LivingMuse)} 次" : "未學")}｜" +
            $"武器構想 {(LevelChecked(SteelMuse) ? $"{GetRemainingCharges(SteelMuse)}/{GetMaxCharges(SteelMuse)} 次" : "未學")}｜" +
            $"星空構想冷卻 {(LevelChecked(ScenicMuse) ? $"{ScenicCD:F1} 秒" : "未學")}｜" +
            $"畫好：動物 {(gauge.CreatureMotifDrawn ? "是" : "否")}、武器 {(gauge.WeaponMotifDrawn ? "是" : "否")}、風景 {(gauge.LandscapeMotifDrawn ? "是" : "否")}";
    }

    /// <summary> 連段求值目標的爆發控制結論；<paramref name="target" />＝OptionalTarget，null 用目前目標。 </summary>
    internal static BurstContext BurstCtx(IGameObject? target) => BurstControl.Resolve(BurstJob, target ?? CurrentTarget);

    /// <summary> 保留勾選：簡易模式用預設、進階讀 <c>PCT_Burst_Hold</c>。 </summary>
    internal static bool[] BurstHold(bool simple) =>
        simple ? _simpleHold ??= BurstJobKit.DefaultMask(PctBurstPolicy.Profile) : Config.PCT_Burst_Hold;

    private static bool BurstHeld(in BurstContext ctx, bool[] on, PctBurstPolicy.Slot slot, in HoldFacts facts) =>
        BurstJobKit.Held(ctx, on, PctBurstPolicy.Profile, (int)slot, facts);

    /// <summary> 星空構想扣住中（已學會才算：沒學會時等它的對齊照舊）。 </summary>
    internal static bool ScenicHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && LevelChecked(ScenicMuse) && BurstHeld(ctx, on, PctBurstPolicy.Slot.StarryMuse, default);

    /// <summary> 重錘、動物構想、武器構想、莫古利、減色混合等星空構想用的冷卻。 </summary>
    internal static float ScenicCdFor(bool scenicHeld) => PctBurstPolicy.ScenicCd(scenicHeld, ScenicCD);

    internal static bool LivingHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, PctBurstPolicy.Slot.LivingMuse,
            HoldFacts.ForCharges(GetRemainingCharges(LivingMuse), GetMaxCharges(LivingMuse)));

    internal static bool MogHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, PctBurstPolicy.Slot.MogOfTheAges,
            PctBurstPolicy.MogFacts(GetRemainingCharges(LivingMuse), GetMaxCharges(LivingMuse)));

    internal static bool SteelHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, PctBurstPolicy.Slot.SteelMuse,
            HoldFacts.ForCharges(GetRemainingCharges(SteelMuse), GetMaxCharges(SteelMuse)));

    internal static bool PaletteHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, PctBurstPolicy.Slot.SubtractivePalette,
            PctBurstPolicy.PaletteFacts(gauge.PalleteGauge, HasStatusEffect(Buffs.SubtractiveSpectrum)));

    internal static bool CometHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, PctBurstPolicy.Slot.CometInBlack,
            PctBurstPolicy.CometFacts(gauge.PalleteGauge, gauge.Paint));

    #endregion

    #region Functions
    // 門檻 0 時不碰目標與首領判斷。
    internal static bool ScenicHpAllows(int hpStop, int scope) =>
        hpStop <= 0 || PctPolicy.ScenicHpAllows(GetTargetHPPercent(), hpStop, scope == 1, InBossEncounter());

    internal static bool HyperPhantasiaMovementPaint()
    //Increase priority for using casts as soon as possible to avoid losing DPS and ensure all abilities fit within buff windows
    //previously, there were situations where Wrath prioritized using Hammer Combo over casts during hyperphantasia, which would prevent us from generating Rainbow Bright in time when movement is required
    //so, if we have Hyperphantasia stacks and Inspiration is active from standing in PCT LeyLines, we burn it all down
    {
        if (GetStatusEffectStacks(Buffs.Hyperphantasia) > 0 && HasStatusEffect(Buffs.Inspiration) && HasPaint)
        {
            if ((IsEnabled(CustomComboPreset.PCT_ST_AdvancedMode_MovementOption_HolyInWhite) || IsEnabled(CustomComboPreset.PCT_ST_SimpleMode)) 
                && HolyInWhite.LevelChecked())
                return true;

            if ((IsEnabled(CustomComboPreset.PCT_ST_AdvancedMode_MovementOption_CometinBlack) || IsEnabled(CustomComboPreset.PCT_ST_SimpleMode)) 
                && CometinBlack.LevelChecked())
                return true;
        }
        return false;
    }


    internal static uint BurstWindow(uint actionId)
    {
        if (LandscapeMotifReady) //Emergency Landscape Paint if someone started a fight with no motifs.
            return OriginalHook(LandscapeMotif);        

        if (!HasStatusEffect(Buffs.StarryMuse))
        {
            if (SteelMuseReady && HasCharges(SteelMuse))
                return OriginalHook(SteelMuse);

            if (ActionReady(HammerStamp) && !HasStatusEffect(Buffs.StarryMuse) && ScenicCD < 1 && !JustUsed(HammerStamp, 3f) && GetStatusEffectStacks(Buffs.HammerTime) == 3)
                return HammerStamp;

            if (CanWeave() && ActionReady(SubtractivePalette) && !HasStatusEffect(Buffs.SubtractivePalette) && 
                !HasStatusEffect(Buffs.MonochromeTones) && IsOffCooldown(ScenicMuse) &&
                (HasStatusEffect(Buffs.SubtractiveSpectrum) || gauge.PalleteGauge >= 50))
                return SubtractivePalette;

            if (ScenicMuseReady && (CanDelayedWeave() || !CanWeave()) && IsOffCooldown(ScenicMuse)) // The !canweave option is specifically so that it can minimize drift IF it does not catch the delayed weave in time.
                return OriginalHook(ScenicMuse);            
        }

        if (HyperPhantasiaMovementPaint() && IsMoving())
            return HasStatusEffect(Buffs.MonochromeTones) ? OriginalHook(CometinBlack) : OriginalHook(HolyInWhite);

        if (HasStatusEffect(Buffs.SubtractivePalette) && (GetStatusEffectRemainingTime(Buffs.StarryMuse) > 10 || !HasStatusEffect(Buffs.StarryMuse)))
            return OriginalHook(BlizzardinCyan);

        if (HasStatusEffect(Buffs.StarryMuse) && GetStatusEffectRemainingTime(Buffs.StarryMuse) < 15)
        {
            if (CanWeave() && !HasStatusEffect(Buffs.MonochromeTones))
            {                
                if (ActionReady(SubtractivePalette) && !HasStatusEffect(Buffs.Starstruck) &&
                    !HasStatusEffect(Buffs.SubtractivePalette) && (HasStatusEffect(Buffs.SubtractiveSpectrum) || gauge.PalleteGauge >= 50))
                    return SubtractivePalette;
               
                if (PortraitReady && IsOffCooldown(OriginalHook(MogoftheAges)))
                    return OriginalHook(MogoftheAges);

                if (LivingMuseReady && !PortraitReady)
                    return OriginalHook(LivingMuse);
            }

            if (LevelChecked(CometinBlack) && HasStatusEffect(Buffs.MonochromeTones) && HasPaint && HasStatusEffect(Buffs.HammerTime))
                return OriginalHook(CometinBlack);  

            if (ActionReady(OriginalHook(HammerStamp)))
                return OriginalHook(HammerStamp);

            if (HasStatusEffect(Buffs.Starstruck))
                return StarPrism;

            if (HasStatusEffect(Buffs.RainbowBright))
                return RainbowDrip;

            if (CometinBlack.LevelChecked() && HasStatusEffect(Buffs.MonochromeTones) && HasPaint && !HasStatusEffect(Buffs.RainbowBright))
                return OriginalHook(CometinBlack);

            if (HasStatusEffect(Buffs.SubtractivePalette))
                return OriginalHook(BlizzardinCyan);
        }
        return actionId;
    }

   
    #endregion

    #region ID's

    public const byte JobID = 42;

    public const uint
        BlizzardinCyan = 34653,
        StoneinYellow = 34654,
        BlizzardIIinCyan = 34659,
        ClawMotif = 34666,
        ClawedMuse = 34672,
        CometinBlack = 34663,
        CreatureMotif = 34689,
        FireInRed = 34650,
        AeroInGreen = 34651,
        WaterInBlue = 34652,
        FireIIinRed = 34656,
        AeroIIinGreen = 34657,
        HammerMotif = 34668,
        WingedMuse = 34671,
        StrikingMuse = 34674,
        StarryMuse = 34675,
        HammerStamp = 34678,
        HammerBrush = 34679,
        PolishingHammer = 34680,
        HolyInWhite = 34662,
        StarrySkyMotif = 34669,
        LandscapeMotif = 34691,
        LivingMuse = 35347,
        MawMotif = 34667,
        MogoftheAges = 34676,
        PomMotif = 34664,
        PomMuse = 34670,
        RainbowDrip = 34688,
        RetributionoftheMadeen = 34677,
        ScenicMuse = 35349,
        Smudge = 34684,
        StarPrism = 34681,
        SteelMuse = 35348,
        SubtractivePalette = 34683,
        StoneIIinYellow = 34660,
        ThunderIIinMagenta = 34661,
        ThunderinMagenta = 34655,
        WaterinBlue = 34652,
        WeaponMotif = 34690,
        WingMotif = 34665;

    public static class Buffs
    {
        public const ushort
            SubtractivePalette = 3674,
            RainbowBright = 3679,
            HammerTime = 3680,
            MonochromeTones = 3691,
            StarryMuse = 3685,
            Hyperphantasia = 3688,
            Inspiration = 3689,
            SubtractiveSpectrum = 3690,
            Starstruck = 3681;
    }

    public static class Debuffs
    {

    }

    #endregion

    #region Openers

    internal static PCTopenerMaxLevel1 Opener1 = new();
    internal static PCTopenerMaxLevel2 Opener2 = new();

    private static PCTGauge Gauge = GetJobGauge<PCTGauge>();

    internal static WrathOpener Opener()
    {
        if (Opener1.LevelChecked && Config.PCT_Opener_Choice == 0)
            return Opener1;

        if (Opener2.LevelChecked && Config.PCT_Opener_Choice == 1)
            return Opener2;

        return WrathOpener.Dummy;
    }

    public static bool HasMotifs()
    {

        if (!Gauge.CanvasFlags.HasFlag(Dalamud.Game.ClientState.JobGauge.Enums.CanvasFlags.Pom))
            return false;

        if (!Gauge.CanvasFlags.HasFlag(Dalamud.Game.ClientState.JobGauge.Enums.CanvasFlags.Weapon))
            return false;

        if (!Gauge.CanvasFlags.HasFlag(Dalamud.Game.ClientState.JobGauge.Enums.CanvasFlags.Landscape))
            return false;

        return true;
    }

    internal class PCTopenerMaxLevel1 : WrathOpener
    {
        //2nd GCD Starry Opener
        public override int MinOpenerLevel => 100;

        public override int MaxOpenerLevel => 109;
        public override List<uint> OpenerActions { get; set; } =
        [
            RainbowDrip,
            PomMuse,
            StrikingMuse,
            WingMotif,
            StarryMuse, //5
            HammerStamp,
            SubtractivePalette,
            BlizzardinCyan,
            StoneinYellow,
            ThunderinMagenta,//10
            CometinBlack,
            WingedMuse,
            MogoftheAges,
            StarPrism,
            HammerBrush,//15
            PolishingHammer,
            RainbowDrip,
            Role.Swiftcast,
            ClawMotif,
            ClawedMuse,//20
        ];
        internal override UserData? ContentCheckConfig => Config.PCT_Balance_Content;

        public override List<(int[] Steps, uint NewAction, Func<bool> Condition)> SubstitutionSteps { get; set; } =
[
            ([8, 9, 10], BlizzardinCyan, () => OriginalHook(BlizzardinCyan) == BlizzardinCyan),
            ([8, 9, 10], StoneinYellow, () => OriginalHook(BlizzardinCyan) == StoneinYellow),
            ([8, 9, 10], ThunderinMagenta, () => OriginalHook(BlizzardinCyan) == ThunderinMagenta),
            ([11], HolyInWhite, () => !HasStatusEffect(Buffs.MonochromeTones)),
        ];
        public override List<(int[] Steps, Func<bool> Condition)> SkipSteps { get; set; } = [([17], () => !HasStatusEffect(Buffs.RainbowBright))];

        public override bool HasCooldowns()
        {
            if (!IsOffCooldown(StarryMuse))
                return false;

            if (GetRemainingCharges(LivingMuse) < 3)
                return false;

            if (GetRemainingCharges(SteelMuse) < 2)
                return false;

            if (!HasMotifs())
                return false;

            if (HasStatusEffect(Buffs.SubtractivePalette))
                return false;

            if (IsOnCooldown(Role.Swiftcast))
                return false;

            return true;
        }
    }

    internal class PCTopenerMaxLevel2 : WrathOpener
    {
        //3rd GCD Starry Opener
        public override int MinOpenerLevel => 100;

        public override int MaxOpenerLevel => 109;
        public override List<uint> OpenerActions { get; set; } =
        [
            RainbowDrip,
            StrikingMuse,
            HolyInWhite,
            PomMuse,
            WingMotif, //5 
            StarryMuse,
            HammerStamp,
            SubtractivePalette,
            BlizzardinCyan,
            BlizzardinCyan, //10
            BlizzardinCyan,
            CometinBlack,
            WingedMuse,
            MogoftheAges,
            StarPrism, //15
            HammerBrush,
            PolishingHammer,
            RainbowDrip,
            FireInRed,
            Role.Swiftcast, //20
            ClawMotif,
            ClawedMuse
        ];
        internal override UserData? ContentCheckConfig => Config.PCT_Balance_Content;

        public override List<(int[] Steps, Func<bool> Condition)> SkipSteps { get; set; } = [([18], () => !HasStatusEffect(Buffs.RainbowBright))];

        public override List<(int[] Steps, uint NewAction, Func<bool> Condition)> SubstitutionSteps { get; set; } =
        [
            ([3], CometinBlack, () => HasStatusEffect(Buffs.MonochromeTones)),
            ([9, 10, 11], BlizzardinCyan, () => OriginalHook(BlizzardinCyan) == BlizzardinCyan),
             ([9, 10, 11], StoneinYellow, () => OriginalHook(BlizzardinCyan) == StoneinYellow),
            ([9, 10, 11], ThunderinMagenta, () => OriginalHook(BlizzardinCyan) == ThunderinMagenta),
            ([12], HolyInWhite, () => !HasStatusEffect(Buffs.MonochromeTones)),
        ];

        public override bool HasCooldowns()
        {
            if (!IsOffCooldown(StarryMuse))
                return false;

            if (GetRemainingCharges(LivingMuse) < 3)
                return false;

            if (GetRemainingCharges(SteelMuse) < 2)
                return false;

            if (!HasMotifs())
                return false;

            if (HasStatusEffect(Buffs.SubtractivePalette))
                return false;

            if (IsOnCooldown(Role.Swiftcast))
                return false;

            return true;
        }
        
    }
#endregion
}