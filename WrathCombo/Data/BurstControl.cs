#region

using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.Logging;
using WrathCombo.Combos.PvE;
using WrathCombo.Core;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Services;

#endregion

namespace WrathCombo.Data;

/// <summary>
///     各職業接爆發控制要實作的介面。<see cref="Profile" /> 用 <c>_p ??= Build()</c> 延遲建立；
///     <see cref="TryGetRowSettings" /> 回 false＝這個職業不接該列（表來源對它無效，手動指令照樣有效）。
/// </summary>
internal interface IBurstJob
{
    string JobName { get; }
    BurstProfile Profile { get; }
    bool TryGetRowSettings(in BossHpWindowRow row, out int holdFrom, out int burstAt);

    /// <summary> 診斷行尾的資源摘要（Information，只在轉換時呼叫）。 </summary>
    string DescribeResources();
}

/// <summary>
///     爆發控制的框架層：每幀快照（手動請求到期、表列首領的狀態機）與每幀快取（以求值目標 EntityId 為鍵）。
///     仲裁本身在純函式 <see cref="BurstArbiter.Resolve" />。不跨幀保存遊戲物件：只存 EntityId 與數值，每幀重查。
///     只在框架執行緒寫入；連段在別的執行緒求值時不用快取、只讀快照數值。
/// </summary>
internal static class BurstControl
{
    /// <summary> 各職業 <see cref="IBurstJob.DescribeResources" /> 用：學會了印剩餘冷卻秒數，沒學印「未學」。 </summary>
    internal static string CdText(uint id) =>
        CustomComboFunctions.LevelChecked(id) ? $"{CustomComboFunctions.GetCooldownRemainingTime(id):F1} 秒" : "未學";

    private static Dictionary<uint, IBurstJob>? _jobs;

    /// <summary> 已接爆發控制的職業。延遲建立：各職業的轉接物件不寫進別的 static 初始式。 </summary>
    private static Dictionary<uint, IBurstJob> Jobs => _jobs ??= new Dictionary<uint, IBurstJob>
    {
        [MCH.JobID] = MCH.BurstJob,
        [RDM.JobID] = RDM.BurstJob,
        [SCH.JobID] = SCH.BurstJob,
        [SMN.JobID] = SMN.BurstJob,
        [SMN.ClassID] = SMN.BurstJob,
        [WAR.JobID] = WAR.BurstJob,
        [WAR.ClassID] = WAR.BurstJob,
        [VPR.JobID] = VPR.BurstJob,
        [WHM.JobID] = WHM.BurstJob,
        [WHM.ClassID] = WHM.BurstJob,
        [AST.JobID] = AST.BurstJob,
        [SGE.JobID] = SGE.BurstJob,
        [SAM.JobID] = SAM.BurstJob,
        [RPR.JobID] = RPR.BurstJob,
        [PCT.JobID] = PCT.BurstJob,
        [BRD.JobID] = BRD.BurstJob,
        [BRD.ClassID] = BRD.BurstJob,
        [DNC.JobID] = DNC.BurstJob,
        [BLM.JobID] = BLM.BurstJob,
        [BLM.ClassID] = BLM.BurstJob,
        [PLD.JobID] = PLD.BurstJob,
        [PLD.ClassID] = PLD.BurstJob,
        [DRK.JobID] = DRK.BurstJob,
        [GNB.JobID] = GNB.BurstJob,
        [MNK.JobID] = MNK.BurstJob,
        [MNK.ClassID] = MNK.BurstJob,
        [DRG.JobID] = DRG.BurstJob,
        [DRG.ClassID] = DRG.BurstJob,
        [NIN.JobID] = NIN.BurstJob,
        [NIN.ClassID] = NIN.BurstJob,
    };

    private static ManualBurst _manual;
    private static TableEpisode _episode;
    private static bool _snapRowOn;
    private static int _snapHoldFrom;
    private static int _snapBurstAt;
    private static uint _lastJob;
    private static ushort _lastTerritory;
    private static bool _primed;
    private static long _tickErrorLogNextAt;
    private static volatile bool _snapInDeepDungeon;

