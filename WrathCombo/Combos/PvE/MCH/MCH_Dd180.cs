#region

using System;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using static WrathCombo.Combos.PvE.MCH.Config;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;

#endregion

namespace WrathCombo.Combos.PvE;

internal partial class MCH
{
    /// <summary> 首領身上的受傷加重（變身後的虛空・中火焰疊的）。 </summary>
    private const ushort VulnerabilityUp = 714;

    private static Dd180MeteorWatch _meteor;
    private static Dd180Push _push;
    private static bool _secondWindHoldLogged;
    private static long _secondWindLoggedAt = long.MinValue / 2;
    private static long _tacticianLoggedAt = long.MinValue / 2;
    private static long _foodOffAt = long.MinValue / 2;
    private static uint _foodOffMaxHp;

    // 目標暫時換掉時用存下的 EntityId 重查；不保存物件。
    private static IBattleNpc? FindDd180Boss()
    {
        if (CurrentTarget is IBattleNpc { BaseId: BossHpWindow.PotD180Boss } target)
            return target;
        return _meteor.BossId != 0 && Svc.Objects.SearchByEntityId(_meteor.BossId) is IBattleNpc { BaseId: BossHpWindow.PotD180Boss } npc
            ? npc
            : null;
    }

    private static float MeteorRemaining(IBattleNpc boss) =>
        boss.IsCasting && boss.CastActionId == BossHpWindow.PotD180Meteor ? Math.Max(0f, boss.TotalCastTime - boss.CurrentCastTime) : -1f;

    /// <summary> 這隻首領戰中內丹的處置，順便更新隕石計數（戰鬥中每次求值循環都會經 <c>FixedPercentHits.SecondWindFirstNow</c> 呼叫到）。 </summary>
    internal static Dd180SecondWind Dd180SecondWindPlan()
    {
        if (!MCH_DD180_Enabled || FindDd180Boss() is not { } boss)
        {
            _meteor = default;
            return Dd180SecondWind.Free;
        }

        float hp = boss.MaxHp == 0 ? 0f : boss.CurrentHp * 100f / boss.MaxHp;
        int burstAt = MCH_DD180_BurstAt;
        float meteor = MeteorRemaining(boss);
        _meteor.Step(boss.EntityId, hp, burstAt, meteor >= 0f);

        int holdFrom = MchPolicy.HoldWindowStart((bool[])MCH_DD180_Hold, (int[])MCH_DD180_HoldStart);
        var plan = Dd180Policy.SecondWind(hp, holdFrom, burstAt, PlayerHealthPercentageHp(), _meteor.Landed, meteor,
            GetStatusEffectRemainingTime(Dd180Policy.SustainingRegen, anyOwner: true));

        if (plan == Dd180SecondWind.Free)
            _secondWindHoldLogged = false;
        else if (!_secondWindHoldLogged)
        {
            _secondWindHoldLogged = true;
            Svc.Log.Information($"[MCH][死者宮殿180][內丹] 首領 {hp:F1}%，開始保留到第一發隕石打到後（自己 HP ≤ {Dd180Policy.EmergencyPercent:F0}% 照放）｜" +
                                $"自己 HP {PlayerHealthPercentageHp():F0}%｜內丹冷卻 {GetCooldownRemainingTime(Role.SecondWind):F1} 秒");
        }

        return plan;
    }

    /// <summary> 循環裡所有內丹都走這裡：不在 180 層首領戰時就是原本的血量門檻。 </summary>
    internal static bool SecondWindDue(int healthPercent)
    {
        var plan = Dd180SecondWindPlan();
        return plan == Dd180SecondWind.Free ? Role.CanSecondWind(healthPercent) : Dd180SecondWindNow(plan);
    }

    /// <summary> 隕石前後該放的內丹（插在所有能力技之前）；null＝不在 180 層首領戰，由呼叫端照舊判斷。 </summary>
    internal static bool? Dd180SecondWindFirst(bool enabled)
    {
        if (LocalPlayer?.ClassJob.RowId != JobID)
            return null;
        var plan = Dd180SecondWindPlan();
        if (plan == Dd180SecondWind.Free)
            return null;
        Dd180FoodOff();
        return enabled && plan is Dd180SecondWind.BeforeMeteor or Dd180SecondWind.AfterMeteor && CanWeave() && Dd180SecondWindNow(plan);
    }

