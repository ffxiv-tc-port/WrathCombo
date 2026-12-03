#region

using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using WrathCombo.AutoRotation;
using WrathCombo.Extensions;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;

#endregion

namespace WrathCombo.Data;

/// <summary>
///     深層迷宮裡，自動循環的範圍技不順手打到還沒進戰鬥的敵人：範圍門檻只算已在戰鬥中的敵人（加上這一招本來就要打的目標），
///     作用範圍內有其他還沒進戰鬥的敵人時不放範圍技，交給單體預設。
/// </summary>
/// <remarks>
///     「還沒進戰鬥」＝對方 <c>Character.InCombat</c> 為假（同 <see cref="DeepDungeonPullSafety" /> 與 BMR 的拉怪判斷用的旗標）。
///     只給自動循環用、只在框架執行緒呼叫；設定關閉、不在框架執行緒、不在深層迷宮 ⇒ 一律放行、計數照舊，且不碰任何遊戲物件。
///     形狀判定沿用 <see cref="BossModAoeAvoid.InArea" />（圓、錐、直線、自身腳下的地面圓）。
/// </remarks>
internal static class DeepDungeonAoeSpare
{
    internal const long BlockedLogIntervalMs = 10_000;
    private static readonly Dictionary<uint, long> BlockedLogNextAt = [];

    internal static bool Active =>
        AutoRotationController.cfg?.DeepDungeonAoeSpareUnengaged == true &&
        Svc.Framework.IsInFrameworkUpdateThread &&
        Svc.Condition[ConditionFlag.InDeepDungeon];

    /// <summary> 會被「順手拉到」的敵人：還沒進戰鬥，也不是這一招本來就要打的目標。 </summary>
    /// <param name="exemptId"> 本來就要打的目標；0＝沒有。 </param>
    internal static bool IsStray(bool inCombat, ulong objectId, ulong exemptId) =>
        !inCombat && (exemptId == 0 || objectId != exemptId);

    /// <summary> 算不算進範圍門檻；<paramref name="engagedOnly" /> 為假時一律算（舊行為）。 </summary>
    internal static bool CountsTowardThreshold(bool engagedOnly, bool inCombat, ulong objectId, ulong exemptId) =>
        !engagedOnly || !IsStray(inCombat, objectId, exemptId);

    internal static unsafe bool InCombat(IGameObject o) => o is IBattleChara c && c.Struct()->InCombat;

    /// <summary> 範圍門檻要用的目標數：<see cref="Active" /> 時只算已在戰鬥中的敵人與 <paramref name="target" />。 </summary>
    internal static int ThresholdCount(uint actionId, IGameObject? target) =>
        NumberOfEnemiesInRange(actionId, target, true, Active);

    /// <summary>
    ///     這一招會不會打到 <paramref name="target" /> 以外、還沒進戰鬥的敵人；會＝<see langword="false" />（不放）。
    /// </summary>
    internal static bool AllowsAction(uint actionId, IGameObject? target)
    {
        if (!Active || !ActionWatching.ActionSheet.TryGetValue(actionId, out var row) ||
            row.AttackType.RowId == 0 || row.CastType is not (2 or 3 or 4 or 7) ||
            LocalPlayer is not { } player)
            return true;

        var exemptId = target?.GameObjectId ?? 0;
        foreach (var o in Svc.Objects)
        {
            if (o is not IBattleNpc npc || !npc.IsTargetable || npc.IsDead || !npc.IsHostile() ||
                !IsStray(InCombat(npc), npc.GameObjectId, exemptId) || !BossModAoeAvoid.InArea(row, npc, target, player))
                continue;
            LogBlocked(actionId, npc);
            return false;
        }

        return true;
    }

    private static void LogBlocked(uint actionId, IGameObject victim)
    {
        var now = Environment.TickCount64;
        if (BlockedLogNextAt.TryGetValue(actionId, out var next) && now < next)
            return;
        if (BlockedLogNextAt.Count >= 128)
            BlockedLogNextAt.Clear();
        BlockedLogNextAt[actionId] = now + BlockedLogIntervalMs;
        Svc.Log.Information(
            $"[AutoRotation][深宮] 範圍技「{actionId.ActionName()}」會打到還沒開打的「{victim.Name.TextValue}」(0x{victim.GameObjectId:X})，" +
            $"改用單體；同一招 {BlockedLogIntervalMs / 1000} 秒內不再記。");
    }
}