    // 連段可能在別的執行緒求值 ⇒ 讀寫都在鎖內；只存 EntityId。
    private static readonly HashSet<uint> BonusLogged = [];
    private const int BonusLoggedLimit = 64;

    private static readonly PerFrameGate CacheGate = new();
    private static readonly Dictionary<uint, BurstContext> Cache = new();
    private const int CacheLimit = 64;

    internal static bool Enabled => Service.Configuration.BurstControlEnabled;

    /// <summary> 不重複（職業與基礎職業登記同一份）。 </summary>
    internal static IEnumerable<IBurstJob> RegisteredJobs => BurstJobKit.Unique(Jobs.Values);

    /// <summary> 每幀一次（框架執行緒、自動循環之前）。整段 try/catch：同一插件的 Framework.Update 共用一個 catch。 </summary>
    internal static void Tick()
    {
        try
        {
            TickCore();
        }
        catch (Exception e)
        {
            var now = Environment.TickCount64;
            if (!LogThrottle.Due(ref _tickErrorLogNextAt, now, 60_000))
                return;
            PluginLog.Error($"[爆發控制] 每幀快照失敗，這一幀照現行循環（60 秒內不再記）：{e}");
        }
    }

    private static void TickCore()
    {
        var now = Environment.TickCount64;
        var player = Svc.Objects.LocalPlayer;
        uint job = player?.ClassJob.RowId ?? 0;
        ushort territory = Svc.ClientState.TerritoryType;
        bool inCombat = Svc.Condition[ConditionFlag.InCombat];
        bool playerDead = player is not null && player.CurrentHp == 0;
        _snapInDeepDungeon = Svc.Condition[ConditionFlag.InDeepDungeon];

        if (_primed && territory != _lastTerritory)
            lock (BonusLogged)
                BonusLogged.Clear();

        if (_primed && (job != _lastJob || territory != _lastTerritory) && _manual.Active)
        {
            PluginLog.Information($"[爆發控制] {(territory != _lastTerritory ? "換區" : "換職業")}，清除手動指令（{ModeName(_manual.Mode)}）");
            _manual = default;
        }

        _primed = true;
        _lastJob = job;
        _lastTerritory = territory;

        var end = BurstArbiter.StepManual(ref _manual, inCombat, now);
        if (end != ManualEnd.None)
            PluginLog.Information($"[爆發控制] 手動指令結束：{(end == ManualEnd.Expired ? "時間到" : "戰鬥結束")}，回到自動判斷");

        Jobs.TryGetValue(job, out var adapter);
        uint bossId = 0;
        float bossHp = 0f;
        BossHpWindowRow row = default;
        if (Enabled && inCombat && adapter is not null)
            FindEngagedBoss(out bossId, out bossHp, out row);

        int holdFrom = 0, burstAt = 0;
        _snapRowOn = bossId != 0 && adapter!.TryGetRowSettings(row, out holdFrom, out burstAt);
        if (!_snapRowOn)
            bossId = 0;
        _snapHoldFrom = holdFrom;
        _snapBurstAt = burstAt;

        uint prevBoss = _episode.BossId;
        var ev = _episode.Step(bossId, row.Key, bossHp, holdFrom, burstAt, playerDead, now, BurstArbiter.HoldCapMs);
        if (ev != TableEvent.None)
            LogTransition(ev, adapter, bossId != 0 ? bossId : prevBoss, row, holdFrom, burstAt);
        if (_episode.BurstEnded)
            LogSummary(adapter);
    }

    // 只找在戰、未倒的表列首領；場上同時有兩隻時取第一隻（目前表上只有單首領的樓層）。
    private static void FindEngagedBoss(out uint id, out float hp, out BossHpWindowRow row)
    {
        id = 0;
        hp = 0f;
        row = default;
        foreach (var o in Svc.Objects)
        {
            if (o is not IBattleNpc npc || npc.IsDead || npc.CurrentHp == 0 || npc.MaxHp == 0 ||
                !BossHpWindow.TryGetRow(npc.BaseId, out row))
                continue;
            id = npc.EntityId;
            hp = npc.CurrentHp * 100f / npc.MaxHp;
            return;
        }

        row = default;
    }

