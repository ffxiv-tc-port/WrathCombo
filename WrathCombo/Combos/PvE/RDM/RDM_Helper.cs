#region Dependencies
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using ECommons.GameHelpers;
using ECommons.Logging;
using System;
using System.Collections.Generic;
using WrathCombo.AutoRotation;
using WrathCombo.Core;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
using MitPolicy = WrathCombo.Data.RaidwideMitigationPolicy;
#endregion

namespace WrathCombo.Combos.PvE;

internal partial class RDM
{
    #region ID's
    public const byte JobID = 35;
    
    #region Spells
    public const uint
        Verthunder = 7505,
        Veraero = 7507,
        Veraero2 = 16525,
        Veraero3 = 25856,
        Verthunder2 = 16524,
        Verthunder3 = 25855,
        Impact = 16526,
        Redoublement = 7516,
        EnchantedRedoublement = 7529,
        Zwerchhau = 7512,
        EnchantedZwerchhau = 7528,
        Riposte = 7504,
        EnchantedRiposte = 7527,
        Scatter = 7509,
        Verstone = 7511,
        Verfire = 7510,
        Vercure = 7514,
        Jolt = 7503,
        Jolt2 = 7524,
        Jolt3 = 37004,
        Verholy = 7526,
        Verflare = 7525,
        Fleche = 7517,
        ContreSixte = 7519,
        Engagement = 16527,
        Verraise = 7523,
        Scorch = 16530,
        Resolution = 25858,
        Moulinet = 7513,
        EnchantedMoulinet = 7530,
        EnchantedMoulinetDeux = 37002,
        EnchantedMoulinetTrois = 37003,
        Corpsacorps = 7506,
        Displacement = 7515,
        EnchantedReprise = 16528,
        Reprise = 16529,
        ViceOfThorns = 37005,
        GrandImpact = 37006,
        Prefulgence = 37007,
        Acceleration = 7518,
        Manafication = 7521,
        Embolden = 7520,
        MagickBarrier = 25857;
    #endregion
    
    #region Buffs & Debuffs
    public static class Buffs
    {
        public const ushort
            Swiftcast = 167,
            VerfireReady = 1234,
            VerstoneReady = 1235,
            Dualcast = 1249,
            Chainspell = 2560,
            Acceleration = 1238,
            Embolden = 1239,
            EmboldenOthers = 1297,
            Manafication = 1971,
            MagickBarrier = 2707,
            MagickedSwordPlay = 3875,
            ThornedFlourish = 3876,
            GrandImpactReady = 3877,
            PrefulgenceReady = 3878;
    }
    public static class Debuffs
    {
        public const ushort
            Addle = 1203;
    }
    #endregion
    
    #region Traits
    public static class Traits
    {
        public const uint
            EnhancedEmbolden = 620,
            EnhancedManaficationII = 486,
            EnhancedManaficationIII = 622,
            EnhancedAccelerationII = 621;
    }
    #endregion
    #endregion
    
    #region Variables

    // Combo List
    internal static readonly List<uint>
    ComboActionsList =
    [
        Riposte, EnchantedRiposte, Zwerchhau, EnchantedZwerchhau, Redoublement, EnchantedRedoublement, Verholy,
        Verflare, Scorch, Moulinet, EnchantedMoulinet, EnchantedMoulinetDeux, EnchantedMoulinetTrois
    ];
    internal static bool InCombo => ComboActionsList.Contains(ComboAction);
    internal static bool ManaficationWouldBreakCombo
    {
        get
        {
            uint next = RdmPolicy.NextComboStep(ComboAction);
            return RdmPolicy.ManaficationBreaksCombo(ComboTimer > 0, next, next != 0 && LevelChecked(next));
        }
    }

    /// <summary> 見 <see cref="RdmPolicy.BuffTrashGate" />；門檻 0 時不掃首領（<c>InBossEncounter</c> 要走整張物件表）。 </summary>
    internal static bool BuffTrashGateOpen(int floor, IGameObject? optionalTarget)
    {
        if (floor <= 0)
            return true;
        var target = optionalTarget ?? CurrentTarget;
        return RdmPolicy.BuffTrashGate(floor, InBossEncounterOrBossTarget(target), target is IBattleChara && target.IsHostile(), GetTargetHPPercent(target));
    }
    
    // Gauge Stuff
    private static RDMGauge Gauge => GetJobGauge<RDMGauge>();
    internal static bool BlackHigher => Gauge.BlackMana >= Gauge.WhiteMana;
    internal static bool WhiteHigher => Gauge.BlackMana < Gauge.WhiteMana;
    internal static bool HasEnoughManaToStart => Gauge.BlackMana >= ManaLevel() && Gauge.WhiteMana >= ManaLevel();
    internal static bool HasEnoughManaToStartAt(int level) => Gauge.BlackMana >= level && Gauge.WhiteMana >= level;
    internal static bool HasEnoughManaToStartStandalone => Gauge.BlackMana >= ManaLevelStandalone() && Gauge.WhiteMana >= ManaLevelStandalone();
    internal static bool HasEnoughManaForCombo => Gauge is { BlackMana: >= 15, WhiteMana: >= 15 };
    internal static bool HasManaStacks => Gauge.ManaStacks == 3;
    internal static bool CanFlare => BlackHigher && Gauge.BlackMana - Gauge.WhiteMana < 18;
    internal static bool CanHoly => WhiteHigher && Gauge.WhiteMana - Gauge.BlackMana < 18;
    
