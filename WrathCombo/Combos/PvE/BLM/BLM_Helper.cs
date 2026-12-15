using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Statuses;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
namespace WrathCombo.Combos.PvE;

internal partial class BLM
{
    internal static uint CurMp =>
        GetPartyMembers().First().CurrentMP;

    internal static int MaxPolyglot =>
        TraitLevelChecked(Traits.EnhancedPolyglotII) ? 3 :
        TraitLevelChecked(Traits.EnhancedPolyglot) ? 2 : 1;

    internal static bool EndOfFirePhase =>
        FirePhase && !ActionReady(Despair) && !ActionReady(FireSpam) && !ActionReady(FlareStar);

    internal static bool EndOfIcePhase =>
        IcePhase && BlmPolicy.IceDone(TraitLevelChecked(Traits.UmbralHeart), UmbralHearts, CurMp is MP.MaxMP);

    internal static bool EndOfIcePhaseAoEMaxLevel =>
        IcePhase && HasMaxUmbralHeartStacks && TraitLevelChecked(Traits.EnhancedAstralFire);

    internal static bool FlarestarReady =>
        LevelChecked(FlareStar) && AstralSoulStacks is 6;

    internal static Status? ThunderDebuffST =>
        GetStatusEffect(ThunderList[OriginalHook(Thunder)], CurrentTarget);

    internal static Status? ThunderDebuffAoE =>
        GetStatusEffect(ThunderList[OriginalHook(Thunder2)], CurrentTarget);

    internal static float TimeSinceFirestarterBuff =>
        HasStatusEffect(Buffs.Firestarter) ? GetPartyMembers().First().TimeSinceBuffApplied(Buffs.Firestarter) : 0;

    internal static bool HasMaxPolyglotStacks =>
        PolyglotStacks == MaxPolyglot;

    internal static uint FireSpam =>
        LevelChecked(Fire4)
            ? Fire4
            : Fire;

    internal static uint BlizzardSpam =>
        LevelChecked(Blizzard4)
            ? Blizzard4
            : Blizzard;

    internal static bool HasMaxUmbralHeartStacks =>
        BlmPolicy.UmbralHeartsFull(UmbralHearts);

    internal static bool HasPolyglotStacks() =>
        PolyglotStacks > 0;

    // 兩個門檻都是 0 時不碰目標、首領判斷與移動計時。
    internal static bool LeyLinesGate(int hpStop, int hpScope, float stillSeconds) =>
        hpStop <= 0 && stillSeconds <= 0 ||
        BlmPolicy.LeyLinesAllowed(GetTargetHPPercent(), hpStop, hpScope == 1, hpStop > 0 && InBossEncounter(),
            stillSeconds, IsMoving(), TimeStoodStill.TotalSeconds);

    internal static bool PolyglotCastableNow =>
        BlmPolicy.PolyglotCastable(TraitLevelChecked(Traits.EnhancedFoul), IsMoving());

    /// <summary> 66 級前移動中的崩潰，星極火中先換成其他瞬發；0＝沒有可放的。 </summary>
    internal static uint ScatheMovementAction(uint thunderAction) =>
        BlmPolicy.ScatheFiller(FirePhase,
            LevelChecked(Fire3) && HasStatusEffect(Buffs.Firestarter),
            LevelChecked(thunderAction) && HasStatusEffect(Buffs.Thunderhead),
            ActionReady(Scathe)) switch
        {
            BlmPolicy.MoveFill.Fire3 => Fire3,
            BlmPolicy.MoveFill.Thunder => OriginalHook(thunderAction),
            BlmPolicy.MoveFill.Scathe => Scathe,
            _ => 0,
        };

    #region Movement Prio