    /// <summary>
    ///     連段求值時呼叫：<paramref name="target" />＝連段正在求值的目標（<c>OptionalTarget ?? CurrentTarget</c>）。
    ///     同一幀同一目標只算一次。
    /// </summary>
    internal static BurstContext Resolve(IBurstJob job, IGameObject? target)
    {
        if (!Svc.Framework.IsInFrameworkUpdateThread)
            return Compute(job, target);

        if (CacheGate.IsNewFrame())
            Cache.Clear();
        uint key = target?.EntityId ?? 0;
        if (Cache.TryGetValue(key, out var hit))
            return hit;

        var ctx = Compute(job, target);
        if (Cache.Count < CacheLimit)
            Cache[key] = ctx;
        return ctx;
    }

    private static BurstContext Compute(IBurstJob job, IGameObject? target)
    {
        bool listed = false;
        uint rowKey = 0;
        bool tableOn = _snapRowOn;
        int holdFrom = _snapHoldFrom, burstAt = _snapBurstAt;
        float hp = 0f;
        uint id = 0;
        bool bonus = false;
        if (target is IBattleChara chara)
        {
            id = chara.EntityId;
            hp = CustomComboFunctions.GetTargetHPPercent(chara);
            if (BossHpWindow.TryGetRow(chara.BaseId, out var row))
            {
                listed = true;
                rowKey = row.Key;
                tableOn = job.TryGetRowSettings(row, out holdFrom, out burstAt);
            }

            bonus = BurstArbiter.IsDeepDungeonBonus(Service.Configuration.DeepDungeonBonusNoBurst, _snapInDeepDungeon,
                chara.NameId);
            if (bonus)
                LogBonusOnce(job, chara);
        }

        return BurstArbiter.Resolve(new BurstInputs(Enabled, _manual, id, hp, listed, rowKey, tableOn, holdFrom, burstAt,
            _episode.View, bonus));
    }

    private static void LogBonusOnce(IBurstJob job, IBattleChara target)
    {
        lock (BonusLogged)
        {
            if (BonusLogged.Count >= BonusLoggedLimit)
                BonusLogged.Clear();
            if (!BonusLogged.Add(target.EntityId))
                return;
        }

        PluginLog.Information(
            $"[爆發控制] 深宮獎勵怪「{target.Name.TextValue}」(0x{target.EntityId:X}, NameId {target.NameId})：{job.JobName} 不開爆發，只用一般連段");
    }

    /// <summary> 指令 <c>/wrath burstmode</c>：設定或取消手動請求，回傳要印到聊天欄的繁中回應。 </summary>
    internal static string Command(BurstMode mode, int? seconds)
    {
        if (!Enabled)
            return "爆發控制目前關閉（/wrath settings →「爆發控制」可開啟），指令沒有作用。";

        var now = Environment.TickCount64;
        bool inCombat = Svc.Condition[ConditionFlag.InCombat];
        _manual = BurstArbiter.NewManual(mode, seconds, inCombat, now);
        Cache.Clear();

        int sec = _manual.Active ? (int)((_manual.ExpiresAtMs - now) / 1000) : 0;
        string msg = mode switch
        {
            BurstMode.Hold => $"爆發控制：保留 {sec} 秒（戰鬥結束也會解除）。一般循環照打，扣住爆發技能與資源。",
            BurstMode.Burst => $"爆發控制：立刻爆發 {sec} 秒（戰鬥結束也會解除），對目前的目標把扣住的打出去。",
            _ => "爆發控制：已取消手動指令，回到自動判斷（內建首領血量表照常）。",
        };
        uint job = Svc.Objects.LocalPlayer?.ClassJob.RowId ?? 0;
        if (mode != BurstMode.Auto && !Jobs.ContainsKey(job))
            msg += "目前的職業還沒接爆發控制，這個指令對它沒有作用。";

        PluginLog.Information($"[爆發控制] 手動指令：{ModeName(mode)}" +
                              (mode == BurstMode.Auto ? "" : $" {sec} 秒｜{(inCombat ? "戰鬥中" : "戰鬥外，開打後戰鬥結束才解除")}"));
        return msg;
    }