    //Floats
    internal static float EmboldenCD => GetCooldownRemainingTime(Embolden);
    internal static float VerFireRemaining => GetStatusEffectRemainingTime(Buffs.VerfireReady);
    internal static float VerStoneRemaining => GetStatusEffectRemainingTime(Buffs.VerstoneReady);
    
    //Bools
    internal static bool CanVerStone => HasStatusEffect(Buffs.VerstoneReady);
    internal static bool CanVerFire => HasStatusEffect(Buffs.VerfireReady);
    internal static bool CanVerFireAndStone => HasStatusEffect(Buffs.VerstoneReady) && HasStatusEffect(Buffs.VerfireReady);
    internal static bool CanGrandImpact => HasStatusEffect(Buffs.GrandImpactReady);
    internal static bool CanMagickedSwordplay => HasStatusEffect(Buffs.MagickedSwordPlay);
    internal static bool CanPrefulgence => HasStatusEffect(Buffs.PrefulgenceReady);
    internal static bool CanViceOfThorns => HasStatusEffect(Buffs.ThornedFlourish) && !JustUsed(Embolden, 6f);
    internal static bool HasDualcast => HasStatusEffect(Buffs.Dualcast);
    internal static bool HasAccelerate => HasStatusEffect(Buffs.Acceleration);
    internal static bool HasSwiftcast => HasStatusEffect(Buffs.Swiftcast);
    internal static bool HasEmbolden => HasStatusEffect(Buffs.Embolden);
    // 刻意不看鼓勵冷卻：上游的 (EmboldenCD > N || LevelChecked(Embolden)) 在學會鼓勵後恆真、
    // 學會前冷卻剩餘恆為 0 而恆假（站著時永遠不放促進／即刻詠唱）。
    internal static bool CanAcceleration => LevelChecked(Acceleration) && !CanVerFireAndStone && HasCharges(Acceleration) && CanInstantCD;
    internal static bool CanAccelerationMovement => LevelChecked(Acceleration) && IsMoving() && HasCharges(Acceleration) && CanInstantCD;
    internal static bool CanSwiftcast => Role.CanSwiftcast() && CanInstantCD && !CanVerFireAndStone;
    internal static bool CanSwiftcastMovement => Role.CanSwiftcast() && CanInstantCD && IsMoving();
    internal static bool CanInstantCD => !InCombo && !HasSwiftcast && !CanGrandImpact && !HasEmbolden && !HasDualcast && !HasAccelerate && !InCombo && !InstantJustSent;
    // 見 RdmPolicy.InstantSentGraceSeconds：送出時間取自 SendAction（手動、別的插件送的也算）。
    internal static bool InstantJustSent => JustUsed(Acceleration, RdmPolicy.InstantSentGraceSeconds) ||
                                            JustUsed(Role.Swiftcast, RdmPolicy.InstantSentGraceSeconds);
    internal static bool CanEngagement => InMeleeRange() && HasCharges(Engagement) && LevelChecked(Engagement);
    internal static bool PoolEngagement => !LevelChecked(Embolden) || HasEmbolden || GetRemainingCharges(Engagement) >= 1 && GetCooldownChargeRemainingTime(Engagement) < 3;
    internal static bool CanCorps => LevelChecked(Corpsacorps) && GetRemainingCharges(Corpsacorps) >= 1 && GetCooldownChargeRemainingTime(Corpsacorps) < 1;
    // 連擊中途被擠出近戰時衝回去接下一段。只認 BossMod 明確回「安全」：DashAllowed 在端點不在或不知道時放行。
    // target＝這一輪出招的對象（自動循環傳 OptionalTarget；null＝目前選中的目標）。
    internal static bool ShouldGapCloseMidCombo(IGameObject? target) =>
        (ComboAction is Riposte or EnchantedRiposte && LevelChecked(Zwerchhau) ||
         ComboAction is Zwerchhau or EnchantedZwerchhau && LevelChecked(Redoublement)) &&
        (target ?? CurrentTarget) is { } t && t.IsHostile() && !InMeleeRange(t) && (HasEnoughManaForCombo || CanMagickedSwordplay) &&
        ActionReady(Corpsacorps) && InActionRange(Corpsacorps, t) && DashSafety.ConfirmedSafe(Corpsacorps);
    // 這個 GCD 之後的能力技空檔會不會用短兵相接衝進近戰：條件同單體能力技區的兩個短兵相接分支（不看能不能插入）。
    internal static bool StGapCloseExpected(int manaLevel) =>
        !InMeleeRange() && ActionReady(Corpsacorps) && InActionRange(Corpsacorps) &&
        (IsEnabled(CustomComboPreset.RDM_ST_MeleeCombo_GapCloser) &&
         TimeStoodStill >= TimeSpan.FromSeconds(Config.RDM_ST_GapCloseCorpsacorps_Time) &&
         (HasEnoughManaToStartAt(manaLevel) || CanMagickedSwordplay) ||
         IsEnabled(CustomComboPreset.RDM_ST_Corpsacorps) && CanCorps &&
         GetTargetDistance() <= Config.RDM_ST_Corpsacorps_Distance &&
         TimeStoodStill >= TimeSpan.FromSeconds(Config.RDM_ST_Corpsacorps_Time)) &&
        DashAllowed(Corpsacorps);
    // 見 RdmPolicy.RepriseForOvercap；便宜的先判，最後才問短兵相接（會問 BossMod）。
    internal static bool ShouldRepriseForOvercap(int manaLevel)
    {
        if (Gauge.BlackMana < RdmPolicy.RepriseOvercapMana || Gauge.WhiteMana < RdmPolicy.RepriseOvercapMana ||
            !InCombat() || !HasBattleTarget())
            return false;
        var inMelee = InMeleeRange();
        var comboLive = InCombo && ComboTimer > 0;
        var instantPending = CanInstantCast || CanGrandImpact;
        var ready = ActionReady(EnchantedReprise) && InActionRange(EnchantedReprise);
        if (inMelee || comboLive || instantPending || !ready)
            return false;
        return RdmPolicy.RepriseForOvercap(Gauge.BlackMana, Gauge.WhiteMana, inMelee, comboLive, instantPending,
            StGapCloseExpected(manaLevel), ready);
    }
    internal static bool CanInstantCast => HasDualcast || HasAccelerate || HasSwiftcast;
    // 魔劃圓斬會清掉連續魔法、即刻詠唱撐不過整段近戰＋終結技 ⇒ 戰鬥中先把瞬發用在衝擊上再起手。
    // 鼓勵或魔法劍術中照常起手：延後一個 GCD 會把終結技擠出爆發窗口。脫戰不限。
    internal static bool HoldMoulinetForInstant => InCombat() && CanInstantCast && !HasEmbolden && !CanMagickedSwordplay;