    private static (uint Action, CustomComboPreset Preset, System.Func<bool> Logic)
        PrioritizedMovement(int index) => index switch
    {
        // 只建被要求的那一格（快捷列 hook 路徑每次都呼叫）；OriginalHook 的格要在呼叫當下求值，不可改成靜態快取。
        //Triplecast
        0 => (Triplecast, CustomComboPreset.BLM_ST_Movement,
            () => Config.BLM_ST_MovementOption[0] &&
                  ActionReady(Triplecast) &&
                  !HasStatusEffect(Buffs.Triplecast) &&
                  !HasStatusEffect(Role.Buffs.Swiftcast) &&
                  !HasStatusEffect(Buffs.LeyLines)),

        // Paradox
        1 => (OriginalHook(Paradox), CustomComboPreset.BLM_ST_Movement,
            () => Config.BLM_ST_MovementOption[1] &&
                  ActionReady(Paradox) &&
                  FirePhase && ActiveParadox &&
                  !HasStatusEffect(Buffs.Firestarter) &&
                  !HasStatusEffect(Buffs.Triplecast) &&
                  !HasStatusEffect(Role.Buffs.Swiftcast)),

        //Swiftcast
        2 => (Role.Swiftcast, CustomComboPreset.BLM_ST_Movement,
            () => Config.BLM_ST_MovementOption[2] &&
                  ActionReady(Role.Swiftcast) &&
                  !HasStatusEffect(Buffs.Triplecast)),

        //Xeno
        3 => (Xenoglossy, CustomComboPreset.BLM_ST_Movement,
            () => Config.BLM_ST_MovementOption[3] &&
                  HasPolyglotStacks() &&
                  !HasStatusEffect(Buffs.Triplecast) &&
                  !HasStatusEffect(Role.Buffs.Swiftcast)),
        _ => throw new System.IndexOutOfRangeException()
    };

    private static bool CheckMovementConfigMeetsRequirements
        (int index, out uint action)
    {
        var entry = PrioritizedMovement(index);
        action = entry.Action;
        return ActionReady(action) && LevelChecked(action) &&
               entry.Logic() &&
               IsEnabled(entry.Preset);
    }

    #endregion

    #region Openers

    internal static WrathOpener Opener()
    {
        if (StandardOpener.LevelChecked &&
            Config.BLM_SelectedOpener == 0)
            return StandardOpener;

        if (FlareOpener.LevelChecked &&
            Config.BLM_SelectedOpener == 1)
            return FlareOpener;

        return WrathOpener.Dummy;
    }

    internal static BLMStandardOpener StandardOpener = new();
    internal static BLMFlareOpener FlareOpener = new();

    internal class BLMStandardOpener : WrathOpener
    {
        public override int MinOpenerLevel => 100;

        public override int MaxOpenerLevel => 109;

        public override List<uint> OpenerActions { get; set; } =
        [
            Fire3,
            HighThunder,
            Role.Swiftcast,
            Amplifier,
            Fire4,
            LeyLines,
            Fire4,
            Fire4,
            Fire4,
            Fire4,
            Xenoglossy,
            Manafont,
            Fire4,
            FlareStar,
            Fire4,
            Fire4,
            HighThunder,
            Fire4,
            Fire4,
            Fire4,
            Fire4,
            FlareStar,
            Despair,
            Transpose,
            Triplecast,
            Blizzard3,
            Blizzard4,
            Paradox,
            Transpose,
            Paradox,
            Fire3
        ];

        internal override UserData ContentCheckConfig => Config.BLM_Balance_Content;

        public override List<int> DelayedWeaveSteps { get; set; } =
        [
            6
        ];

        public override bool HasCooldowns() =>
            CurMp == MP.MaxMP &&
            IsOffCooldown(Manafont) &&
            GetRemainingCharges(Triplecast) >= 1 &&
            GetRemainingCharges(LeyLines) >= 1 &&
            IsOffCooldown(Role.Swiftcast) &&
            IsOffCooldown(Amplifier);
    }

    internal class BLMFlareOpener : WrathOpener
    {
        public override int MinOpenerLevel => 100;

        public override int MaxOpenerLevel => 109;

