using System;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using ECommons.Logging;
using Serilog.Events;
using WrathCombo.CustomComboNS.Functions;

namespace WrathCombo.Data;

// 本檔假設與契約：
// - 只寫 log、不改行為；只在框架執行緒（循環求值）呼叫，不加鎖、不用 EzThrottler。
// - 已記過的區域只讀一次區域編號就返回；Information 關掉時不掃物件表、不組字串。
// - 名牌判斷（InBossEncounter）要走整張物件表且會配置，所以最多每秒一次。

/// <summary> 目標是首領（Rank 2／6）卻 <c>InBossEncounter()</c> 回 false 時記一行 Information，每區域一次。 </summary>
internal static class BossEncounterDiag
{
    internal const string Tag = "[首領判斷]";
    private const long CheckIntervalMs = 1_000;

    private static uint _loggedTerritory;
    private static long _nextCheckMs;

    /// <param name="boss"> 已確定是首領（<c>TargetIsBoss</c>）的目標；這一幀內用完即丟。 </param>
    internal static void Check(IGameObject? boss)
    {
        uint territory = Svc.ClientState.TerritoryType;
        if (territory == _loggedTerritory || boss is not IBattleChara chara)
            return;
        long now = Environment.TickCount64;
        bool inCombat = (chara.StatusFlags & StatusFlags.InCombat) != 0;
        if (!BossEncounterDiagPolicy.Due(territory, _loggedTerritory, Dalamud.EntryPoint.LogLevelSwitch.MinimumLevel <= LogEventLevel.Information,
                now, _nextCheckMs, inCombat, chara.CurrentHp < chara.MaxHp))
            return;
        _nextCheckMs = now + CheckIntervalMs;
        if (CustomComboFunctions.InBossEncounter())
            return;
        _loggedTerritory = territory;
        string kind;
        try { kind = chara.GetNameplateKind().ToString(); }
        catch (Exception e) { kind = $"讀不到（{e.GetType().Name}）"; }
        PluginLog.Information($"{Tag} 目標是首領（BNpcBase {chara.BaseId}，HP {chara.CurrentHp * 100f / chara.MaxHp:F0}%）但名牌判斷不成立：" +
                              $"名牌種類 {kind}，區域 {territory}。雜兵血量門檻已改看目標，不受影響；同區域不再記。");
    }
}
