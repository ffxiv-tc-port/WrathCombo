using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using FFXIVClientStructs.FFXIV.Client.Game;
using System;
using System.Collections.Generic;
using System.Linq;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using static WrathCombo.Combos.PvE.MCH.Config;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
using static WrathCombo.Data.ActionWatching;
using WrathCombo.Extensions;
using WrathCombo.Services;
using EZ = ECommons.Throttlers.EzThrottler;
using ObjectKind = Dalamud.Game.ClientState.Objects.Enums.ObjectKind;
namespace WrathCombo.Combos.PvE;

internal partial class MCH
{
    internal static int BSUsed =>
        CombatActions.Count(x => x == BarrelStabilizer);

    internal static bool UseGaussRound =>
        GetRemainingCharges(OriginalHook(GaussRound)) >= GetRemainingCharges(OriginalHook(Ricochet));

    internal static bool UseRicochet =>
        GetRemainingCharges(OriginalHook(Ricochet)) > GetRemainingCharges(OriginalHook(GaussRound));

    /// <summary> 見 <see cref="MchPolicy.ChargeNearCap" />；<paramref name="action" /> 傳 OriginalHook 後的 ID。 </summary>
    internal static bool GaussNearCap(uint action) =>
        MchPolicy.ChargeNearCap(GetRemainingCharges(action), GetMaxCharges(action), GetCooldownChargeRemainingTime(action), GCDTotal);

    internal static bool HasNotWeaved =>
        GetAttackType(LastAction) != ActionAttackType.Ability;

    #region Queen

