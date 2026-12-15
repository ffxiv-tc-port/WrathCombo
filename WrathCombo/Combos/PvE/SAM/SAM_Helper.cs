using Dalamud.Game.ClientState.JobGauge.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using System;
using System.Collections.Generic;
using System.Linq;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using static WrathCombo.Combos.PvE.SAM.Config;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
using static WrathCombo.Data.ActionWatching;
using ActionType = FFXIVClientStructs.FFXIV.Client.Game.ActionType;
namespace WrathCombo.Combos.PvE;

internal partial class SAM
{
    internal static bool RefreshFugetsu =>
        GetStatusEffectRemainingTime(Buffs.Fugetsu) < GetStatusEffectRemainingTime(Buffs.Fuka);

    internal static bool RefreshFuka =>
        GetStatusEffectRemainingTime(Buffs.Fuka) < GetStatusEffectRemainingTime(Buffs.Fugetsu);

    internal static bool EnhancedSenei =>
        TraitLevelChecked(Traits.EnhancedHissatsu);

    internal static int SenCount =>
        GetSenCount();

    internal static float GCD => GetCooldown(OriginalHook(Hakaze)).CooldownTotal;

    internal static bool UseTsubame =>
        LevelChecked(TsubameGaeshi) &&
        (HasStatusEffect(Buffs.TendoKaeshiSetsugekkaReady) ||
         (HasStatusEffect(Buffs.TsubameReady) && (SenCount is 3 || GetCooldownRemainingTime(Senei) > 33)) ||
         SamPolicy.TsubameFallback(HasStatusEffect(Buffs.TsubameReady),
             GetStatusEffectRemainingTime(Buffs.TsubameReady), GCD, InBossEncounter()));

    /// <summary> 刃風／曉風之後的第二段（見 <see cref="SamPolicy.AfterHakaze" />）。 </summary>
    internal static SamPolicy.SecondStep AfterHakaze(bool useGekko, bool useKasha, bool useYukikaze) =>
        SamPolicy.AfterHakaze(
            LevelChecked(Jinpu), LevelChecked(Shifu), LevelChecked(Gekko), LevelChecked(Kasha), LevelChecked(Yukikaze),
            useGekko, useKasha, useYukikaze,
            HasGetsu, HasKa, HasSetsu,
            GetStatusEffectRemainingTime(Buffs.Fugetsu), GetStatusEffectRemainingTime(Buffs.Fuka), GCD);

    /// <summary> 第二段對應的技能 ID；<see cref="SamPolicy.SecondStep.None" /> 回 0。 </summary>
    internal static uint SecondStepAction(SamPolicy.SecondStep step) => step switch
    {
        SamPolicy.SecondStep.Yukikaze => Yukikaze,
        SamPolicy.SecondStep.Jinpu => Jinpu,
        SamPolicy.SecondStep.Shifu => Shifu,
        _ => 0,
    };

    internal static bool M6SReady =>
        !HiddenFeaturesData.IsEnabledWith(CustomComboPreset.SAM_Hid_M6SHoldSquirrelBurst, () =>
            HiddenFeaturesData.Targeting.R6SSquirrel && CombatEngageDuration().TotalSeconds < 275);

    #region Meikyo

