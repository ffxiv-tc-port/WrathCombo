#region Dependencies
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using FFXIVClientStructs.FFXIV.Client.Game;
using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using WrathCombo.Core;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using ECommons.Logging;
using MitPolicy = WrathCombo.Data.RaidwideMitigationPolicy;

#endregion

namespace WrathCombo.Combos.PvE;
internal partial class SCH
{
    #region Lists
    internal static readonly FrozenDictionary<uint, ushort> BioList = new Dictionary<uint, ushort>
    {
        { Bio, Debuffs.Bio1 },
        { Bio2, Debuffs.Bio2},
        { Biolysis, Debuffs.Biolysis},
    }.ToFrozenDictionary();

    internal static readonly List<uint>
        BroilList = [Ruin, Broil, Broil2, Broil3, Broil4],
        AetherflowList = [EnergyDrain, Lustrate, SacredSoil, Indomitability, Excogitation],
        ReplacedActionsList = [Ruin, Broil, Broil2, Broil3, Broil4, Bio, Biolysis, Bio2, Ruin2, Succor, Concitation, Accession, Physick], //Used for Hidden Features Retarget Sacred Soil
        FairyList = [WhisperingDawn, FeyBlessing, FeyIllumination, Dissipation, Aetherpact, SummonSeraph];
    #endregion
    internal static SCHGauge Gauge => GetJobGauge<SCHGauge>();
    internal static IBattleChara? AetherPactTarget => Svc.Objects.Where(x => x is IBattleChara chara && chara.StatusList.Any(y => y.StatusId == 1223 && y.SourceObject.GameObjectId == Svc.Buddies.PetBuddy.ObjectId)).Cast<IBattleChara>().FirstOrDefault();
    internal static bool HasAetherflow => Gauge.Aetherflow > 0;
    internal static bool FairyDismissed => Gauge.DismissedFairy > 0;
    internal static bool FairyBusy => JustUsed(WhisperingDawn, 2f) || JustUsed(FeyIllumination, 2f) || JustUsed(FeyBlessing, 2f) || 
                                      JustUsed(Aetherpact, 2f) || JustUsed(Dissipation, 2f) || JustUsed(Consolation, 2f) || JustUsed(SummonSeraph, 2f);
    internal static bool EndAetherpact => IsEnabled(CustomComboPreset.SCH_ST_Heal_Aetherpact) && IsEnabled(CustomComboPreset.SCH_ST_Heal)
                                            && OriginalHook(Aetherpact) is DissolveUnion //Quick check to see if Fairy Aetherpact is Active
                                            && AetherPactTarget is not null //Null checking so GetTargetHPPercent doesn't fall back to CurrentTarget
                                            && GetTargetHPPercent(AetherPactTarget) >= Config.SCH_ST_Heal_AetherpactDissolveOption;
    internal static bool ShieldCheck => GetPartyBuffPercent(Buffs.Galvanize) <= Config.SCH_AoE_Heal_SuccorShieldOption &&
                                        GetPartyBuffPercent(SGE.Buffs.EukrasianPrognosis) <= Config.SCH_AoE_Heal_SuccorShieldOption;
    internal static bool CanChainStrategem => ActionReady(ChainStratagem) && ChainTargetOk;

    /// <summary> 現在的目標接得到連環計（不看冷卻）：還能上狀態，而且身上沒有任何人的連環計。 </summary>
    internal static bool ChainTargetOk => CanApplyStatus(CurrentTarget, Debuffs.ChainStratagem) &&
                                          !HasStatusEffect(Debuffs.ChainStratagem, CurrentTarget, true);

    internal static float AetherflowCD => GetCooldownRemainingTime(Aetherflow);

    /// <summary> 現在的 GCD 秒數：GCD 群組的總長，沒在轉時改讀毀滅的調整後複唱。 </summary>
    internal static float GcdSeconds =>
        GCDTotal > 0 ? GCDTotal : ActionManager.GetAdjustedRecastTime(ActionType.Action, Ruin) / 1000f;