    #region BossMod(Reborn) 詠唱上限：唸不完先挑瞬發、快要動身不開近戰（跟自動循環的「唸不完不起詠唱」同一個開關）

    private static long _tightLogNextAt, _meleeHoldLogNextAt, _movingLogNextAt;

    // 同 CanInstantCD 但不看鼓勵：鼓勵中站著不放是刻意的，移動空轉不是同一件事。
    private static bool CanInstantWhileMoving => !InCombo && !HasSwiftcast && !CanGrandImpact && !HasDualcast && !HasAccelerate && !InstantJustSent;

    /// <summary>
    ///     BMR 回報的詠唱上限連 2 秒招（單體激盪／範圍赤中雷電）都唸不完，或單純移動中 GCD 已轉好（見 <see cref="RdmPolicy.MovingInstantWanted" />）時，
    ///     先用促進或即刻詠唱換瞬發；顯貴衝擊與已有的瞬發由呼叫端原本的分支處理（回 0）。都沒有＝回 0，交給自動循環擋下詠唱。
    ///     <paramref name="allowMoving" />＝這個 GCD 接下來只剩詠唱招（單體魔續斬要放時傳 false）；<paramref name="target" />＝這一輪的目標（自動循環傳入的，沒有就看選中的）。
    ///     移動那條沿用能力技區的移動條件：促進要開「移動中」子選項、即刻詠唱跟著即刻詠唱選項。
    /// </summary>
    internal static unsafe uint TightWindowInstantSetup(bool aoe, IGameObject? target, bool allowMoving = true)
    {
        uint shortCast = 0;
        float castSeconds = 0;
        var tight = false;
        var window = CastWindow.Seconds();
        var inCombat = InCombat();
        var hostile = (target ?? CurrentTarget) is { } t && t.IsHostile();
        if (window is { } w)
        {
            shortCast = aoe && LevelChecked(Verthunder2) ? Verthunder2 : OriginalHook(Jolt);
            castSeconds = FFXIVClientStructs.FFXIV.Client.Game.ActionManager.GetAdjustedCastTime(
                FFXIVClientStructs.FFXIV.Client.Game.ActionType.Action, shortCast) / 1000f;
            tight = RdmPolicy.TightWindowWanted(w, castSeconds, inCombat, hostile);
        }
        var moving = allowMoving && RdmPolicy.MovingInstantWanted(IsMoving(), TimeMoving.TotalMilliseconds, RemainingGCD,
            inCombat, hostile);
        if (!tight && !moving)
            return 0;

        var accelMoving = moving && CanInstantWhileMoving &&
                          IsEnabled(aoe ? CustomComboPreset.RDM_AoE_Acceleration_Movement : CustomComboPreset.RDM_ST_Acceleration_Movement);
        var accel = IsEnabled(aoe ? CustomComboPreset.RDM_AoE_Acceleration : CustomComboPreset.RDM_ST_Acceleration) &&
                    LevelChecked(Acceleration) && HasCharges(Acceleration) && (tight && CanInstantCD || accelMoving);
        var swift = IsEnabled(aoe ? CustomComboPreset.RDM_AoE_Swiftcast : CustomComboPreset.RDM_ST_Swiftcast) &&
                    Role.CanSwiftcast(false) && (tight && CanInstantCD || moving && CanInstantWhileMoving);
        // 剛送出的促進／即刻當成已有瞬發：回 0 由後面的分支照常處理，也不記「沒有可換瞬發」。
        var pick = RdmPolicy.PickForTightWindow(CanGrandImpact, CanInstantCast || InstantJustSent, accel, swift,
            swift && SimpleTarget.AnyDeadPartyMember is not null);
        uint result = pick switch
        {
            RdmPolicy.TightWindowPick.Acceleration => Acceleration,
            RdmPolicy.TightWindowPick.Swiftcast => Role.Swiftcast,
            _ => 0,
        };
        var now = Environment.TickCount64;
        if (tight && pick != RdmPolicy.TightWindowPick.GrandImpact && pick != RdmPolicy.TightWindowPick.Instant && LogThrottle.Due(ref _tightLogNextAt, now, 10_000))
            PluginLog.Information(
                $"[WrathCombo][赤魔節奏] BossMod(Reborn) 回報只能再唸 {window:f2} 秒（{shortCast.ActionName()} 要 {castSeconds:f2} 秒）：" +
                (result != 0 ? $"先放 {result.ActionName()} 換瞬發" : "沒有可換瞬發的技能，詠唱交給自動循環擋下"));
        else if (!tight && result != 0 && LogThrottle.Due(ref _movingLogNextAt, now, 10_000))
            PluginLog.Information(
                $"[WrathCombo][赤魔節奏] 移動中 GCD 已轉好（已移動 {TimeMoving.TotalSeconds:f1} 秒），這個 GCD 只剩詠唱招：先放 {result.ActionName()} 換瞬發");
        return result;
    }