    /// <param name="burstNow"> 爆發控制的爆發階段：前置條件（剛打完終結技等）照舊，只略過 7 輪計數與首領判斷這些時機。 </param>
    internal static bool UseMeikyo(bool burstNow = false)
    {
        float gcd = SamPolicy.RecastMsToSeconds(ActionManager.GetAdjustedRecastTime(ActionType.Action, Hakaze));
        int meikyoUsed = CombatActions.Count(x => x == MeikyoShisui);

        if (ActionReady(MeikyoShisui) && !HasStatusEffect(Buffs.Tendo) && !HasStatusEffect(Buffs.MeikyoShisui) &&
            (JustUsed(Gekko) || JustUsed(Kasha) || JustUsed(Yukikaze)))
        {
            if (burstNow)
                return true;

            if ((SAM_ST_Meikyo_Suboption == 0 || InBossEncounter() ||
                 IsEnabled(CustomComboPreset.SAM_ST_SimpleMode) && InBossEncounter()))
            {
                if (EnhancedSenei)
                {
                    //if no opener
                    if ((IsEnabled(CustomComboPreset.SAM_ST_Opener) && SAM_Balance_Content == 1 && !InBossEncounter() ||
                         IsNotEnabled(CustomComboPreset.SAM_ST_Opener)) &&
                        meikyoUsed < 1 && !HasStatusEffect(Buffs.TsubameReady))
                        return true;

                    if (HasStatusEffect(Buffs.TsubameReady))
                    {
                        switch (gcd)
                        {
                            //2.14 GCD
                            case >= 2.09f when GetCooldownRemainingTime(Senei) <= 10 &&
                                               (meikyoUsed % 7 is 1 or 2 && SenCount is 3 ||
                                                meikyoUsed % 7 is 3 or 4 && SenCount is 2 ||
                                                meikyoUsed % 7 is 5 or 6 && SenCount is 1):
                            //2.08 gcd
                            case <= 2.08f when GetCooldownRemainingTime(Senei) <= 10 && SenCount is 3:
                                return true;
                        }
                    }

                    // reset meikyo
                    if (gcd >= 2.09f && meikyoUsed % 7 is 0 && JustUsed(Yukikaze))
                        return true;

                    if (SamPolicy.MeikyoOvercap(TraitLevelChecked(Traits.EnhancedMeikyoShishui),
                            GetCooldownChargeRemainingTime(MeikyoShisui), GCD, GetCooldownRemainingTime(Senei)))
                        return true;
                }

                //Pre Enhanced Senei
                if (!EnhancedSenei && ActionReady(MeikyoShisui) && !HasStatusEffect(Buffs.TsubameReady))
                    return true;
            }

            if (IsEnabled(CustomComboPreset.SAM_ST_SimpleMode) && !InBossEncounter() ||
                SAM_ST_Meikyo_Suboption == 1 && !InBossEncounter())
                return true;
        }

        return false;
    }

    #endregion

    #region Iaijutsu

    internal static bool UseIaijutsu()
    {
        int higanbanaHPThreshold = SAM_ST_Higanbana_HP_Threshold;
        int higanbanaRefresh = SAM_ST_Higanbana_Refresh;

        if (LevelChecked(Iaijutsu))
        {
            if (IsEnabled(CustomComboPreset.SAM_ST_AdvancedMode) &&

                //Higanbana
                ((SAM_ST_CDs_IaijutsuOption_v2[0] &&
                  SenCount is 1 && GetTargetHPPercent() > higanbanaHPThreshold &&
                  (SAM_ST_Higanbana_Suboption == 0 || TargetIsBoss()) &&
                  CanApplyStatus(CurrentTarget, Debuffs.Higanbana) &&
                  ((JustUsed(MeikyoShisui, 15f) && GetStatusEffectRemainingTime(Debuffs.Higanbana, CurrentTarget) <= higanbanaRefresh) ||
                   !HasStatusEffect(Debuffs.Higanbana, CurrentTarget))) ||

                 //Tenka Goken
                 (SAM_ST_CDs_IaijutsuOption_v2[1] && SenCount is 2 &&
                  !LevelChecked(MidareSetsugekka)) ||

                 //Midare Setsugekka
                 (SAM_ST_CDs_IaijutsuOption_v2[2] && SenCount is 3 &&
                  LevelChecked(MidareSetsugekka) && !HasStatusEffect(Buffs.TsubameReady))))
                return true;

            if (IsEnabled(CustomComboPreset.SAM_ST_SimpleMode) &&

                //Higanbana
                ((SenCount is 1 && GetTargetHPPercent() > 1 && TargetIsBoss() &&
                  CanApplyStatus(CurrentTarget, Debuffs.Higanbana) &&
                  ((JustUsed(MeikyoShisui, 15f) && GetStatusEffectRemainingTime(Debuffs.Higanbana, CurrentTarget) <= 15) ||
                   !HasStatusEffect(Debuffs.Higanbana, CurrentTarget))) ||

                 //Tenka Goken
                 (SenCount is 2 &&
                  !LevelChecked(MidareSetsugekka)) ||

                 //Midare Setsugekka
                 (SenCount is 3 &&
                  LevelChecked(MidareSetsugekka) && !HasStatusEffect(Buffs.TsubameReady))))
                return true;
        }

        return false;
    }

    #endregion

    #region 爆發控制

    private static IBurstJob? _burstJob;
    private static bool[]? _simpleHold;

    /// <summary> 武士接爆發控制的轉接物件。 </summary>
    internal static IBurstJob BurstJob => _burstJob ??= new SamBurstJob();

    private sealed class SamBurstJob : IBurstJob
    {
        public string JobName => "武士";

        public BurstProfile Profile => SamBurstPolicy.Profile;