    /// <summary> 吸取能量開始清層的乙太超流剩餘冷卻，見 <see cref="SchPolicy.EnergyDrainThreshold" />。 </summary>
    internal static float EnergyDrainWindow(int configured) =>
        SchPolicy.EnergyDrainThreshold(configured, Gauge.Aetherflow, GcdSeconds);
    
    internal static float ChainStrategemCD => GetCooldownRemainingTime(ChainStratagem);

    #region 爆發控制

    private static IBurstJob? _burstJob;

    /// <summary> 學者接爆發控制的轉接物件（核心的職業登記表會讀它）。只登記學者 28：秘術師 26 對到召喚。 </summary>
    internal static IBurstJob BurstJob => _burstJob ??= new SchBurstJob();

    private sealed class SchBurstJob : IBurstJob
    {
        public string JobName => "學者";

        public BurstProfile Profile => SchBurstPolicy.Profile;

        public bool TryGetRowSettings(in BossHpWindowRow row, out int holdFrom, out int burstAt) =>
            BurstJobRows.RowSettings(Config.SCH_Burst_Row, row, Config.SCH_Burst_HoldFrom, Config.SCH_Burst_BurstAt,
                out holdFrom, out burstAt);

        public string DescribeResources() =>
            $"{Aetherflow.ActionName()} {Gauge.Aetherflow} 層、冷卻 {AetherflowCD:F1} 秒｜{ChainStratagem.ActionName()}冷卻 {ChainStrategemCD:F1} 秒｜" +
            $"{Dissipation.ActionName()}冷卻 {GetCooldownRemainingTime(Dissipation):F1} 秒｜小仙女{(HasPetPresent() ? "在場" : "不在場")}";
    }

    /// <summary> 連段求值目標（OptionalTarget，null 用目前目標）的爆發結論；每次呼叫都重查目標。只給輸出分支用。 </summary>
    internal static BurstContext BurstContextFor(IGameObject? target) => BurstControl.Resolve(BurstJob, target ?? CurrentTarget);

    /// <summary> <paramref name="simple" />＝簡易模式：沒有勾選介面，用 profile 的預設勾選。 </summary>
    internal static bool[] BurstHold(bool simple) => simple ? SchBurstPolicy.DefaultHold : Config.SCH_Burst_Hold;

    /// <summary> 埋伏之毒預備在身上就照放（UnlessExpiring、不設提前量）：保留窗裡它只會在保留前放過連環計時出現，30 秒撐不到爆發。 </summary>
    internal static bool BanefulHeld(in BurstContext ctx, bool[] hold) =>
        SchBurstPolicy.SlotHeld(ctx, hold, SchBurstPolicy.Slot.BanefulImpaction,
            HoldFacts.ForStatus(HasStatusEffect(Buffs.ImpactImminent) ? Math.Max(GetStatusEffectRemainingTime(Buffs.ImpactImminent), 0.001f) : 0f));

    #endregion

    #region Dissipation

    /// <summary> 單體或範圍的「轉化當輸出技」任一開著（含上層連擊）＝治療分支的轉化讓給輸出分支。 </summary>
    internal static bool DpsDissipationOwns =>
        IsEnabled(CustomComboPreset.SCH_ST_ADV_DPS) && IsEnabled(CustomComboPreset.SCH_ST_ADV_DPS_Dissipation) ||
        IsEnabled(CustomComboPreset.SCH_AoE_ADV_DPS) && IsEnabled(CustomComboPreset.SCH_AoE_ADV_DPS_Dissipation);

    /// <summary> 見 <see cref="SchPolicy.DissipationForDps" />；隊伍血量要走過 8 格隊員，放在最後才查。 </summary>
    /// <param name="chainEnabled"> 這個連擊會放連環計（子選項開著）。 </param>
    /// <param name="chainCanLand"> 連環計放得出去的其他條件（目標血量門檻等），與吸取能量的保留同一套。 </param>
    internal static bool DissipationForDpsNow(bool chainEnabled, bool chainCanLand) =>
        ActionReady(Dissipation) &&
        SchPolicy.DissipationForDps(InCombat(), Gauge.Aetherflow, AetherflowCD, GcdSeconds,
            HasPetPresent() && !FairyBusy, false, chainEnabled && LevelChecked(ChainStratagem),
            HasStatusEffect(Debuffs.ChainStratagem, CurrentTarget, true), ChainStrategemCD, ChainTargetOk && chainCanLand) &&
        !PartyNeedsHealNow();

