using Dalamud.Game.ClientState.JobGauge.Types;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;
using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.JobGauge.Enums;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
using Dalamud.Game.ClientState.Objects.Types;
using WrathCombo.Data;
using System.Diagnostics.Metrics;
using WrathCombo.Core;

namespace WrathCombo.Combos.PvE;

internal partial class SMN
{
    #region ID's

    public const byte ClassID = 26;
    public const byte JobID = 27;

    public const float CooldownThreshold = 0.5f;

    public const uint
        // Summons
        SummonRuby = 25802,
        SummonTopaz = 25803,
        SummonEmerald = 25804,

        SummonIfrit = 25805,
        SummonTitan = 25806,
        SummonGaruda = 25807,

        SummonIfrit2 = 25838,
        SummonTitan2 = 25839,
        SummonGaruda2 = 25840,

        SummonCarbuncle = 25798,

        // Summon abilities
        Gemshine = 25883,
        PreciousBrilliance = 25884,
        DreadwyrmTrance = 3581,

        // Summon Ruins
        RubyRuin1 = 25808,
        RubyRuin2 = 25811,
        RubyRuin3 = 25817,
        TopazRuin1 = 25809,
        TopazRuin2 = 25812,
        TopazRuin3 = 25818,
        EmeralRuin1 = 25810,
        EmeralRuin2 = 25813,
        EmeralRuin3 = 25819,

        // Summon Outbursts
        Outburst = 16511,
        RubyOutburst = 25814,
        TopazOutburst = 25815,
        EmeraldOutburst = 25816,

        // Summon single targets
        RubyRite = 25823,
        TopazRite = 25824,
        EmeraldRite = 25825,

        // Summon AoEs
        RubyCata = 25832,
        TopazCata = 25833,
        EmeraldCata = 25834,

        // Summon Astral Flows
        CrimsonCyclone = 25835,     // Dash
        CrimsonStrike = 25885,      // Melee
        MountainBuster = 25836,
        Slipstream = 25837,

        // Demi summons
        SummonBahamut = 7427,
        SummonPhoenix = 25831,
        SummonSolarBahamut = 36992,

        // Demi summon abilities
        AstralImpulse = 25820,      // Single target Bahamut GCD
        AstralFlare = 25821,        // AoE Bahamut GCD
        Deathflare = 3582,          // Damage oGCD Bahamut
        EnkindleBahamut = 7429,

        FountainOfFire = 16514,     // Single target Phoenix GCD
        BrandOfPurgatory = 16515,   // AoE Phoenix GCD
        Rekindle = 25830,           // Healing oGCD Phoenix
        EnkindlePhoenix = 16516,

        UmbralImpulse = 36994,          //Single target Solar Bahamut GCD
        UmbralFlare = 36995,            //AoE Solar Bahamut GCD
        Sunflare = 36996,               //Damage oGCD Solar Bahamut
        EnkindleSolarBahamut = 36998,
        LuxSolaris = 36997,             //Healing oGCD Solar Bahamut

        // Shared summon abilities
        AstralFlow = 25822,

        // Summoner GCDs
        Ruin = 163,
        Ruin2 = 172,
        Ruin3 = 3579,
        Ruin4 = 7426,
        Tridisaster = 25826,

        // Summoner AoE
        RubyDisaster = 25827,
        TopazDisaster = 25828,
        EmeraldDisaster = 25829,

        // Summoner oGCDs
        EnergyDrain = 16508,
        Fester = 181,
        EnergySiphon = 16510,
        Painflare = 3578,
        Necrotize = 36990,
        SearingFlash = 36991,
        Exodus = 36999,

        // Revive
        Resurrection = 173,

        // Heal
        Physick = 190,

        // Buff 
        RadiantAegis = 25799,
        Aethercharge = 25800,
        SearingLight = 25801;

