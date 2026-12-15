using Dalamud.Game.ClientState.JobGauge.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using System.Collections.Generic;
using System.Linq;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using static WrathCombo.Combos.PvE.MNK.Config;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
namespace WrathCombo.Combos.PvE;

internal partial class MNK
{
    internal static float GCD =>
        GetCooldown(OriginalHook(Bootshine)).CooldownTotal;

    internal static bool M6SReady =>
        !HiddenFeaturesData.IsEnabledWith(CustomComboPreset.MNK_Hid_M6SHoldSquirrelBurst, () =>
            HiddenFeaturesData.Targeting.R6SSquirrel && CombatEngageDuration().TotalSeconds < 300);

    #region 爆發控制

    private static IBurstJob? _burstJob;
    private static bool[]? _simpleHold;

    /// <summary> 武僧接爆發控制的轉接物件（格鬥家也登記到這一份）。 </summary>
    internal static IBurstJob BurstJob => _burstJob ??= new MnkBurstJob();

    private sealed class MnkBurstJob : IBurstJob
    {
        public string JobName => "武僧";

        public BurstProfile Profile => MnkBurstPolicy.Profile;

        public bool TryGetRowSettings(in BossHpWindowRow row, out int holdFrom, out int burstAt) =>
            BurstJobRows.RowSettings(MNK_Burst_Participate, row, MNK_Burst_HoldFrom, MNK_Burst_BurstAt, out holdFrom, out burstAt);

        public string DescribeResources() =>
            $"鬥氣 {Chakra}｜震腳 {(LevelChecked(PerfectBalance) ? $"{GetRemainingCharges(PerfectBalance)}/{GetMaxCharges(PerfectBalance)} 次" : "未學")}｜" +
            $"義結金蘭冷卻 {CdText(Brotherhood)}｜紅蓮極意冷卻 {CdText(RiddleOfFire)}｜疾風極意冷卻 {CdText(RiddleOfWind)}";

        private static string CdText(uint id) => LevelChecked(id) ? $"{GetCooldownRemainingTime(id):F1} 秒" : "未學";
    }

    /// <summary> 連段求值目標的爆發控制結論；<paramref name="target" />＝OptionalTarget，null 用目前目標。 </summary>
    internal static BurstContext BurstCtx(IGameObject? target) => BurstControl.Resolve(BurstJob, target ?? CurrentTarget);

    /// <summary> 保留勾選：簡易模式用預設、進階讀 <c>MNK_Burst_Hold</c>。 </summary>
    internal static bool[] BurstHold(bool simple) =>
        simple ? _simpleHold ??= BurstJobKit.DefaultMask(MnkBurstPolicy.Profile) : MNK_Burst_Hold;

    private static bool BurstHeld(in BurstContext ctx, bool[] on, MnkBurstPolicy.Slot slot, in HoldFacts facts) =>
        BurstJobKit.Held(ctx, on, MnkBurstPolicy.Profile, (int)slot, facts);

