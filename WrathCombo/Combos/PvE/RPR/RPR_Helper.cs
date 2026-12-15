using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using System;
using System.Collections.Generic;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using static WrathCombo.Combos.PvE.RPR.Config;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
namespace WrathCombo.Combos.PvE;

internal partial class RPR
{
    #region 爆發控制

    private static IBurstJob? _burstJob;
    private static bool[]? _simpleHold;

    /// <summary> 鐮刀接爆發控制的轉接物件。 </summary>
    internal static IBurstJob BurstJob => _burstJob ??= new RprBurstJob();

    private sealed class RprBurstJob : IBurstJob
    {
        public string JobName => "奪魂者";

        public BurstProfile Profile => RprBurstPolicy.Profile;

        public bool TryGetRowSettings(in BossHpWindowRow row, out int holdFrom, out int burstAt) =>
            BurstJobRows.RowSettings(RPR_Burst_Participate, row, RPR_Burst_HoldFrom, RPR_Burst_BurstAt, out holdFrom, out burstAt);

        public string DescribeResources() =>
            $"靈魂 {Soul}｜魂衣 {Shroud}｜" +
            $"靈魂切片 {(LevelChecked(SoulSlice) ? $"{GetRemainingCharges(SoulSlice)}/{GetMaxCharges(SoulSlice)} 次" : "未學")}｜" +
            $"暴食冷卻 {(LevelChecked(Gluttony) ? $"{GetCooldownRemainingTime(Gluttony):F1} 秒" : "未學")}｜" +
            $"神秘環冷卻 {(LevelChecked(ArcaneCircle) ? $"{GetCooldownRemainingTime(ArcaneCircle):F1} 秒" : "未學")}";
    }

    /// <summary> 連段求值目標的爆發控制結論；<paramref name="target" />＝OptionalTarget，null 用目前目標。 </summary>
    internal static BurstContext BurstCtx(IGameObject? target) => BurstControl.Resolve(BurstJob, target ?? CurrentTarget);

    /// <summary> 保留勾選：簡易模式用預設、進階讀 <c>RPR_Burst_Hold</c>。 </summary>
    internal static bool[] BurstHold(bool simple) =>
        simple ? _simpleHold ??= BurstJobKit.DefaultMask(RprBurstPolicy.Profile) : RPR_Burst_Hold;

    private static bool BurstHeld(in BurstContext ctx, bool[] on, RprBurstPolicy.Slot slot, in HoldFacts facts) =>
        BurstJobKit.Held(ctx, on, RprBurstPolicy.Profile, (int)slot, facts);

    /// <summary> 神秘環扣住中（已學會才算：沒學會時等它的對齊照舊）。 </summary>
    internal static bool ArcaneHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && LevelChecked(ArcaneCircle) && BurstHeld(ctx, on, RprBurstPolicy.Slot.ArcaneCircle, default);

    /// <summary> 暴食扣住中（已學會才算）。 </summary>
    internal static bool GluttonyHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && LevelChecked(Gluttony) && BurstHeld(ctx, on, RprBurstPolicy.Slot.Gluttony, default);