    /// <summary> 剩下能站的時間夠不夠打完整段近戰；設定關閉或不知道＝照開。擋下時記一行（10 秒節流）。 </summary>
    internal static bool MeleeStartOk(float comboSeconds)
    {
        if (!Config.RDM_MeleeStart_CastWindow)
            return true;
        var window = CastWindow.Seconds();
        if (RdmPolicy.MeleeStartAllowed(window, comboSeconds))
            return true;
        var now = Environment.TickCount64;
        if (LogThrottle.Due(ref _meleeHoldLogNextAt, now, 10_000))
            PluginLog.Information(
                $"[WrathCombo][赤魔節奏] BossMod(Reborn) 回報只能再站 {window:f2} 秒（整段近戰約 {comboSeconds:f1} 秒），先不開近戰連段、繼續遠程");
        return false;
    }

    /// <summary>
    ///     見 <see cref="RdmPolicy.MidComboApproach" />：條件成立時請 BossMod(Reborn) 帶回近戰（只記要求，不改這一招）。
    ///     <paramref name="midComboDash" />＝連段中途衝回去的選項開著（會不會衝由 <see cref="ShouldGapCloseMidCombo" /> 判，只在自動循環這一輪、連擊計時還在時才問）。
    ///     手動按鍵與圖示更新不送。
    /// </summary>
    internal static void NoteMidComboApproach(IGameObject? optionalTarget, bool midComboDash)
    {
        if (!Config.RDM_MidCombo_Approach || !BossModApproach.Enabled || !AutoRotationController.InRotation ||
            ComboTimer <= 0)
            return;
        var next = RdmPolicy.NextComboStep(ComboAction);
        var target = optionalTarget ?? CurrentTarget;
        if (!RdmPolicy.MidComboApproach(true, next, next != 0 && LevelChecked(next),
                HasEnoughManaForCombo || CanMagickedSwordplay, target is IBattleChara && target.IsHostile(),
                InMeleeRange(target), midComboDash && ShouldGapCloseMidCombo(target)))
            return;
        BossModApproach.NoteMeleeComboOutOfReach(target!, next == Zwerchhau ? EnchantedZwerchhau : EnchantedRedoublement);
    }

    #endregion
    // 與 RDM_EmboldenProtection 換成佔位技的條件相同：隊上別的赤魔已開鼓勵時按鼓勵放不出去。
    internal static bool EmboldenBlockedByProtection => IsEnabled(CustomComboPreset.RDM_EmboldenProtection) &&
        ActionReady(Embolden) && HasStatusEffect(Buffs.EmboldenOthers, anyOwner: true);
    internal static bool CanNotMagickBarrier => !ActionReady(MagickBarrier) || HasStatusEffect(Buffs.MagickBarrier, anyOwner: true);
    #endregion
    
    #region 爆發控制

    private static IBurstJob? _burstJob;

    /// <summary> 赤魔接爆發控制的轉接物件（核心的職業登記表會讀它）。 </summary>
    internal static IBurstJob BurstJob => _burstJob ??= new RdmBurstJob();

    private sealed class RdmBurstJob : IBurstJob
    {
        public string JobName => "赤魔道士";

        public BurstProfile Profile => RdmBurstPolicy.Profile;

