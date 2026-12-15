using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Statuses;
using System.Collections.Frozen;
using System.Collections.Generic;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using static WrathCombo.Combos.PvE.DRG.Config;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
namespace WrathCombo.Combos.PvE;

internal partial class DRG
{
    internal static Status? ChaosDebuff =>
        GetStatusEffect(ChaoticList[OriginalHook(ChaosThrust)], CurrentTarget);

    internal static bool ChaosThrustDue()
    {
        var dot = ChaosDebuff;
        return DrgPolicy.ChaosThrustDue(dot is not null, dot?.RemainingTime ?? 0f, GCDTotal);
    }

    #region 爆發控制

    private static IBurstJob? _burstJob;
    private static bool[]? _simpleHold;

    /// <summary> 龍騎士接爆發控制的轉接物件（槍術士也登記到這一份）。 </summary>
    internal static IBurstJob BurstJob => _burstJob ??= new DrgBurstJob();

    private sealed class DrgBurstJob : IBurstJob
    {
        public string JobName => "龍騎士";

        public BurstProfile Profile => DrgBurstPolicy.Profile;

        public bool TryGetRowSettings(in BossHpWindowRow row, out int holdFrom, out int burstAt) =>
            BurstJobRows.RowSettings(DRG_Burst_Participate, row, DRG_Burst_HoldFrom, DRG_Burst_BurstAt, out holdFrom, out burstAt);

        public string DescribeResources() =>
            $"猛槍冷卻 {CdText(LanceCharge)}｜戰鬥連禱冷卻 {CdText(BattleLitany)}｜" +
            $"龍劍 {(LevelChecked(LifeSurge) ? $"{GetRemainingCharges(LifeSurge)}/{GetMaxCharges(LifeSurge)} 次" : "未學")}｜" +
            $"武神槍冷卻 {CdText(Geirskogul)}｜龍炎衝冷卻 {CdText(DragonfireDive)}｜紅蓮龍血：{(LoTDActive ? "有" : "無")}";

        private static string CdText(uint id) => LevelChecked(id) ? $"{GetCooldownRemainingTime(id):F1} 秒" : "未學";
    }

    /// <summary> 連段求值目標的爆發控制結論；<paramref name="target" />＝OptionalTarget，null 用目前目標。 </summary>
    internal static BurstContext BurstCtx(IGameObject? target) => BurstControl.Resolve(BurstJob, target ?? CurrentTarget);

    /// <summary> 保留勾選：簡易模式用預設、進階讀 <c>DRG_Burst_Hold</c>。 </summary>
    internal static bool[] BurstHold(bool simple) =>
        simple ? _simpleHold ??= BurstJobKit.DefaultMask(DrgBurstPolicy.Profile) : DRG_Burst_Hold;

    private static bool BurstHeld(in BurstContext ctx, bool[] on, DrgBurstPolicy.Slot slot, in HoldFacts facts) =>
        BurstJobKit.Held(ctx, on, DrgBurstPolicy.Profile, (int)slot, facts);

