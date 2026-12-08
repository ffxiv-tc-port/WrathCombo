using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using System.Collections.Generic;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
using PartyRequirement = WrathCombo.Combos.PvE.All.Enums.PartyRequirement;

namespace WrathCombo.Combos.PvE;

internal partial class PLD
{
    internal static PLDOpenerMaxLevel1 Opener1 = new();
    internal static PLDGauge Gauge = GetJobGauge<PLDGauge>();

    #region Mitigation Priority

    /// <summary>
    ///     The list of Mitigations to use in the One-Button Mitigation combo.<br />
    ///     The order of the list needs to match the order in
    ///     <see cref="CustomComboPreset" />.
    /// </summary>
    /// <returns>
    ///     <c>Action</c> is the action to use.<br />
    ///     <c>Preset</c> is the preset to check if the action is enabled.<br />
    ///     <c>Logic</c> is the logic for whether to use the action.
    /// </returns>
    /// <remarks>
    ///     Each logic check is already combined with checking if the preset
    ///     <see cref="IsEnabled(CustomComboPreset)">is enabled</see>
    ///     and if the action is <see cref="ActionReady(uint)">ready</see> and
    ///     <see cref="LevelChecked(uint)">level-checked</see>.<br />
    ///     Do not add any of these checks to <c>Logic</c>.
    /// </remarks>
    private static (uint Action, CustomComboPreset Preset, System.Func<bool> Logic)
        PrioritizedMitigation(int index) => index switch
    {
        // 只建被要求的那一格（快捷列 hook 路徑每次都呼叫）；OriginalHook 的格要在呼叫當下求值，不可改成靜態快取。
        //Sheltron
        0 => (OriginalHook(Sheltron), CustomComboPreset.PLD_Mit_Sheltron,
            () => Gauge.OathGauge >= 50),
        // Reprisal
        1 => (Role.Reprisal, CustomComboPreset.PLD_Mit_Reprisal,
            () => Role.CanReprisal(checkTargetForDebuff: false)),
        //Divine Veil
        2 => (DivineVeil, CustomComboPreset.PLD_Mit_DivineVeil,
            () => Config.PLD_Mit_DivineVeil_PartyRequirement ==
                  (int)PartyRequirement.No ||
                  IsInParty()),
        //Rampart
        3 => (Role.Rampart, CustomComboPreset.PLD_Mit_Rampart,
            () => Role.CanRampart(Config.PLD_Mit_Rampart_Health)),
        //Sentinel
        4 => (OriginalHook(Sentinel), CustomComboPreset.PLD_Mit_Sentinel,
            () => PlayerHealthPercentageHp() <= Config.PLD_Mit_Sentinel_Health),
        //Arm's Length
        5 => (Role.ArmsLength, CustomComboPreset.PLD_Mit_ArmsLength,
            () => Role.CanArmsLength(Config.PLD_Mit_ArmsLength_EnemyCount,
                Config.PLD_Mit_ArmsLength_Boss)),
        //Bulwark
        6 => (Bulwark, CustomComboPreset.PLD_Mit_Bulwark,
            () => PlayerHealthPercentageHp() <= Config.PLD_Mit_Bulwark_Health),
        //Hallowed Ground
        7 => (HallowedGround, CustomComboPreset.PLD_Mit_HallowedGround,
            () => PlayerHealthPercentageHp() <= Config.PLD_Mit_HallowedGround_Health &&
                  ContentCheck.IsInConfiguredContent(
                      Config.PLD_Mit_HallowedGround_Difficulty,
                      Config.PLD_Mit_HallowedGround_DifficultyListSet
                  )),
        //Clemency
        8 => (Clemency, CustomComboPreset.PLD_Mit_Clemency,
            () => LocalPlayer.CurrentMp >= 2000 &&
                  PlayerHealthPercentageHp() <= Config.PLD_Mit_Clemency_Health),
        _ => throw new System.IndexOutOfRangeException()
    };

    /// <summary>
    ///     Given the index of a mitigation in <see cref="PrioritizedMitigation" />,
    ///     checks if the mitigation is ready and meets the provided requirements.
    /// </summary>
    /// <param name="index">
    ///     The index of the mitigation in <see cref="PrioritizedMitigation" />,
    ///     which is the order of the mitigation in <see cref="CustomComboPreset" />.
    /// </param>
    /// <param name="action">
    ///     The variable to set to the action to, if the mitigation is set to be
    ///     used.
    /// </param>
    /// <returns>
    ///     Whether the mitigation is ready, enabled, and passes the provided logic
    ///     check.
    /// </returns>
    private static bool CheckMitigationConfigMeetsRequirements
        (int index, out uint action)
    {
        var entry = PrioritizedMitigation(index);
        action = entry.Action;
        return ActionReady(action) && LevelChecked(action) &&
               entry.Logic() &&
               IsEnabled(entry.Preset);
    }

    #endregion

    #region Openers

    internal static WrathOpener Opener()
    {
        if (Opener1.LevelChecked)
            return Opener1;

        return WrathOpener.Dummy;
    }

    internal class PLDOpenerMaxLevel1 : WrathOpener
    {
        public override List<uint> OpenerActions { get; set; } =
        [
            HolySpirit,
            FastBlade,
            RiotBlade,
            RoyalAuthority,
            FightOrFlight,
            Imperator,
            Confiteor,
            CircleOfScorn,
            Expiacion,
            BladeOfFaith,
            Intervene,
            BladeOfTruth,
            Intervene,
            BladeOfValor,
            BladeOfHonor,
            GoringBlade,
            Atonement,
            Supplication,
            Sepulchre,
            HolySpirit
        ];