        public bool TryGetRowSettings(in BossHpWindowRow row, out int holdFrom, out int burstAt) =>
            BurstJobRows.RowSettings(Config.RDM_Burst_Row, row, Config.RDM_Burst_HoldFrom, Config.RDM_Burst_BurstAt,
                out holdFrom, out burstAt);

        public string DescribeResources() =>
            $"黑魔元 {Gauge.BlackMana}｜白魔元 {Gauge.WhiteMana}｜魔元集 {Gauge.ManaStacks}｜" +
            $"{Embolden.ActionName()}冷卻 {EmboldenCD:F1} 秒｜{Manafication.ActionName()}冷卻 {GetCooldownRemainingTime(Manafication):F1} 秒｜" +
            $"{Engagement.ActionName()} {GetRemainingCharges(Engagement)} 格";
    }

    /// <summary> 連段求值目標（OptionalTarget，null 用目前目標）的爆發結論；每次呼叫都重查目標。 </summary>
    internal static BurstContext BurstContextFor(IGameObject? target) => BurstControl.Resolve(BurstJob, target ?? CurrentTarget);

    /// <summary> <paramref name="simple" />＝簡易模式：沒有勾選介面，用 profile 的預設勾選。 </summary>
    internal static RdmBurstPolicy.View BurstViewOf(in BurstContext ctx, bool simple) =>
        RdmBurstPolicy.ViewOf(ctx, simple ? RdmBurstPolicy.DefaultHold : (bool[])Config.RDM_Burst_Hold);

    /// <summary> 近戰起手的魔元門檻，見 <see cref="RdmBurstPolicy.ManaLevelFor" />。 </summary>
    internal static int ManaLevel(in RdmBurstPolicy.View b) => RdmBurstPolicy.ManaLevelFor(b, ManaLevel());

    #endregion

    #region Functions
    internal static int ManaLevel()
    {
        if (LevelChecked(Embolden)) // Level checks for Embolden then pools certain amounts of mana throughout the cd. 
        {
            if (HasEmbolden)
                return 50;
            switch (EmboldenCD)
            {
                case > 80:
                    return 60; //Fresh out of Embolden window requiring slightly higher to keep a third melee combo from happening before a few of the procs can be used
                case > 40 and <= 80:
                    return 50; // Normal operating fire at 50
                case > 15 and <= 40:
                    return 70; // As it gets closer increases level so if we do a melee combo we still have enough for double melee burst
                case <= 15:
                    return 90; // to prevent it from firing unless it is about to cap, should only fire for manual embolden users. 
            }
        }
        if (LevelChecked(Redoublement)) // Low level stuff
            return 50;
        return LevelChecked(Zwerchhau) ? 35 : 20;
    }
    
    internal static int ManaLevelStandalone()
    {
        if (LevelChecked(Redoublement)) // Low level stuff
            return 50;
        return LevelChecked(Zwerchhau) ? 35 : 20;
    }
    internal static bool UseVerStone()
    {
        if (!CanVerStone || HasDualcast || HasAccelerate || HasSwiftcast || VerStoneRemaining < 2.5 ||
            (CanVerFire && VerFireRemaining < 10 && VerFireRemaining < VerStoneRemaining)) 
            return false;
        
        if (BlackHigher || WhiteHigher && !CanVerFire) return true;

        return false;
    }
    internal static bool UseVerFire()
    {
        if (!CanVerFire || HasDualcast || HasAccelerate || HasSwiftcast || VerFireRemaining < 2.5 ||
            (CanVerStone && VerStoneRemaining < 10 && VerStoneRemaining < VerFireRemaining)) 
            return false;
        
        if (WhiteHigher || BlackHigher && !CanVerStone) return true;

        return false;
    }
    internal static uint UseInstantCastST(uint actionID)
    {
        // 赤勁風（10 級）比赤雷電（4 級）晚學：沒學赤勁風前不能讓下面的魔元平衡挑到它。
        if (!LevelChecked(Veraero))
            return LevelChecked(Verthunder) ? OriginalHook(Verthunder) : actionID;
        
        if (BlackHigher)
            return CanVerStone ?
                OriginalHook(Verthunder) :
                OriginalHook(Veraero);

        if (WhiteHigher)
            return CanVerFire ?
                OriginalHook(Veraero):
                OriginalHook(Verthunder);
    
        return actionID;
    }
    internal static uint UseHolyFlare(uint actionID)
    {
        if (!LevelChecked(Verholy))
            return Verflare;
        
        if (BlackHigher)
        {
            if (CanVerStone && CanFlare)
                return CanVerFire? Verholy : Verflare;
            return Verholy;
        }
        if (WhiteHigher)
        {
            if (CanVerFire && CanHoly)
                return CanVerStone ? Verflare : Verholy;
            return Verflare;
        }
        return actionID;
    }
    internal static uint UseThunderAeroAoE(uint actionID)
    {
        if (!LevelChecked(Verthunder2))
            return OriginalHook(Jolt);
        if (BlackHigher)
            return LevelChecked(Veraero2) ? Veraero2 : Verthunder2;
        return WhiteHigher ? Verthunder2 : actionID;
    }