    private static bool Dd180SecondWindNow(Dd180SecondWind plan)
    {
        if (plan is Dd180SecondWind.Free or Dd180SecondWind.Hold || !ActionReady(Role.SecondWind))
            return false;

        long now = Environment.TickCount64;
        if (now - _secondWindLoggedAt >= 15_000)
        {
            _secondWindLoggedAt = now;
            string why = plan switch
            {
                Dd180SecondWind.AfterMeteor => $"第 {_meteor.Landed} 發隕石已打到",
                Dd180SecondWind.BeforeMeteor => $"第一發隕石判定時 HP 推算不到 {Dd180Policy.SurvivePercent:F0}%",
                _ => $"HP ≤ {Dd180Policy.EmergencyPercent:F0}%，保命",
            };
            Svc.Log.Information($"[MCH][死者宮殿180][內丹] 放：{why}｜自己 HP {PlayerHealthPercentageHp():F0}%");
        }

        return true;
    }

    // 隕石扣的是最大 HP 的八成，補血卻是固定量：第一發打到後解除食物，之後每發少扣約 860。
    private static void Dd180FoodOff()
    {
        bool hasFood = HasStatusEffect(Dd180Policy.WellFed);
        if (_foodOffMaxHp != 0 && !hasFood && LocalPlayer!.MaxHp != _foodOffMaxHp)
        {
            Svc.Log.Information($"[MCH][死者宮殿180][食物] 已解除：最大 HP {_foodOffMaxHp} → {LocalPlayer.MaxHp}");
            _foodOffMaxHp = 0;
        }

        long now = Environment.TickCount64;
        if (!hasFood || now - _foodOffAt < 1_000 || FindDd180Boss() is not { } boss ||
            !Dd180Policy.FoodOffDue(_meteor.Landed, PlayerHealthPercentageHp(), ActionReady(Role.SecondWind), MeteorRemaining(boss)))
            return;

        _foodOffAt = now;
        _foodOffMaxHp = LocalPlayer!.MaxHp;
        bool sent = StatusManager.ExecuteStatusOff(Dd180Policy.WellFed);
        Svc.Log.Information($"[MCH][死者宮殿180][食物] 解除食物效果（{(sent ? "已送出" : "遊戲沒有接受")}）｜已打到 {_meteor.Landed} 發｜自己 HP {PlayerHealthPercentageHp():F0}%");
    }

    private static bool Dd180TacticianDue(BossHpState win, bool burstOgcdDue)
    {
        if (win.Phase != BossHpPhase.Burst || !win.OnBoss || burstOgcdDue || _meteor.BossId == 0 || FindDd180Boss() is not { } boss ||
            !Dd180Policy.TacticianDue(_meteor.Landed, MeteorRemaining(boss)) || !ActionReady(Tactician) ||
            HasStatusEffect(Buffs.Tactician, anyOwner: true) || HasStatusEffect(BRD.Buffs.Troubadour, anyOwner: true) ||
            HasStatusEffect(DNC.Buffs.ShieldSamba, anyOwner: true))
            return false;

        long now = Environment.TickCount64;
        if (now - _tacticianLoggedAt >= 15_000)
        {
            _tacticianLoggedAt = now;
            Svc.Log.Information($"[MCH][死者宮殿180][策動] 放：減兩發隕石之間的普攻｜已打到 {_meteor.Landed} 發｜自己 HP {PlayerHealthPercentageHp():F0}%");
        }

        return true;
    }

    private static int ComboStep =>
        ComboTimer <= 0 ? 0
        : ComboAction is SplitShot && LevelChecked(SlugShot) ? 1
        : ComboAction is SlugShot && LevelChecked(CleanShot) ? 2
        : 0;

    private static uint NextComboAction(uint splitShot) => ComboStep switch
    {
        1 => OriginalHook(SlugShot),
        2 => OriginalHook(CleanShot),
        _ => splitShot,
    };

    private static bool Dd180FillerSafe(float hp, int burstAt, IBattleNpc boss) =>
        Dd180Policy.FillerSafe(hp, burstAt, ComboStep, GetStatusEffectStacks(VulnerabilityUp, boss, true));

    private static float VulnerabilityRemaining(IBattleNpc boss) =>
        GetStatusEffectRemainingTime(VulnerabilityUp, boss, anyOwner: true);

    private static string VulnerabilityText() =>
        FindDd180Boss() is not { } boss ? "？" : VulnerabilityRemaining(boss) is > 0f and var left ? $"剩 {left:F1} 秒" : "沒有";

    private static float CooldownToUse(uint action) =>
        !LevelChecked(action) || GetRemainingCharges(action) >= 1 ? 0f : GetCooldownRemainingTime(action);