    internal static bool PerfectBalanceHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, MnkBurstPolicy.Slot.PerfectBalance,
            HoldFacts.ForCharges(GetRemainingCharges(PerfectBalance), GetMaxCharges(PerfectBalance)));

    internal static bool BrotherhoodHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, MnkBurstPolicy.Slot.Brotherhood, default);

    internal static bool RiddleOfFireHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, MnkBurstPolicy.Slot.RiddleOfFire, default);

    internal static bool RiddleOfWindHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, MnkBurstPolicy.Slot.RiddleOfWind, default);

    #endregion

    #region 1-2-3

    internal static uint DetermineCoreAbility(uint actionId, bool useTrueNorthIfEnabled)
    {
        if (HasStatusEffect(Buffs.OpoOpoForm) || HasStatusEffect(Buffs.FormlessFist))
            return OpoOpo is 0 && LevelChecked(DragonKick)
                ? DragonKick
                : OriginalHook(Bootshine);

        if (HasStatusEffect(Buffs.RaptorForm))
            return Raptor is 0 && LevelChecked(TwinSnakes)
                ? TwinSnakes
                : LevelChecked(TrueStrike)
                    ? OriginalHook(TrueStrike)
                    : OriginalHook(Bootshine); // 正拳 4 級才學：連擊照樣可用，盜龍形不會白白過期

        if (HasStatusEffect(Buffs.CoeurlForm))
        {
            if (Coeurl is 0 && LevelChecked(Demolish))
                return !OnTargetsRear() &&
                       Role.CanTrueNorth() &&
                       useTrueNorthIfEnabled
                    ? TrueNorth
                    : Demolish;

            if (LevelChecked(SnapPunch))
                return !OnTargetsFlank() &&
                       Role.CanTrueNorth() &&
                       useTrueNorthIfEnabled
                    ? TrueNorth
                    : OriginalHook(SnapPunch);
        }

        return actionId;
    }

    #endregion

    #region Masterfull Blitz

    internal static bool InMasterfulRange()
    {
        if (NumberOfEnemiesInRange(ElixirField, null) >= 1 &&
            (OriginalHook(MasterfulBlitz) == ElixirField ||
             OriginalHook(MasterfulBlitz) == FlintStrike ||
             OriginalHook(MasterfulBlitz) == ElixirBurst ||
             OriginalHook(MasterfulBlitz) == RisingPhoenix))
            return true;

        if (NumberOfEnemiesInRange(TornadoKick, CurrentTarget) >= 1 &&
            (OriginalHook(MasterfulBlitz) == TornadoKick ||
             OriginalHook(MasterfulBlitz) == CelestialRevolution ||
             OriginalHook(MasterfulBlitz) == PhantomRush))
            return true;

        return false;
    }

    #endregion

    #region Buffs

    //RoF
    // brotherhoodBlocked：義結金蘭被選項或內容擋住、這場不會放＝當成沒學，紅蓮不等它。
    internal static bool UseRoF(bool brotherhoodBlocked = false) =>
        ActionReady(RiddleOfFire) &&
        !HasStatusEffect(Buffs.FiresRumination) &&
        (JustUsed(Brotherhood, GCD) ||
         (GetCooldownRemainingTime(Brotherhood) is > 50 and < 65) ||
         !LevelChecked(Brotherhood) ||
         brotherhoodBlocked ||
         HasStatusEffect(Buffs.Brotherhood));

    //Brotherhood
    // alignOpen：爆發或紅蓮被扣住時不等紅蓮冷卻（MnkBurstPolicy.AlignOpen）。
    internal static bool UseBrotherhood(bool alignOpen = false) =>
        ActionReady(Brotherhood) &&
        (GetCooldownRemainingTime(RiddleOfFire) < 1 || alignOpen);

    //RoW
    internal static bool UseRoW() =>
        ActionReady(RiddleOfWind) &&
        !HasStatusEffect(Buffs.WindsRumination);

    #endregion

    #region PB

    /// <param name="alignOpen"> 爆發或紅蓮被扣住時不等紅蓮／義結金蘭窗；仍要剛打完魔猿系（不打斷身形）。 </param>
    internal static bool UsePerfectBalanceST(bool alignOpen = false)
    {
        // 60 級前沒有必殺技：震腳只換來三發不帶身形效果的魔猿系，脈輪還會擋下一次震腳。
        if (ActionReady(PerfectBalance) && LevelChecked(MasterfulBlitz) &&
            !HasStatusEffect(Buffs.PerfectBalance) && !HasStatusEffect(Buffs.FormlessFist))
        {
            if (alignOpen && (JustUsed(OriginalHook(Bootshine)) || JustUsed(DragonKick)))
                return true;

            // Odd window
            if ((JustUsed(OriginalHook(Bootshine)) || JustUsed(DragonKick)) &&
                !JustUsed(PerfectBalance, 20) &&
                HasStatusEffect(Buffs.RiddleOfFire) && !HasStatusEffect(Buffs.Brotherhood))
                return true;

            // Even window
            if ((JustUsed(OriginalHook(Bootshine)) || JustUsed(DragonKick)) &&
                (GetCooldownRemainingTime(Brotherhood) <= GCD * 2 || HasStatusEffect(Buffs.Brotherhood)) &&
                (GetCooldownRemainingTime(RiddleOfFire) <= GCD * 2 || HasStatusEffect(Buffs.RiddleOfFire)))
                return true;

            // Low level
            if ((JustUsed(OriginalHook(Bootshine)) || JustUsed(DragonKick)) &&
                (HasStatusEffect(Buffs.RiddleOfFire) && !LevelChecked(Brotherhood) ||
                 !LevelChecked(RiddleOfFire)))
                return true;
        }

        return false;
    }

    /// <param name="alignOpen"> 見 <see cref="UsePerfectBalanceST" />。 </param>
    internal static bool UsePerfectBalanceAoE(bool alignOpen = false)
    {
        // 60 級前沒有必殺技：震腳只換來三發不帶身形效果的魔猿系，脈輪還會擋下一次震腳。
        if (ActionReady(PerfectBalance) && LevelChecked(MasterfulBlitz) &&
            !HasStatusEffect(Buffs.PerfectBalance) && !HasStatusEffect(Buffs.FormlessFist))
        {
            if (alignOpen)
                return true;

            //Initial/Failsafe
            if (GetRemainingCharges(PerfectBalance) == GetMaxCharges(PerfectBalance))
                return true;

            // Odd window
            if (HasStatusEffect(Buffs.RiddleOfFire) && !HasStatusEffect(Buffs.Brotherhood))
                return true;

            // Even window
            if ((GetCooldownRemainingTime(Brotherhood) <= GCD * 2 || HasStatusEffect(Buffs.Brotherhood)) &&
                (GetCooldownRemainingTime(RiddleOfFire) <= GCD * 2 || HasStatusEffect(Buffs.RiddleOfFire)))
                return true;

            // Low level
            if (HasStatusEffect(Buffs.RiddleOfFire) && !LevelChecked(Brotherhood) ||
                !LevelChecked(RiddleOfFire))
                return true;
        }

        return false;
    }

    #endregion

    #region PB Combo

    internal static bool DoPerfectBalanceComboST(ref uint actionID)
    {
        if (HasStatusEffect(Buffs.PerfectBalance))
        {
        #region Open Lunar

            if (!LunarNadi || BothNadisOpen || !SolarNadi && !LunarNadi)
            {
                switch (OpoOpo)
                {
                    case 0:
                        actionID = DragonKick;
                        return true;

                    case > 0:
                        actionID = OriginalHook(Bootshine);
                        return true;
                }
            }

        #endregion

        #region Open Solar

            if (!SolarNadi && !BothNadisOpen)
            {
                if (CoeurlChakra is 0)
                {
                    switch (Coeurl)
                    {
                        case 0:
                            actionID = Demolish;
                            return true;

                        case > 0:
                            actionID = OriginalHook(SnapPunch);
                            return true;
                    }
                }

                if (RaptorChakra is 0)
                {
                    switch (Raptor)
                    {
                        case 0:
                            actionID = TwinSnakes;
                            return true;

                        case > 0:
                            actionID = OriginalHook(TrueStrike);
                            return true;
                    }
                }

                if (OpoOpoChakra is 0)
                {
                    switch (OpoOpo)
                    {
                        case 0:
                            actionID = DragonKick;
                            return true;

                        case > 0:
                            actionID = OriginalHook(Bootshine);
                            return true;
                    }
                }
            }

        #endregion
        }
        return false;
    }

    internal static bool DoPerfectBalanceComboAoE(ref uint actionID)
    {
        if (HasStatusEffect(Buffs.PerfectBalance))
        {
        #region Open Lunar

            if (!LunarNadi || BothNadisOpen || !SolarNadi && !LunarNadi)
            {
                if (LevelChecked(ShadowOfTheDestroyer))
                {
                    actionID = ShadowOfTheDestroyer;
                    return true;
                }

                if (!LevelChecked(ShadowOfTheDestroyer))
                {
                    actionID = Rockbreaker;
                    return true;
                }
            }

        #endregion

        #region Open Solar

            if (!SolarNadi && !BothNadisOpen)
            {
                switch (GetStatusEffectStacks(Buffs.PerfectBalance))
                {
                    case 3:
                        actionID = OriginalHook(ArmOfTheDestroyer);
                        return true;

                    case 2:
                        actionID = FourPointFury;
                        return true;

                    case 1:
                        actionID = Rockbreaker;
                        return true;
                }
            }

        #endregion
        }
        return false;
    }

    #endregion

    #region Openers

    internal static WrathOpener Opener()
    {
        if (LLOpener.LevelChecked &&
            MNK_SelectedOpener == 0)
            return LLOpener;

        if (SLOpener.LevelChecked &&
            MNK_SelectedOpener == 1)
            return SLOpener;

        return WrathOpener.Dummy;
    }

    internal static MNKLLOpener LLOpener = new();
    internal static MNKSLOpener SLOpener = new();

    internal class MNKLLOpener : WrathOpener
    {
        public override int MinOpenerLevel => 100;

        public override int MaxOpenerLevel => 109;

        public override List<uint> OpenerActions { get; set; } =
        [
            DragonKick,
            PerfectBalance,
            LeapingOpo,
            DragonKick,
            Brotherhood,
            RiddleOfFire,
            LeapingOpo,
            TheForbiddenChakra,
            RiddleOfWind,
            ElixirBurst,
            DragonKick,
            WindsReply,
            FiresReply,
            LeapingOpo,
            PerfectBalance,
            DragonKick,
            LeapingOpo,
            DragonKick,
            ElixirBurst,
            LeapingOpo
        ];

        internal override UserData ContentCheckConfig => MNK_Balance_Content;

        public override bool HasCooldowns() =>
            GetRemainingCharges(PerfectBalance) is 2 &&
            IsOffCooldown(Brotherhood) &&
            IsOffCooldown(RiddleOfFire) &&
            IsOffCooldown(RiddleOfWind) &&
            Nadi is Nadi.None &&
            Raptor is 0 &&
            Coeurl is 0;
    }

    internal class MNKSLOpener : WrathOpener
    {
        public override int MinOpenerLevel => 100;

        public override int MaxOpenerLevel => 109;

        public override List<uint> OpenerActions { get; set; } =
        [
            DragonKick,
            PerfectBalance,
            TwinSnakes,
            Demolish,
            Brotherhood,
            RiddleOfFire,
            LeapingOpo,
            TheForbiddenChakra,
            RiddleOfWind,
            RisingPhoenix,
            DragonKick,
            WindsReply,
            FiresReply,
            LeapingOpo,
            PerfectBalance,
            DragonKick,
            LeapingOpo,
            DragonKick,
            ElixirBurst,
            LeapingOpo
        ];

        internal override UserData ContentCheckConfig => MNK_Balance_Content;

        public override bool HasCooldowns() =>
            GetRemainingCharges(PerfectBalance) is 2 &&
            IsOffCooldown(Brotherhood) &&
            IsOffCooldown(RiddleOfFire) &&
            IsOffCooldown(RiddleOfWind) &&
            Nadi is Nadi.None &&
            Raptor is 0 &&
            Coeurl is 0;
    }

    #endregion

    #region Gauge

    internal static MNKGauge Gauge = GetJobGauge<MNKGauge>();

    internal static byte Chakra => Gauge.Chakra;

    internal static int OpoOpoChakra => Gauge.BeastChakra.Count(x => x == BeastChakra.OpoOpo);

    internal static int OpoOpo => Gauge.OpoOpoFury;

    internal static int RaptorChakra => Gauge.BeastChakra.Count(x => x == BeastChakra.Raptor);

    internal static int Raptor => Gauge.RaptorFury;

    internal static int CoeurlChakra => Gauge.BeastChakra.Count(x => x == BeastChakra.Coeurl);

    internal static int Coeurl => Gauge.CoeurlFury;

    internal static Nadi Nadi => Gauge.Nadi;

    internal static bool BothNadisOpen => Nadi == (Nadi.Lunar | Nadi.Solar);

    internal static bool SolarNadi => Nadi is Nadi.Solar;

    internal static bool LunarNadi => Nadi is Nadi.Lunar;

    #endregion

    #region ID's

    public const byte ClassID = 2;
    public const byte JobID = 20;

    public const uint
        Bootshine = 53,
        TrueStrike = 54,
        SnapPunch = 56,
        TwinSnakes = 61,
        ArmOfTheDestroyer = 62,
        Demolish = 66,
        DragonKick = 74,
        Rockbreaker = 70,
        Thunderclap = 25762,
        HowlingFist = 25763,
        FourPointFury = 16473,
        FormShift = 4262,
        SixSidedStar = 16476,
        ShadowOfTheDestroyer = 25767,
        LeapingOpo = 36945,
        RisingRaptor = 36946,
        PouncingCoeurl = 36947,
        TrueNorth = 7546,

        //Blitzes
        PerfectBalance = 69,
        MasterfulBlitz = 25764,
        ElixirField = 3545,
        ElixirBurst = 36948,
        FlintStrike = 25882,
        RisingPhoenix = 25768,
        CelestialRevolution = 25765,
        TornadoKick = 3543,
        PhantomRush = 25769,

        //Riddles + Buffs
        RiddleOfEarth = 7394,
        EarthsReply = 36944,
        RiddleOfFire = 7395,
        FiresReply = 36950,
        RiddleOfWind = 25766,
        WindsReply = 36949,
        Brotherhood = 7396,
        Mantra = 65,

        //Meditations
        InspiritedMeditation = 36941,
        SteeledMeditation = 36940,
        EnlightenedMeditation = 36943,
        ForbiddenMeditation = 36942,
        TheForbiddenChakra = 3547,
        Enlightenment = 16474,
        SteelPeak = 25761;

    internal static class Buffs
    {
        public const ushort
            TwinSnakes = 101,
            OpoOpoForm = 107,
            RaptorForm = 108,
            CoeurlForm = 109,
            PerfectBalance = 110,
            RiddleOfFire = 1181,
            RiddleOfWind = 2687,
            FormlessFist = 2513,
            TrueNorth = 1250,
            WindsRumination = 3842,
            FiresRumination = 3843,
            Brotherhood = 1185;
    }

    #endregion
}