    internal static bool EnshroudHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, RprBurstPolicy.Slot.Enshroud,
            RprBurstPolicy.EnshroudFacts(Shroud, StatusLeft(Buffs.IdealHost)));

    /// <summary> 隱匿揮割／束縛揮割；<paramref name="sliceCapping" />＝這套循環算的「靈魂切片快溢出」。 </summary>
    internal static bool SoulSpenderHeld(in BurstContext ctx, bool[] on, uint spender, bool sliceCapping) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on,
            spender == GrimSwathe ? RprBurstPolicy.Slot.GrimSwathe : RprBurstPolicy.Slot.BloodStalk,
            RprBurstPolicy.SoulFacts(Soul, sliceCapping));

    /// <summary> 靈魂切片／靈魂鐮刀（共用充能）。 </summary>
    internal static bool SoulSliceHeld(in BurstContext ctx, bool[] on, uint action) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on,
            action == SoulScythe ? RprBurstPolicy.Slot.SoulScythe : RprBurstPolicy.Slot.SoulSlice,
            HoldFacts.ForCharges(GetRemainingCharges(SoulSlice), GetMaxCharges(SoulSlice)));

    internal static bool HarvestMoonHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, RprBurstPolicy.Slot.HarvestMoon, default);

    // 不在身上＝0；在身上至少給一點點（剩餘時間讀到 0 的狀態也算在身上）。
    private static float StatusLeft(ushort id) =>
        HasStatusEffect(id) ? Math.Max(GetStatusEffectRemainingTime(id), 0.001f) : 0f;

    #endregion

    #region Enshroud

    /// <param name="gluttonyOn"> 暴食會不會被自動放（進階模式的子項）；關掉時 88 級前不為暴食讓路。 </param>
    /// <param name="soulSliceOn"> 靈魂切片會不會被自動放；關掉時不為它讓路（否則永遠「快溢出」、夜遊魂衣永遠不開）。 </param>
    /// <param name="arcaneHeld"> 神秘環被爆發控制扣住：等它的對齊當成一整個冷卻之後（見 <see cref="RprBurstPolicy.ArcaneCd" />）。 </param>
    /// <param name="burstNow"> 爆發控制的爆發階段：前置條件照舊，只略過時機判斷。 </param>
    internal static bool UseEnshroud(bool gluttonyOn = true, bool soulSliceOn = true, bool arcaneHeld = false, bool burstNow = false)
    {
        if (LevelChecked(Enshroud) && (Shroud >= 50 || HasStatusEffect(Buffs.IdealHost)) &&
            !HasStatusEffect(Buffs.SoulReaver) && !HasStatusEffect(Buffs.Executioner) &&
            !HasStatusEffect(Buffs.PerfectioParata) && !HasStatusEffect(Buffs.Enshrouded) &&
            !IsComboExpiring(6))
        {
            if (burstNow)
                return true;

            float arcaneCd = RprBurstPolicy.ArcaneCd(arcaneHeld, GetCooldownRemainingTime(ArcaneCircle));

            // Before Plentiful Harvest
            if (!LevelChecked(PlentifulHarvest))
                return RprPolicy.EnshroudPrePlentifulOk(gluttonyOn && LevelChecked(Gluttony),
                    GetCooldownRemainingTime(Gluttony), soulSliceOn && SoulSliceCapping);

            // Shroud in Arcane Circle 
            if (HasStatusEffect(Buffs.ArcaneCircle))
                return true;

            // Prep for double Enshroud
            if (LevelChecked(PlentifulHarvest) &&
                arcaneCd <= GCD * 2 + 1.5)
                return true;

            //2nd part of Double Enshroud
            if (LevelChecked(PlentifulHarvest) &&
                JustUsed(PlentifulHarvest, 5))
                return true;

            //Natural Odd Minute Shrouds
            if (!HasStatusEffect(Buffs.ArcaneCircle) && !IsDebuffExpiring(5) &&
                arcaneCd is >= 50 and <= 65)
                return true;

            // Correction for 2 min windows 
            if (!HasStatusEffect(Buffs.ArcaneCircle) && !IsDebuffExpiring(5) &&
                Soul >= 90)
                return true;
        }

        return false;
    }

    #endregion

    #region SoD

    /// <param name="arcaneHeld"> 神秘環被爆發控制扣住（見 <see cref="RprBurstPolicy.ArcaneCd" />）。 </param>
    internal static bool UseShadowOfDeath(bool arcaneHeld = false)
    {
        float arcaneCd = RprBurstPolicy.ArcaneCd(arcaneHeld, GetCooldownRemainingTime(ArcaneCircle));
        bool arcaneOff = RprBurstPolicy.ArcaneOffCooldown(arcaneHeld, IsOffCooldown(ArcaneCircle));

        if (LevelChecked(ShadowOfDeath) && !HasStatusEffect(Buffs.SoulReaver) &&
            !HasStatusEffect(Buffs.Executioner) && !HasStatusEffect(Buffs.PerfectioParata) &&
            !HasStatusEffect(Buffs.ImmortalSacrifice) && !IsComboExpiring(3) &&
            CanApplyStatus(CurrentTarget, Debuffs.DeathsDesign) &&
            !JustUsed(ShadowOfDeath))
        {
            if (IsEnabled(CustomComboPreset.RPR_ST_SimpleMode))
            {
                if (!InBossEncounter() && LevelChecked(PlentifulHarvest) && !HasStatusEffect(Buffs.Enshrouded) &&
                    GetStatusEffectRemainingTime(Debuffs.DeathsDesign, CurrentTarget) <= 8)
                    return true;

                if (InBossEncounter())
                {
                    //1st part double enshroud
                    if (LevelChecked(PlentifulHarvest) && HasStatusEffect(Buffs.Enshrouded) &&
                        arcaneCd <= GCD * 2 + 1.5 && JustUsed(Enshroud))
                        return true;

                    //2nd part double enshroud
                    if (LevelChecked(PlentifulHarvest) && HasStatusEffect(Buffs.Enshrouded) &&
                        (arcaneCd <= GCD || arcaneOff) &&
                        (JustUsed(VoidReaping) || JustUsed(CrossReaping)))
                        return true;

                    //lvl 88+ general use
                    if (LevelChecked(PlentifulHarvest) && !HasStatusEffect(Buffs.Enshrouded) &&
                        GetStatusEffectRemainingTime(Debuffs.DeathsDesign, CurrentTarget) <= 8 &&
                        (arcaneCd > GCD * 8 || arcaneOff))
                        return true;

                    //below lvl 88 use
                    if (!LevelChecked(PlentifulHarvest) &&
                        GetStatusEffectRemainingTime(Debuffs.DeathsDesign, CurrentTarget) <= 8)
                        return true;
                }
            }

            if (IsEnabled(CustomComboPreset.RPR_ST_AdvancedMode))
            {
                if (RPR_ST_ArcaneCircle_SubOption == 1 && !InBossEncounter())
                {
                    if (!HasStatusEffect(Buffs.Enshrouded) &&
                        GetStatusEffectRemainingTime(Debuffs.DeathsDesign, CurrentTarget) <= RPR_SoDRefreshRange)
                        return true;
                }

                if (RPR_ST_ArcaneCircle_SubOption == 0 || InBossEncounter() ||
                    IsNotEnabled(CustomComboPreset.RPR_ST_ArcaneCircle))
                {
                    //1st part double enshroud
                    if (LevelChecked(PlentifulHarvest) && HasStatusEffect(Buffs.Enshrouded) &&
                        arcaneCd <= GCD * 2 + 1.5 && JustUsed(Enshroud))
                        return true;

                    //2nd part double enshroud
                    if (LevelChecked(PlentifulHarvest) && HasStatusEffect(Buffs.Enshrouded) &&
                        (arcaneCd <= GCD || arcaneOff) &&
                        (JustUsed(VoidReaping) || JustUsed(CrossReaping)))
                        return true;

                    //lvl 88+ general use
                    if (LevelChecked(PlentifulHarvest) && !HasStatusEffect(Buffs.Enshrouded) &&
                        GetStatusEffectRemainingTime(Debuffs.DeathsDesign, CurrentTarget) <= RPR_SoDRefreshRange &&
                        (arcaneCd > GCD * 8 || arcaneOff))
                        return true;

                    //below lvl 88 use
                    if (!LevelChecked(PlentifulHarvest) &&
                        GetStatusEffectRemainingTime(Debuffs.DeathsDesign, CurrentTarget) <= RPR_SoDRefreshRange)
                        return true;
                }
            }
        }

        return false;
    }

    #endregion

    #region Combos

    internal static float GCD => GetCooldown(Slice).CooldownTotal;

    /// <summary> 見 <see cref="RprPolicy.SoulSliceCapping" />；未學會時 false。 </summary>
    internal static bool SoulSliceCapping =>
        LevelChecked(SoulSlice) &&
        RprPolicy.SoulSliceCapping(GetRemainingCharges(SoulSlice), GetMaxCharges(SoulSlice),
            GetCooldownChargeRemainingTime(SoulSlice), GCD);

    internal static unsafe bool IsComboExpiring(float times)
    {
        float gcd = GCD * times;

        return ActionManager.Instance()->Combo.Timer != 0 && ActionManager.Instance()->Combo.Timer < gcd;
    }

    internal static bool IsDebuffExpiring(float times)
    {
        float gcd = GCD * times;

        return HasStatusEffect(Debuffs.DeathsDesign, CurrentTarget) && GetStatusEffectRemainingTime(Debuffs.DeathsDesign, CurrentTarget) < gcd;
    }

    #endregion

    #region Openers

    internal static WrathOpener Opener()
    {
        if (StandardOpener.LevelChecked)
            return StandardOpener;

        return WrathOpener.Dummy;
    }

    internal static RPRStandardOpener StandardOpener = new();

    internal class RPRStandardOpener : WrathOpener
    {
        public override int MinOpenerLevel => 100;

        public override int MaxOpenerLevel => 109;

        public override List<uint> OpenerActions { get; set; } =
        [
            Harpe,
            ShadowOfDeath,
            SoulSlice,
            ArcaneCircle,
            Gluttony,
            ExecutionersGibbet, //6
            ExecutionersGallows, //7
            SoulSlice,
            PlentifulHarvest,
            Enshroud,
            VoidReaping,
            Sacrificium,
            CrossReaping,
            LemuresSlice,
            VoidReaping,
            CrossReaping,
            LemuresSlice,
            Communio,
            Perfectio,
            UnveiledGibbet, //20
            Gibbet, //21
            ShadowOfDeath,
            Slice
        ];

        public override List<(int[] Steps, Func<bool> Condition)> SkipSteps { get; set; } =
        [
            ([1], () => RPR_Opener_StartChoice == 1)
        ];

        public override List<(int[], uint, Func<bool>)> SubstitutionSteps { get; set; } =
        [
            ([6], ExecutionersGallows, () => OnTargetsRear()),
            ([7], ExecutionersGibbet, () => HasStatusEffect(Buffs.EnhancedGibbet)),
            ([20], UnveiledGallows, () => HasStatusEffect(Buffs.EnhancedGallows)),
            ([21], Gallows, () => HasStatusEffect(Buffs.EnhancedGallows))
        ];

        internal override UserData ContentCheckConfig => RPR_Balance_Content;

        public override bool HasCooldowns() =>
            GetRemainingCharges(SoulSlice) is 2 &&
            IsOffCooldown(ArcaneCircle) &&
            IsOffCooldown(Gluttony);
    }

    #endregion

    #region Gauge

    internal static RPRGauge Gauge = GetJobGauge<RPRGauge>();

    internal static byte Shroud => Gauge.Shroud;

    internal static byte Soul => Gauge.Soul;

    internal static byte Lemure => Gauge.LemureShroud;

    internal static byte Void => Gauge.VoidShroud;

    #endregion

    #region ID's

    public const byte JobID = 39;

    public const uint

        // Single Target
        Slice = 24373,
        WaxingSlice = 24374,
        InfernalSlice = 24375,
        ShadowOfDeath = 24378,
        SoulSlice = 24380,

        // AoE
        SpinningScythe = 24376,
        NightmareScythe = 24377,
        WhorlOfDeath = 24379,
        SoulScythe = 24381,

        // Unveiled
        Gibbet = 24382,
        Gallows = 24383,
        Guillotine = 24384,
        UnveiledGibbet = 24390,
        UnveiledGallows = 24391,
        ExecutionersGibbet = 36970,
        ExecutionersGallows = 36971,
        ExecutionersGuillotine = 36972,

        // Reaver
        BloodStalk = 24389,
        GrimSwathe = 24392,
        Gluttony = 24393,

        // Sacrifice
        ArcaneCircle = 24405,
        PlentifulHarvest = 24385,

        // Enshroud
        Enshroud = 24394,
        Communio = 24398,
        LemuresSlice = 24399,
        LemuresScythe = 24400,
        VoidReaping = 24395,
        CrossReaping = 24396,
        GrimReaping = 24397,
        Sacrificium = 36969,
        Perfectio = 36973,

        // Miscellaneous
        HellsIngress = 24401,
        HellsEgress = 24402,
        Regress = 24403,
        Harpe = 24386,
        Soulsow = 24387,
        HarvestMoon = 24388;

    public static class Buffs
    {
        public const ushort
            SoulReaver = 2587,
            ImmortalSacrifice = 2592,
            ArcaneCircle = 2599,
            EnhancedGibbet = 2588,
            EnhancedGallows = 2589,
            EnhancedVoidReaping = 2590,
            EnhancedCrossReaping = 2591,
            EnhancedHarpe = 2845,
            Enshrouded = 2593,
            Soulsow = 2594,
            Threshold = 2595,
            BloodsownCircle = 2972,
            IdealHost = 3905,
            Oblatio = 3857,
            Executioner = 3858,
            PerfectioParata = 3860;
    }

    public static class Debuffs
    {
        public const ushort
            DeathsDesign = 2586;
    }

    #endregion
}