    internal static bool LanceChargeHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, DrgBurstPolicy.Slot.LanceCharge, default);

    internal static bool BattleLitanyHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, DrgBurstPolicy.Slot.BattleLitany, default);

    internal static bool LifeSurgeHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, DrgBurstPolicy.Slot.LifeSurge,
            HoldFacts.ForCharges(GetRemainingCharges(LifeSurge), GetMaxCharges(LifeSurge)));

    internal static bool GeirskogulHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, DrgBurstPolicy.Slot.Geirskogul, default);

    internal static bool DragonfireDiveHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, DrgBurstPolicy.Slot.DragonfireDive, default);

    internal static bool JumpHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, DrgBurstPolicy.Slot.Jump, default);

    #endregion

    #region Lifesurge

    /// <param name="alignOpen"> 爆發時不等猛槍／戰鬥連禱（招式位置的條件照舊）。 </param>
    internal static bool UseLifeSurge(bool alignOpen = false)
    {
        if (ActionReady(LifeSurge) && !HasStatusEffect(Buffs.LifeSurge))
        {
            if (LevelChecked(Drakesbane) &&
                DrgPolicy.LifeSurgeTiming(HasStatusEffect(Buffs.LanceCharge) || HasStatusEffect(Buffs.BattleLitany) || alignOpen,
                    (int)GetRemainingCharges(LifeSurge), GetMaxCharges(LifeSurge),
                    GetCooldownChargeRemainingTime(LifeSurge), 5 * GCDTotal) &&
                (JustUsed(WheelingThrust) ||
                 JustUsed(FangAndClaw) ||
                 JustUsed(OriginalHook(VorpalThrust)) && LevelChecked(HeavensThrust)))
                return true;

            if (!LevelChecked(Drakesbane) && JustUsed(VorpalThrust))
                return true;

            if (!LevelChecked(FullThrust) && JustUsed(TrueThrust))
                return true;
        }

        return false;
    }

    #endregion

    #region Animation Locks

    internal static bool CanDRGWeave(float weaveTime = BaseAnimationLock, bool forceFirst = false) =>
        !HasWeavedAction(Stardiver) && (!forceFirst || !HasWeaved()) && CanWeave(weaveTime);

    #endregion

    #region Openers

    internal static WrathOpener Opener()
    {
        if (StandardOpener.LevelChecked &&
            DRG_SelectedOpener == 0)
            return StandardOpener;

        if (PiercingTalonOpener.LevelChecked &&
            DRG_SelectedOpener == 1)
            return PiercingTalonOpener;

        return WrathOpener.Dummy;
    }

    internal static DRGStandardOpener StandardOpener = new();
    internal static DRGPiercingTalonOpener PiercingTalonOpener = new();

    internal class DRGStandardOpener : WrathOpener
    {
        public override int MinOpenerLevel => 100;

        public override int MaxOpenerLevel => 109;

        public override List<uint> OpenerActions { get; set; } =
        [
            TrueThrust,
            SpiralBlow,
            LanceCharge,
            ChaoticSpring,
            BattleLitany,
            Geirskogul,
            WheelingThrust,
            HighJump,
            LifeSurge,
            Drakesbane,
            DragonfireDive,
            Nastrond,
            RaidenThrust,
            Stardiver,
            LanceBarrage,
            Starcross,
            LifeSurge,
            HeavensThrust,
            RiseOfTheDragon,
            MirageDive,
            FangAndClaw,
            Drakesbane,
            RaidenThrust,
            WyrmwindThrust
        ];

        internal override UserData ContentCheckConfig => DRG_Balance_Content;

        public override bool HasCooldowns() =>
            GetRemainingCharges(LifeSurge) is 2 &&
            IsOffCooldown(BattleLitany) &&
            IsOffCooldown(DragonfireDive) &&
            IsOffCooldown(LanceCharge);
    }

    internal class DRGPiercingTalonOpener : WrathOpener
    {
        public override int MinOpenerLevel => 100;

        public override int MaxOpenerLevel => 109;

        public override List<uint> OpenerActions { get; set; } =
        [
            PiercingTalon,
            TrueThrust,
            SpiralBlow,
            LanceCharge,
            BattleLitany,
            ChaoticSpring,
            Geirskogul,
            WheelingThrust,
            HighJump,
            LifeSurge,
            Drakesbane,
            DragonfireDive,
            Nastrond,
            RaidenThrust,
            Stardiver,
            LanceBarrage,
            Starcross,
            LifeSurge,
            HeavensThrust,
            RiseOfTheDragon,
            MirageDive,
            FangAndClaw,
            Drakesbane,
            RaidenThrust,
            WyrmwindThrust
        ];

        internal override UserData ContentCheckConfig => DRG_Balance_Content;

        public override bool HasCooldowns() =>
            GetRemainingCharges(LifeSurge) is 2 &&
            IsOffCooldown(BattleLitany) &&
            IsOffCooldown(DragonfireDive) &&
            IsOffCooldown(LanceCharge);
    }

    #endregion

    #region Gauge

    internal static DRGGauge Gauge = GetJobGauge<DRGGauge>();

    internal static bool LoTDActive => Gauge.IsLOTDActive;

    internal static byte FirstmindsFocus => Gauge.FirstmindsFocusCount;

    internal static readonly FrozenDictionary<uint, ushort> ChaoticList = new Dictionary<uint, ushort>
    {
        { ChaosThrust, Debuffs.ChaosThrust },
        { ChaoticSpring, Debuffs.ChaoticSpring }
    }.ToFrozenDictionary();

    #endregion

    #region ID's

    public const byte ClassID = 4;
    public const byte JobID = 22;

    public const uint
        PiercingTalon = 90,
        ElusiveJump = 94,
        LanceCharge = 85,
        BattleLitany = 3557,
        Jump = 92,
        LifeSurge = 83,
        HighJump = 16478,
        MirageDive = 7399,
        BloodOfTheDragon = 3553,
        Stardiver = 16480,
        CoerthanTorment = 16477,
        DoomSpike = 86,
        SonicThrust = 7397,
        ChaosThrust = 88,
        RaidenThrust = 16479,
        TrueThrust = 75,
        Disembowel = 87,
        FangAndClaw = 3554,
        WheelingThrust = 3556,
        FullThrust = 84,
        VorpalThrust = 78,
        WyrmwindThrust = 25773,
        DraconianFury = 25770,
        ChaoticSpring = 25772,
        DragonfireDive = 96,
        Geirskogul = 3555,
        Nastrond = 7400,
        HeavensThrust = 25771,
        Drakesbane = 36952,
        RiseOfTheDragon = 36953,
        LanceBarrage = 36954,
        SpiralBlow = 36955,
        Starcross = 36956;

    public static class Buffs
    {
        public const ushort
            LanceCharge = 1864,
            BattleLitany = 786,
            DiveReady = 1243,
            RaidenThrustReady = 1863,
            PowerSurge = 2720,
            LifeSurge = 116,
            DraconianFire = 1863,
            NastrondReady = 3844,
            StarcrossReady = 3846,
            DragonsFlight = 3845;
    }

    public static class Debuffs
    {
        public const ushort
            ChaosThrust = 118,
            ChaoticSpring = 2719;
    }

    public static class Traits
    {
        public const ushort
            LifeOfTheDragon = 163;
    }

    #endregion
}