        public bool TryGetRowSettings(in BossHpWindowRow row, out int holdFrom, out int burstAt) =>
            BurstJobRows.RowSettings(SAM_Burst_Participate, row, SAM_Burst_HoldFrom, SAM_Burst_BurstAt, out holdFrom, out burstAt);

        public string DescribeResources() =>
            $"劍氣 {Kenki}｜閃 {SenCount}｜" +
            $"明鏡止水 {(LevelChecked(MeikyoShisui) ? $"{GetRemainingCharges(MeikyoShisui)}/{GetMaxCharges(MeikyoShisui)} 次" : "未學")}｜" +
            $"閃影／紅蓮冷卻 {(LevelChecked(Guren) ? $"{GetCooldownRemainingTime(LevelChecked(Senei) ? Senei : Guren):F1} 秒" : "未學")}｜" +
            $"意氣衝天冷卻 {(LevelChecked(Ikishoten) ? $"{GetCooldownRemainingTime(Ikishoten):F1} 秒" : "未學")}";
    }

    /// <summary> 連段求值目標的爆發控制結論；<paramref name="target" />＝OptionalTarget，null 用目前目標。 </summary>
    internal static BurstContext BurstCtx(IGameObject? target) => BurstControl.Resolve(BurstJob, target ?? CurrentTarget);

    /// <summary> 保留勾選：簡易模式用預設、進階讀 <c>SAM_Burst_Hold</c>。 </summary>
    internal static bool[] BurstHold(bool simple) =>
        simple ? _simpleHold ??= BurstJobKit.DefaultMask(SamBurstPolicy.Profile) : SAM_Burst_Hold;

    private static bool BurstHeld(in BurstContext ctx, bool[] on, SamBurstPolicy.Slot slot, in HoldFacts facts) =>
        BurstJobKit.Held(ctx, on, SamBurstPolicy.Profile, (int)slot, facts);