    /// <summary> 見 <see cref="SchPolicy.PartyNeedsHeal" />；門檻用自動循環的生效值（含 IPC 覆寫）。 </summary>
    internal static bool PartyNeedsHealNow()
    {
        float lowest = float.MaxValue, sum = 0f;
        var n = 0;
        for (var i = 1; i <= 8; i++)
        {
            if (SimpleTarget.GetPartyMemberInSlotSlot(i) is not IBattleChara { IsDead: false } member)
                continue;
            var hp = GetTargetHPPercent(member);
            lowest = MathF.Min(lowest, hp);
            sum += hp;
            n++;
        }

        if (n == 0)
        {
            lowest = sum = PlayerHealthPercentageHp();
            n = 1;
        }

        var hs = global::WrathCombo.AutoRotation.AutoRotationController.cfg?.HealerSettings;
        var raw = global::WrathCombo.Services.Service.Configuration.RotationConfig.HealerSettings;
        return SchPolicy.PartyNeedsHeal(lowest, sum / n, hs?.SingleTargetHPP ?? raw.SingleTargetHPP,
            hs?.AoETargetHPP ?? raw.AoETargetHPP);
    }

    /// <summary>
    ///     「轉化當輸出技」開著時吸取能量不等乙太超流快轉好、直接清層的兩種情況：
    ///     <see cref="SchPolicy.SpendDissipationStacks" />（轉化給的層數）與 <see cref="SchPolicy.PreDumpForDissipation" />（替轉化騰出 0 層）。
    /// </summary>
    internal static bool SpendForDissipation(CustomComboPreset dpsOption)
    {
        if (!IsEnabled(dpsOption) || Gauge.Aetherflow == 0)
            return false;
        if (SchPolicy.SpendDissipationStacks(true, HasStatusEffect(Buffs.Dissipation), Gauge.Aetherflow))
            return true;
        return InCombat() &&
               SchPolicy.PreDumpForDissipation(Gauge.Aetherflow, ActionReady(Dissipation) && HasPetPresent(), AetherflowCD, GcdSeconds) &&
               !PartyNeedsHealNow();
    }

    #endregion

    #region Raidwides
    
    internal static bool RaidwideSacredSoil()
    {
        return IsEnabled(CustomComboPreset.SCH_Raidwide_SacredSoil) && ActionReady(SacredSoil) && CanWeave() &&
               MitPolicy.Due(SacredSoil, 15f) && PickRaidwideSacredSoilSpot();
    }

    /// <summary> 自動團減的野戰治療陣落點：<see cref="RaidwideSacredSoil" /> 選定的隊員，找不到就自己腳下。 </summary>
    [ActionRetargeting.TargetResolver]
    internal static IGameObject? RaidwideSacredSoilResolver() =>
        (_soilCenterId != 0 ? GameObjectExtensions.FindObjectById(_soilCenterId) : null) ?? SimpleTarget.Self;

    // 只存 ID、每次重查：判斷與真正送出可能隔好幾幀。
    private static ulong _soilCenterId;
    private static long _soilSkipLoggedAt = long.MinValue / 2;