    public static class Buffs
    {
        public const ushort
            FurtherRuin = 2701,
            GarudasFavor = 2725,
            TitansFavor = 2853,
            IfritsFavor = 2724,
            EverlastingFlight = 16517,
            SearingLight = 2703,
            RubysGlimmer = 3873,
            RefulgentLux = 3874,
            CrimsonStrike = 4403,
            RadiantAegis = 2702;
    }

    public static class Traits
    {
        public const ushort
            EnhancedDreadwyrmTrance = 178,
            RuinMastery3 = 476,
            EnhancedBahamut = 619;
    }

    #endregion

    #region Variables
    internal static readonly List<uint>
        AllRuinsList = [Ruin, Ruin2, Ruin3],
        NotRuin3List = [Ruin, Ruin2];

    internal static SMNGauge Gauge => GetJobGauge<SMNGauge>();

    internal static bool IsIfritAttuned => Gauge.AttunementType is SummonAttunement.Ifrit;
    internal static bool IsTitanAttuned => Gauge.AttunementType is SummonAttunement.Titan;
    internal static bool IsGarudaAttuned => Gauge.AttunementType is SummonAttunement.Garuda;
    internal static bool GemshineReady => Gauge.AttunementCount > 0;
    internal static bool IsAttunedAny => IsIfritAttuned || IsTitanAttuned || IsGarudaAttuned;
    internal static bool IsDreadwyrmTranceReady => !LevelChecked(SummonBahamut) && IsBahamutReady;
    internal static bool IsBahamutReady => !IsPhoenixReady && !IsSolarBahamutReady;
    internal static bool IsPhoenixReady => Gauge.AetherFlags.HasFlag((AetherFlags)4) && !Gauge.AetherFlags.HasFlag((AetherFlags)8);
    internal static bool IsSolarBahamutReady => Gauge.AetherFlags.HasFlag((AetherFlags)8) || Gauge.AetherFlags.HasFlag((AetherFlags)12);
    internal static bool DemiExists => CurrentDemiSummon is not DemiSummon.None;
    internal static bool DemiNone => CurrentDemiSummon is DemiSummon.None;
    internal static bool DemiNotPheonix => CurrentDemiSummon is not DemiSummon.Phoenix;
    internal static bool DemiPheonix => CurrentDemiSummon is DemiSummon.Phoenix;
    internal static bool SearingBurstDriftCheck => SearingCD >=3 && SearingCD <=8;
    internal static bool SummonerWeave => CanWeave();
    internal static float SearingCD => GetCooldownRemainingTime(SearingLight);

    /// <summary> 見 <see cref="SmnPolicy.SearingPlanned" />；職業用 ClassJob 判，不用上游的 ActionLearned（對秘術師的回傳沒驗過）。 </summary>
    internal static bool SearingPlanned(bool optionOn) =>
        SmnPolicy.SearingPlanned(optionOn, LevelChecked(SearingLight), LocalPlayer?.ClassJob.RowId == JobID);

    /// <summary> 見 <see cref="SmnPolicy.HoldSwiftcastForRaise" />；復活集合要整串走一遍，前兩個條件成立才查。 </summary>
    internal static bool HoldSwiftcastForRaise(int swiftcastPhase, bool optionOn) =>
        SmnPolicy.HoldSwiftcastForRaise(swiftcastPhase, optionOn, true) && SimpleTarget.Stack.AllyToRaise is not null;

    #endregion

    #region 爆發控制

    private static IBurstJob? _burstJob;
    private static bool[]? _simpleHold;

    /// <summary> 召喚接爆發控制的轉接物件（秘術師也登記到這一份）。 </summary>
    internal static IBurstJob BurstJob => _burstJob ??= new SmnBurstJob();

    private sealed class SmnBurstJob : IBurstJob
    {
        public string JobName => "召喚士";

        public BurstProfile Profile => SmnBurstPolicy.Profile;

        public bool TryGetRowSettings(in BossHpWindowRow row, out int holdFrom, out int burstAt) =>
            BurstJobRows.RowSettings(Config.SMN_Burst_Participate, row, Config.SMN_Burst_HoldFrom, Config.SMN_Burst_BurstAt,
                out holdFrom, out burstAt);