        public override int MinOpenerLevel => 100;
        public override int MaxOpenerLevel => 109;

        internal override UserData ContentCheckConfig => Config.PLD_Balance_Content;

        public override bool HasCooldowns() =>
            IsOffCooldown(FightOrFlight) &&
            IsOffCooldown(Imperator) &&
            IsOffCooldown(CircleOfScorn) &&
            IsOffCooldown(Expiacion) &&
            GetRemainingCharges(Intervene) >= 2 &&
            IsOffCooldown(GoringBlade);
    }

    #endregion

    #region 爆發控制

    private static IBurstJob? _burstJob;
    private static bool[]? _simpleHold;

    /// <summary> 騎士接爆發控制的轉接物件（劍術士也登記到這一份）。 </summary>
    internal static IBurstJob BurstJob => _burstJob ??= new PldBurstJob();

    private sealed class PldBurstJob : IBurstJob
    {
        public string JobName => "騎士";

        public BurstProfile Profile => PldBurstPolicy.Profile;

        public bool TryGetRowSettings(in BossHpWindowRow row, out int holdFrom, out int burstAt) =>
            BurstJobRows.RowSettings(Config.PLD_Burst_Participate, row, Config.PLD_Burst_HoldFrom, Config.PLD_Burst_BurstAt,
                out holdFrom, out burstAt);

        public string DescribeResources() =>
            $"MP {LocalPlayer.CurrentMp}｜戰逃反應冷卻 {GetCooldownRemainingTime(FightOrFlight):F1} 秒｜" +
            $"{OriginalHook(Requiescat).ActionName()} {(LevelChecked(Requiescat) ? $"冷卻 {GetCooldownRemainingTime(Requiescat):F1} 秒" : "未學")}｜" +
            $"調停 {(LevelChecked(Intervene) ? $"{GetRemainingCharges(Intervene)}/{GetMaxCharges(Intervene)} 次" : "未學")}｜" +
            $"忠義 {Gauge.OathGauge}";
    }

    /// <summary> 連段求值目標的爆發控制結論；<paramref name="target" />＝OptionalTarget，null 用目前目標。 </summary>
    internal static BurstContext BurstCtx(IGameObject? target) => BurstControl.Resolve(BurstJob, target ?? CurrentTarget);

    /// <summary> 保留勾選：簡易模式用預設、進階讀 <c>PLD_Burst_Hold</c>。 </summary>
    internal static bool[] BurstHold(bool simple) =>
        simple ? _simpleHold ??= BurstJobKit.DefaultMask(PldBurstPolicy.Profile) : Config.PLD_Burst_Hold;

    /// <summary> 這一槽此刻要扣（保留階段、有勾、規則說要扣）；不在保留時恆為 false、不讀遊戲狀態。 </summary>
    internal static bool BurstHeld(in BurstContext ctx, bool[] on, PldBurstPolicy.Slot slot) =>
        ctx.Mode == BurstMode.Hold && BurstJobKit.Held(ctx, on, PldBurstPolicy.Profile, (int)slot,
            slot == PldBurstPolicy.Slot.Intervene
                ? HoldFacts.ForCharges(GetRemainingCharges(Intervene), GetMaxCharges(Intervene))
                : default);

    #endregion

    #region ID's

    public const byte ClassID = 1;
    public const byte JobID = 19;

    public const float CooldownThreshold = 0.5f;

    public const uint
        FastBlade = 9,
        RiotBlade = 15,
        ShieldBash = 16,
        Sentinel = 17,
        RageOfHalone = 21,
        Bulwark = 22,
        CircleOfScorn = 23,
        ShieldLob = 24,
        IronWill = 28,
        SpiritsWithin = 29,
        HallowedGround = 30,
        GoringBlade = 3538,
        DivineVeil = 3540,
        PassageOfArms = 7385,
        RoyalAuthority = 3539,
        Guardian = 36920,
        TotalEclipse = 7381,
        Intervention = 7382,
        Requiescat = 7383,
        Imperator = 36921,
        HolySpirit = 7384,
        Prominence = 16457,
        HolyCircle = 16458,
        Confiteor = 16459,
        Expiacion = 25747,
        BladeOfFaith = 25748,
        BladeOfTruth = 25749,
        BladeOfValor = 25750,
        FightOrFlight = 20,
        Atonement = 16460,
        Supplication = 36918, // Second Atonement
        Sepulchre = 36919, // Third Atonement
        Intervene = 16461,
        BladeOfHonor = 36922,
        Sheltron = 3542,
        HolySheltron = 25746,
        Clemency = 3541;

    public static class Buffs
    {
        public const ushort
            IronWill = 79,
            Requiescat = 1368,
            AtonementReady = 1902, // First Atonement Buff
            SupplicationReady = 3827, // Second Atonement Buff
            SepulchreReady = 3828, // Third Atonement Buff
            GoringBladeReady = 3847,
            BladeOfHonor = 3831,
            FightOrFlight = 76,
            ConfiteorReady = 3019,
            DivineMight = 2673,
            HolySheltron = 2674,
            PassageOfArms = 1175,
            Sheltron = 1856,
            Intervention = 2020;
    }

    public static class Debuffs
    {
        public const ushort
            BladeOfValor = 2721,
            GoringBlade = 725;
    }

    #endregion
}