    /// <summary> 震天／九天（劍氣消耗）：劍氣快溢出照放。 </summary>
    internal static bool KenkiSpenderHeld(in BurstContext ctx, bool[] on, uint spender) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on,
            spender == Kyuten ? SamBurstPolicy.Slot.Kyuten : SamBurstPolicy.Slot.Shinten, SamBurstPolicy.KenkiFacts(Kenki));

    internal static bool MeikyoHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, SamBurstPolicy.Slot.Meikyo,
            HoldFacts.ForCharges(GetRemainingCharges(MeikyoShisui), GetMaxCharges(MeikyoShisui)));

    internal static bool IkishotenHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, SamBurstPolicy.Slot.Ikishoten, default);

    /// <summary> 閃影（72 級前紅蓮，共用冷卻）。 </summary>
    internal static bool SeneiHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, SamBurstPolicy.Slot.Senei, default);

    /// <summary> 奧義斬浪；回返斬浪永不扣（見 <see cref="SamBurstPolicy.OgiHeld" />）。 </summary>
    internal static bool OgiHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && SamBurstPolicy.OgiHeld(
            BurstHeld(ctx, on, SamBurstPolicy.Slot.OgiNamikiri, HoldFacts.ForStatus(StatusLeft(Buffs.OgiNamikiriReady))),
            NamikiriReady);

    internal static bool ZanshinHeld(in BurstContext ctx, bool[] on) =>
        ctx.Mode == BurstMode.Hold && BurstHeld(ctx, on, SamBurstPolicy.Slot.Zanshin,
            SamBurstPolicy.ZanshinFacts(Kenki, StatusLeft(Buffs.ZanshinReady)));

    /// <summary> 爆發時燕回返預備在身上就放，不等 3 閃／閃影冷卻；其他模式照 <see cref="UseTsubame" />。 </summary>
    internal static bool UseTsubameNow(in BurstContext ctx) =>
        UseTsubame || ctx.Mode == BurstMode.Burst && LevelChecked(TsubameGaeshi) && HasStatusEffect(Buffs.TsubameReady);

    // 不在身上＝0；在身上至少給一點點（剩餘時間讀到 0 的狀態也算在身上）。
    private static float StatusLeft(ushort id) =>
        HasStatusEffect(id) ? Math.Max(GetStatusEffectRemainingTime(id), 0.001f) : 0f;

    #endregion

    #region Openers

    internal static WrathOpener Opener()
    {
        if (StandardOpener.LevelChecked)
            return StandardOpener;

        return WrathOpener.Dummy;
    }

    internal static SAMStandardOpener StandardOpener = new();

    internal class SAMStandardOpener : WrathOpener
    {
        public override int MinOpenerLevel => 100;

        public override int MaxOpenerLevel => 109;

        public override List<uint> OpenerActions { get; set; } =
        [
            MeikyoShisui,
            Role.TrueNorth, //2
            Gekko,
            Kasha,
            Ikishoten,
            Yukikaze,
            TendoSetsugekka,
            Senei,
            TendoKaeshiSetsugekka,
            MeikyoShisui,
            Gekko,
            Zanshin,
            Higanbana,
            OgiNamikiri,
            Shoha,
            KaeshiNamikiri,
            Kasha,
            Shinten,
            Gekko,
            Gyoten, //20
            Gyofu,
            Yukikaze,
            Shinten,
            TendoSetsugekka,
            TendoKaeshiSetsugekka
        ];

        internal override UserData ContentCheckConfig => SAM_Balance_Content;

        public override List<(int[] Steps, Func<int> HoldDelay)> PrepullDelays { get; set; } =
        [
            ([2], () => SAM_Opener_PrePullDelay)
        ];

        public override List<(int[] Steps, uint NewAction, Func<bool> Condition)> SubstitutionSteps { get; set; } =
        [
            ([2], 11, () => !TargetNeedsPositionals())
        ];

        public override bool HasCooldowns() =>
            GetRemainingCharges(MeikyoShisui) is 2 &&
            GetRemainingCharges(Role.TrueNorth) is 2 &&
            IsOffCooldown(Senei) &&
            IsOffCooldown(Ikishoten) &&
            SenCount is 0;
    }

    #endregion

    #region Gauge

    internal static SAMGauge Gauge = GetJobGauge<SAMGauge>();

    internal static bool HasGetsu => Gauge.HasGetsu;

    internal static bool HasSetsu => Gauge.HasSetsu;

    internal static bool HasKa => Gauge.HasKa;

    internal static byte Kenki => Gauge.Kenki;

    internal static byte MeditationStacks => Gauge.MeditationStacks;

    internal static Kaeshi Kaeshi => Gauge.Kaeshi;

    internal static bool NamikiriReady => Kaeshi is Kaeshi.Namikiri;

    private static int GetSenCount()
    {
        int senCount = 0;

        if (HasGetsu)
            senCount++;

        if (HasSetsu)
            senCount++;

        if (HasKa)
            senCount++;

        return senCount;
    }

    #endregion

    #region ID's

    public const byte JobID = 34;

    public const uint
        Hakaze = 7477,
        Yukikaze = 7480,
        Gekko = 7481,
        Enpi = 7486,
        Jinpu = 7478,
        Kasha = 7482,
        Shifu = 7479,
        Mangetsu = 7484,
        Fuga = 7483,
        Oka = 7485,
        Higanbana = 7489,
        TenkaGoken = 7488,
        MidareSetsugekka = 7487,
        Shinten = 7490,
        Kyuten = 7491,
        Hagakure = 7495,
        Guren = 7496,
        Senei = 16481,
        MeikyoShisui = 7499,
        Seigan = 7501,
        ThirdEye = 7498,
        Iaijutsu = 7867,
        TsubameGaeshi = 16483,
        KaeshiHiganbana = 16484,
        Shoha = 16487,
        Ikishoten = 16482,
        Fuko = 25780,
        OgiNamikiri = 25781,
        KaeshiNamikiri = 25782,
        Yaten = 7493,
        Gyoten = 7492,
        KaeshiSetsugekka = 16486,
        TendoGoken = 36965,
        TendoKaeshiSetsugekka = 36968,
        Zanshin = 36964,
        TendoSetsugekka = 36966,
        Tengentsu = 36962,
        Gyofu = 36963;

    public static class Buffs
    {
        public const ushort
            MeikyoShisui = 1233,
            EnhancedEnpi = 1236,
            EyesOpen = 1252,
            OgiNamikiriReady = 2959,
            Fuka = 1299,
            Fugetsu = 1298,
            TsubameReady = 4216,
            TendoKaeshiSetsugekkaReady = 4218,
            KaeshiGokenReady = 3852,
            TendoKaeshiGokenReady = 4217,
            ZanshinReady = 3855,
            Tengentsu = 3853,
            Tendo = 3856;
    }

    public static class Debuffs
    {
        public const ushort
            Higanbana = 1228;
    }

    public static class Traits
    {
        public const ushort
            EnhancedHissatsu = 591,
            EnhancedMeikyoShishui = 443,
            EnhancedMeikyoShishui2 = 593;
    }

    #endregion
}