        public string DescribeResources() =>
            $"灼熱之光冷卻 {(LevelChecked(SearingLight) ? $"{SearingCD:F1} 秒" : "未學")}｜乙太超流 {Gauge.AetherflowStacks} 層｜" +
            $"吸取能量冷卻 {GetCooldownRemainingTime(EnergyDrain):F1} 秒｜亞靈神冷卻 {GetCooldownRemainingTime(OriginalHook(Aethercharge)):F1} 秒｜" +
            $"亞靈神{(DemiExists ? "在場" : "不在")}";
    }

    /// <summary> 連段求值目標的爆發控制結論；<paramref name="target" />＝OptionalTarget，null 用目前目標。 </summary>
    internal static BurstContext BurstCtx(IGameObject? target) => BurstControl.Resolve(BurstJob, target ?? CurrentTarget);

    /// <summary> 保留勾選：簡易模式用預設、進階讀 <c>SMN_Burst_Hold</c>。 </summary>
    internal static bool[] BurstHold(bool simple) =>
        simple ? _simpleHold ??= BurstJobKit.DefaultMask(SmnBurstPolicy.Profile) : Config.SMN_Burst_Hold;

    internal static bool SearingHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstJobKit.Held(ctx, on, SmnBurstPolicy.Profile, (int)SmnBurstPolicy.Slot.SearingLight, default);

    internal static bool SearingFlashHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstJobKit.Held(ctx, on, SmnBurstPolicy.Profile, (int)SmnBurstPolicy.Slot.SearingFlash,
            HoldFacts.ForStatus(StatusLeft(Buffs.RubysGlimmer)));

    internal static bool FesterHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstJobKit.Held(ctx, on, SmnBurstPolicy.Profile, (int)SmnBurstPolicy.Slot.Fester,
            SmnBurstPolicy.FesterFacts(Gauge.AetherflowStacks, GetCooldownRemainingTime(EnergyDrain), GCDTotal));

    internal static bool DemiHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstJobKit.Held(ctx, on, SmnBurstPolicy.Profile, (int)SmnBurstPolicy.Slot.Demi, default);

    // 不在身上＝0；在身上至少給一點點（剩餘時間讀到 0 的狀態也算在身上）。
    private static float StatusLeft(ushort id) =>
        HasStatusEffect(id) ? Math.Max(GetStatusEffectRemainingTime(id), 0.001f) : 0f;

    #endregion

    #region Carbuncle Summoner
    private static DateTime SummonTime
    {
        get
        {
            if (HasPetPresent())
                return field = DateTime.Now.AddSeconds(1);

            return field;
        }
    }
    public static bool NeedToSummon => DateTime.Now > SummonTime && !HasPetPresent() && ActionReady(SummonCarbuncle);

    // 自動循環移動中一律不送詠唱技（不看移動寬限秒數），這裡跟它用同一把尺。
    private static bool MovingForCast => IsMoving() || TimeMoving.Ticks > 0;