    /// <summary> 挑罩到最多存活隊員的落點；人數不到 <see cref="SchPolicy.RequiredSoilCoverage" /> 就不放。 </summary>
    private static bool PickRaidwideSacredSoilSpot()
    {
        _soilCenterId = 0;
        if (LocalPlayer is not { } player)
            return true;

        var party = GetPartyMembers();
        Span<SchPolicy.SoilMember> members = stackalloc SchPolicy.SoilMember[Math.Min(party.Count, 16)];
        Span<ulong> ids = stackalloc ulong[members.Length];
        var n = 0;
        var range = GetActionRange(SacredSoil);
        foreach (var pm in party)
        {
            if (n == members.Length)
                break;
            if (pm.BattleChara is not { IsDead: false } chara)
                continue;
            var self = chara.GameObjectId == player.GameObjectId;
            var dx = chara.Position.X - player.Position.X;
            var dz = chara.Position.Z - player.Position.Z;
            var placeable = self || dx * dx + dz * dz <= range * range && IsInLineOfSight(chara);
            ids[n] = chara.GameObjectId;
            members[n++] = new(chara.Position.X, chara.Position.Z, chara.HitboxRadius, self, placeable);
        }

        // 讀不到隊伍（剛換區之類）＝照舊放自己腳下。
        if (n == 0)
            return true;

        var effectRange = ActionWatching.ActionSheet.TryGetValue(SacredSoil, out var row) && row.EffectRange > 0 ? row.EffectRange : 15f;
        var pick = SchPolicy.PickSacredSoil(members[..n], effectRange);
        if (pick.Use)
        {
            _soilCenterId = ids[pick.Index];
            return true;
        }

        var now = Environment.TickCount64;
        if (now - _soilSkipLoggedAt >= 15_000)
        {
            _soilSkipLoggedAt = now;
            PluginLog.Information($"[SCH] 野戰治療陣自動團減：最多只罩得到 {pick.Covered}/{n} 名隊員（至少要 {pick.Required}），這次不放，乙太超流留給吸取能量");
        }
        return false;
    }
    internal static bool RaidwideExpedient()
    {
        return IsEnabled(CustomComboPreset.SCH_Raidwide_Expedient) && ActionReady(Expedient) && CanWeave() &&
               MitPolicy.Due(Expedient, 20f);
    }
    internal static bool RaidwideSuccor()
    {
        // 剛送出的士氣高揚之策護盾還沒落地；JustUsed 放在 Due 前，免得飛行中的那發被記成新的團減決定。
        return IsEnabled(CustomComboPreset.SCH_Raidwide_Succor) && ActionReady(OriginalHook(Succor)) && ShieldCheck &&
               !JustUsed(OriginalHook(Succor)) &&
               MitPolicy.Due(OriginalHook(Succor), 30f, castSeconds: GetActionCastTime(OriginalHook(Succor)));
    }
    internal static bool RaidwideRecitation()
    {
        return Config.SCH_Raidwide_Succor_Recitation&& ActionReady(Recitation);
    }
    #endregion
    
    #region Eos Summoner
    public static bool NeedToSummon => DateTime.Now > SummonTime && !HasPetPresent() && !FairyDismissed;
    private static DateTime SummonTime
    {
        get
        {
            if (HasPetPresent() || FairyDismissed)
                return field = DateTime.Now.AddSeconds(1);

            return field;
        }
    }
    
    #endregion

    #region Art of War (46～53)

    /// <summary>
    ///     破陣法（自身周圍）會不會順手打到 <paramref name="target" /> 以外、還沒開打的敵人。
    ///     開打判準同 <see cref="DeepDungeonPullSafety.IsEngaged" />；只在當下讀、不保存任何物件。
    /// </summary>
    internal static bool ArtOfWarHitsUnengaged(IGameObject? target)
    {
        if (LocalPlayer is not { } player)
            return true;
        var radius = ActionWatching.ActionSheet.TryGetValue(ArtOfWar, out var row) ? row.EffectRange : 5f;
        var exemptId = target?.GameObjectId ?? 0;
        foreach (var o in Svc.Objects)
        {
            if (o is not IBattleNpc npc || !npc.IsTargetable || npc.IsDead || !npc.IsHostile())
                continue;
            if (SchPolicy.PullsStray(DeepDungeonPullSafety.IsEngaged(npc), npc.GameObjectId, exemptId,
                    (npc.Position - player.Position).LengthSquared(), radius, npc.HitboxRadius))
                return true;
        }
        return false;
    }

