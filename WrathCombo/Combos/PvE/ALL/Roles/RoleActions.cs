using WrathCombo.Data;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;

namespace WrathCombo.Combos.PvE;

internal static partial class RoleActions
{
    public static class Magic
    {
        public const uint
            LucidDreaming = 7562,
            Swiftcast = 7561,
            Surecast = 7559;

        public static class Buffs
        {
            public const ushort
                Raise = 148,
                Swiftcast = 167,
                Surecast = 160;
        }

        public static bool CanLucidDream(int MPThreshold, bool weave = true) =>
            ActionReady(LucidDreaming) &&
            LocalPlayer.CurrentMp <= MPThreshold &&
            (!weave || CanWeave());

        public static bool CanSwiftcast(bool weave = true) =>
            ActionReady(Swiftcast) && (!weave || CanWeave());

        public static bool CanSurecast() =>
            ActionReady(Surecast);
    }

    public static class Caster
    {
        public const uint
            Skyshard = 203,
            Starstorm = 204,
            Addle = 7560,
            Sleep = 25880;

        public static class Debuffs
        {
            public const ushort
                Addle = 1203;
        }

        public static bool CanAddle() =>
            ActionReady(Addle) && !HasStatusEffect(Debuffs.Addle, CurrentTarget, true);

        public static bool CanSleep() =>
            ActionReady(Sleep);
    }

    public static class Healer
    {
        public const uint
            HealingWind = 206,
            BreathOfTheEarth = 207,
            Repose = 16560,
            Esuna = 7568,
            Rescue = 7571;

        public static bool CanRepose() =>
            ActionReady(Repose);

        public static bool CanEsuna() =>
            ActionReady(Esuna);

        public static bool CanRescue() =>
            ActionReady(Rescue);
    }

    public static class Physical
    {
        public const uint
            SecondWind = 7541,
            ArmsLength = 7548;

        public static class Buffs
        {
            public const ushort
                ArmsLength = 1209;
        }

        public static bool CanSecondWind(int healthPercent) =>
            ActionReady(SecondWind) && PlayerHealthPercentageHp() <= healthPercent;

        public static bool CanArmsLength(int enemyCount, All.Enums.BossAvoidance avoidanceSetting) =>
            ActionReady(ArmsLength) && NumberOfEnemiesInRange(ArmsLength) >= enemyCount &&
            ((int)avoidanceSetting == (int)All.Enums.BossAvoidance.Off || !InBossEncounter());
    }

    public static class PhysRanged
    {
        public const uint
            BigShot = 4238,
            Desperado = 4239,
            LegGraze = 7554,
            FootGraze = 7553,
            Peloton = 7557,
            HeadGraze = 7551;

        public static class Buffs
        {
            public const ushort
                Peloton = 1199;
        }

        public static bool CanLegGraze() =>
            ActionReady(LegGraze);

        public static bool CanFootGraze() =>
            ActionReady(FootGraze);

        public static bool CanPeloton() =>
            ActionReady(Peloton);

        // 深宮改打：目前目標不該打時，被標記的施放者也算（送出時由 DeepDungeonInterruptFilter 換技能目標）。
        public static bool CanHeadGraze(CustomComboPreset preset, WeaveTypes weave = WeaveTypes.None) =>
            IsEnabled(preset) && (CanInterruptEnemy() || DeepDungeonInterruptFilter.RetargetCaster(HeadGraze) is not null) &&
            ActionReady(HeadGraze) && CheckWeave(weave);

        public static bool CanHeadGraze(bool simpleMode, WeaveTypes weave = WeaveTypes.None) =>
            simpleMode && (CanInterruptEnemy() || DeepDungeonInterruptFilter.RetargetCaster(HeadGraze) is not null) &&
            ActionReady(HeadGraze) && CheckWeave(weave);
    }

    public static class Melee
    {
        public const uint
            Braver = 200,
            Bladedance = 201,
            LegSweep = 7863,
            Bloodbath = 7542,
            Feint = 7549,
            TrueNorth = 7546;

        public static class Buffs
        {
            public const ushort
                BloodBath = 84,
                TrueNorth = 1250;
        }

        public static class Debuffs
        {
            public const ushort
                Feint = 1195;
        }

        public static bool CanLegSweep() =>
            ActionReady(LegSweep);

        /// <summary>
        ///     近戰自動掃腿：只在 BossMod(Reborn) 標記目前目標這一發該暈眩時，oGCD 窗內、射程內、冷卻好、遞減未滿才成立。
        /// </summary>
        /// <remarks>刻意不對沒標記的讀條出手（使用者要求危險性低的省下來）；標記判定放最後，只有真的要放時才記 log。</remarks>
        public static bool CanLegSweepMarkedCast() =>
            CanLegSweep() && TargetIsCasting() && CanWeave() && InActionRange(LegSweep) &&
            (ICDTracker.StatusIsExpired(All.Debuffs.Stun, CurrentTarget.GameObjectId) || ICDTracker.NumberOfTimesApplied(All.Debuffs.Stun, CurrentTarget.GameObjectId) < 3) &&
            !MechanicHints.StunHeldByReservation(CurrentTarget) &&
            MechanicHints.StunMarkedForLegSweep(CurrentTarget);