    // 簡易模式與「全內容照 The Balance」沒有電能門檻設定 ⇒ 等滿 100。
    private static int QueenFallbackThreshold =>
        !IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) && MCH_ST_Adv_Turret_SubOption == 1 ? MCH_ST_TurretUsage : 100;

    /// <param name="wildfireHeld"> 野火被首領血量窗扣住時不讓路，否則砲塔會等一個不會來的野火。 </param>
    internal static bool UseQueen(bool wildfireHeld = false)
    {
        if (!HasStatusEffect(Buffs.Wildfire) &&
            !JustUsed(OriginalHook(Heatblast)) && ActionReady(RookAutoturret) &&
            !RobotActive && Battery >= 50)
        {
            if ((MCH_ST_Adv_Turret_SubOption == 0 || InBossEncounter() ||
                 IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) && InBossEncounter()) &&
                (wildfireHeld ||
                 !MchPolicy.QueenHeldForWildfire(LevelChecked(Wildfire), GetCooldownRemainingTime(Wildfire), GCD,
                     WildfireGateAllowsCheck)))
            {
                if (LevelChecked(BarrelStabilizer))
                {
                    // 還沒放過槍管加熱（關掉或被擋下）：下面的分支都要求放過，不補這條會整場不叫
                    if (MchPolicy.QueenBeforeFirstStabilizer(BSUsed, Battery, QueenFallbackThreshold))
                        return true;

                    //1min
                    if (BSUsed == 1 && Battery >= 90)
                        return true;

                    //even mins
                    if (BSUsed >= 2 && Battery == 100)
                        return true;

                    //odd mins 1st queen
                    if (BSUsed >= 2 && Battery is 50 && LastSummonBattery is 100)
                        return true;

                    //odd mins 2nd queen
                    if ((BSUsed % 3 is 2 && Battery >= 60 ||
                         BSUsed % 3 is 0 && Battery >= 70 ||
                         BSUsed % 3 is 1 && Battery >= 80) && LastSummonBattery is 50)
                        return true;
                }

                if (!LevelChecked(BarrelStabilizer))
                    return true;
            }

            if (IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) && !InBossEncounter() && Battery is 100 ||
                MCH_ST_Adv_Turret_SubOption == 1 && !InBossEncounter() && Battery >= MCH_ST_TurretUsage)
                return true;
        }

        return false;
    }

    #endregion

    #region HP cutoff

    private static readonly Func<bool> TargetIsBossCheck = static () => TargetIsBoss();
    private static readonly Func<bool> InBossEncounterCheck = static () => InBossEncounter();
    private static readonly Func<float> TargetHpCheck = static () => GetTargetHPPercent();

    // UseQueen 簡易／進階共用：任一邊的野火閘門會放行就讓路（寧可多等，不漏掉真的會放的野火）。
    private static readonly Func<bool> WildfireGateAllowsCheck = static () =>
        IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) && TargetIsBoss() ||
        IsEnabled(CustomComboPreset.MCH_ST_Adv_WildFire) &&
        (MCH_ST_Adv_Wildfire_SubOption == 0 || TargetIsBoss()) &&
        StHpAllows(MCH_ST_WildfireHPOption, MCH_ST_WildfireHPBossOption, TargetIsBossCheck);

    // 門檻 0 時只讀一次設定就放行，不讀範圍選項、不碰目標。
    internal static bool StHpAllows(int hpCutoff, UserInt bossScope, Func<bool> isBoss) =>
        hpCutoff <= 0 || HpCutoffAllows(hpCutoff, bossScope, isBoss, TargetHpCheck);

    internal static bool AoEHpAllows(int hpCutoff) =>
        hpCutoff <= 0 || HpCutoffAllows(hpCutoff, 1, TargetIsBossCheck, TargetHpCheck);

    #endregion

    #region Reassembled

    internal static bool ReassembledExcavatorST =>
        IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[0] && (HasStatusEffect(Buffs.Reassembled) || !HasStatusEffect(Buffs.Reassembled)) ||
        IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && !MCH_ST_Reassembled[0] && !HasStatusEffect(Buffs.Reassembled) ||
        !HasStatusEffect(Buffs.Reassembled) && !PoolAllows(Reassemble, MCH_ST_ReassemblePool) ||
        !IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble);

    internal static bool ReassembledChainsawST =>
        IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[1] && (HasStatusEffect(Buffs.Reassembled) || !HasStatusEffect(Buffs.Reassembled)) ||
        IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && !MCH_ST_Reassembled[1] && !HasStatusEffect(Buffs.Reassembled) ||
        !HasStatusEffect(Buffs.Reassembled) && !PoolAllows(Reassemble, MCH_ST_ReassemblePool) ||
        !IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble);

    internal static bool ReassembledAnchorST =>
        IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[2] && (HasStatusEffect(Buffs.Reassembled) || !HasStatusEffect(Buffs.Reassembled)) ||
        IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && !MCH_ST_Reassembled[2] && !HasStatusEffect(Buffs.Reassembled) ||
        !HasStatusEffect(Buffs.Reassembled) && !PoolAllows(Reassemble, MCH_ST_ReassemblePool) ||
        !IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble);

    internal static bool ReassembledDrillST =>
        IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[3] && (HasStatusEffect(Buffs.Reassembled) || !HasStatusEffect(Buffs.Reassembled)) ||
        IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && !MCH_ST_Reassembled[3] && !HasStatusEffect(Buffs.Reassembled) ||
        !HasStatusEffect(Buffs.Reassembled) && !PoolAllows(Reassemble, MCH_ST_ReassemblePool) ||
        !IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble);

    internal static bool Reassembled(BossHpState win = default)
    {
        if (!JustUsed(OriginalHook(Heatblast)) && !HasStatusEffect(Buffs.Reassembled) &&
            ActionReady(Reassemble) && !JustUsed(OriginalHook(Heatblast)))
        {
            if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) && !InBossEncounter() ||
                 IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[0] &&
                 (MCH_ST_Adv_Excavator_SubOption == 1 && !InBossEncounter() ||
                  IsNotEnabled(CustomComboPreset.MCH_ST_Adv_TurretQueen))) &&
                LevelChecked(Excavator) && HasStatusEffect(Buffs.ExcavatorReady) &&
                !HeldByBossWindow(win, MchPolicy.HoldSlot.ChainsawExcavator))
                return true;

            if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) && InBossEncounter() ||
                 IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[0] &&
                 IsEnabled(CustomComboPreset.MCH_ST_Adv_TurretQueen) &&
                 (MCH_ST_Adv_Excavator_SubOption == 0 ||
                  MCH_ST_Adv_Excavator_SubOption == 1 && InBossEncounter())) &&
                LevelChecked(Excavator) && HasStatusEffect(Buffs.ExcavatorReady) &&
                (BSUsed is 1 ||
                 BSUsed % 3 is 2 && Battery <= 40 ||
                 BSUsed % 3 is 0 && Battery <= 50 ||
                 BSUsed % 3 is 1 && Battery <= 60 ||
                 GetStatusEffectRemainingTime(Buffs.ExcavatorReady) <= 6) &&
                !HeldByBossWindow(win, MchPolicy.HoldSlot.ChainsawExcavator))
                return true;

            if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) ||
                 IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[1]) &&
                !LevelChecked(Excavator) && MchPolicy.GateOpen(win.Phase, !MaxBattery) && LevelChecked(Chainsaw) &&
                GetCooldownRemainingTime(Chainsaw) <= GCD &&
                !HeldByBossWindow(win, MchPolicy.HoldSlot.ChainsawExcavator))
                return true;

            if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) ||
                 IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[2]) &&
                MchPolicy.GateOpen(win.Phase, !MaxBattery) && LevelChecked(AirAnchor) &&
                GetCooldownRemainingTime(AirAnchor) <= GCD &&
                !HeldByBossWindow(win, MchPolicy.HoldSlot.HotShotAirAnchor))
                return true;

            // 26 級前連擊沒有第三段，整備改給熱彈（勾「用在空氣錨」的人；熱彈是 76 級前的空氣錨）。
            if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) ||
                 IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[2] &&
                 IsEnabled(CustomComboPreset.MCH_ST_Adv_AirAnchor)) &&
                MchPolicy.ReassembleForHotShot(LevelChecked(CleanShot), LevelChecked(HotShot),
                    GetCooldownRemainingTime(HotShot), RemainingGCD, GCD) &&
                MchPolicy.GateOpen(win.Phase, !MaxBattery) &&
                !HeldByBossWindow(win, MchPolicy.HoldSlot.HotShotAirAnchor))
                return true;

            if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) ||
                 IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && MCH_ST_Reassembled[3]) &&
                LevelChecked(Drill) &&
                (!LevelChecked(AirAnchor) && MCH_ST_Reassembled[2] || !MCH_ST_Reassembled[2]) &&
                ActionReady(Drill) &&
                // 與 Tools 的鑽頭同一道野火保留；不然整備放了、鑽頭卻被扣住，整備落到連擊上。
                MchPolicy.GateOpen(win.Phase, !MchPolicy.DrillHeldForWildfire(GetCooldownRemainingTime(Wildfire), RemainingGCD, 0.5f)) &&
                !HeldByBossWindow(win, MchPolicy.HoldSlot.Drill))
                return true;
        }

        return false;
    }

    #endregion

    #region 首領血量窗（死者宮殿 180 層）

    private static IBurstJob? _burstJob;

    /// <summary> 機工接爆發控制的轉接物件（核心的職業登記表會讀它）。 </summary>
    internal static IBurstJob BurstJob => _burstJob ??= new MchBurstJob();

    private sealed class MchBurstJob : IBurstJob
    {
        public string JobName => "機工士";

        public BurstProfile Profile => MchPolicy.Profile;

        // 機工只接 DD180 列：保留起點＝有勾的項目裡最高的起始門檻，爆發門檻＝MCH_DD180_BurstAt。
        public bool TryGetRowSettings(in BossHpWindowRow row, out int holdFrom, out int burstAt)
        {
            holdFrom = burstAt = 0;
            if (row.Key != BossHpWindow.PotD180Boss || !MCH_DD180_Enabled)
                return false;
            holdFrom = MchPolicy.HoldWindowStart((bool[])MCH_DD180_Hold, (int[])MCH_DD180_HoldStart);
            burstAt = MCH_DD180_BurstAt;
            return true;
        }

        public string DescribeResources() => ResourceSummary();
    }

    // 先判階段再讀設定與遊戲狀態：不在保留窗時每次呼叫只多一個比較。
    private static bool SlotHeld(BossHpState win, MchPolicy.HoldSlot slot, in HoldFacts facts) =>
        MchPolicy.SlotHeld(win, slot, MCH_DD180_Hold[(int)slot], HoldStart((int)slot), facts);

    // 讀取路徑不寫設定：陣列比預期短時退回內建預設。
    private static int HoldStart(int slot)
    {
        int[] starts = MCH_DD180_HoldStart;
        return slot < starts.Length ? starts[slot] : MchPolicy.HoldStartDefaults[slot];
    }

    internal static bool HeldByBossWindow(BossHpState win, MchPolicy.HoldSlot slot) =>
        win.Phase == BossHpPhase.Hold && SlotHeld(win, slot, SlotFacts(slot));

    internal static bool HyperchargeHeldByBossWindow(BossHpState win) =>
        HeldByBossWindow(win, MchPolicy.HoldSlot.Hypercharge);

    internal static bool ReassembleHeldByBossWindow(BossHpState win) =>
        HeldByBossWindow(win, MchPolicy.HoldSlot.Reassemble);

    // 過熱中照放：熱衝擊每發縮短冷卻，扣著會讓縮短的時間溢出。層數按這一發自己的算（兩招各有層數）。
    internal static bool GaussHeldByBossWindow(BossHpState win, uint action) =>
        win.Phase == BossHpPhase.Hold && !IsOverheated &&
        SlotHeld(win, MchPolicy.HoldSlot.GaussRicochet, HoldFacts.ForCharges(GetRemainingCharges(action), GetMaxCharges(action)));

    private static HoldFacts SlotFacts(MchPolicy.HoldSlot slot) => slot switch
    {
        MchPolicy.HoldSlot.Hypercharge => HoldFacts.ForStatus(StatusLeft(Buffs.Hypercharged)),
        MchPolicy.HoldSlot.Reassemble => HoldFacts.ForCharges(GetRemainingCharges(Reassemble), GetMaxCharges(Reassemble)),
        MchPolicy.HoldSlot.Drill => HoldFacts.ForCharges(GetRemainingCharges(Drill), GetMaxCharges(Drill)),
        MchPolicy.HoldSlot.ChainsawExcavator => HoldFacts.ForStatus(StatusLeft(Buffs.ExcavatorReady)),
        _ => default,
    };

    // 不在身上＝0；在身上至少給一點點（剩餘時間讀到 0 的狀態也算在身上）。
    private static float StatusLeft(ushort id) =>
        HasStatusEffect(id) ? Math.Max(GetStatusEffectRemainingTime(id), 0.001f) : 0f;

    internal static bool QueenOverdriveDeferredByBossWindow(BossHpState win) =>
        win.Phase == BossHpPhase.Burst &&
        MchPolicy.QueenOverdriveDeferred(win.Phase, MCH_DD180_NoEarlyOverdrive, LethalMeteorImminent());

    // 目標（首領）正在讀黃道隕石；每次重查目標，不保存物件。
    private static bool LethalMeteorImminent() =>
        CurrentTarget is IBattleChara { IsCasting: true } boss &&
        BossHpWindow.LethalMeteorImminent(boss.CastActionId, boss.TotalCastTime - boss.CurrentCastTime,
            PlayerHealthPercentageHp());

    /// <summary>
    ///     連段求值目標（<paramref name="target" />＝OptionalTarget，null 用目前目標）的血量窗狀態；仲裁與轉換紀錄在爆發控制核心。
    ///     每次呼叫都重查目標，不保存物件。
    /// </summary>
    internal static BossHpState StBossPhase(IGameObject? target = null) =>
        MchPolicy.StateOf(BurstControl.Resolve(BurstJob, target ?? CurrentTarget));

    private static string ResourceText(float hp) =>
        $"首領 HP {(hp > 0f ? $"{hp:F1}%" : "?（目標不是該首領或已倒）")}｜" + ResourceSummary();

    private static string ResourceSummary() =>
        $"野火冷卻 {GetCooldownRemainingTime(Wildfire):F1} 秒｜熱量 {Heat}｜電能 {Battery}｜" +
        $"整備 {GetRemainingCharges(Reassemble)} 層｜鑽頭冷卻 {GetCooldownRemainingTime(Drill):F1} 秒｜" +
        $"內丹冷卻 {GetCooldownRemainingTime(Role.SecondWind):F1} 秒｜" +
        $"{HealPotionName}{(HealPotionOnCooldown(out float potion) ? $"冷卻 {potion:F1} 秒" : "可用或未帶／讀不到")}｜" +
        $"虹吸彈 {GetRemainingCharges(OriginalHook(GaussRound))}／跳彈射擊 {GetRemainingCharges(OriginalHook(Ricochet))} 層｜" +
        $"砲塔{(RobotActive ? "在場" : "未叫")}";

    private static PreBurstGate _gate;

    /// <summary>
    ///     爆發前閘門此刻要不要停手。開始等與結束等（備齊／逾時／血量已掉過門檻）各記一行 Information、聊天欄提示一次。
    ///     只讀時間與目標，不保存物件；資源只在閘門血量區間內才查。
    /// </summary>
    internal static bool PreBurstGateWaiting(BossHpState win)
    {
        // 只看「正在打首領本身」的血量：換到雜兵（或手動指令）＝視同沒有目標，打雜兵不會把首領推過門檻。
        float hp = win.OnBoss ? win.HpPercent : 0f;
        if (hp <= 0f && !_gate.Waiting && !_gate.Released)
            return false;

        float top = MCH_DD180_GateTop;
        int burstAt = MCH_DD180_BurstAt;
        bool inBand = hp > burstAt && hp <= top;
        bool ready = !inBand || BurstResourcesReady();
        int maxSec = MCH_DD180_GateMaxSeconds;
        var ev = _gate.Step(MCH_DD180_PreBurstGate, hp, burstAt, top, ready, Environment.TickCount64,
            maxSec * 1000L);

        if (ev != PreBurstGateEvent.None)
            ReportGate(ev, hp, burstAt, maxSec);

        return _gate.Waiting;
    }

    // 爆發要用的五樣：野火、整備、鑽頭、內丹（沒學會的不算缺）、聖級治療劑（見 HealPotionOnCooldown）。
    private static bool BurstResourcesReady() =>
        (!LevelChecked(Wildfire) || GetCooldownRemainingTime(Wildfire) <= 0f) &&
        (!LevelChecked(Reassemble) || GetRemainingCharges(Reassemble) >= 1) &&
        (!LevelChecked(Drill) || GetRemainingCharges(Drill) >= 1) &&
        (!LevelChecked(Role.SecondWind) || GetCooldownRemainingTime(Role.SecondWind) <= 0f) &&
        !HealPotionOnCooldown(out _);

    /// <summary> 聖級治療劑（道具 38956；HQ 的道具 ID 是 ＋1,000,000，NQ／HQ 共用冷卻群組）。 </summary>
    private const uint HealPotionItem = 38956;

    private const string HealPotionName = "聖級治療劑";

    /// <summary>
    ///     身上有聖級治療劑（HQ 或 NQ）而且冷卻還沒好。判定見 <see cref="MchPolicy.PotionWaits" />：讀不到一律回 false（不等）。
    ///     冷卻群組照 BMR 送道具時的讀法（GetRecastGroup(道具, HQ ID) → GetRecastGroupDetail）。
    /// </summary>
    private static unsafe bool HealPotionOnCooldown(out float remaining)
    {
        remaining = 0f;
        try
        {
            var inv = InventoryManager.Instance();
            var am = ActionManager.Instance();
            if (inv == null || am == null)
                return false;
            bool has = inv->GetInventoryItemCount(HealPotionItem, true) + inv->GetInventoryItemCount(HealPotionItem) > 0;
            if (!has)
                return false;
            int group = am->GetRecastGroup((int)ActionType.Item, HealPotionItem + 1_000_000);
            var d = group >= 0 ? am->GetRecastGroupDetail(group) : null;
            if (d == null || !MchPolicy.PotionWaits(true, true, d->IsActive, d->Total, d->Elapsed))
                return false;
            remaining = d->Total - d->Elapsed;
            return true;
        }
        catch (InvalidOperationException)
        {
            // CS 函式位址解不到：當作讀不到、不等。
            return false;
        }
    }

    private static string MissingResources()
    {
        var missing = new List<string>(4);
        if (LevelChecked(Wildfire) && GetCooldownRemainingTime(Wildfire) > 0f) missing.Add(Wildfire.ActionName());
        if (LevelChecked(Reassemble) && GetRemainingCharges(Reassemble) < 1) missing.Add(Reassemble.ActionName());
        if (LevelChecked(Drill) && GetRemainingCharges(Drill) < 1) missing.Add(Drill.ActionName());
        if (LevelChecked(Role.SecondWind) && GetCooldownRemainingTime(Role.SecondWind) > 0f) missing.Add(Role.SecondWind.ActionName());
        if (HealPotionOnCooldown(out float potion)) missing.Add($"{HealPotionName}（剩 {potion:F0} 秒）");
        return missing.Count == 0 ? "（無）" : string.Join("／", missing);
    }

    private static void ReportGate(PreBurstGateEvent ev, float hp, int burstAt, int maxSec)
    {
        string chat = ev switch
        {
            PreBurstGateEvent.Started => $"[WC] 180 層：首領 {hp:F1}%，等{MissingResources()}好了再推過 {burstAt}%（最多 {maxSec} 秒）",
            PreBurstGateEvent.ReleasedReady => $"[WC] 180 層：爆發資源已備齊，推過 {burstAt}% 開始爆發",
            PreBurstGateEvent.ReleasedTimeout => $"[WC] 180 層：等滿 {maxSec} 秒仍缺{MissingResources()}，照樣推過 {burstAt}%",
            _ => hp > 0f
                ? $"[WC] 180 層：首領已掉到 {hp:F1}%（普攻或其他傷害），不再等"
                : "[WC] 180 層：目標換掉或首領已倒，不再等",
        };
        Svc.Log.Information($"[MCH][死者宮殿180][爆發前閘門] {ev}｜{chat}｜{ResourceText(hp)}");
        Svc.Chat.Print(chat);
    }

    #endregion

    #region Cooldowns

    internal static bool DrillCD =>
        !LevelChecked(Drill) ||
        !TraitLevelChecked(Traits.EnhancedMultiWeapon) && GetCooldownRemainingTime(Drill) >= 9 ||
        TraitLevelChecked(Traits.EnhancedMultiWeapon) && GetRemainingCharges(Drill) < GetMaxCharges(Drill) && GetCooldownRemainingTime(Drill) >= 9;

    internal static bool AnchorCD =>
        MchPolicy.AnchorOnCooldown(LevelChecked(AirAnchor), GetCooldownRemainingTime(AirAnchor),
            LevelChecked(HotShot), GetCooldownRemainingTime(HotShot));

    internal static bool SawCD =>
        !LevelChecked(Chainsaw) ||
        LevelChecked(Chainsaw) && GetCooldownRemainingTime(Chainsaw) >= 9;

    /// <summary> <paramref name="win" /> 只有進階單體循環會傳；簡易模式用預設值＝行為不變。 </summary>
    internal static bool Tools(ref uint actionID, BossHpState win = default)
    {
        if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) && !InBossEncounter() ||
             IsEnabled(CustomComboPreset.MCH_ST_Adv_Excavator) && ReassembledExcavatorST &&
             (MCH_ST_Adv_Excavator_SubOption == 1 && !InBossEncounter() ||
              IsNotEnabled(CustomComboPreset.MCH_ST_Adv_TurretQueen))) &&
            LevelChecked(Excavator) && HasStatusEffect(Buffs.ExcavatorReady) &&
            !HeldByBossWindow(win, MchPolicy.HoldSlot.ChainsawExcavator))
        {
            actionID = Excavator;

            return true;
        }

        if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) && InBossEncounter() ||
             IsEnabled(CustomComboPreset.MCH_ST_Adv_Excavator) && ReassembledExcavatorST &&
             IsEnabled(CustomComboPreset.MCH_ST_Adv_TurretQueen) &&
             (MCH_ST_Adv_Excavator_SubOption == 0 || InBossEncounter())) &&
            LevelChecked(Excavator) && HasStatusEffect(Buffs.ExcavatorReady) &&
            (BSUsed is 1 ||
             BSUsed % 3 is 2 && Battery <= 40 ||
             BSUsed % 3 is 0 && Battery <= 50 ||
             BSUsed % 3 is 1 && Battery <= 60 ||
             GetStatusEffectRemainingTime(Buffs.ExcavatorReady) <= 6) &&
            !HeldByBossWindow(win, MchPolicy.HoldSlot.ChainsawExcavator))
        {
            actionID = Excavator;

            return true;
        }

        if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) ||
             IsEnabled(CustomComboPreset.MCH_ST_Adv_Chainsaw) && ReassembledChainsawST) &&
            MchPolicy.GateOpen(win.Phase, !MaxBattery) && !HasStatusEffect(Buffs.ExcavatorReady) && LevelChecked(Chainsaw) &&
            GetCooldownRemainingTime(Chainsaw) <= GCD / 2 &&
            !HeldByBossWindow(win, MchPolicy.HoldSlot.ChainsawExcavator))
        {
            actionID = Chainsaw;

            return true;
        }

        if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) ||
             IsEnabled(CustomComboPreset.MCH_ST_Adv_AirAnchor) && ReassembledAnchorST) &&
            MchPolicy.GateOpen(win.Phase, !MaxBattery) && LevelChecked(AirAnchor) &&
            GetCooldownRemainingTime(AirAnchor) <= GCD / 2 &&
            !HeldByBossWindow(win, MchPolicy.HoldSlot.HotShotAirAnchor))
        {
            actionID = AirAnchor;

            return true;
        }

        if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) ||
             IsEnabled(CustomComboPreset.MCH_ST_Adv_Drill) && ReassembledDrillST) &&
            !JustUsed(Drill) &&
            ActionReady(Drill) && MchPolicy.GateOpen(win.Phase, !MchPolicy.DrillHeldForWildfire(GetCooldownRemainingTime(Wildfire))) &&
            !HeldByBossWindow(win, MchPolicy.HoldSlot.Drill))
        {
            actionID = Drill;

            return true;
        }

        if ((IsEnabled(CustomComboPreset.MCH_ST_SimpleMode) ||
             IsEnabled(CustomComboPreset.MCH_ST_Adv_AirAnchor)) &&
            LevelChecked(HotShot) && !LevelChecked(AirAnchor) && MchPolicy.GateOpen(win.Phase, !MaxBattery) &&
            GetCooldownRemainingTime(HotShot) <= GCD / 2 &&
            !HeldByBossWindow(win, MchPolicy.HoldSlot.HotShotAirAnchor))
        {
            actionID = HotShot;

            return true;
        }

        return false;
    }

    #endregion

    #region Combos

    internal static float GCD => GetCooldown(OriginalHook(SplitShot)).CooldownTotal;

    internal static unsafe bool IsComboExpiring(float times)
    {
        float gcd = GCD * times;

        return ActionManager.Instance()->Combo.Timer != 0 && ActionManager.Instance()->Combo.Timer < gcd;
    }

  #endregion

    #region Openers

    internal static WrathOpener Opener()
    {
        if (Lvl90EarlyTools.LevelChecked)
            return Lvl90EarlyTools;

        if (StandardOpener.LevelChecked)
            return StandardOpener;

        return WrathOpener.Dummy;
    }

    internal static MCHStandardOpener StandardOpener = new();
    internal static MCHLvl90EarlyToolsOpener Lvl90EarlyTools = new();

    internal class MCHStandardOpener : WrathOpener
    {
        public override int MinOpenerLevel => 100;

        public override int MaxOpenerLevel => 109;
        public override List<uint> OpenerActions { get; set; } =
        [
            Reassemble,
            AirAnchor,
            CheckMate,
            DoubleCheck,
            Drill,
            BarrelStabilizer,
            Chainsaw,
            Excavator,
            AutomatonQueen,
            Reassemble,
            Drill,
            CheckMate,
            Wildfire,
            FullMetalField,
            DoubleCheck,
            Hypercharge,
            BlazingShot,
            CheckMate,
            BlazingShot,
            DoubleCheck,
            BlazingShot,
            CheckMate,
            BlazingShot,
            DoubleCheck,
            BlazingShot,
            CheckMate,
            Drill,
            DoubleCheck,
            CheckMate,
            HeatedSplitShot,
            DoubleCheck,
            HeatedSlugShot,
            HeatedCleanShot
        ];

        internal override UserData ContentCheckConfig => MCH_Balance_Content;

        public override List<(int[] Steps, Func<int> HoldDelay)> PrepullDelays { get; set; } =
        [
            ([2], () => 4)
        ];

        public override bool HasCooldowns() =>
            GetRemainingCharges(Reassemble) is 2 &&
            GetRemainingCharges(OriginalHook(GaussRound)) is 3 &&
            GetRemainingCharges(OriginalHook(Ricochet)) is 3 &&
            IsOffCooldown(Chainsaw) &&
            IsOffCooldown(Wildfire) &&
            IsOffCooldown(BarrelStabilizer) &&
            IsOffCooldown(Excavator) &&
            IsOffCooldown(FullMetalField);
    }

    internal class MCHLvl90EarlyToolsOpener : WrathOpener
    {
        public override int MinOpenerLevel => 90;

        public override int MaxOpenerLevel => 99;
        public override List<uint> OpenerActions { get; set; } =
        [
            Reassemble,
            AirAnchor,
            GaussRound,
            Ricochet,
            Drill,
            BarrelStabilizer,
            Chainsaw,
            GaussRound,
            Ricochet,
            HeatedSplitShot,
            GaussRound,
            Ricochet,
            HeatedSlugShot,
            Wildfire,
            HeatedCleanShot,
            AutomatonQueen,
            Hypercharge,
            BlazingShot,
            Ricochet,
            BlazingShot,
            GaussRound,
            BlazingShot,
            Ricochet,
            BlazingShot,
            GaussRound,
            BlazingShot,
            Reassemble,
            Drill
        ];

        internal override UserData ContentCheckConfig => MCH_Balance_Content;

        public override List<(int[] Steps, Func<int> HoldDelay)> PrepullDelays { get; set; } =
        [
            ([2], () => 4)
        ];

        public override List<int> DelayedWeaveSteps { get; set; } =
        [
            14
        ];

        public override List<int> AllowUpgradeSteps { get; set; } =
        [
            3, 4,
            8, 9,
            11, 12,
            19, 21, 23, 25
        ];

        public override bool HasCooldowns() =>
            GetRemainingCharges(Reassemble) is 2 &&
            GetRemainingCharges(OriginalHook(GaussRound)) is 3 &&
            GetRemainingCharges(OriginalHook(Ricochet)) is 3 &&
            IsOffCooldown(Chainsaw) &&
            IsOffCooldown(Wildfire) &&
            IsOffCooldown(BarrelStabilizer);
    }

    #endregion

    #region Gauge

    internal static MCHGauge Gauge = GetJobGauge<MCHGauge>();

    internal static bool IsOverheated => Gauge.IsOverheated;

    internal static bool RobotActive => Gauge.IsRobotActive;

    internal static byte LastSummonBattery => Gauge.LastSummonBatteryPower;

    internal static byte Heat => Gauge.Heat;

    internal static byte Battery => Gauge.Battery;

    internal static bool MaxBattery => Battery >= 100;

    internal static bool OverheatGcdDue
    {
        get
        {
            bool gauge = IsOverheated;
            bool status = HasStatusEffect(Buffs.Overheated);
            return (gauge || status) &&
                   MchPolicy.OverheatGcdDue(gauge, gauge && ActionReady(Heatblast), LevelChecked(Heatblast), status);
        }
    }

    #endregion

    #region 濺射誤拉防護（跳彈射擊／將死／雙將）

    /// <summary>
    ///     跳彈射擊(2890)、將死(36980)、雙將(36979) 在 Action 表裡都是
    ///     <c>CastType == 2</c>、<c>EffectRange == 5</c>——以「目標」為圓心的濺射，
    ///     不是單體。圈內只要站著一隻還沒進戰鬥的敵人就會被一起打到、直接拉進來。
    /// </summary>
    /// <remarks>
    ///     半徑一律從 <see cref="ActionWatching.ActionSheet" /> 的 EffectRange 讀，不寫死；
    ///     90 級以下的虹吸彈(2874) 是 <c>CastType == 1 / EffectRange == 0</c>，
    ///     會在第一個判斷就回 false（＝安全），所以低等級時「擋跳彈、退回虹吸炮」仍然成立。
    ///     92 級之後 <b>虹吸彈也會被換成雙將(36979)，而雙將同樣是 5y 濺射</b>，所以這個閘門必須同時套在 Gauss 與 Ricochet 兩條線上。
    ///     只在當幀走訪 <c>Svc.Objects</c>，不保存任何 IGameObject／IBattleChara；最貴的 <c>IsHostile()</c>（原生 nameplate 呼叫）排在距離與交戰狀態之後。
    /// </remarks>
    /// <param name="actionId">已經過 OriginalHook 解析的實際技能 ID。</param>
    /// <returns>true = 這一發會掃到未交戰的敵人，不該放。</returns>
    internal static unsafe bool SplashWouldPullIdleEnemy(uint actionId)
    {
        if (!MCH_GaussRico_NoIdlePull)
            return false;

        if (!ActionSheet.TryGetValue(actionId, out var sheet))
            return false;

        // CastType 1＝純單體；CanTargetSelf＝以自己為圓心（本家族沒有），兩者都不會誤拉目標周圍的怪
        if (sheet.CastType != 2 || sheet.EffectRange <= 0 || sheet.CanTargetSelf)
            return false;

        if (CurrentTarget is not IBattleChara centre)
            return false;

        float radius = sheet.EffectRange;
        int idle = 0;

        foreach (var o in Svc.Objects)
        {
            if (o is not IBattleChara chara || o.ObjectKind != ObjectKind.BattleNpc)
                continue;

            // 距離用 hitbox 修正，與 CustomComboFunctions.NumberOfObjectsInRange<Circle> 同一套算法
            float reach = radius + o.HitboxRadius;
            if ((o.Position - centre.Position).LengthSquared() > reach * reach)
                continue;

            if (chara.IsDead || !o.IsTargetable)
                continue;

            // 已經在戰鬥中的怪不算「誤拉」
            if (chara.Struct()->InCombat)
                continue;

            // 使用者自己標記要忽略的 NPC 不列入考慮
            if (Service.Configuration.IgnoredNPCs.ContainsKey(o.BaseId))
                continue;

            if (!o.IsHostile())
                continue;

            idle++;
        }

        if (idle == 0)
            return false;

        // 要使用者回報的診斷；10 秒最多一次，避免洗版
        if (EZ.Throttle($"MCH_IdleSplashBlocked_{actionId}", 10000))
            Svc.Log.Information(
                $"[MCH] {actionId.ActionName()} 被擋：以目標為圓心半徑 {radius}y 內有 {idle} 隻未交戰的敵人（避免誤拉）。");

        return true;
    }

    /// <summary> 這一發虹吸彈／雙將不會掃到未交戰的敵人。 </summary>
    internal static bool GaussSplashSafe => !SplashWouldPullIdleEnemy(OriginalHook(GaussRound));

    /// <summary> 這一發跳彈射擊／將死不會掃到未交戰的敵人。 </summary>
    internal static bool RicochetSplashSafe => !SplashWouldPullIdleEnemy(OriginalHook(Ricochet));

    #endregion

    #region ID's

    public const byte JobID = 31;

    public const uint
        CleanShot = 2873,
        HeatedCleanShot = 7413,
        SplitShot = 2866,
        HeatedSplitShot = 7411,
        SlugShot = 2868,
        HeatedSlugShot = 7412,
        GaussRound = 2874,
        Ricochet = 2890,
        Reassemble = 2876,
        Drill = 16498,
        HotShot = 2872,
        AirAnchor = 16500,
        Hypercharge = 17209,
        Heatblast = 7410,
        SpreadShot = 2870,
        Scattergun = 25786,
        AutoCrossbow = 16497,
        RookAutoturret = 2864,
        RookOverdrive = 7415,
        AutomatonQueen = 16501,
        QueenOverdrive = 16502,
        Tactician = 16889,
        Chainsaw = 25788,
        BioBlaster = 16499,
        BarrelStabilizer = 7414,
        Wildfire = 2878,
        Dismantle = 2887,
        Flamethrower = 7418,
        BlazingShot = 36978,
        DoubleCheck = 36979,
        CheckMate = 36980,
        Excavator = 36981,
        FullMetalField = 36982;

    public static class Buffs
    {
        public const ushort
            Reassembled = 851,
            Tactician = 1951,
            Wildfire = 1946,
            Overheated = 2688,
            Flamethrower = 1205,
            Hypercharged = 3864,
            ExcavatorReady = 3865,
            FullMetalMachinist = 3866;
    }

    public static class Debuffs
    {
        public const ushort
            Dismantled = 860,
            Wildfire = 861,
            Bioblaster = 1866;
    }

    public static class Traits
    {
        public const ushort
            EnhancedMultiWeapon = 605;
    }

    #endregion
}