        public override List<uint> OpenerActions { get; set; } =
        [
            Fire3,
            HighThunder,
            Role.Swiftcast,
            Amplifier,
            Fire4,
            LeyLines,
            Fire4,
            Xenoglossy,
            Fire4,
            Fire4,
            Despair,
            Manafont,
            Fire4,
            Fire4,
            FlareStar,
            Fire4,
            HighThunder,
            Fire4,
            Fire4,
            Fire4,
            Paradox,
            Triplecast,
            Flare,
            FlareStar,
            Transpose,
            Blizzard3,
            Blizzard4,
            Paradox,
            Transpose,
            Fire3
        ];

        internal override UserData ContentCheckConfig => Config.BLM_Balance_Content;

        public override List<int> DelayedWeaveSteps { get; set; } =
        [
            6
        ];

        public override bool HasCooldowns() =>
            CurMp == MP.MaxMP &&
            IsOffCooldown(Manafont) &&
            GetRemainingCharges(Triplecast) >= 1 &&
            GetRemainingCharges(LeyLines) >= 1 &&
            IsOffCooldown(Role.Swiftcast) &&
            IsOffCooldown(Amplifier);
    }

  #endregion

    #region 爆發控制

    private static IBurstJob? _burstJob;
    private static bool[]? _simpleHold;

    /// <summary> 黑魔接爆發控制的轉接物件（咒術士也登記到這一份）。 </summary>
    internal static IBurstJob BurstJob => _burstJob ??= new BlmBurstJob();

    private sealed class BlmBurstJob : IBurstJob
    {
        public string JobName => "黑魔道士";

        public BurstProfile Profile => BlmBurstPolicy.Profile;

        public bool TryGetRowSettings(in BossHpWindowRow row, out int holdFrom, out int burstAt) =>
            BurstJobRows.RowSettings(Config.BLM_Burst_Participate, row, Config.BLM_Burst_HoldFrom, Config.BLM_Burst_BurstAt,
                out holdFrom, out burstAt);

        public string DescribeResources() =>
            $"MP {CurMp}｜{(FirePhase ? $"星極火 {AstralFireStacks}" : IcePhase ? $"靈極冰 {UmbralIceStacks}" : "無屬性")}｜" +
            $"{LeyLines.ActionName()} {(LevelChecked(LeyLines) ? $"{GetRemainingCharges(LeyLines)}/{GetMaxCharges(LeyLines)} 次" : "未學")}｜" +
            $"{Manafont.ActionName()}冷卻 {(LevelChecked(Manafont) ? $"{GetCooldownRemainingTime(Manafont):F1} 秒" : "未學")}｜" +
            $"通曉 {(LevelChecked(Foul) ? $"{PolyglotStacks}/{MaxPolyglot}" : "未學")}";
    }

    /// <summary> 連段求值目標的爆發控制結論；<paramref name="target" />＝OptionalTarget，null 用目前目標。 </summary>
    internal static BurstContext BurstCtx(IGameObject? target) => BurstControl.Resolve(BurstJob, target ?? CurrentTarget);

    /// <summary> 保留勾選：簡易模式用預設、進階讀 <c>BLM_Burst_Hold</c>。 </summary>
    internal static bool[] BurstHold(bool simple) =>
        simple ? _simpleHold ??= BurstJobKit.DefaultMask(BlmBurstPolicy.Profile) : Config.BLM_Burst_Hold;

    /// <summary> 整段扣住的槽（黑魔紋、魔泉、詳述）。 </summary>
    internal static bool SlotHeld(in BurstContext ctx, bool[] on, BlmBurstPolicy.Slot slot) =>
        ctx.Mode == BurstMode.Hold && BurstJobKit.Held(ctx, on, BlmBurstPolicy.Profile, (int)slot, default);

    internal static bool PolyglotHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstJobKit.Held(ctx, on, BlmBurstPolicy.Profile, (int)BlmBurstPolicy.Slot.Polyglot,
            BlmBurstPolicy.PolyglotFacts(PolyglotStacks, MaxPolyglot));

