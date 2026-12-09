using Dalamud.Game.ClientState.JobGauge.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using System;
using System.Collections.Generic;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using static WrathCombo.Combos.PvE.VPR.Config;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
namespace WrathCombo.Combos.PvE;

internal partial class VPR
{
    internal static float IreCD =>
        GetCooldownRemainingTime(SerpentsIre);

    internal static bool InRange() =>
        IsInRange(CurrentTarget, 5f);

    internal static bool CappedOnCoils() =>
        TraitLevelChecked(Traits.EnhancedVipersRattle) && RattlingCoilStacks > 2 ||
        !TraitLevelChecked(Traits.EnhancedVipersRattle) && RattlingCoilStacks > 1;

    internal static bool HasRattlingCoilStack() =>
        RattlingCoilStacks > 0;

    internal static int CoilHold(int configured) =>
        VprPolicy.CoilHold(configured, TraitLevelChecked(Traits.EnhancedVipersRattle));

    internal static bool HasHindVenom() =>
        HasStatusEffect(Buffs.HindstungVenom) ||
        HasStatusEffect(Buffs.HindsbaneVenom);

    internal static bool HasFlankVenom() =>
        HasStatusEffect(Buffs.FlankstungVenom) ||
        HasStatusEffect(Buffs.FlanksbaneVenom);

    internal static bool NoSwiftscaled() =>
        !HasStatusEffect(Buffs.Swiftscaled);

    internal static bool NoHuntersInstinct() =>
        !HasStatusEffect(Buffs.HuntersInstinct);

    internal static bool NoVenom() =>
        !HasStatusEffect(Buffs.FlanksbaneVenom) &&
        !HasStatusEffect(Buffs.FlankstungVenom) &&
        !HasStatusEffect(Buffs.HindsbaneVenom) &&
        !HasStatusEffect(Buffs.HindstungVenom);

    /// <summary> 單體連擊第一段之後該接的第二段；0＝第二段還沒學會。 </summary>
    internal static uint SecondStepST() =>
        VprPolicy.SecondStepST(LevelChecked(HuntersSting), LevelChecked(SwiftskinsSting), LevelChecked(FlankstingStrike),
                HasHindVenom(), HasFlankVenom(),
                HasStatusEffect(Buffs.HuntersInstinct), GetStatusEffectRemainingTime(Buffs.HuntersInstinct),
                HasStatusEffect(Buffs.Swiftscaled), GetStatusEffectRemainingTime(Buffs.Swiftscaled)) switch
            {
                VprPolicy.SecondStep.Swiftskin => OriginalHook(ReavingFangs),
                VprPolicy.SecondStep.Hunters => OriginalHook(SteelFangs),
                _ => 0,
            };

    /// <summary> 範圍連擊第一段之後該接的第二段；0＝第二段還沒學會。 </summary>
    internal static uint SecondStepAoE() =>
        VprPolicy.SecondStepAoE(LevelChecked(HuntersBite), LevelChecked(SwiftskinsBite), LevelChecked(JaggedMaw),
                HasStatusEffect(Buffs.GrimhuntersVenom), HasStatusEffect(Buffs.GrimskinsVenom),
                HasStatusEffect(Buffs.HuntersInstinct), GetStatusEffectRemainingTime(Buffs.HuntersInstinct),
                HasStatusEffect(Buffs.Swiftscaled), GetStatusEffectRemainingTime(Buffs.Swiftscaled)) switch
            {
                VprPolicy.SecondStep.Swiftskin => OriginalHook(ReavingMaw),
                VprPolicy.SecondStep.Hunters => OriginalHook(SteelMaw),
                _ => 0,
            };

    /// <summary>
    ///     範圍技（壹之大牙，25 級）還沒學會時範圍預設改打單體 1-2 連擊；否則範圍預設回傳未學會的技能、自動循環整輪不出招。
    /// </summary>
    internal static uint LowLevelSTFallback()
    {
        if (ComboTimer > 0 && ComboAction is ReavingFangs or SteelFangs && SecondStepST() is var next and not 0)
            return next;

        if (LevelChecked(ReavingFangs) &&
            (HasStatusEffect(Buffs.HonedReavers) || !HasStatusEffect(Buffs.HonedSteel)))
            return OriginalHook(ReavingFangs);

        return SteelFangs;
    }