    /// <summary> 不帶參數的 <c>/wrath burstmode</c>：目前狀態＋用法。 </summary>
    internal static string Status()
    {
        var now = Environment.TickCount64;
        string state = !Enabled
            ? "關閉"
            : _manual.Active
                ? $"手動{ModeName(_manual.Mode)}，剩 {Math.Max(0, (_manual.ExpiresAtMs - now) / 1000)} 秒"
                : _episode.BossId != 0
                    ? $"自動（{PhaseName(_episode.Phase)}，首領 HP {_episode.LastHp:F1}%）"
                    : "自動";
        return $"爆發控制：{state}。用法：/wrath burstmode hold｜go｜auto [秒]（保留預設 {BurstArbiter.DefaultManualHoldSeconds} 秒、" +
               $"爆發預設 {BurstArbiter.DefaultManualBurstSeconds} 秒，最多 {BurstArbiter.HoldCapSeconds} 秒；不存檔）";
    }

    private static void LogTransition(TableEvent ev, IBurstJob? job, uint bossId, in BossHpWindowRow row, int holdFrom, int burstAt)
    {
        string who = $"{job?.JobName ?? "?"} 目標「{BossName(bossId)}」(0x{bossId:X})";
        string hp = _episode.LastHp > 0f ? $"{_episode.LastHp:F1}%" : "?（首領已離場或已倒）";
        string res = job?.DescribeResources() ?? "";
        if (ev == TableEvent.Capped)
        {
            PluginLog.Information(
                $"[爆發控制] {who} 保留已連續 {BurstArbiter.HoldCapSeconds} 秒，視為異常、取消保留（爆發照常）；" +
                $"首領血量回到保留起點以上或換一場才會再保留｜HP {hp}｜{res}");
            return;
        }

        string src = row.Key != 0 ? $"血量窗 {row.Name}（{holdFrom}/{burstAt}）" : "血量窗（首領已離場）";
        PluginLog.Information(
            $"[爆發控制] {who} {PhaseName(_episode.PrevPhase)}→{PhaseName(_episode.Phase)}｜來源：{src}｜HP {hp}｜{res}");
    }

    private static void LogSummary(IBurstJob? job)
    {
        var s = _episode.LastBurst;
        PluginLog.Information(
            $"[爆發控制] 爆發結束｜{job?.JobName ?? "?"} 目標「{BossName(s.BossId)}」(0x{s.BossId:X})｜持續 {s.DurationMs / 1000f:F1} 秒｜" +
            $"首領 HP {s.StartHp:F1}%→{s.EndHp:F1}%｜首領倒了：{BossDead(s.BossId)}｜玩家死亡：{(s.PlayerDied ? "是" : "否")}");
    }

    private static string BossName(uint id) =>
        id == 0 ? "?" : Svc.Objects.SearchByEntityId(id)?.Name.TextValue ?? "?";

    private static string BossDead(uint id) =>
        Svc.Objects.SearchByEntityId(id) is IBattleChara c
            ? c.IsDead || c.CurrentHp == 0 ? "是" : "否"
            : "?（已不在物件表）";

    internal static string ModeName(BurstMode mode) => mode switch
    {
        BurstMode.Hold => "保留",
        BurstMode.Burst => "爆發",
        _ => "自動",
    };

    private static string PhaseName(BossHpPhase phase) => phase switch
    {
        BossHpPhase.Hold => "保留",
        BossHpPhase.Burst => "爆發",
        _ => "一般",
    };
}