    #endregion

    #region Gauge

    internal static BLMGauge Gauge = GetJobGauge<BLMGauge>();

    internal static bool FirePhase => Gauge.InAstralFire;

    internal static byte AstralFireStacks => Gauge.AstralFireStacks;

    internal static bool IcePhase => Gauge.InUmbralIce;

    internal static byte UmbralIceStacks => Gauge.UmbralIceStacks;

    internal static byte UmbralHearts => Gauge.UmbralHearts;

    internal static bool ActiveParadox => Gauge.IsParadoxActive;

    internal static int AstralSoulStacks => Gauge.AstralSoulStacks;

    internal static byte PolyglotStacks => Gauge.PolyglotStacks;

    internal static short PolyglotTimer => Gauge.EnochianTimer;

    internal static class MP
    {
        internal const int MaxMP = 10000;

        internal static int FireI => GetResourceCost(OriginalHook(Fire));

        internal static int FlareAoE => GetResourceCost(OriginalHook(Flare));

        internal static int FireAoE => GetResourceCost(OriginalHook(Fire2));

        internal static int FireIII => GetResourceCost(OriginalHook(Fire3));

        internal static int BlizzardAoE => GetResourceCost(OriginalHook(Blizzard2));

        internal static int BlizzardI => GetResourceCost(OriginalHook(Blizzard));

        internal static int Freeze => GetResourceCost(OriginalHook(BLM.Freeze));

        internal static int Despair => GetResourceCost(OriginalHook(BLM.Despair));
    }

    internal static readonly FrozenDictionary<uint, ushort> ThunderList = new Dictionary<uint, ushort>
    {
        { Thunder, Debuffs.Thunder },
        { Thunder2, Debuffs.Thunder2 },
        { Thunder3, Debuffs.Thunder3 },
        { Thunder4, Debuffs.Thunder4 },
        { HighThunder, Debuffs.HighThunder },
        { HighThunder2, Debuffs.HighThunder2 }
    }.ToFrozenDictionary();

    #endregion

    #region ID's

    public const byte ClassID = 7;
    public const byte JobID = 25;

    public const uint
        Fire = 141,
        Blizzard = 142,
        Thunder = 144,
        Fire2 = 147,
        Transpose = 149,
        Fire3 = 152,
        Thunder3 = 153,
        Blizzard3 = 154,
        AetherialManipulation = 155,
        Scathe = 156,
        Manaward = 157,
        Manafont = 158,
        Freeze = 159,
        Flare = 162,
        LeyLines = 3573,
        Blizzard4 = 3576,
        Fire4 = 3577,
        BetweenTheLines = 7419,
        Thunder4 = 7420,
        Triplecast = 7421,
        Foul = 7422,
        Thunder2 = 7447,
        Despair = 16505,
        UmbralSoul = 16506,
        Xenoglossy = 16507,
        Blizzard2 = 25793,
        HighFire2 = 25794,
        HighBlizzard2 = 25795,
        Amplifier = 25796,
        Paradox = 25797,
        HighThunder = 36986,
        HighThunder2 = 36987,
        FlareStar = 36989;

    // Debuff Pairs of Actions and Debuff
    public static class Buffs
    {
        public const ushort
            Firestarter = 165,
            LeyLines = 737,
            CircleOfPower = 738,
            Triplecast = 1211,
            Thunderhead = 3870;
    }

    public static class Debuffs
    {
        public const ushort
            Thunder = 161,
            Thunder2 = 162,
            Thunder3 = 163,
            Thunder4 = 1210,
            HighThunder = 3871,
            HighThunder2 = 3872;
    }

    public static class Traits
    {
        public const uint
            UmbralHeart = 295,
            EnhancedPolyglot = 297,
            AspectMasteryIII = 459,
            EnhancedFoul = 461,
            EnhancedManafont = 463,
            Enochian = 460,
            EnhancedPolyglotII = 615,
            EnhancedAstralFire = 616;
    }

    #endregion
}