        public static bool CanBloodBath(int healthPercent) =>
            ActionReady(Bloodbath) && PlayerHealthPercentageHp() <= healthPercent;

        public static bool CanFeint() =>
            ActionReady(Feint) && !HasStatusEffect(Debuffs.Feint, CurrentTarget, true);

        public static bool CanTrueNorth() =>
            ActionReady(TrueNorth) && TargetNeedsPositionals() && !HasStatusEffect(Buffs.TrueNorth) && CanDelayedWeave();
    }

    public static class Tank
    {
        public const uint
            ShieldWall = 197,
            Stronghold = 198,
            Rampart = 7531,
            LowBlow = 7540,
            Provoke = 7533,
            Interject = 7538,
            Reprisal = 7535,
            Shirk = 7537;

        public static class Debuffs
        {
            public const ushort
                Reprisal = 1193;
        }

        public static bool CanRampart(int healthPercent = 100) =>
            ActionReady(Rampart) && PlayerHealthPercentageHp() <= healthPercent;

        public static bool CanLowBlow() =>
            ActionReady(LowBlow) && TargetIsCasting() && (ICDTracker.StatusIsExpired(All.Debuffs.Stun, CurrentTarget.GameObjectId) || ICDTracker.NumberOfTimesApplied(All.Debuffs.Stun, CurrentTarget.GameObjectId) < 3) &&
            !MechanicHints.StunHeldByReservation(CurrentTarget);

        /// <summary>自動眩暈的首領排除：BMR 標記目前目標該眩暈時越過，否則照舊不暈首領、首領戰中不暈。</summary>
        public static bool StunBossGuardPasses() =>
            MechanicHints.StunOverridesBossCheck(CurrentTarget) || !TargetIsBoss() && !InBossEncounter();

        public static bool CanProvoke() =>
            ActionReady(Provoke);

        public static bool CanInterject() =>
            ActionReady(Interject) && CanInterruptEnemy();

        public static bool CanReprisal(int healthPercent = 100, int? enemyCount = null, bool checkTargetForDebuff = true) =>
            (checkTargetForDebuff && !HasStatusEffect(Debuffs.Reprisal, CurrentTarget, true) || !checkTargetForDebuff) &&
            (enemyCount is null ? InActionRange(Reprisal) : NumberOfEnemiesInRange(Reprisal) >= enemyCount) &&
            ActionReady(Reprisal) && PlayerHealthPercentageHp() <= healthPercent && CanApplyStatus(CurrentTarget, Debuffs.Reprisal);

        /// <summary>
        ///     騎士／戰士／絕槍戰士自動循環的雪仇：有隊伍的首領戰不看血量（見 <see cref="TankReprisalPolicy" />），單人與雜兵用 <paramref name="legacyHealthPercent" />。
        ///     成立時呼叫端要在條件鏈最後接 <see cref="ReprisalTimingAllows" />(<paramref name="raidwideTiming" />)。
        /// </summary>
        /// <remarks>雪仇沒轉好就不查首領戰與隊伍（要掃物件表），此時 <paramref name="raidwideTiming" /> 為假、本式也必為假。</remarks>
        public static bool CanReprisalBossAware(int legacyHealthPercent, out bool raidwideTiming, int? enemyCount = null, bool checkTargetForDebuff = true)
        {
            var boss = ActionReady(Reprisal) && InBossEncounter();
            raidwideTiming = TankReprisalPolicy.UsesRaidwideTiming(boss, boss ? GetPartyMembers().Count : 0);
            return CanReprisal(TankReprisalPolicy.HealthThreshold(raidwideTiming, legacyHealthPercent), enemyCount, checkTargetForDebuff);
        }

        /// <summary>有隊伍的首領戰：照 BMR 全體傷害預告（沒有預告＝看敵方全體範圍詠唱）；其餘恆真。</summary>
        public static bool ReprisalTimingAllows(bool raidwideTiming) =>
            TankReprisalPolicy.TimingAllows(raidwideTiming, ReprisalRaidwideDue);

        // 持續時間給各等級最短值 10 秒（98 級起 15 秒），與暗黑騎士同一接法。
        private static readonly System.Func<bool> ReprisalRaidwideDue = () => RaidwideMitigationPolicy.Due(Reprisal, 10f);

        public static bool CanShirk() =>
            ActionReady(Shirk);
    }
}