    #endregion

    #region Dot Checker
    internal static bool NeedsDoT()
    {
        var dotAction = OriginalHook(Bio);
        var hpThreshold = IsNotEnabled(CustomComboPreset.SCH_ST_Simple_DPS) &&
            (Config.SCH_DPS_BioSubOption == 1 || !InBossEncounter()) ? Config.SCH_DPS_BioOption : 0;
        BioList.TryGetValue(dotAction, out var dotDebuffID);
        var dotRefresh = IsNotEnabled(CustomComboPreset.SCH_ST_Simple_DPS) ? Config.SCH_DPS_BioUptime_Threshold : 2.5;
        var dotRemaining = GetStatusEffectRemainingTime(dotDebuffID, CurrentTarget);

        return ActionReady(dotAction) &&
               CanApplyStatus(CurrentTarget, dotDebuffID) &&
               !JustUsedOn(dotAction, CurrentTarget, 5f) &&
               HasBattleTarget() &&
               GetTargetHPPercent() > hpThreshold &&
               dotRemaining <= dotRefresh &&
               DotOutlivesBreakeven();
    }

    /// <summary>
    ///     進階模式的「目標快死時不上毒化」：預計活不到 <see cref="SchPolicy.BioBreakevenSeconds" /> 就不上。
    ///     首領戰或目標是首領、估不出來、簡易模式＝照舊上。
    /// </summary>
    private static bool DotOutlivesBreakeven()
    {
        if (!Config.SCH_DPS_BioTTK || IsEnabled(CustomComboPreset.SCH_ST_Simple_DPS))
            return true;
        var known = TryGetTimeToKill(out var seconds);
        return SchPolicy.BioPaysOff(known, seconds, LocalPlayer?.Level ?? 0) || InBossEncounter() || TargetIsBoss();
    }
    #endregion
    
    #region Get ST Heals
    internal static int GetMatchingConfigST(int i, IGameObject? OptionalTarget, out uint action, out bool enabled)
    {
        IGameObject? healTarget = OptionalTarget ?? SimpleTarget.Stack.AllyToHeal;
        // 鼓舞要等效果落地才出現；剛對同一人送出過鼓舞激勵之策就當已有盾。賢者盾任一在身就不蓋。
        bool ShieldCheck = !Config.SCH_ST_Heal_AldoquimOpts[0] || 
                           !HasStatusEffect(Buffs.Galvanize, healTarget, true) &&
                           !JustUsedOn(OriginalHook(Adloquium), healTarget) || 
                           HasStatusEffect(Buffs.EmergencyTactics);
        bool SageShieldCheck = !Config.SCH_ST_Heal_AldoquimOpts[1] ||
                               !HasStatusEffect(SGE.Buffs.EukrasianDiagnosis, healTarget, true) &&
                               !HasStatusEffect(SGE.Buffs.EukrasianPrognosis, healTarget, true) ||
                               HasStatusEffect(Buffs.EmergencyTactics);
        bool EmergencyAdlo = Config.SCH_ST_Heal_AldoquimOpts[2] && ActionReady(EmergencyTactics) &&
                             GetTargetHPPercent(healTarget, Config.SCH_ST_Heal_IncludeShields) <=
                             Config.SCH_ST_Heal_AdloquiumOption_Emergency;
        
        switch (i)
        {
            case 0:
                action = Lustrate;
                enabled = IsEnabled(CustomComboPreset.SCH_ST_Heal_Lustrate) && HasAetherflow;
                return Config.SCH_ST_Heal_LustrateOption;
            case 1:
                action = Excogitation;
                enabled = IsEnabled(CustomComboPreset.SCH_ST_Heal_Excogitation) && (HasAetherflow || HasStatusEffect(Buffs.Recitation));
                return Config.SCH_ST_Heal_ExcogitationOption;
            case 2:
                action = Protraction;
                enabled = IsEnabled(CustomComboPreset.SCH_ST_Heal_Protraction);
                return Config.SCH_ST_Heal_ProtractionOption;
            case 3:
                action = Aetherpact;
                enabled = IsEnabled(CustomComboPreset.SCH_ST_Heal_Aetherpact) && Gauge.FairyGauge >= Config.SCH_ST_Heal_AetherpactFairyGauge && IsOriginal(Aetherpact) && !FairyBusy;
                return Config.SCH_ST_Heal_AetherpactOption;
            case 4:
                action = OriginalHook(Adloquium);
                enabled = IsEnabled(CustomComboPreset.SCH_ST_Heal_Adloquium) &&
                          ActionReady(OriginalHook(Adloquium)) &&
                          GetTargetHPPercent(healTarget, Config.SCH_ST_Heal_IncludeShields) <= Config.SCH_ST_Heal_AdloquiumOption &&
                          (EmergencyAdlo || ShieldCheck && SageShieldCheck);
                return Config.SCH_ST_Heal_AdloquiumOption;
            case 5:
                action = OriginalHook(WhisperingDawn);
                enabled = IsEnabled(CustomComboPreset.SCH_ST_Heal_WhisperingDawn) && HasPetPresent() && !FairyBusy &&
                          (!Config.SCH_ST_Heal_WhisperingDawnBossOption || !InBossEncounter());
                return Config.SCH_ST_Heal_WhisperingDawnOption;
            case 6:
                action = OriginalHook(FeyIllumination);
                enabled = IsEnabled(CustomComboPreset.SCH_ST_Heal_FeyIllumination) && HasPetPresent() && !FairyBusy &&
                          (!Config.SCH_ST_Heal_FeyIlluminationBossOption || !InBossEncounter());
                return Config.SCH_ST_Heal_FeyIlluminationOption;
            case 7:
                action = FeyBlessing;
                enabled = IsEnabled(CustomComboPreset.SCH_ST_Heal_FeyBlessing) && HasPetPresent() && !FairyBusy &&
                          (!Config.SCH_ST_Heal_FeyBlessingBossOption || !InBossEncounter());
                return Config.SCH_ST_Heal_FeyBlessingOption;
        }

        enabled = false;
        action = 0;
        return 0;
    }
    #endregion
    