    /// <summary> 壹之蛇前的真北：只在兩發貳之蛇都站不到時開。 </summary>
    internal static bool TrueNorthBeforeVicewinder() =>
        Role.CanTrueNorth() &&
        VprPolicy.TrueNorthBeforeVicewinder(TargetNeedsPositionals(), OnTargetsFlank(), OnTargetsRear());

    /// <summary> 第二發貳之蛇（<paramref name="nextCoil" />）站錯方向而且真北可用。 </summary>
    internal static bool TrueNorthForSecondCoil(uint nextCoil) =>
        Role.CanTrueNorth() &&
        VprPolicy.SecondCoilWrongSide(TargetNeedsPositionals(), nextCoil == SwiftskinsCoil, OnTargetsFlank(), OnTargetsRear());

    #region 爆發控制

    private static IBurstJob? _burstJob;
    private static bool[]? _simpleHold;

    /// <summary> 毒蛇接爆發控制的轉接物件。 </summary>
    internal static IBurstJob BurstJob => _burstJob ??= new VprBurstJob();

    private sealed class VprBurstJob : IBurstJob
    {
        public string JobName => "毒蛇劍士";

        public BurstProfile Profile => VprBurstPolicy.Profile;

        public bool TryGetRowSettings(in BossHpWindowRow row, out int holdFrom, out int burstAt) =>
            BurstJobRows.RowSettings(VPR_Burst_Participate, row, VPR_Burst_HoldFrom, VPR_Burst_BurstAt, out holdFrom, out burstAt);

        public string DescribeResources() =>
            LevelChecked(Vicewinder)
                ? $"靈力值 {SerpentOffering}｜飛蛇之魂 {RattlingCoilStacks} 層｜蛇靈氣冷卻 {(LevelChecked(SerpentsIre) ? $"{IreCD:F1} 秒" : "未學")}｜" +
                  $"壹之蛇 {GetRemainingCharges(Vicewinder)}/{GetMaxCharges(Vicewinder)} 次"
                : "65 級前沒有可保留的技能";
    }

    /// <summary> 連段求值目標的爆發控制結論；<paramref name="target" />＝OptionalTarget，null 用目前目標。 </summary>
    internal static BurstContext BurstCtx(IGameObject? target) => BurstControl.Resolve(BurstJob, target ?? CurrentTarget);

    /// <summary> 保留勾選：簡易模式用預設、進階讀 <c>VPR_Burst_Hold</c>。 </summary>
    internal static bool[] BurstHold(bool simple) =>
        simple ? _simpleHold ??= BurstJobKit.DefaultMask(VprBurstPolicy.Profile) : VPR_Burst_Hold;

    private static bool BurstHeld(in BurstContext ctx, bool[] on, VprBurstPolicy.Slot slot, in HoldFacts facts) =>
        BurstJobKit.Held(ctx, on, VprBurstPolicy.Profile, (int)slot, facts);