    /// <summary>
    ///     單人或隊伍裡沒有活著的治療職業時，戰鬥中要不要對自己放赤療傷。
    ///     有連續魔法／即刻詠唱時看 <paramref name="instantThreshold" />；都沒有時只在
    ///     <paramref name="hardcastThreshold" /> 以下且站著不動才詠唱（0＝不詠唱）。
    ///     瞬發門檻恆不低於詠唱門檻：會詠唱的血量，有瞬發時一定也補。
    /// </summary>
    internal static bool ShouldSelfVercure(int instantThreshold, int hardcastThreshold)
    {
        if (!InCombat() || InCombo || HasManaStacks || !ActionReady(Vercure))
            return false;

        var hp = PlayerHealthPercentageHp();
        if (HasDualcast || HasSwiftcast)
        {
            if (hp > Math.Max(instantThreshold, hardcastThreshold))
                return false;
            // 即刻詠唱留給復活；兩個增益同時在時不確定遊戲先吃哪一個，一律不拿來補自己。
            if (HasSwiftcast && SimpleTarget.AnyDeadPartyMember is not null)
                return false;
        }
        else if (hp > hardcastThreshold || IsMoving())
            return false;

        return SimpleTarget.AnyLivingHealer is null;
    }

    // 解析時才取自己，不把物件包裝留到按下按鈕那一幀。
    [ActionRetargeting.TargetResolver]
    internal static IGameObject? VercureSelfResolver() => SimpleTarget.Self;

    private static long _addleLoggedAt, _magickBarrierLoggedAt, _magickBarrierKindSkipLoggedAt;

    /// <summary>
    ///     全體傷害是否將至：BMR 給得出危險度時交給 <see cref="MitPolicy" />（自己寫 log，<paramref name="byPolicy" /> 為真）；
    ///     否則照舊：BMR 有預告時只看預告（≤ 提前秒數），沒有預告或 BMR 不可用時退回敵方詠唱判斷，兩條都用同一個提前秒數。
    ///     <paramref name="forecast" /> 為 <see langword="null" />＝這次是詠唱判斷給的答案。
    ///     <paramref name="only" /> 不是 Unknown 時三條路都再看屬性（預告看 BMR 來源技能、詠唱看敵方詠唱的技能），對不上就不放。
    /// </summary>
    /// <remarks>只在框架執行緒判斷：BMR 端點在別的執行緒會阻塞，詠唱判斷也用了不分執行緒的 EzThrottler。</remarks>
    private static bool RaidwideMitigationDue(uint action, float durationSeconds, MitPolicy.DamageKind bias,
        out float? forecast, out bool byPolicy,
        MitPolicy.DamageKind only = MitPolicy.DamageKind.Unknown, bool unknownAllowsOnly = false)
    {
        forecast = null;
        byPolicy = false;
        if (!Svc.Framework.IsInFrameworkUpdateThread)
            return false;

        int lead = Config.RDM_RaidwideMit_LeadTime;
        if (MitPolicy.Active)
        {
            byPolicy = true;
            return MitPolicy.Due(action, durationSeconds, bias, leadSeconds: lead > 0 ? lead : null,
                only: only, unknownAllowsOnly: unknownAllowsOnly);
        }

        forecast = RaidwideForecast.NextRaidwideIn();
        // RaidWideCasting(0) 等於不看剩餘秒數；滑桿下限 1，0 只會來自手改設定檔，那時照舊不限。
        var due = RaidwideForecast.Verdict(forecast, lead) ?? RaidWideCasting(lead);
        if (due && MitPolicy.SkipForFixedPercent(action))
            return false;
        if (!due || only == MitPolicy.DamageKind.Unknown)
            return due;

        var kind = forecast is null ? RaidWideCastKind(lead) : RaidwideForecast.NextRaidwideKind();
        if (MitPolicy.KindAllows(only, kind, unknownAllowsOnly))
            return true;

        LogRaidwideKindSkip(action, forecast, kind, only);
        return false;
    }

    /// <summary>戰鬥中、目標是射程內的敵人且身上沒有任何人的昏亂、全體傷害將至。</summary>
    internal static bool ShouldRaidwideAddle()
    {
        if (!InCombat() || !Role.CanAddle() || !HasBattleTarget() || !InActionRange(Role.Addle) ||
            !RaidwideMitigationDue(Role.Addle, 10f, MitPolicy.DamageKind.Magic, out var forecast, out var byPolicy))
            return false;

        if (!byPolicy)
            LogRaidwideMitigation(Role.Addle, forecast, ref _addleLoggedAt);
        return true;
    }

    /// <summary>
    ///     戰鬥中、自己身上沒有抗死、6 秒內沒放過昏亂（同一波不疊兩招）、範圍內隊友達隊伍人數 75%、全體傷害將至。
    /// </summary>
    internal static bool ShouldRaidwideMagickBarrier()
    {
        if (!InCombat() || !ActionReady(MagickBarrier) ||
            HasStatusEffect(Buffs.MagickBarrier, anyOwner: true) || JustUsed(Role.Addle, 6) ||
            NumberOfAlliesInRange(MagickBarrier) < GetPartyMembers().Count * .75 ||
            !RaidwideMitigationDue(MagickBarrier, 10f, MitPolicy.DamageKind.Unknown, out var forecast, out var byPolicy,
                MitPolicy.DamageKind.Magic, Config.RDM_MagickBarrier_UnknownKind))
            return false;

        if (!byPolicy)
            LogRaidwideMitigation(MagickBarrier, forecast, ref _magickBarrierLoggedAt);
        return true;
    }

