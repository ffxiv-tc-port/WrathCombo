#region

using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Ipc.Exceptions;
using ECommons;
using ECommons.DalamudServices;
using ECommons.Logging;
using WrathCombo.AutoRotation;
using WrathCombo.Data.Conflicts;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;

#endregion

namespace WrathCombo.Data;

/// <summary>
///     自動循環的範圍技不波及 BossMod(Reborn) 宣告「範圍技不可波及」的敵人（寶物庫還沒輪到的曼德拉）。
/// </summary>
/// <remarks>
///     只給自動循環用、只在框架執行緒呼叫；清單每幀最多問一次 IPC，只存 EntityId、不跨幀保存遊戲物件。
///     設定關閉、清單為空、BMR 沒載入／沒有這個端點／型別不合／擲例外 ⇒ 一律放行（與沒有這個功能時相同），失敗時退避。
///     形狀判定沿用 <see cref="DeepDungeonPullSafety.InEffectArea" />（同 <c>NumberOfEnemiesInRange</c>）。
/// </remarks>
internal static class BossModAoeAvoid
{
    internal const long MissingBackoffMs = 5_000;
    internal const long FailedBackoffMs = 60_000;
    private const long BlockedLogIntervalMs = 10_000;
    private const long MissingLogIntervalMs = 600_000;
    private const long FailedLogIntervalMs = 60_000;

    private static ulong[] _flagged = [];
    private static DateTime _cachedForFrame;
    private static bool _primed;
    private static long _queryBlockedUntil;
    private static long _missingLogNextAt;
    private static long _failedLogNextAt;
    private static readonly Dictionary<uint, long> BlockedLogNextAt = [];

    private static bool Active =>
        AutoRotationController.cfg?.BossModAoeAvoid == true &&
        Svc.Framework.IsInFrameworkUpdateThread;

    /// <summary> 這一招送出去會不會打到 BMR 標成不可波及的敵人；會＝<see langword="false" />。 </summary>
    /// <param name="hitsTarget"> 這一招直接打 <paramref name="target" />。 </param>
    /// <param name="exemptTarget">
    ///     不管 <paramref name="target" /> 本身（單體預設：目標是玩家或選目標設定挑的，這裡只擋範圍連帶波及的其他敵人）。
    /// </param>
    internal static bool AllowsAction(uint actionId, IGameObject? target, bool hitsTarget, bool exemptTarget)
    {
        if (!Active || !ActionWatching.ActionSheet.TryGetValue(actionId, out var row))
            return true;
        var aoe = row.AttackType.RowId != 0 && row.CastType is 2 or 3 or 4 or 7;
        var checkTarget = hitsTarget && !exemptTarget && target is not null;
        if (!aoe && !checkTarget || LocalPlayer is not { } player)
            return true;

        var flagged = Flagged();
        if (flagged.Length == 0)
            return true;

        if (checkTarget && MechanicHints.IsFlagged(flagged, target))
            return Blocked(actionId, target!);
        if (!aoe)
            return true;

        foreach (var id in flagged)
        {
            if (id > uint.MaxValue || Svc.Objects.SearchByEntityId((uint)id) is not { } o)
                continue;
            if (target is not null && o.EntityId == target.EntityId && (exemptTarget || checkTarget))
                continue;
            if (InArea(row, o, target, player))
                return Blocked(actionId, o);
        }

        return true;
    }

    // CastType 7＝落在自己腳下的地面範圍（土遁之術之類）；深宮那份判定不收它，這裡補上。
    internal static bool InArea(in Lumina.Excel.Sheets.Action row, IGameObject o, IGameObject? target, IGameObject player) =>
        row.CastType == 7
            ? row.CanTargetSelf && PointInCircle(o.Position - player.Position, row.EffectRange + o.HitboxRadius)
            : DeepDungeonPullSafety.InEffectArea(row, o, target, player);

    private static bool Blocked(uint actionId, IGameObject victim)
    {
        var now = Environment.TickCount64;
        if (!BlockedLogNextAt.TryGetValue(actionId, out var next) || now >= next)
        {
            if (BlockedLogNextAt.Count >= 128)
                BlockedLogNextAt.Clear();
            BlockedLogNextAt[actionId] = now + BlockedLogIntervalMs;
            PluginLog.Information(
                $"[AutoRotation][範圍技避讓] 技能 {actionId} 會波及 BossMod(Reborn) 標成不可波及的敵人 {victim.BaseId}(0x{victim.EntityId:X})，" +
                $"這一招先不放；同一招 {BlockedLogIntervalMs / 1000} 秒內不再記。");
        }

        return false;
    }

    private static ulong[] Flagged()
    {
        var frame = Svc.Framework.LastUpdate;
        if (_primed && frame == _cachedForFrame)
            return _flagged;
        _primed = true;
        _cachedForFrame = frame;
        _flagged = [];

        var now = Environment.TickCount64;
        if (now < _queryBlockedUntil)
            return _flagged;
        var query = ResolveQuery();
        if (query is null)
            return _flagged;

        try
        {
            _flagged = query() ?? [];
        }
        catch (IpcNotReadyError)
        {
            _queryBlockedUntil = now + MissingBackoffMs;
            if (now >= _missingLogNextAt)
            {
                _missingLogNextAt = now + MissingLogIntervalMs;
                PluginLog.Information("[AutoRotation][範圍技避讓] BossMod(Reborn) 沒有 BossMod.Hints.AoeAvoidTargets（版本較舊），範圍技照舊施放。");
            }
        }
        catch (Exception e)
        {
            // IpcTypeMismatchError、對方擲出的例外都走這裡；ECommons 的 TryInvoke 攔不到它們。
            _queryBlockedUntil = now + FailedBackoffMs;
            if (now >= _failedLogNextAt)
            {
                _failedLogNextAt = now + FailedLogIntervalMs;
                PluginLog.Information(
                    $"[AutoRotation][範圍技避讓] 呼叫 BossMod.Hints.AoeAvoidTargets 失敗，{FailedBackoffMs / 1000} 秒內範圍技照舊施放：{e.ToStringFull()}");
            }
        }

        return _flagged;
    }

    // BossModReborn 優先、沒裝才退回原版 BossMod（同 DeepDungeonPullSafety）。
    private static Func<ulong[]>? ResolveQuery()
    {
        var reborn = ConflictingPluginsChecks.BossModReborn;
        if (reborn.IpcAvailable)
            return reborn.AoeAvoidQuery;
        var original = ConflictingPluginsChecks.BossMod;
        return original.IpcAvailable ? original.AoeAvoidQuery : null;
    }
}