    /// <summary> <see cref="NeedToSummon" /> 成立時這一回合回什麼；見 <see cref="SmnPolicy.WhenCarbuncleMissing" />。 </summary>
    /// <param name="aoe"> 範圍連段：改用能量抽取／痛苦火光。 </param>
    /// <param name="useEnergy"> 吸取能量與潰爛爆發可用（進階＝對應子選項）。 </param>
    /// <param name="useRuin4"> 超毀滅可用（進階＝對應子選項）。 </param>
    internal static uint CarbuncleMissingAction(IGameObject? target, bool simple, bool aoe, bool useEnergy, bool useRuin4)
    {
        if (!MovingForCast || HasStatusEffect(Role.Buffs.Swiftcast))
            return SummonCarbuncle;

        uint energy = aoe && LevelChecked(EnergySiphon) ? EnergySiphon : OriginalHook(EnergyDrain);
        uint fester = aoe && LevelChecked(Painflare) ? OriginalHook(Painflare) : OriginalHook(Fester);
        bool stacks = Gauge.HasAetherflowStacks;

        var step = SmnPolicy.WhenCarbuncleMissing(
            moving: true,
            hasSwiftcast: false,
            canWeave: CanWeave(),
            gcdIdle: RemainingGCD <= 0,
            swiftcastReady: ActionReady(Role.Swiftcast) && SimpleTarget.Stack.AllyToRaise is null,
            ruin4Ready: useRuin4 && LevelChecked(Ruin4) && HasStatusEffect(Buffs.FurtherRuin) && ActionReady(Ruin4),
            energyDrainReady: useEnergy && !stacks && ActionReady(EnergyDrain),
            festerReady: useEnergy && stacks && ActionReady(fester) && !FesterHeld(BurstCtx(target), BurstHold(simple)));

        return step switch
        {
            SmnPolicy.CarbuncleStep.Swiftcast => Role.Swiftcast,
            SmnPolicy.CarbuncleStep.Ruin4 => Ruin4,
            SmnPolicy.CarbuncleStep.EnergyDrain => energy,
            SmnPolicy.CarbuncleStep.Fester => fester,
            _ => SummonCarbuncle,
        };
    }
    #endregion

    #region 低血量自保

    /// <summary> 見 <see cref="SmnPolicy.AegisForLowHp" />；守護之光要寶石獸在場才放得出來。 </summary>
    internal static bool ShouldAegisForLowHp()
    {
        int threshold = Config.SMN_SelfDefense_AegisHp;
        var hp = PlayerHealthPercentageHp();
        if (hp >= threshold)
            return false;
        return SmnPolicy.AegisForLowHp(Config.SMN_SelfDefense, InCombat(), hp, threshold,
            HasStatusEffect(Buffs.RadiantAegis), HasPetPresent() && ActionReady(RadiantAegis));
    }

    /// <summary> 「滿層就放」守護之光：見 <see cref="SmnPolicy.AegisReservedForLowHp" />（1 層時留給低血量）。 </summary>
    internal static bool AegisOvercapDue =>
        GetRemainingCharges(RadiantAegis) >= GetMaxCharges(RadiantAegis) && ActionReady(RadiantAegis) &&
        !SmnPolicy.AegisReservedForLowHp(GetMaxCharges(RadiantAegis), Config.SMN_SelfDefense, Config.SMN_SelfDefense_AegisHp);

    /// <summary> 見 <see cref="SmnPolicy.SelfPhysick" />。 </summary>
    internal static bool ShouldSelfPhysick()
    {
        int threshold = Config.SMN_SelfDefense_PhysickHp;
        var hp = PlayerHealthPercentageHp();
        if (hp >= threshold)
            return false;
        return SmnPolicy.SelfPhysick(Config.SMN_SelfDefense, InCombat(), hp, threshold, MovingForCast,
            HasStatusEffect(Role.Buffs.Swiftcast), ActionReady(Physick), static () => SimpleTarget.AnyLivingHealer is null);
    }

    // 解析時才取自己，不把物件包裝留到按下按鈕那一幀。
    [ActionRetargeting.TargetResolver]
    internal static IGameObject? PhysickSelfResolver() => SimpleTarget.Self;
    #endregion

    #region Demi Summon Detector

    internal static DemiSummon CurrentDemiSummon
    {
        get
        {
            if (Gauge.SummonTimerRemaining > 0 && Gauge.AttunementTimerRemaining == 0)
            {
                if (IsDreadwyrmTranceReady) return DemiSummon.Dreadwyrm;
                if (IsBahamutReady) return DemiSummon.Bahamut;
                if (IsPhoenixReady) return DemiSummon.Phoenix;
                if (IsSolarBahamutReady) return DemiSummon.SolarBahamut;
            }
            return DemiSummon.None;
        }
    }