    /// <summary> 閘門放行當下還缺的資源（以最快用到的時候為準）。 </summary>
    private static Dd180Missing Dd180GateMissing(float hp, int burstAt) =>
        Dd180Policy.MissingAtUse(
            new Dd180GateCooldowns(
                LevelChecked(Wildfire) ? GetCooldownRemainingTime(Wildfire) : 0f,
                CooldownToUse(Reassemble), CooldownToUse(Drill),
                LevelChecked(Role.SecondWind) ? GetCooldownRemainingTime(Role.SecondWind) : 0f,
                HealPotionOnCooldown(out float potion) ? potion : 0f),
            // 上一個 GCD 的傷害可能還沒結算，GCD 轉好時的血量才算數。
            RemainingGCD <= BaseAnimationLock && FindDd180Boss() is { } boss && Dd180FillerSafe(hp, burstAt, boss));

    /// <summary> 閘門放行後推過爆發門檻的步驟。只在閘門開著、整備與鑽頭都交給循環放、目標就是首領時介入。 </summary>
    private static Dd180PushStep Dd180PushNow(BossHpState win)
    {
        float hp = win.OnBoss ? win.HpPercent : 0f;
        int burstAt = MCH_DD180_BurstAt;
        bool enabled = _gate.Released && MCH_DD180_PreBurstGate && hp > 0f &&
                       IsEnabled(CustomComboPreset.MCH_ST_Adv_Reassemble) && IsEnabled(CustomComboPreset.MCH_ST_Adv_Drill);
        long now = Environment.TickCount64;
        Dd180PushFacts facts = default;
        uint castId = 0;
        float castRemaining = 0f, vulnerability = 0f;
        if (enabled && hp > burstAt && !_push.Done && FindDd180Boss() is { } boss)
        {
            if (boss.IsCasting)
            {
                castId = boss.CastActionId;
                castRemaining = boss.TotalCastTime - boss.CurrentCastTime;
            }

            float sinceCommit = (now - _push.CommitMs) / 1000f;
            bool fillerSafe = Dd180FillerSafe(hp, burstAt, boss);
            vulnerability = VulnerabilityRemaining(boss);
            // 推的那個 GCD 之前會轉好就算有；真的要按時（GcdReady）才要求已經好了。
            float nextPush = RemainingGCD + (fillerSafe ? Dd180Policy.FillerLeadSeconds : 0f) + 0.3f;
            float drill = CooldownToUse(Drill), reassemble = CooldownToUse(Reassemble);
            facts = new Dd180PushFacts(
                LevelChecked(Drill) && drill <= nextPush,
                LevelChecked(Reassemble) && reassemble <= nextPush,
                HasStatusEffect(Buffs.Reassembled) || _push.Committed && JustUsed(Reassemble, sinceCommit),
                _push.Committed && JustUsed(Drill, sinceCommit),
                fillerSafe,
                Dd180Policy.FreshCast(castId, castRemaining),
                RemainingGCD <= BaseAnimationLock && drill <= BaseAnimationLock &&
                (reassemble <= 0f || HasStatusEffect(Buffs.Reassembled)),
                Dd180Policy.VulnerabilityHurry(vulnerability, Dd180Policy.PushNeedSeconds));
        }

        var step = _push.Step(enabled, hp, burstAt, facts, now, out var ev);
        if (ev != Dd180PushEvent.None)
        {
            string text = ev switch
            {
                Dd180PushEvent.WaitStarted => $"等首領讀下一招再用整備＋鑽頭推過 {burstAt}%（最多 {Dd180Policy.PushMaxWaitMs / 1000} 秒）",
                Dd180PushEvent.PushOnCast => $"首領開始讀 {castId}（剩 {castRemaining:F1} 秒），整備＋鑽頭推過 {burstAt}%",
                Dd180PushEvent.PushTimeout => $"等滿 {Dd180Policy.PushMaxWaitMs / 1000} 秒沒有讀條，整備＋鑽頭照推",
                Dd180PushEvent.PushHurry => $"受傷加重剩 {vulnerability:F1} 秒，不等讀條，整備＋鑽頭先推",
                _ => "等待中首領血量自己掉過門檻，直接爆發",
            };
            Svc.Log.Information($"[MCH][死者宮殿180][推線] {ev}｜{text}｜首領 HP {hp:F2}%｜受傷加重{VulnerabilityText()}｜自己 HP {PlayerHealthPercentageHp():F0}%");
        }

        return step;
    }
}