    #region Get Aoe Heals
    public static int GetMatchingConfigAoE(int i, out uint action, out bool enabled)
    {
        switch (i)
        {
            case 0:
                action = OriginalHook(WhisperingDawn);
                enabled = IsEnabled(CustomComboPreset.SCH_AoE_Heal_WhisperingDawn) && HasPetPresent() && !FairyBusy;
                return Config.SCH_AoE_Heal_WhisperingDawnOption;
            case 1:
                action = OriginalHook(FeyIllumination);
                enabled = IsEnabled(CustomComboPreset.SCH_AoE_Heal_FeyIllumination) && HasPetPresent() && !FairyBusy;
                return Config.SCH_AoE_Heal_FeyIlluminationOption;
            case 2:
                action = FeyBlessing;
                enabled = IsEnabled(CustomComboPreset.SCH_AoE_Heal_FeyBlessing) && HasPetPresent() && !FairyBusy;
                return Config.SCH_AoE_Heal_FeyBlessingOption;
            case 3:
                action = Consolation;
                enabled = IsEnabled(CustomComboPreset.SCH_AoE_Heal_Consolation) && Gauge.SeraphTimer > 0 && !FairyBusy;
                return Config.SCH_AoE_Heal_ConsolationOption;
            case 4:
                action = Seraphism;
                enabled = IsEnabled(CustomComboPreset.SCH_AoE_Heal_Seraphism) && HasPetPresent();
                return Config.SCH_AoE_Heal_SeraphismOption;
            case 5:
                action = Indomitability;
                enabled = IsEnabled(CustomComboPreset.SCH_AoE_Heal_Indomitability) && HasAetherflow;
                return Config.SCH_AoE_Heal_IndomitabilityOption;
            case 6:
                action = SummonSeraph;
                enabled = IsEnabled(CustomComboPreset.SCH_AoE_Heal_SummonSeraph) && HasPetPresent() && !FairyBusy;
                return Config.SCH_AoE_Heal_SummonSeraph;
            
            case 7:
                action = OriginalHook(Succor);
                enabled = IsEnabled(CustomComboPreset.SCH_AoE_Heal) && ShieldCheck && LevelChecked(Succor);
                return 100; //Don't HP Check
        }

        enabled = false;
        action = 0;
        return 0;
    }
    #endregion
    