    // 快捷列與自動循環每幀都會問好幾次；同一招 10 秒內只記一行（兩招冷卻 90／120 秒）。
    private static void LogRaidwideMitigation(uint action, float? forecast, ref long loggedAt)
    {
        var now = Environment.TickCount64;
        if (now - loggedAt < 10_000)
            return;

        loggedAt = now;
        PluginLog.Information(forecast is { } seconds
            ? $"[WrathCombo][自動減傷] {action.ActionName()}：BMR 預告 {seconds:0.0} 秒後全體傷害"
            : $"[WrathCombo][自動減傷] {action.ActionName()}：退回詠唱判斷（敵方全體範圍技詠唱剩 {(int)Config.RDM_RaidwideMit_LeadTime} 秒以內）");
    }

    // 與上面同一種節流；只有抗死會走到這裡（只減魔法傷害）。
    private static void LogRaidwideKindSkip(uint action, float? forecast, MitPolicy.DamageKind kind, MitPolicy.DamageKind only)
    {
        var now = Environment.TickCount64;
        if (now - _magickBarrierKindSkipLoggedAt < 10_000)
            return;

        _magickBarrierKindSkipLoggedAt = now;
        var why = MitPolicy.KindSkipReason(only, kind);
        PluginLog.Information(forecast is { } seconds
            ? $"[WrathCombo][自動減傷] {action.ActionName()}：BMR 預告 {seconds:0.0} 秒後全體傷害是{MitPolicy.KindName(kind)}（{why}），不開"
            : $"[WrathCombo][自動減傷] {action.ActionName()}：退回詠唱判斷，敵方全體範圍技是{MitPolicy.KindName(kind)}（{why}），不開");
    }
    #endregion

    #region Opener
    internal static Standard Opener1 = new();
    internal static GapClosing Opener2 = new();
    internal static WrathOpener Opener()
    {
        if (Config.RDM_Opener_Selection == 0 && Opener1.LevelChecked) return Opener1;
        if (Config.RDM_Opener_Selection == 1 && Opener2.LevelChecked) return Opener2;
        
        return  (Opener1.LevelChecked) ? Opener1 : WrathOpener.Dummy;
    }

    /// <summary>
    ///     兩個赤魔起手共用的失敗判斷：起手只在 5 秒詠唱那一步假設前一步剛給了瞬發，沒有瞬發就不硬唱、起手判失敗回一般循環；
    ///     起手期間別的預設（範圍循環、手按）出過 GCD＝排定的瞬發可能已被吃掉，也判失敗。
    /// </summary>
    internal abstract class RdmOpener : WrathOpener
    {
        private HashSet<uint>? _ownActions;

        // 兩個起手的第 8 步都是鼓勵：被防覆蓋換掉時跳過，否則起手停在這一步直到逾時失敗。
        public override List<(int[] Steps, Func<bool> Condition)> SkipSteps { get; set; } =
        [
            ([8], () => EmboldenBlockedByProtection)
        ];

        // 起手排定的招＋第 1 步的替換招；赤療傷是單體循環刻意在起手中插入的（插完從同一步接著走）。
        private HashSet<uint> OwnActions => _ownActions ??= [.. OpenerActions, Jolt3, Vercure];

        protected override bool CountsAsForeignGcd(uint actionId) =>
            RdmPolicy.IsForeignOpenerGcd(actionId,
                ActionWatching.ActionSheet.TryGetValue(actionId, out var row) && row.ActionCategory.RowId is 2 or 3,
                OwnActions);

        // 先判招式：每次連段求值（含快捷列圖示）都會問，不是 5 秒招就不查狀態。
        private static RdmPolicy.OpenerStepVerdict LongCastVerdict(uint actionId) =>
            !RdmPolicy.IsLongCast(actionId)
                ? RdmPolicy.OpenerStepVerdict.Go
                : RdmPolicy.OpenerLongCastVerdict(true, CanInstantCast,
                    Player.Object?.IsCasting == true, ActionWatching.TimeSinceLastAction.TotalSeconds,
                    RdmPolicy.OpenerInstantGraceSeconds);

        protected override bool HoldStep(uint actionId) => LongCastVerdict(actionId) != RdmPolicy.OpenerStepVerdict.Go;

        protected sealed override string? AbortReason()
        {
            if (ForeignGcd != 0)
                return $"起手期間別的預設出了 GCD（{ForeignGcd.ActionName()}），排定的瞬發可能已被用掉";
            if (OpenerStep >= 2 && OpenerStep <= OpenerActions.Count &&
                OpenerActions[OpenerStep - 1] is var step && LongCastVerdict(step) == RdmPolicy.OpenerStepVerdict.Abort)
                return $"輪到 5 秒詠唱的{step.ActionName()}，身上卻沒有連續魔法／促進／即刻詠唱" +
                       $"（上一招結束後 {ActionWatching.TimeSinceLastAction.TotalSeconds:0.0} 秒），不硬唱、改回一般循環";
            return StepAbortReason();
        }

