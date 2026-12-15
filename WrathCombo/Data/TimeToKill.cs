#region

using System;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using ECommons.Logging;

#endregion

namespace WrathCombo.Data;

/// <summary>
///     框架執行緒每 <see cref="SampleIntervalMs" /> 毫秒把已開打的敵對 NPC 血量記進 <see cref="TimeToKillTable" />；
///     查詢端用 <see cref="TryGetSeconds" />。估不出來＝false，呼叫端一律當「照舊」。
/// </summary>
/// <remarks>
///     只存 EntityId 與數值，不保存任何遊戲物件；讀寫都在框架執行緒，其他執行緒查詢一律回未知。
///     本身擲例外會被吞掉並只記一次，不讓同一個 Framework.Update 裡後面的自動循環跟著跳過。
/// </remarks>
internal static class TimeToKill
{
    internal const long SampleIntervalMs = 500;

    private static readonly TimeToKillTable Table = new();
    private static long _nextSampleAt;
    private static bool _failureLogged;

    internal static void Tick()
    {
        try
        {
            var now = Environment.TickCount64;
            if (now < _nextSampleAt)
                return;
            _nextSampleAt = now + SampleIntervalMs;

            if (Svc.Objects.LocalPlayer is null)
            {
                Table.Clear();
                return;
            }

            Table.BeginSweep();
            foreach (var o in Svc.Objects)
            {
                if (o is not IBattleNpc npc || npc.IsDead || !npc.IsTargetable ||
                    !DeepDungeonPullSafety.IsEngaged(npc) || !npc.IsHostile())
                    continue;
                Table.Observe(npc.EntityId, npc.CurrentHp, now);
            }
            Table.EndSweep();
        }
        catch (Exception e)
        {
            Table.Clear();
            if (_failureLogged)
                return;
            _failureLogged = true;
            PluginLog.Warning($"[TimeToKill] 血量取樣失敗，存活秒數估計改回「未知」（只記這一次）：{e}");
        }
    }

    /// <summary> <paramref name="target" /> 還能活幾秒；不是敵對 NPC、沒有紀錄或估不出來＝false。 </summary>
    internal static bool TryGetSeconds(IGameObject? target, out float seconds)
    {
        seconds = 0;
        if (target is not IBattleNpc npc || !Svc.Framework.IsInFrameworkUpdateThread)
            return false;
        return Table.TryEstimate(npc.EntityId, Environment.TickCount64, out seconds);
    }
}