    #region Openers
    
    internal static SCHOpenerMaxLevel1 Opener1 = new();
    internal static WrathOpener Opener()
    {
        if (Opener1.LevelChecked)
            return Opener1;

        return WrathOpener.Dummy;
    }

    internal class SCHOpenerMaxLevel1 : WrathOpener
    {
        public override List<uint> OpenerActions { get; set; } =
        [
            Broil4,
            Biolysis,
            Dissipation,
            Broil4,
            ChainStratagem,
            Broil4,
            EnergyDrain,
            Broil4,
            EnergyDrain,
            Broil4,
            EnergyDrain,
            Broil4,
            Aetherflow,
            Broil4,
            BanefulImpaction,
            Broil4,
            EnergyDrain,
            Broil4,
            EnergyDrain,
            Broil4,
            EnergyDrain,
            Biolysis
        ];

        public override List<(int[] Steps, uint NewAction, Func<bool> Condition)> SubstitutionSteps { get; set; } =
        [
            ([3], Aetherflow, () => Config.SCH_ST_DPS_OpenerOption == 1),
            ([13], Dissipation, () => Config.SCH_ST_DPS_OpenerOption == 1)
        ];

        public override int MinOpenerLevel => 100;
        public override int MaxOpenerLevel => 109;

        internal override UserData ContentCheckConfig => Config.SCH_ST_DPS_OpenerContent;

        public override bool HasCooldowns()
        {
            if (!HasPetPresent())
                return false;

            if (!IsOffCooldown(ChainStratagem) ||
                !IsOffCooldown(Dissipation) ||
                !IsOffCooldown(Aetherflow))
                return false;

            return true;
        }
    }
    
    #endregion

    #region ID's

    public const byte ClassID = 26;
    public const byte JobID = 28;

    internal const uint

        // Heals
        Physick = 190,
        Adloquium = 185,
        Succor = 186,
        Concitation = 37013,
        Lustrate = 189,
        SacredSoil = 188,
        Indomitability = 3583,
        Excogitation = 7434,
        Consolation = 16546,
        Resurrection = 173,
        Protraction = 25867,
        Seraphism = 37014,
        Manifestation = 37015,
        Accession = 37016,

        // Offense
        Bio = 17864,
        Bio2 = 17865,
        Biolysis = 16540,
        Ruin = 17869,
        Ruin2 = 17870,
        Broil = 3584,
        Broil2 = 7435,
        Broil3 = 16541,
        Broil4 = 25865,
        EnergyDrain = 167,
        ArtOfWar = 16539,
        ArtOfWarII = 25866,
        BanefulImpaction = 37012,

        // Faerie
        SummonSeraph = 16545,
        SummonEos = 17215,
        WhisperingDawn = 16537,
        FeyIllumination = 16538,
        Dissipation = 3587,
        Aetherpact = 7437,
        DissolveUnion = 7869,
        FeyBlessing = 16543,

        // Other
        Aetherflow = 166,
        Recitation = 16542,
        ChainStratagem = 7436,
        DeploymentTactics = 3585,
        Expedient = 25868,
        EmergencyTactics = 3586;

    //Action Groups


    internal static class Buffs
    {
        internal const ushort
            Galvanize = 297,
            SacredSoil = 299,
            Dissipation = 791,
            EmergencyTactics = 792,
            Recitation = 1896,
            ImpactImminent = 3882;
    }

    internal static class Debuffs
    {
        internal const ushort
            Bio1 = 179,
            Bio2 = 189,
            Biolysis = 1895,
            ChainStratagem = 1221;
    }

    //Debuff Pairs of Actions and Debuff

    #endregion
}