    internal enum DemiSummon
    {
        None,
        Dreadwyrm,
        Bahamut,
        Phoenix,
        SolarBahamut
    }
    #endregion

    #region Egi Priority

    public static int GetMatchingConfigST(
        int i,
        IGameObject? optionalTarget,
        out uint action,
        out bool enabled)
    {      
        switch (i)
        {
            case 0:
                action = OriginalHook(SummonTopaz);

                enabled = IsEnabled(CustomComboPreset.SMN_ST_Advanced_Combo_Titan) && Gauge.IsTitanReady;
                return 0;

            case 1:
                action = OriginalHook(SummonEmerald);

                enabled = IsEnabled(CustomComboPreset.SMN_ST_Advanced_Combo_Garuda) && Gauge.IsGarudaReady;
                return 0;

            case 2:
                action = OriginalHook(SummonRuby);

                enabled = IsEnabled(CustomComboPreset.SMN_ST_Advanced_Combo_Ifrit) && Gauge.IsIfritReady;
                return 0;
        }

        enabled = false;
        action = 0;

        return 0;
    }

    public static int GetMatchingConfigAoE(
        int i,
        IGameObject? optionalTarget,
        out uint action,
        out bool enabled)
    {       
        switch (i)
        {
            case 0:
                action = OriginalHook(SummonTopaz);

                enabled = IsEnabled(CustomComboPreset.SMN_AoE_Advanced_Combo_Titan) && Gauge.IsTitanReady;
                return 0;
            case 1:
                action = OriginalHook(SummonEmerald);

                enabled = IsEnabled(CustomComboPreset.SMN_AoE_Advanced_Combo_Garuda) && Gauge.IsGarudaReady;
                return 0;
            case 2:
                action = OriginalHook(SummonRuby);

                enabled = IsEnabled(CustomComboPreset.SMN_AoE_Advanced_Combo_Ifrit) && Gauge.IsIfritReady;
                return 0;
        }

        enabled = false;
        action = 0;

        return 0;
    }

    #endregion   

    #region Opener

    internal static SMNOpenerMaxLevel1 Opener1 = new();
    internal static WrathOpener Opener()
    {
        if (Opener1.LevelChecked)
            return Opener1;

        return WrathOpener.Dummy;
    }

    internal class SMNOpenerMaxLevel1 : WrathOpener
    {
        public override List<uint> OpenerActions { get; set; } =
        [
            Ruin3,
            SummonSolarBahamut,
            UmbralImpulse,
            SearingLight,
            UmbralImpulse,
            UmbralImpulse,
            EnergyDrain,
            UmbralImpulse,
            EnkindleSolarBahamut,
            Necrotize,
            UmbralImpulse,
            Sunflare,
            Necrotize,
            UmbralImpulse,
            SearingFlash,
            SummonTitan2,
            TopazRite,
            MountainBuster,
            TopazRite,
            MountainBuster,
            TopazRite,
            MountainBuster,
            TopazRite,
            MountainBuster,
            SummonGaruda2,
            Role.Swiftcast,
            Slipstream,

        ];

        public override List<int> DelayedWeaveSteps { get; set; } =
        [
            4,
        ];

        public override List<(int[] Steps, Func<bool> Condition)> SkipSteps { get; set; } = [([26], () => Config.SMN_Opener_SkipSwiftcast == 2)];
        public override int MinOpenerLevel => 100;
        public override int MaxOpenerLevel => 109;
        internal override UserData? ContentCheckConfig => Config.SMN_Balance_Content;

        public override bool HasCooldowns()
        {
            if (!HasPetPresent())
                return false;

            if (!ActionReady(SummonSolarBahamut) ||
                !IsOffCooldown(SearingFlash) ||
                !IsOffCooldown(SearingLight) ||
                !IsOffCooldown(Role.Swiftcast) ||
                !IsOffCooldown(EnergyDrain))
                return false;

            return true;
        }
    }
    #endregion
}