        /// <summary> 各起手自己的失敗原因；共用判斷都沒成立時才問。 </summary>
        protected virtual string? StepAbortReason() => null;
    }

    internal class Standard : RdmOpener
    {
        public override List<uint> OpenerActions { get; set; } =
        [
            Veraero3, 
            Verthunder3,
            Role.Swiftcast,
            Verthunder3,
            Fleche, // 5
            Acceleration,
            Verthunder3,
            Embolden,
            Manafication,
            EnchantedRiposte, //10
            ContreSixte,
            EnchantedZwerchhau,
            Engagement,
            EnchantedRedoublement,
            Corpsacorps, //15
            Verholy,
            ViceOfThorns,
            Scorch,
            Engagement,
            Corpsacorps, //20
            Resolution,
            Prefulgence,
            GrandImpact,
            Acceleration,
            Verfire,   //25
            GrandImpact,
            Verthunder3,
            Fleche,
            Veraero3,
            Verfire,  //30
            Verthunder3,
            Verstone,
            Veraero3,
            Role.Swiftcast,
            Veraero3, //35
            ContreSixte
        ];
        public override int MinOpenerLevel => 100;
        public override int MaxOpenerLevel => 109;

        public override List<(int[] Steps, uint NewAction, Func<bool> Condition)> SubstitutionSteps { get; set; } =
        [
            ([1], Jolt3, () => PartyInCombat() && !Player.Object.IsCasting)
        ];

        internal override UserData? ContentCheckConfig => Config.RDM_BalanceOpener_Content;

            public override bool HasCooldowns()
            {
                if (!ActionsReady([Role.Swiftcast, Fleche, Embolden, ContreSixte]) || GetRemainingCharges(Acceleration) < 2 ||
                    !IsOffCooldown(Manafication) ||
                    GetRemainingCharges(Engagement) < 2 ||
                    GetRemainingCharges(Corpsacorps) < 2)
                    return false;

            return true;
        }
    }
    internal class GapClosing : RdmOpener
    {
        public override List<uint> OpenerActions { get; set; } =
        [
            Veraero3, 
            Verthunder3,
            Role.Swiftcast,
            Verthunder3,
            Fleche, // 5
            Acceleration,
            Verthunder3,
            Embolden,
            Manafication,
            GrandImpact, //10
            Corpsacorps,
            ContreSixte,
            EnchantedRiposte,
            Engagement,
            EnchantedZwerchhau, //15
            EnchantedRedoublement,
            Verholy,
            ViceOfThorns,
            Scorch,
            Engagement, //20
            Corpsacorps, 
            Resolution,
            Prefulgence,
            Acceleration,
            Verfire,   //25
            GrandImpact,
            Verthunder3,
            Fleche,
            Veraero3,
            Verfire,  //30
            Verthunder3,
            Verstone,
            Veraero3,
            Role.Swiftcast,
            Veraero3, //35
            ContreSixte
        ];
        public override int MinOpenerLevel => 100;
        public override int MaxOpenerLevel => 109;

        public override List<(int[] Steps, uint NewAction, Func<bool> Condition)> SubstitutionSteps { get; set; } =
        [
            ([1], Jolt3, () => PartyInCombat() && !Player.Object.IsCasting)
        ];

        internal override UserData? ContentCheckConfig => Config.RDM_BalanceOpener_Content;

        // 近戰射程（Action 表 Range＝-1）才放得出的步驟。
        private static readonly HashSet<uint> MeleeSteps = [EnchantedRiposte, EnchantedZwerchhau, EnchantedRedoublement, Engagement];

        // 短兵相接被跳過（落點危險）或沒有次數時，人在近戰外的近戰步驟只能空等到逾時。
        protected override string? StepAbortReason()
        {
            if (OpenerStep < 1 || OpenerStep > OpenerActions.Count || !MeleeSteps.Contains(OpenerActions[OpenerStep - 1]) ||
                !HasBattleTarget() || InMeleeRange())
                return null;

            if (!ActionReady(Corpsacorps))
                return $"不在近戰距離（{GetTargetDistance():0.0} 米），{Corpsacorps.ActionName()}沒有可用次數";
            if (!DashAllowed(Corpsacorps))
                return $"不在近戰距離（{GetTargetDistance():0.0} 米），BossMod 判{Corpsacorps.ActionName()}落點危險";
            return null;
        }

        public override bool HasCooldowns()
        {
            if (!ActionsReady([Role.Swiftcast, Fleche, Embolden, ContreSixte]) || GetRemainingCharges(Acceleration) < 2 ||
                !IsOffCooldown(Manafication) ||
                GetRemainingCharges(Engagement) < 2 ||
                GetRemainingCharges(Corpsacorps) < 2)
                return false;

            return true;
        }
    }
    #endregion
}