    internal static bool IreHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, VprBurstPolicy.Slot.SerpentsIre, default);

    internal static bool ReawakenHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, VprBurstPolicy.Slot.Reawaken,
            VprBurstPolicy.ReawakenFacts(SerpentOffering, StatusLeft(Buffs.ReadyToReawaken)));

    internal static bool UncoiledHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, VprBurstPolicy.Slot.UncoiledFury,
            VprBurstPolicy.CoilFacts(RattlingCoilStacks, TraitLevelChecked(Traits.EnhancedVipersRattle)));

    internal static bool VicewinderHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, VprBurstPolicy.Slot.Vicewinder,
            HoldFacts.ForCharges(GetRemainingCharges(Vicewinder), GetMaxCharges(Vicewinder)));

    internal static bool VicepitHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, VprBurstPolicy.Slot.Vicepit,
            HoldFacts.ForCharges(GetRemainingCharges(Vicepit), GetMaxCharges(Vicepit)));

    /// <summary> 見 <see cref="VprBurstPolicy.ReawakenBurstNow" />。 </summary>
    internal static bool ReawakenBurstNow(in BurstContext ctx) =>
        ctx.Mode == BurstMode.Burst &&
        VprBurstPolicy.ReawakenBurstNow(ctx, SerpentOffering, HasStatusEffect(Buffs.ReadyToReawaken));

    // 不在身上＝0；在身上至少給一點點（剩餘時間讀到 0 的狀態也算在身上）。
    private static float StatusLeft(ushort id) =>
        HasStatusEffect(id) ? Math.Max(GetStatusEffectRemainingTime(id), 0.001f) : 0f;

    #endregion

    #region Reawaken

    /// <param name="burstNow"> 爆發控制要求現在開（<see cref="ReawakenBurstNow" />）；只略過時機判斷，前置條件照舊。 </param>
    internal static bool UseReawaken(bool burstNow = false)
    {
        if (LevelChecked(Reawaken) && !HasStatusEffect(Buffs.Reawakened) && InActionRange(Reawaken) &&
            !HasStatusEffect(Buffs.HuntersVenom) && !HasStatusEffect(Buffs.SwiftskinsVenom) &&
            !HasStatusEffect(Buffs.PoisedForTwinblood) && !HasStatusEffect(Buffs.PoisedForTwinfang) &&
            !IsEmpowermentExpiring(6) &&
            VprPolicy.ReawakenComboGate(ComboTimer, GCD,
                HasStatusEffect(Buffs.ReadyToReawaken), GetStatusEffectRemainingTime(Buffs.ReadyToReawaken)))
        {
            if (burstNow)
                return true;

            //Use whenever
            if (SerpentOffering >= 50 && TargetIsBoss() &&
                ((IsEnabled(CustomComboPreset.VPR_ST_SimpleMode) && GetTargetHPPercent() < 5) ||
                 (IsEnabled(CustomComboPreset.VPR_ST_AdvancedMode) && GetTargetHPPercent() < VPR_ST_ReAwaken_Threshold)))
                return true;

            //2min burst
            if (!JustUsed(SerpentsIre, 2.2f) && HasStatusEffect(Buffs.ReadyToReawaken) ||
                WasLastWeaponskill(Ouroboros) && SerpentOffering >= 50 && IreCD >= 50)
                return true;

            //1min
            if (SerpentOffering is >= 50 and <= 80 &&
                IreCD is >= 50 and <= 62)
                return true;

            //overcap protection
            if (SerpentOffering >= 100)
                return true;

            //non boss encounters
            if (((IsEnabled(CustomComboPreset.VPR_ST_SimpleMode) && !InBossEncounter()) ||
                 (IsEnabled(CustomComboPreset.VPR_ST_AdvancedMode) && VPR_ST_SerpentsIre_SubOption == 1 && !InBossEncounter())) &&
                SerpentOffering >= 50)
                return true;

            //Lower lvl
            if (SerpentOffering >= 50 &&
                WasLastWeaponskill(FourthGeneration) && !LevelChecked(Ouroboros) &&
                !(VprPolicy.SaveOfferingForIre(LevelChecked(SerpentsIre), IreCD) && InBossEncounter()))
                return true;
        }

        return false;
    }

    internal static bool ReawakenComboST(ref uint actionID)
    {
        if (HasStatusEffect(Buffs.Reawakened))
        {
        #region Pre Ouroboros

            if (!TraitLevelChecked(Traits.EnhancedSerpentsLineage))
                switch (AnguineTribute)
                {
                    case 4:
                        actionID = OriginalHook(SteelFangs);
                        return true;

                    case 3:
                        actionID = OriginalHook(ReavingFangs);
                        return true;

                    case 2:
                        actionID = OriginalHook(HuntersCoil);
                        return true;

                    case 1:
                        actionID = OriginalHook(SwiftskinsCoil);
                        return true;
                }

                #endregion

        #region With Ouroboros

            if (TraitLevelChecked(Traits.EnhancedSerpentsLineage))
                switch (AnguineTribute)
                {
                    case 5:
                        actionID = OriginalHook(SteelFangs);
                        return true;

                    case 4:
                        actionID = OriginalHook(ReavingFangs);
                        return true;

                    case 3:
                        actionID = OriginalHook(HuntersCoil);
                        return true;

                    case 2:
                        actionID = OriginalHook(SwiftskinsCoil);
                        return true;

                    case 1:
                        actionID = OriginalHook(Reawaken);
                        return true;
                }

                #endregion
        }

        return false;
    }

    internal static bool ReawakenComboAoE(ref uint actionID)
    {
        if (HasStatusEffect(Buffs.Reawakened))
        {
        #region Pre Ouroboros

            if (!TraitLevelChecked(Traits.EnhancedSerpentsLineage))
                switch (AnguineTribute)
                {
                    case 4:
                        actionID = OriginalHook(SteelMaw);
                        return true;

                    case 3:
                        actionID = OriginalHook(ReavingMaw);
                        return true;

                    case 2:
                        actionID = OriginalHook(HuntersDen);
                        return true;

                    case 1:
                        actionID = OriginalHook(SwiftskinsDen);
                        return true;
                }

                #endregion

        #region With Ouroboros

            if (TraitLevelChecked(Traits.EnhancedSerpentsLineage))
                switch (AnguineTribute)
                {
                    case 5:
                        actionID = OriginalHook(SteelMaw);
                        return true;

                    case 4:
                        actionID = OriginalHook(ReavingMaw);
                        return true;

                    case 3:
                        actionID = OriginalHook(HuntersDen);
                        return true;

                    case 2:
                        actionID = OriginalHook(SwiftskinsDen);
                        return true;

                    case 1:
                        actionID = OriginalHook(Reawaken);
                        return true;
                }

                #endregion
        }
        return false;
    }

    #endregion

    #region Combos

    internal static float GCD => GetCooldown(OriginalHook(ReavingFangs)).CooldownTotal;

    internal static bool IsHoningExpiring(float times)
    {
        float gcd = GCD * times;

        return HasStatusEffect(Buffs.HonedSteel) && GetStatusEffectRemainingTime(Buffs.HonedSteel) < gcd ||
               HasStatusEffect(Buffs.HonedReavers) && GetStatusEffectRemainingTime(Buffs.HonedReavers) < gcd;
    }

    internal static bool IsVenomExpiring(float times)
    {
        float gcd = GCD * times;

        return HasStatusEffect(Buffs.FlankstungVenom) && GetStatusEffectRemainingTime(Buffs.FlankstungVenom) < gcd ||
               HasStatusEffect(Buffs.FlanksbaneVenom) && GetStatusEffectRemainingTime(Buffs.FlanksbaneVenom) < gcd ||
               HasStatusEffect(Buffs.HindstungVenom) && GetStatusEffectRemainingTime(Buffs.HindstungVenom) < gcd ||
               HasStatusEffect(Buffs.HindsbaneVenom) && GetStatusEffectRemainingTime(Buffs.HindsbaneVenom) < gcd;
    }

    internal static bool IsEmpowermentExpiring(float times)
    {
        float gcd = GCD * times;

        return GetStatusEffectRemainingTime(Buffs.Swiftscaled) < gcd || GetStatusEffectRemainingTime(Buffs.HuntersInstinct) < gcd;
    }

    internal static unsafe bool IsComboExpiring(float times)
    {
        float gcd = GCD * times;

        return ActionManager.Instance()->Combo.Timer != 0 && ActionManager.Instance()->Combo.Timer < gcd;
    }

    #endregion

    #region Openers

    internal static WrathOpener Opener()
    {
        if (StandardOpener.LevelChecked)
            return StandardOpener;

        return WrathOpener.Dummy;
    }

    internal static VPRStandardOpener StandardOpener = new();

    internal class VPRStandardOpener : WrathOpener
    {
        public override int MinOpenerLevel => 100;

        public override int MaxOpenerLevel => 109;

        public override List<uint> OpenerActions { get; set; } =
        [
            ReavingFangs,
            SerpentsIre,
            SwiftskinsSting,
            Vicewinder,
            HuntersCoil,
            TwinfangBite,
            TwinbloodBite,
            SwiftskinsCoil,
            TwinbloodBite,
            TwinfangBite,
            Reawaken,
            FirstGeneration,
            FirstLegacy,
            SecondGeneration,
            SecondLegacy,
            ThirdGeneration,
            ThirdLegacy,
            FourthGeneration,
            FourthLegacy,
            Ouroboros,
            UncoiledFury, //21
            UncoiledTwinfang, //22
            UncoiledTwinblood, //23
            UncoiledFury, //24
            UncoiledTwinfang, //25
            UncoiledTwinblood, //26
            HindstingStrike,
            DeathRattle,
            Vicewinder,
            UncoiledFury, //30
            UncoiledTwinfang, //31
            UncoiledTwinblood, //32
            HuntersCoil, //33
            TwinfangBite, //34
            TwinbloodBite, //35
            SwiftskinsCoil, //36
            TwinbloodBite, //37
            TwinfangBite //38
        ];

        public override List<(int[], uint, Func<bool>)> SubstitutionSteps { get; set; } =
        [
            ([33], SwiftskinsCoil, () => OnTargetsRear()),
            ([34], TwinbloodBite, () => HasStatusEffect(Buffs.SwiftskinsVenom)),
            ([35], TwinfangBite, () => HasStatusEffect(Buffs.HuntersVenom)),
            ([36], HuntersCoil, () => SwiftskinsCoilReady),
            ([37], TwinfangBite, () => HasStatusEffect(Buffs.HuntersVenom)),
            ([38], TwinbloodBite, () => HasStatusEffect(Buffs.SwiftskinsVenom))
        ];

        public override List<(int[] Steps, Func<bool> Condition)> SkipSteps { get; set; } =
        [
            ([21, 22, 23, 24, 25, 26, 30, 31, 32], () => VPR_Opener_ExcludeUF)
        ];

        internal override UserData ContentCheckConfig => VPR_Balance_Content;

        public override bool HasCooldowns() =>
            IsOriginal(ReavingFangs) &&
            GetRemainingCharges(Vicewinder) is 2 &&
            IsOffCooldown(SerpentsIre);
    }

    #endregion

    #region Gauge

    internal static VPRGauge Gauge = GetJobGauge<VPRGauge>();

    internal static byte RattlingCoilStacks => Gauge.RattlingCoilStacks;

    internal static byte SerpentOffering => Gauge.SerpentOffering;

    internal static byte AnguineTribute => Gauge.AnguineTribute;

    internal static DreadCombo DreadCombo => Gauge.DreadCombo;

    internal static bool VicewinderReady => DreadCombo is DreadCombo.Dreadwinder;

    internal static bool HuntersCoilReady => DreadCombo is DreadCombo.HuntersCoil;

    internal static bool SwiftskinsCoilReady => DreadCombo is DreadCombo.SwiftskinsCoil;

    internal static bool VicepitReady => DreadCombo is DreadCombo.PitOfDread;

    internal static bool SwiftskinsDenReady => DreadCombo is DreadCombo.SwiftskinsDen;

    internal static bool HuntersDenReady => DreadCombo is DreadCombo.HuntersDen;

    #endregion

    #region ID's

    public const byte JobID = 41;

    public const uint
        ReavingFangs = 34607,
        ReavingMaw = 34615,
        Vicewinder = 34620,
        HuntersCoil = 34621,
        HuntersDen = 34624,
        HuntersSnap = 39166,
        Vicepit = 34623,
        RattlingCoil = 39189,
        Reawaken = 34626,
        SerpentsIre = 34647,
        SerpentsTail = 35920,
        Slither = 34646,
        SteelFangs = 34606,
        SteelMaw = 34614,
        SwiftskinsCoil = 34622,
        SwiftskinsDen = 34625,
        Twinblood = 35922,
        Twinfang = 35921,
        UncoiledFury = 34633,
        WrithingSnap = 34632,
        SwiftskinsSting = 34609,
        TwinfangBite = 34636,
        TwinbloodBite = 34637,
        UncoiledTwinfang = 34644,
        UncoiledTwinblood = 34645,
        HindstingStrike = 34612,
        DeathRattle = 34634,
        HuntersSting = 34608,
        HindsbaneFang = 34613,
        FlankstingStrike = 34610,
        FlanksbaneFang = 34611,
        HuntersBite = 34616,
        JaggedMaw = 34618,
        SwiftskinsBite = 34617,
        BloodiedMaw = 34619,
        FirstGeneration = 34627,
        FirstLegacy = 34640,
        SecondGeneration = 34628,
        SecondLegacy = 34641,
        ThirdGeneration = 34629,
        ThirdLegacy = 34642,
        FourthGeneration = 34630,
        FourthLegacy = 34643,
        Ouroboros = 34631,
        LastLash = 34635,
        TwinfangThresh = 34638,
        TwinbloodThresh = 34639;

    public static class Buffs
    {
        public const ushort
            FellhuntersVenom = 3659,
            FellskinsVenom = 3660,
            FlanksbaneVenom = 3646,
            FlankstungVenom = 3645,
            HindstungVenom = 3647,
            HindsbaneVenom = 3648,
            GrimhuntersVenom = 3649,
            GrimskinsVenom = 3650,
            HuntersVenom = 3657,
            SwiftskinsVenom = 3658,
            HuntersInstinct = 3668,
            Swiftscaled = 3669,
            Reawakened = 3670,
            ReadyToReawaken = 3671,
            PoisedForTwinfang = 3665,
            PoisedForTwinblood = 3666,
            HonedReavers = 3772,
            HonedSteel = 3672;
    }

    public static class Debuffs
    {
    }

    public static class Traits
    {
        public const uint
            EnhancedVipersRattle = 530,
            EnhancedSerpentsLineage = 533,
            SerpentsLegacy = 534;
    }

    #endregion
}
