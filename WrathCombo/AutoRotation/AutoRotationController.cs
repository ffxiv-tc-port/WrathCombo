using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons;
using ECommons.DalamudServices;
using ECommons.ExcelServices;
using ECommons.GameFunctions;
using ECommons.GameHelpers;
using ECommons.Logging;
using ECommons.Throttlers;
using FFXIVClientStructs.FFXIV.Client.Game;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using WrathCombo.Combos;
using WrathCombo.Combos.PvE;
using WrathCombo.Core;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Data.Conflicts;
using WrathCombo.Extensions;
using WrathCombo.Services;
using WrathCombo.Services.IPC_Subscriber;
using WrathCombo.Window.Functions;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
using static WrathCombo.Data.ActionWatching;
using Action = Lumina.Excel.Sheets.Action;
using ActionType = FFXIVClientStructs.FFXIV.Client.Game.ActionType;

#pragma warning disable CS0414 // Field is assigned but its value is never used

namespace WrathCombo.AutoRotation
{
    internal unsafe static class AutoRotationController
    {
        public static AutoRotationConfigIPCWrapper? cfg;

        static long LastHealAt = 0;
        static long LastRezAt = 0;

        // 康復送出後的短鎖：鎖內不重推康復、也不推輸出（BMR 佇列只有一格，輸出會把康復換掉）。
        static long _cleanseLockUntil;
        static long _cleanseSentAt;
        static int _cleanseMisses;
        static long _cleanseBackoffUntil;
        const int CleanseLockMs = 1200;
        const int CleanseBackoffMs = 5000;

        // 復活（含先放的即刻詠唱）送出後的短鎖，理由同康復；放出了就提早解鎖，鎖到期沒放出算一次落空。
        static uint _rezSentId;
        static long _rezSentAt;
        static long _rezLockUntil;
        static int _rezMisses;
        static long _rezBackoffUntil;

        static bool _lockedST = false;
        static bool _lockedAoE = false;

        static DateTime? TimeToHeal;

        const float QueryRange = 30f;

        // 模式以 Enum 往下傳，每傳一次就裝箱一次；同值共用一個裝箱好的物件（內容不可變，判斷照舊用型別比對）。
        private static readonly Enum[] DpsModeBoxes = BoxAll<DPSRotationMode>();
        private static readonly Enum[] HealerModeBoxes = BoxAll<HealerRotationMode>();

        private static Enum[] BoxAll<T>() where T : struct, Enum
        {
            var values = Enum.GetValues<T>();
            var boxes = new Enum[values.Length];
            for (var i = 0; i < values.Length; i++)
                boxes[i] = values[i];
            return boxes;
        }

        private static Enum Boxed(DPSRotationMode m) =>
            (uint)m < (uint)DpsModeBoxes.Length && DpsModeBoxes[(int)m] is DPSRotationMode b && b == m ? DpsModeBoxes[(int)m] : m;

        private static Enum Boxed(HealerRotationMode m) =>
            (uint)m < (uint)HealerModeBoxes.Length && HealerModeBoxes[(int)m] is HealerRotationMode b && b == m ? HealerModeBoxes[(int)m] : m;

        static Func<WrathPartyMember, bool> RezQuery => x =>
            x.BattleChara is not null &&
            x.BattleChara.IsDead &&
            x.BattleChara.IsTargetable &&
            (cfg.HealerSettings.AutoRezOutOfParty || PartyHasObjectOf(GetPartyMembers(), x)) &&
            GetTargetDistance(x.BattleChara) <= QueryRange &&
            !RaiseStatuses.HasAny(x.BattleChara, RaiseStatuses.Transcendent) && // Transcendent Effect
            !RaiseStatuses.HasAny(x.BattleChara, RaiseStatuses.Raised) && // Raise Effect
            !RaiseStatuses.HasAny(x.BattleChara, RaiseStatuses.Unraisable) && // 無法復活
            TimeSpentDead(x.BattleChara.GameObjectId).TotalSeconds > 2 &&
            !(Service.Configuration.RotationConfig.HealerSettings.AutoRezSkipLimitedRaise &&
              RezThrottle.SkipLimitedRaise(x.BattleChara, "自動復活")) &&
            !RezThrottle.Skip(x);

        // 寫成 lambda 會捕獲 x，RezQuery 每問一個人就配置一個閉包；比對式照舊每個隊員重讀一次。
        private static bool PartyHasObjectOf(List<WrathPartyMember> party, WrathPartyMember x)
        {
            foreach (var y in party)
                if (y.GameObjectId == x.BattleChara.GameObjectId)
                    return true;
            return false;
        }

        public static bool LockedST
        {
            get => _lockedST;
            set
            {
                //if (_lockedST != value)
                //    Svc.Log.Debug($"Locked ST updated to {value}");

                _lockedST = value;
            }
        }
        public static bool LockedAoE
        {
            get => _lockedAoE;
            set
            {
                //if (_lockedAoE != value)
                //    Svc.Log.Debug($"Locked AoE updated to {value}");

                _lockedAoE = value;
            }
        }

        private static AoeLockPolicy.MudraOwner _ninjaMudraOwner;
        private static long _ninjaMudraSignAt;

        private static void SetNinjaMudraOwner(AoeLockPolicy.MudraOwner owner)
        {
            _ninjaMudraOwner = owner;
            if (owner != AoeLockPolicy.MudraOwner.None)
                _ninjaMudraSignAt = Environment.TickCount64;
        }

        private static bool NinjaMudraHeldByAoE => _ninjaMudraOwner == AoeLockPolicy.MudraOwner.AoE;

        // 送出紀錄（SendAction）在印送出當下就成立；身上的結印狀態補送出紀錄沒更新到的情況。
        private static bool NinjaInMudra => NIN.InMudra || HasStatusEffect(NIN.Buffs.Mudra);

        // 0＝連段沒給技能；等級與習得任務都要過（同步時看同步後的等級）。
        internal static bool ActionLearnedNow(uint actionId) =>
            actionId != 0 && LocalPlayer is not null && LevelChecked(actionId);

        /// <summary>
        ///     BossMod(Reborn) 的手動動作佇列是不是正在接管我們送出的技能。
        /// </summary>
        /// <remarks>
        ///     BMR 的 <c>ActionManagerEx.UseActionDetour</c> 在
        ///     <c>mode == UseActionMode.None</c> 且動作型別是 <c>Spell</c>／<c>Item</c>
        ///     （<c>BossMod.ActionType.Spell == 1 == CS 的 ActionType.Action</c>，
        ///     也就是本檔所有 <c>UseAction</c> 呼叫）時，會把技能推進它自己的手動佇列，
        ///     然後<b>回傳 <c>false</c></b>、不讓遊戲看到這次呼叫。
        /// </remarks>
        private static bool BossModRebornQueueTakeover =>
            ConflictingPluginsChecks.BossModReborn.ManualQueueTakeover;

        /// <summary>
        ///     這次 <c>ActionManager.UseAction</c> 是否「實際上被接受了」。
        /// </summary>
        /// <param name="ret">
        ///     <c>UseAction</c> 的原始回傳值。
        /// </param>
        /// <returns>
        ///     <c>ret</c> 為真，或 BossMod(Reborn) 的手動佇列正在接管（此時
        ///     <c>ret == false</c> 代表<b>已排隊、稍後由對方送出</b>，不是失敗）。
        /// </returns>
        /// <remarks>
        ///     注意：這裡<b>只改記帳，絕不重送</b>。技能已經在對方佇列裡，重送＝雙重施放。
        ///     兩害相權取其輕：照字面當失敗＝<b>每個節流週期都重打同一發治療</b>，
        ///     而重複 Push 同一個動作還會讓 BMR 進入 emergency 模式（清空佇列裡其他項目、
        ///     強制插隊）；視同成功最壞只是偶爾晚約 1.2 秒（＋詠唱時間）。取後者。
        ///     例外：玩家手動排的同群組技能還在 BMR 佇列、這一發被先擋下沒送＝真的沒排入，照失敗算。
        /// </remarks>
        private static bool ActionAccepted(bool ret) =>
            ret || BossModRebornQueueTakeover && !ActionWatching.LastSendHeldForManual;

        // 同 BaseSelection.Any(IsCombatBypassTarget)、判斷順序相同；非戰鬥時每一輪都問，不建 Where 列舉器。
        // 兩個繞過都不可能成立時直接回 false：不掃物件表（每隻都要做視線檢查）。
        static bool CombatBypass
        {
            get
            {
                if (HuntMarkBypassFor(Svc.Targets.Target))
                    return true;
                if (!cfg.BypassQuest && !(cfg.BypassFATE && InFATE()))
                    return false;
                var priority = DPSTargeting.AnyPriority();
                foreach (var x in Svc.Objects)
                    if (DPSTargeting.InBaseSelection(x, priority) && IsCombatBypassTarget(x))
                        return true;
                return false;
            }
        }

        private static bool IsCombatBypassTarget(IGameObject x) =>
            IsCombatBypassCandidate(cfg.BypassQuest, IsQuestMob(x), cfg.BypassFATE, x.Struct()->FateId, InFATE());

        /// <summary> 可選目標（BaseSelection）裡的這一隻，能不能讓「僅於戰鬥中」被繞過。 </summary>
        /// <remarks> FATE 繞過要「人在 FATE 內」且「這隻本身是 FATE 怪」兩者都成立；只在 FATE 範圍內不夠。 </remarks>
        internal static bool IsCombatBypassCandidate(bool bypassQuest, bool isQuestMob, bool bypassFate,
            uint fateId, bool inFate) =>
            (bypassQuest && isQuestMob) || (bypassFate && fateId != 0 && inFate);

        /// <summary> 會對敵人出招時用：同 <see cref="IsCombatBypassCandidate" />，但 FATE 繞過另要「這一招的目標本身是 FATE 怪」。 </summary>
        /// <remarks> 任務目標繞過不看目標。<paramref name="targetFateId" /> 為 0＝目標不是 FATE 怪或沒有目標。 </remarks>
        internal static bool IsCombatBypassCandidateFor(bool bypassQuest, bool isQuestMob, bool bypassFate,
            uint fateId, bool inFate, uint targetFateId) =>
            IsCombatBypassCandidate(bypassQuest, isQuestMob, bypassFate && targetFateId != 0, fateId, inFate);

        // 對敵人出招的閘門用這支；總閘門仍用 CombatBypass（後面還有補血、復活等不對敵人的動作）。
        private static bool CombatBypassFor(IGameObject? target)
        {
            if (HuntMarkBypassFor(target))
                return true;
            var targetFateId = TargetFateId(target);
            var inFate = InFATE();
            if (!cfg.BypassQuest && !(cfg.BypassFATE && inFate && targetFateId != 0))
                return false;
            foreach (var x in DPSTargeting.BaseSelection)
                if (IsCombatBypassCandidateFor(cfg.BypassQuest, IsQuestMob(x), cfg.BypassFATE, x.Struct()->FateId, inFate, targetFateId))
                    return true;
            return false;
        }

        // 只在取得目標的同一幀呼叫。
        private static uint TargetFateId(IGameObject? target) => target is null ? 0u : target.Struct()->FateId;

        /// <summary> DailyDuty 通緝目標繞過：設定開著、而且這一隻的 GameObjectId 正是 DailyDuty 此刻要求開打的那個值。 </summary>
        internal static bool IsHuntMarkBypass(bool enabled, ulong targetId, ulong requestedId) =>
            enabled && targetId != 0 && targetId == requestedId;

        private static ulong _huntLoggedTarget;

        // 目標是戰鬥 NPC 才去問 DailyDuty（IPC 同一幀最多問一次）；只在取得目標的同一幀呼叫。
        private static bool HuntMarkBypassFor(IGameObject? target)
        {
            if (!cfg.BypassDailyDutyHunt || target is not IBattleNpc)
                return false;
            var targetId = target.GameObjectId;
            var requested = DailyDutyIPC.HuntEngageTargetId();
            if (requested == 0)
                _huntLoggedTarget = 0;
            if (!IsHuntMarkBypass(true, targetId, requested))
                return false;
            if (_huntLoggedTarget != targetId)
            {
                _huntLoggedTarget = targetId;
                PluginLog.Information($"[AutoRotation][通緝目標] DailyDuty 要求開打目標 0x{targetId:X}（{target.Name.TextValue}），「僅於戰鬥中」對這一隻放行");
            }
            return true;
        }

        static bool NotInCombat => !GetPartyMembers().Any(x => x.BattleChara is not null && x.BattleChara.Struct()->InCombat) || PartyEngageDuration().TotalSeconds < cfg.CombatDelay;

        private static bool ShouldSkipAutorotation()
        {
            var stage = PreGateStage();
            if (stage != NoActStage.Rotation)
            {
                DiagReportPreGate(stage);
                return true;
            }

            if (!EzThrottler.Throttle("Autorot", cfg.Throttler))
                return true;

            // 放在節流之後：BMR 最多每個節流間隔被問一次。只擋自動循環，連段替換（玩家按鍵）不經過這裡。
            return Data.BossModHold.ShouldPause(cfg.BossModHoldPause);
        }

        // 順序有意義：Player.Available 要先於 Player.Object 的讀取，前面成立就不看後面。
        private static NoActStage PreGateStage()
        {
            if (!cfg.Enabled) return NoActStage.Disabled;
            if (!Player.Available) return NoActStage.Unavailable;
            if (Player.Object.IsDead) return NoActStage.Dead;
            if (GenericHelpers.IsOccupied()) return NoActStage.Occupied;
            if (Player.Mounted) return NoActStage.Mounted;
            return NoActStage.Rotation;
        }

        #region 不出招診斷（只在框架執行緒讀寫；判定與節流本體在 NoActDiagnostics）

        private static bool _diagFired;
        private static bool _diagFiredMain;
        private static bool _diagMainPass;
        private static NoActStOutcome _diagStOutcome;
        private static int _diagDpsSeen;
        private static int _diagDpsPvpBlocked;
        private static bool _diagTranscendent;
        private static NoActLogGate _diagGate;
        private static long _diagPreGateNextAt;
        private static long _diagRelevanceNextAt;
        private static bool _diagHostileTarget;
        private static bool _diagPlayerInCombat;
        private static long _diagSourceNextAt;
        private static int _diagSourceSkipped;
        private static ulong _diagNotFateTargetId;
        private static uint _diagMovingAct;
        private static CustomComboPreset _diagMovingPreset;
        private static NoActReason _diagLastRaw;
        private static long _diagLastRawAt;
        private static uint _diagCastWindowAct;
        private static CustomComboPreset _diagCastWindowPreset;
        private static uint _diagRangeAct;
        private static ulong _diagRangeTargetId;
        private static long _diagRangeSince;
        private static long _diagRangeLastSeen;
        private static long _diagRangeLastSpanMs;
        private static NoActReason _diagLastEmitted;

        /// <summary> 自動循環最近一次呼叫 UseAction 的預設與時刻（起手診斷用來指認「誰出的招」）。 </summary>
        internal static CustomComboPreset LastUsePreset { get; private set; }
        internal static long LastUseAt { get; private set; }

        private static void NoteUsePreset(CustomComboPreset preset)
        {
            LastUsePreset = preset;
            LastUseAt = Environment.TickCount64;
        }

        private static void DiagBeginTick()
        {
            _diagFired = false;
            _diagFiredMain = false;
            _diagMainPass = false;
            DiagResetPass();
        }

        // 「連擊建議自用技能時繞過」前置輪的單體結果不算數，主輪重新累計。
        private static void DiagEnterMainPass()
        {
            _diagMainPass = true;
            DiagResetPass();
        }

        private static void DiagResetPass()
        {
            _diagStOutcome = NoActStOutcome.None;
            _diagNotFateTargetId = 0;
            _diagMovingAct = 0;
            _diagDpsSeen = 0;
            _diagDpsPvpBlocked = 0;
            _diagTranscendent = false;
        }

        private static void DiagNoteFired()
        {
            _diagFired = true;
            if (_diagMainPass)
                _diagFiredMain = true;
        }

        /// <returns> 恆為 <c>false</c>，讓呼叫端可以直接 <c>return DiagSt(...)</c>。 </returns>
        private static bool DiagSt(bool record, NoActStOutcome outcome)
        {
            if (record && outcome > _diagStOutcome)
                _diagStOutcome = outcome;
            return false;
        }

        // 同一輪記第一個（優先序最高的）被移動擋下的招；只存數值，字串等真的要寫 log 才組。
        private static bool DiagMovingCaster(bool record, uint outAct, CustomComboPreset preset)
        {
            if (record && NoActStOutcome.MovingCaster > _diagStOutcome)
            {
                _diagMovingAct = outAct;
                _diagMovingPreset = preset;
            }
            return DiagSt(record, NoActStOutcome.MovingCaster);
        }

        private static bool DiagCastWindow(bool record, uint outAct, CustomComboPreset preset)
        {
            if (record && NoActStOutcome.CastWindow > _diagStOutcome)
            {
                _diagCastWindowAct = outAct;
                _diagCastWindowPreset = preset;
            }
            return DiagSt(record, NoActStOutcome.CastWindow);
        }

        // 射程與視線分開記；目標只存 id，寫 log 時（同一幀）才重查距離。
        private static bool DiagOutOfRange(bool record, uint outAct, IGameObject? target, bool lineOfSight)
        {
            var outcome = lineOfSight ? NoActStOutcome.OutOfRange : NoActStOutcome.NoLineOfSight;
            if (record && outcome > _diagStOutcome)
            {
                _diagRangeAct = outAct;
                _diagRangeTargetId = target?.GameObjectId ?? 0;
            }
            return DiagSt(record, outcome);
        }

        // 對敵人出招的閘門擋下時用：拿掉「目標是 FATE 怪」條件就會放行的，才算目標不是 FATE 怪。
        private static bool DiagCombatGate(bool record, IGameObject? target)
        {
            if (!record) return false;
            if (!cfg.BypassFATE || !InFATE() || TargetFateId(target) != 0 || !CombatBypass)
                return DiagSt(true, NoActStOutcome.StGate);
            if (target is null)
                return DiagSt(true, NoActStOutcome.NoTarget);
            if (NoActStOutcome.NotFateTarget > _diagStOutcome)
                _diagNotFateTargetId = target.GameObjectId;
            return DiagSt(true, NoActStOutcome.NotFateTarget);
        }

        // 前置判定每幀都會走到；節流器要 3 秒穩定才寫，每 250 毫秒餵一次就夠。
        private static void DiagReportPreGate(NoActStage stage)
        {
            if (stage == NoActStage.Unavailable) return;
            var now = Environment.TickCount64;
            if (now < _diagPreGateNextAt) return;
            _diagPreGateNextAt = now + 250;
            DiagOffer(now, NoActDiagnostics.ClassifyRaw(stage, false, NoActStOutcome.None, 0, 0, false));
        }

        private static void DiagEndTick(NoActStage stage)
        {
            var now = Environment.TickCount64;
            if (_diagFiredMain && !InCombat())
                DiagReportGateSource(now);

            DiagOffer(now, NoActDiagnostics.ClassifyRaw(stage, _diagFired, _diagStOutcome,
                _diagDpsSeen, _diagDpsPvpBlocked, _diagTranscendent));
        }

        private static void DiagOffer(long now, NoActReason raw)
        {
            _diagLastRaw = raw;
            _diagLastRawAt = now;
            // 射程／視線問題的持續時間：中間夾不到 1 秒的其他狀態（GCD 轉動等）不算中斷。
            if (raw is NoActReason.OutOfRange or NoActReason.NoLineOfSight)
            {
                if (_diagRangeSince != 0 && now - _diagRangeLastSeen > 1000)
                {
                    _diagRangeLastSpanMs = _diagRangeLastSeen - _diagRangeSince;
                    _diagRangeSince = 0;
                }
                if (_diagRangeSince == 0)
                    _diagRangeSince = now;
                _diagRangeLastSeen = now;
            }
            else if (_diagRangeSince != 0 && now - _diagRangeLastSeen > 1000)
            {
                _diagRangeLastSpanMs = _diagRangeLastSeen - _diagRangeSince;
                _diagRangeSince = 0;
            }
            var reason = raw;
            if (NoActDiagnostics.IsComplaint(raw))
            {
                if (now >= _diagRelevanceNextAt)
                {
                    _diagRelevanceNextAt = now + 250;
                    _diagHostileTarget = Svc.Targets.Target is IBattleChara { IsDead: false } t && t.IsHostile();
                    _diagPlayerInCombat = InCombat();
                }

                reason = NoActDiagnostics.ApplyRelevance(raw, _diagHostileTarget, _diagPlayerInCombat);
            }

            if (!_diagGate.Offer(now, reason, out var emitted, out var skipped))
                return;

            var text = NoActDiagnostics.Describe(emitted);
            var detail = DiagDetail(emitted);
            if (detail.Length > 0)
                text += "：" + detail;
            // 射程／視線問題結束（恢復出招、目標死亡、脫戰都算）時補上它持續了多久：「原地發呆到打完」要看得出來。
            if (_diagLastEmitted is NoActReason.OutOfRange or NoActReason.NoLineOfSight &&
                emitted is not (NoActReason.OutOfRange or NoActReason.NoLineOfSight))
                text += _diagRangeSince != 0
                    ? $"（前一段射程／視線問題已持續 {(now - _diagRangeSince) / 1000f:f1} 秒）"
                    : _diagRangeLastSpanMs > 0 ? $"（前一段射程／視線問題持續 {_diagRangeLastSpanMs / 1000f:f1} 秒）" : "";
            if (skipped > 0)
                text += $"（上一行之後另有 {skipped} 種狀態因頻率上限未記錄）";
            _diagLastEmitted = emitted;
            PluginLog.Information($"[AutoRotation][不出招] {text}");
        }

        // 細節只是輔助判讀，取不到不可以讓自動循環本身擲例外。
        private static string DiagDetail(NoActReason reason)
        {
            try
            {
                return reason switch
                {
                    NoActReason.NotInCombat => DiagNotInCombatDetail(),
                    NoActReason.NoTarget => $"目標選擇模式 {cfg.DPSRotationMode}",
                    NoActReason.NotFateTarget => DiagNotFateTargetDetail(),
                    NoActReason.MovingCaster => _diagMovingAct == 0
                        ? ""
                        : $"{_diagMovingAct.ActionName()}（{_diagMovingAct}，{_diagMovingPreset}）",
                    NoActReason.CastWindow => _diagCastWindowAct == 0
                        ? ""
                        : $"{_diagCastWindowAct.ActionName()}（{_diagCastWindowAct}，{_diagCastWindowPreset}），" +
                          $"詠唱 {ActionManager.GetAdjustedCastTime(ActionType.Action, _diagCastWindowAct) / 1000f:f2} 秒，" +
                          $"BMR 上限 {(CastWindow.Seconds() is { } w ? $"{w:f2} 秒" : "無")}",
                    NoActReason.OutOfRange or NoActReason.NoLineOfSight => DiagRangeDetail(),
                    _ => "",
                };
            }
            catch (Exception ex)
            {
                return $"細節取得失敗（{ex.GetType().Name}）";
            }
        }

        // 與記下 ID 的那一輪同一幀呼叫，用 ID 重查物件；BMR 導航狀態只在寫 log 時問一次。
        private static string DiagRangeDetail()
        {
            var sb = new StringBuilder();
            if (_diagRangeAct != 0)
                sb.Append(_diagRangeAct.ActionName()).Append('（').Append(_diagRangeAct).Append("），");
            if (_diagRangeTargetId != 0 && Svc.Objects.SearchById(_diagRangeTargetId) is { } t)
                sb.Append("目標「").Append(t.Name.TextValue).Append("」距離 ").Append(GetTargetDistance(t).ToString("f1"))
                    .Append(" 米（射程 ").Append(_diagRangeAct != 0 && ActionWatching.ActionSheet.TryGetValue(_diagRangeAct, out var row) ? row.Range : -1)
                    .Append("），");
            if (_diagRangeSince != 0)
                sb.Append("已持續 ").Append(((Environment.TickCount64 - _diagRangeSince) / 1000f).ToString("f1")).Append(" 秒，");
            sb.Append("移動中＝").Append(TimeMoving.TotalMilliseconds > 0 ? "是" : "否");
            sb.Append("，BMR 導航中＝").Append(BmrNavigatingText());
            if (Player.JobId == RDM.JobID)
                sb.Append("，").Append(RDM.Corpsacorps.ActionName()).Append(" 剩 ").Append(GetRemainingCharges(RDM.Corpsacorps))
                    .Append(" 次（下一次 ").Append(GetCooldownChargeRemainingTime(RDM.Corpsacorps).ToString("f1")).Append(" 秒）");
            sb.Append("，").Append(DiagContentText());
            return sb.ToString();
        }

        // 區域與內容類型、隊伍組成：分得出個人副本／親信（NPC）四人本與一般副本。
        private static string DiagContentText()
        {
            var territory = Svc.ClientState.TerritoryType;
            var sb = new StringBuilder();
            sb.Append("區域 ").Append(territory);
            if (Svc.Data.GetExcelSheet<Lumina.Excel.Sheets.TerritoryType>().TryGetRow(territory, out var row))
            {
                sb.Append("（用途 ").Append(row.TerritoryIntendedUse.RowId);
                if (row.ContentFinderCondition.RowId != 0 && row.ContentFinderCondition.ValueNullable is { } cfc)
                    sb.Append("、內容類型 ").Append(cfc.ContentType.RowId).Append("「").Append(cfc.Name.ExtractText()).Append("」");
                sb.Append('）');
            }
            var members = GetPartyMembers();
            var npcs = members.Count(x => x.BattleChara is not null and not IPlayerCharacter);
            sb.Append("，隊伍 ").Append(members.Count).Append(" 人（NPC ").Append(npcs).Append('）');
            return sb.ToString();
        }

        private static string BmrNavigatingText()
        {
            var source = ConflictingPluginsChecks.PreferredBossMod;
            if (source is null)
                return "沒載入";
            try
            {
                return source.AiIsNavigatingQuery() ? "是" : "否";
            }
            catch (Exception e)
            {
                return $"讀不到（{e.GetType().Name}）";
            }
        }

        // 與記下 ID 的那一輪同一幀呼叫，用 ID 重查物件。
        private static string DiagNotFateTargetDetail()
        {
            var sb = new StringBuilder();
            sb.Append("目標選擇模式 ").Append(cfg.DPSRotationMode);
            if (_diagNotFateTargetId != 0 && Svc.Objects.SearchById(_diagNotFateTargetId) is { } t)
                sb.Append("，被擋下的目標「").Append(t.Name.TextValue).Append("」");
            sb.Append("，優先選擇 FATE 目標=").Append(cfg.DPSSettings.FATEPriority ? "開" : "關");
            return sb.ToString();
        }

        private static string DiagNotInCombatDetail()
        {
            var sb = new StringBuilder();
            sb.Append("FATE 目標繞過=").Append(cfg.BypassFATE ? "開" : "關")
                .Append("，人在 FATE 內（等級已同步）=").Append(InFATE() ? "是" : "否")
                .Append("，可選目標裡有 FATE 怪=")
                .Append(DPSTargeting.BaseSelection.Any(x => x.Struct()->FateId != 0) ? "是" : "否")
                .Append("，任務目標繞過=").Append(cfg.BypassQuest ? "開" : "關")
                .Append("，DailyDuty 通緝目標繞過=").Append(cfg.BypassDailyDutyHunt ? "開" : "關");
            if (cfg.BypassDailyDutyHunt)
            {
                var requested = DailyDutyIPC.HuntEngageTargetId();
                sb.Append(requested == 0
                    ? "（DailyDuty 沒有要求開打）"
                    : Svc.Targets.Target?.GameObjectId == requested
                        ? $"（DailyDuty 要求開打 0x{requested:X}＝目前目標）"
                        : $"（DailyDuty 要求開打 0x{requested:X}，不是目前目標）");
            }
            if (cfg.CombatDelay > 0)
                sb.Append("，開戰延遲 ").Append(cfg.CombatDelay).Append(" 秒");
            if (Svc.Targets.Target is IBattleNpc npc)
                sb.Append("，目標「").Append(npc.Name.TextValue).Append("」")
                    .Append(DiagPlateText(npc.GetNameplateKind()))
                    .Append(npc.Struct()->FateId != 0 ? "、是 FATE 怪" : "、不是 FATE 怪");
            return sb.ToString();
        }

        private static string DiagPlateText(NameplateKind kind) => kind switch
        {
            NameplateKind.HostileNotEngaged => "未交戰",
            NameplateKind.HostileEngagedSelfDamaged or NameplateKind.HostileEngagedSelfUndamaged => "與你的隊伍交戰中",
            NameplateKind.HostileEngagedOther => "與其他人交戰中",
            NameplateKind.Dead => "已死亡",
            _ => $"名牌類型 {(int)kind}",
        };

        // 只在主輪出了招、自己卻還不在戰鬥中時才進來（每次開打最多幾次）。
        private static void DiagReportGateSource(long now)
        {
            var source = DiagGateSource();
            if (!NoActDiagnostics.IsSuspiciousGateSource(source)) return;
            if (now < _diagSourceNextAt)
            {
                _diagSourceSkipped++;
                return;
            }

            _diagSourceNextAt = now + 60_000;
            var skipped = _diagSourceSkipped;
            _diagSourceSkipped = 0;
            var tail = skipped > 0 ? $"（上一行之後同類另有 {skipped} 次未記錄）" : "";
            PluginLog.Information($"[AutoRotation][開打依據] 自己不在戰鬥中，自動循環仍出招：{NoActDiagnostics.DescribeGateSource(source)}{tail}");
        }

        private static NoActGateSource DiagGateSource()
        {
            Span<ulong> slots = stackalloc ulong[7];
            var slotCount = 0;
            for (var i = 2; i <= 8; i++)
                if (CustomComboNS.SimpleTarget.GetPartyMemberInSlotSlot(i) is { } slotMember)
                    slots[slotCount++] = slotMember.GameObjectId;

            var selfId = Player.Object.GameObjectId;
            bool self = false, slot = false, nonSlot = false, npc = false;
            foreach (var member in GetPartyMembers())
            {
                var chara = member.BattleChara;
                if (chara is null || !chara.Struct()->InCombat) continue;
                if (chara.GameObjectId == selfId) self = true;
                else if (member.IsOutOfPartyNPC) npc = true;
                else if (slots[..slotCount].Contains(chara.GameObjectId)) slot = true;
                else nonSlot = true;
            }

            var engageDelayBlocking = PartyEngageDuration().TotalSeconds < cfg.CombatDelay;
            var source = NoActDiagnostics.ClassifyGateSource(cfg.InCombatOnly, engageDelayBlocking,
                self, InCombat(), slot, nonSlot, npc, false, false);
            if (source != NoActGateSource.Unknown)
                return source;

            // 繞過依據要掃 BaseSelection，只在其他依據都不成立時才算；判定與 CombatBypass 共用同一支。
            var selection = DPSTargeting.BaseSelection;
            var fate = selection.Any(x => IsCombatBypassCandidate(false, false, cfg.BypassFATE, x.Struct()->FateId, InFATE()));
            var quest = selection.Any(x => IsCombatBypassCandidate(cfg.BypassQuest, IsQuestMob(x), false, 0, false));
            source = NoActDiagnostics.ClassifyGateSource(cfg.InCombatOnly, engageDelayBlocking,
                self, InCombat(), slot, nonSlot, npc, fate, quest);
            return source == NoActGateSource.Unknown && HuntMarkBypassFor(Svc.Targets.Target)
                ? NoActGateSource.DailyDutyHuntBypass
                : source;
        }

        #endregion

        #region 赤魔接戰：「僅於戰鬥中」的例外（只在框架執行緒）

        private enum EngageGateNote : byte
        {
            None,
            NoBypass,
            NoTarget,
            TargetNotFate,
            Busy,
            NotOffered,
            Unusable,
            Rejected,
            Sent,
        }

        private static EngageGateNote _engageNote;
        private static long _engageNoteAt;
        private static uint _engageNoteStatus;
        private static ulong _engageLoggedTarget;

        // AoE 在前，與 ProcessAutoActions 的順序相同。
        private static readonly CustomComboPreset[] EngagePresets = [CustomComboPreset.RDM_AoE_DPS, CustomComboPreset.RDM_ST_DPS];

        private static void NoteEngage(EngageGateNote note, uint status = 0)
        {
            _engageNote = note;
            _engageNoteAt = Environment.TickCount64;
            _engageNoteStatus = status;
        }

        /// <summary>
        ///     「僅於戰鬥中」擋下整輪時唯一的例外：赤魔接戰這一幀交給目標的接戰動作，目標照 FATE 目標繞過的條件
        ///     （開著、人在 FATE 內、目標是 FATE 怪）就只送那一發，其餘一律照舊不出招。
        /// </summary>
        /// <remarks> 可選目標清單受「最大距離」「只打已在戰鬥中的目標」限制，射程內但較遠的接戰目標進不去，總閘門不會因它放行。 </remarks>
        private static bool TryEngagePastCombatGate(Dictionary<CustomComboPreset, bool> autoActions)
        {
            if (Player.Job != Job.RDM)
                return false;
            var inFate = InFATE();
            if (!cfg.BypassFATE || !inFate)
            {
                NoteEngage(EngageGateNote.NoBypass);
                return false;
            }

            var target = AutoRotationHelper.GetSingleTarget(Boxed(cfg.DPSRotationMode));
            if (target is null)
            {
                NoteEngage(EngageGateNote.NoTarget);
                return false;
            }

            var fateId = TargetFateId(target);
            if (fateId == 0)
            {
                NoteEngage(EngageGateNote.TargetNotFate);
                return false;
            }

            if (Player.Object.CurrentCastTime > 0 || ActionManager.Instance()->AnimationLock > 0 || HasStatusEffect(418))
            {
                NoteEngage(EngageGateNote.Busy);
                return false;
            }

            var frame = Svc.Framework.LastUpdate.Ticks;
            var targetId = target.GameObjectId;
            foreach (var preset in EngagePresets)
            {
                if (!autoActions.TryGetValue(preset, out var on) || !on)
                    continue;
                var attributes = preset.Attributes();
                if (attributes is not { AutoAction: { IsHeal: false } auto, ReplaceSkill: not null })
                    continue;

                uint gameAct = attributes.ReplaceSkill.ActionIDs.First();
                if (auto.IsAoE)
                {
                    var aoeTargets = cfg.DPSSettings.DPSAoETargets;
                    if (aoeTargets == null || DeepDungeonAoeSpare.ThresholdCount(OriginalHook(gameAct), target) < aoeTargets)
                        continue;
                }

                var combo = AutoRotationHelper.InvokeCombo(preset, attributes, ref gameAct, target);
                if (!RDM.Engage.PassesCombatGate(RDM.EngageState, targetId, combo, frame, cfg.BypassFATE, inFate, fateId))
                {
                    NoteEngage(EngageGateNote.NotOffered);
                    continue;
                }

                var outAct = OriginalHook(combo);
                var status = ActionManager.Instance()->GetActionStatus(ActionType.Action, outAct);
                var hostile = ActionSheet[outAct].CanTargetHostile;
                if (!CanQueue(outAct) || status != 0 || hostile && !IsInLineOfSight(target))
                {
                    NoteEngage(EngageGateNote.Unusable, status);
                    return false;
                }

                Svc.Targets.Target = target;
                var accepted = ActionAccepted(ActionManager.Instance()->UseAction(ActionType.Action,
                    Service.ActionReplacer.getActionHook?.IsEnabled == true ? gameAct : outAct,
                    hostile ? targetId : Player.Object.GameObjectId));
                NoteEngage(accepted ? EngageGateNote.Sent : EngageGateNote.Rejected);
                if (accepted && _engageLoggedTarget != targetId)
                {
                    _engageLoggedTarget = targetId;
                    PluginLog.Information($"[AutoRotation][赤魔接戰] 自己不在戰鬥中、「僅於戰鬥中」開著：照 FATE 目標繞過，" +
                        $"只送接戰動作「{outAct.ActionName()}」（目標：{target.Name.TextValue} 0x{targetId:X}，F.A.T.E. {fateId}）");
                }
                return accepted;
            }

            return false;
        }

        /// <summary> 給接戰沒送出的診斷行：自動循環最後一次的不出招原因，以及接戰例外最後的結果（不受診斷去抖影響）。 </summary>
        internal static string EngageGateSummary(long now)
        {
            var raw = _diagLastRawAt == 0
                ? "沒有紀錄"
                : $"{NoActDiagnostics.Describe(_diagLastRaw)}（{(now - _diagLastRawAt) / 1000.0:0.0} 秒前）";
            var engage = _engageNote switch
            {
                EngageGateNote.None => "沒有走到",
                EngageGateNote.NoBypass => "FATE 目標繞過關著或人不在 FATE 內",
                EngageGateNote.NoTarget => "沒有目標",
                EngageGateNote.TargetNotFate => "目標不是 F.A.T.E. 怪",
                EngageGateNote.Busy => "詠唱中、動畫鎖或無敵中",
                EngageGateNote.NotOffered => "這一幀沒有交出接戰動作",
                EngageGateNote.Unusable => $"遊戲不讓放或看不到目標（狀態碼 {_engageNoteStatus}）",
                EngageGateNote.Rejected => "送出被拒",
                _ => "已送出",
            };
            if (_engageNote != EngageGateNote.None)
                engage += $"（{(now - _engageNoteAt) / 1000.0:0.0} 秒前）";
            return $"{raw}；「僅於戰鬥中」的接戰例外：{engage}";
        }

        #endregion

        /// <summary> 自動循環本體正在跑（只在框架執行緒讀寫）；讓連段分得出呼叫來自自動循環還是快捷列圖示。 </summary>
        internal static bool InRotation;

        internal static void Run()
        {
            cfg ??= new AutoRotationConfigIPCWrapper(Service.Configuration.RotationConfig);
          
            // Early exit for all conditions that should prevent autorotation
            if (!ShouldSkipAutorotation())
            {
                InRotation = true;
                try
                {
                    RunRotation();
                }
                finally
                {
                    InRotation = false;
                    ManualPressDiag.DirectPath = null;
                }
            }

            // 每幀都要跑：自動循環停掉、被節流或跳過的幀也要能放掉接近要求。
            BossModApproach.Update();
        }

        // 每一輪都會跑：不要用 lambda 捕獲區域變數（下面的 _），閉包類別會在方法入口就配置。
        private static void RunRotation()
        {
            uint _ = 0;
            var autoActions = Presets.GetJobAutorots;
            Data.DashSafety.AutoPresets = autoActions;
            DiagBeginTick();
            RestoreTargetAfterHeal();

            // Pre-emptive HoT for healers
            if (cfg.HealerSettings.PreEmptiveHoT && Player.Job is Job.CNJ or Job.WHM or Job.AST)
            {
                ManualPressDiag.DirectPath = "預先放持續回復";
                PreEmptiveHot();
                ManualPressDiag.DirectPath = null;
            }

            // Bypass buffs logic
            if (cfg.BypassBuffs && NotInCombat)
            {
                if (ProcessAutoActions(autoActions, ref _, false, true))
                {
                    DiagEndTick(NoActStage.Processed);
                    return;
                }
            }

            DiagEnterMainPass();

            // Only run in combat if required
            if (cfg.InCombatOnly && NotInCombat && !CombatBypass)
            {
                TryEngagePastCombatGate(autoActions);
                DiagEndTick(NoActStage.NotInCombat);
                return;
            }

            // Healer logic
            bool isHealer = Player.Object.GetRole() is CombatRole.Healer;
            var healTarget = isHealer ? AutoRotationHelper.GetSingleTarget(Boxed(cfg.HealerRotationMode)) : null;

            bool aoeheal = isHealer
                && HealerTargeting.CanAoEHeal()
                && HasAutoHeal(autoActions, true);

            bool needsHeal = ((healTarget != null
                && HasAutoHeal(autoActions, false))
                || aoeheal)
                && isHealer;

            if (needsHeal && TimeToHeal is null)
                TimeToHeal = DateTime.Now;
            else if (!needsHeal)
                TimeToHeal = null;

            // Check if any healing action is ready
            bool actCheck = false;
            foreach (var pair in autoActions)
            {
                var attr = pair.Key.Attributes();
                if (attr?.AutoAction?.IsHeal == true && ActionReady(AutoRotationHelper.InvokeCombo(pair.Key, attr, ref _)))
                {
                    actCheck = true;
                    break;
                }
            }

            bool canHeal = TimeToHeal is not null
                && (DateTime.Now - TimeToHeal.Value).TotalSeconds >= cfg.HealerSettings.HealDelay
                && actCheck;

            // Don't act if currently casting
            if (Player.Object?.CurrentCastTime > 0)
            {
                DiagEndTick(NoActStage.Busy);
                return;
            }

            // Healer cleanse/rez logic
            if (isHealer || (Player.Job is Job.SMN or Job.RDM && cfg.HealerSettings.AutoRezDPSJobs) || OccultCrescent.ReviveEnabledAndUsable)
            {
                // 有人要補時只清致命狀態（死亡宣告這類），其餘照舊等補完再清。
                ManualPressDiag.DirectPath = "自動康復";
                if (cfg.HealerSettings.AutoCleanse && isHealer && CleanseParty(lethalOnly: needsHeal))
                {
                    DiagEndTick(NoActStage.Busy);
                    return;
                }

                ManualPressDiag.DirectPath = "自動復活";
                if (!needsHeal && cfg.HealerSettings.AutoRez && RezParty())
                {
                    DiagEndTick(NoActStage.Busy);
                    return;
                }
                ManualPressDiag.DirectPath = null;
            }

            // SGE Kardia logic
            if (Player.Job is Job.SGE && cfg.HealerSettings.ManageKardia)
            {
                ManualPressDiag.DirectPath = "心關目標";
                UpdateKardiaTarget();
                ManualPressDiag.DirectPath = null;
            }

            // Don't act if animation locked (beyond the queue window)
            if (ActionManager.Instance()->AnimationLock > cfg.QueueWindow)
            {
                DiagEndTick(NoActStage.Busy);
                return;
            }

            // Reset locks if no action for 3 seconds
            if (TimeSinceLastAction.TotalSeconds >= 3)
            {
                LockedAoE = false;
                LockedST = false;
                _ninjaMudraOwner = AoeLockPolicy.MudraOwner.None;
            }

            ProcessAutoActions(autoActions, ref _, canHeal, false);
            DiagEndTick(canHeal ? NoActStage.Healing : NoActStage.Processed);
        }

        #region 單體治療後換回原本的敵人目標

        // 單體治療要把選中的目標換成隊友：遊戲送出時重算連擊與重定向，靠治療集合裡的「選中的目標」找到同一位隊友，
        // 所以不能不換；改成補完再換回。只存 ID、每次重查，不跨幀保存物件。
        private static ulong _healRestoreEnemyId;
        private static ulong _healRestoreAllyId;
        private static long _healRestoreUntil;
        private const long HealRestoreWindowMs = 10_000;

        private static void NoteHealRetarget(IGameObject? healTarget)
        {
            if (healTarget is null || !Service.Configuration.RotationConfig.HealerSettings.RestoreTargetAfterHeal)
                return;

            // 連續補好幾個人時，換回的是第一次補之前的那隻敵人。
            if (Svc.Targets.Target is IBattleChara { IsDead: false } prev && prev.IsHostile())
                _healRestoreEnemyId = prev.GameObjectId;
            if (_healRestoreEnemyId == 0)
                return;
            _healRestoreAllyId = healTarget.GameObjectId;
            _healRestoreUntil = Environment.TickCount64 + HealRestoreWindowMs;
        }

        private static void RestoreTargetAfterHeal()
        {
            if (_healRestoreEnemyId == 0)
                return;

            var now = Environment.TickCount64;
            // 治療還在排隊或詠唱中就先不換：送出時要靠選中的目標找到同一位隊友。
            if (now <= _healRestoreUntil &&
                (now < LastHealAt || ActionManager.Instance()->ActionQueued || Player.Object.IsCasting()))
                return;

            var enemyId = _healRestoreEnemyId;
            _healRestoreEnemyId = 0;
            if (now > _healRestoreUntil)
                return;

            // 玩家自己換過目標（不是剛才補的那位隊友）就不動。
            if (Svc.Targets.Target?.GameObjectId != _healRestoreAllyId)
                return;

            if (GameObjectExtensions.FindObjectById(enemyId) is IBattleChara { IsDead: false, IsTargetable: true } enemy &&
                enemy.IsHostile())
                Svc.Targets.Target = enemy;
        }

        #endregion

        // 有沒有開著自動模式的治療預設；aoe＝true 找範圍治療，false 找非範圍治療。
        private static bool HasAutoHeal(Dictionary<CustomComboPreset, bool> autoActions, bool aoe)
        {
            foreach (var pair in autoActions)
            {
                var auto = pair.Key.Attributes()?.AutoAction;
                if (auto?.IsHeal == true && (auto.IsAoE == true) == aoe)
                    return true;
            }

            return false;
        }

        private static bool ProcessAutoActions(Dictionary<CustomComboPreset, bool> autoActions, ref uint _, bool canHeal, bool stOnly)
        {
            if (_ninjaMudraOwner != AoeLockPolicy.MudraOwner.None)
                _ninjaMudraOwner = AoeLockPolicy.HeldMudraOwner(_ninjaMudraOwner, NinjaInMudra,
                    Environment.TickCount64 - _ninjaMudraSignAt);

            // 兩輪走訪＝原本的穩定排序（先 AoE、再單體，各自照字典順序），不配置；本體不改 autoActions。
            for (var aoePass = 1; aoePass >= 0; aoePass--)
            foreach (var pair in autoActions)
            {
                var preset = pair.Key;
                var attributes = preset.Attributes();
                if (attributes is not { AutoAction: { } action, ReplaceSkill: not null } ||
                    action.IsHeal != canHeal ||
                    (stOnly && action.IsAoE) ||
                    action.IsAoE != (aoePass == 1))
                    continue;

                if (!action.IsHeal)
                    _diagDpsSeen++;

                // Skip if locked
                if ((action.IsAoE && LockedST) || (!action.IsAoE && LockedAoE))
                    continue;

                // Skip if rez invuln is up
                if (!action.IsHeal && HasStatusEffect(418))
                {
                    _diagTranscendent = true;
                    continue;
                }

                uint gameAct = attributes.ReplaceSkill!.ActionIDs.First();

                // Skip if action is unavailable
                if (ActionManager.Instance()->GetActionStatus(ActionType.Action, gameAct) == 639)
                {
                    if (!action.IsHeal)
                        _diagDpsPvpBlocked++;
                    continue;
                }

                // 不動範圍鎖：同職業另一個範圍預設可能已經合法上鎖。
                if (AoeLockPolicy.SkipForUnlearnedTrigger(action.IsAoE, action.IsHeal, ActionLearnedNow(gameAct)))
                    continue;

                // 單體開始結的印由單體結完；這一職業的範圍預設全都讓位，所以鎖可以直接放。
                if (action.IsAoE && !action.IsHeal && AoeLockPolicy.YieldsToMudraOwner(_ninjaMudraOwner, true))
                {
                    LockedAoE = false;
                    continue;
                }

                var outAct = OriginalHook(AutoRotationHelper.InvokeCombo(preset, attributes, ref _));
                if (!CanQueue(outAct) && outAct is not All.SavageBlade)
                {
                    // 上一輪留下的範圍鎖會把下面的單體整輪擋掉，直到 3 秒沒出招才解。
                    if (AoeLockPolicy.ReleaseForUnlearned(action.IsAoE, action.IsHeal, false, ActionLearnedNow(outAct)))
                        LockedAoE = false;
                    continue;
                }

                if (action.IsHeal)
                {
                    AutomateHealing(preset, attributes, gameAct);
                    continue;
                }

                // Tank logic
                if (Player.Object?.GetRole() is CombatRole.Tank)
                {
                    AutomateTanking(preset, attributes, gameAct);
                    continue;
                }

                // DPS logic
                if (!action.IsHeal && AutomateDPS(preset, attributes, gameAct))
                    return false;
            }

            return false;
        }

        private static void PreEmptiveHot()
        {
            if (PartyInCombat() || Svc.Targets.FocusTarget is null || (InDuty() && !Svc.DutyState.IsDutyStarted))
                return;

            ushort regenBuff = Player.Job switch
            {
                Job.AST => AST.Buffs.AspectedBenefic,
                Job.CNJ or Job.WHM => WHM.Buffs.Regen,
                _ => 0
            };

            uint regenSpell = Player.Job switch
            {
                Job.AST => AST.AspectedBenefic,
                Job.CNJ or Job.WHM => WHM.Regen,
                _ => 0
            };

            if (regenSpell != 0 && !JustUsed(regenSpell, 4) && Svc.Targets.FocusTarget != null && (!HasStatusEffect(regenBuff, out var regen, Svc.Targets.FocusTarget) || regen?.RemainingTime <= 5f))
            {
                var query = Svc.Objects.Where(x => !x.IsDead && x.IsTargetable && x.IsHostile());
                if (!query.Any())
                    return;

                if (query.Min(x => GetTargetDistance(x, Svc.Targets.FocusTarget)) <= QueryRange)
                {
                    var spell = ActionManager.Instance()->GetAdjustedActionId(regenSpell);

                    if (Svc.Targets.FocusTarget.IsDead)
                        return;

                    if (!ActionReady(spell))
                        return;

                    if (ActionManager.CanUseActionOnTarget(spell, Svc.Targets.FocusTarget.Struct()) && !OutOfRange(spell, Player.Object, Svc.Targets.FocusTarget) && ActionManager.Instance()->GetActionStatus(ActionType.Action, spell) == 0)
                    {
                        ActionManager.Instance()->UseAction(ActionType.Action, regenSpell, Svc.Targets.FocusTarget.GameObjectId);
                        return;
                    }
                }
            }
        }

        private static long _rezSelfSafetyLoggedAt;

        /// <summary> 見 <see cref="RezSelfSafetyPolicy.HoldRez" />；血量沒低於門檻就不掃物件表。 </summary>
        private static bool SelfAtRiskForRez()
        {
            int threshold = Service.Configuration.RotationConfig.HealerSettings.AutoRezSelfSafetyHpp;
            float hp = PlayerHealthPercentageHp();
            if (!RezSelfSafetyPolicy.NeedsAttackerCount(threshold, hp))
                return false;
            int attackers = EnemiesTargetingMe(RezSelfSafetyPolicy.MinAttackers);
            if (!RezSelfSafetyPolicy.HoldRez(threshold, hp, attackers))
                return false;
            long now = Environment.TickCount64;
            if (now - _rezSelfSafetyLoggedAt >= 15_000)
            {
                _rezSelfSafetyLoggedAt = now;
                PluginLog.Information($"[AutoRez] 自己血量 {hp:F0}%（門檻 {threshold}%）且被 {attackers} 隻以上敵人選中，先不拉人。15 秒內不再記。");
            }
            return true;
        }

        /// <summary> 選中自己、可選取、活著的敵對物件數，數到 <paramref name="stopAt" /> 就停；用索引走物件表，不配置。 </summary>
        private static int EnemiesTargetingMe(int stopAt)
        {
            ulong myId = Player.Object.GameObjectId;
            int n = 0;
            var table = Svc.Objects;
            for (int i = 0; i < table.Length && n < stopAt; i++)
            {
                var o = table[i];
                if (o is IBattleNpc npc && !npc.IsDead && npc.IsTargetable && npc.TargetObjectId == myId && npc.IsHostile())
                    n++;
            }
            return n;
        }

        /// <returns> true＝這一節拍已被復活佔用（剛送出即刻詠唱／復活，或仍在送出後的短鎖內），呼叫端不可再推別的動作。 </returns>
        private static bool RezParty()
        {
            var now = Environment.TickCount64;
            if (_rezSentAt != 0)
            {
                var executed = ActionTimestamps.TryGetValue(_rezSentId, out var usedAt) && usedAt >= _rezSentAt;
                if (!executed && now < _rezLockUntil)
                    return true;
                if (executed)
                    _rezMisses = 0;
                else if (++_rezMisses >= 2)
                {
                    _rezMisses = 0;
                    _rezBackoffUntil = now + CleanseBackoffMs;
                }
                _rezSentAt = 0;
            }

            if (now < _rezBackoffUntil || HasStatusEffect(418)) return false;
            uint resSpell =
                OccultCrescent.ReviveEnabledAndUsable
                ? OccultCrescent.Revive
                : Player.Job switch
            {
                Job.CNJ or Job.WHM => WHM.Raise,
                Job.SCH or Job.SMN => SCH.Resurrection,
                Job.AST => AST.Ascend,
                Job.SGE => SGE.Egeiro,
                Job.RDM => RDM.Verraise,
                _ => 0,
            };

            if (resSpell == 0)
                return false;

            if (Player.Object.CurrentMp >= GetResourceCost(resSpell) && ActionReady(resSpell))
            {
                var timeSinceLastRez = TimeSinceLastSuccessfulCast(resSpell);
                if ((timeSinceLastRez != -1f && timeSinceLastRez < 4f) || Player.Object.IsCasting())
                    return false;

                if (Player.Job is Job.RDM && resSpell == RDM.Verraise && RdmPolicyOn(out var reserve, out var emergency, out var priority))
                    return !SelfAtRiskForRez() && RdmRez(resSpell, now, reserve, emergency, priority);

                if (FirstRezTarget() is { } member)
                {
                    if (SelfAtRiskForRez())
                        return false;

                    if (resSpell == OccultCrescent.Revive)
                    {
                        ClearQueuedRez(resSpell);
                        ActionManager.Instance()->UseAction(ActionType.Action, resSpell, member.BattleChara.GameObjectId);
                        return false;
                    }

                    if (Player.Job is Job.RDM)
                    {
                        if (ActionReady(RoleActions.Magic.Swiftcast) && !HasStatusEffect(RDM.Buffs.Dualcast))
                            return SendRez(RoleActions.Magic.Swiftcast, null, now);

                        if (ActionManager.GetAdjustedCastTime(ActionType.Action, resSpell) == 0)
                            return SendRez(resSpell, member.BattleChara.GameObjectId, now);
                    }
                    else
                    {
                        if (ActionReady(RoleActions.Magic.Swiftcast))
                        {
                            if (ActionManager.Instance()->GetActionStatus(ActionType.Action, RoleActions.Magic.Swiftcast) == 0)
                                return SendRez(RoleActions.Magic.Swiftcast, null, now);
                        }

                        if (!IsMoving() || HasStatusEffect(RoleActions.Magic.Buffs.Swiftcast))
                        {

                            if ((cfg is not null) && ((cfg.HealerSettings.AutoRezRequireSwift && ActionManager.GetAdjustedCastTime(ActionType.Action, resSpell) == 0) || !cfg.HealerSettings.AutoRezRequireSwift))
                                return SendRez(resSpell, member.BattleChara.GameObjectId, now);
                        }
                    }
                }
            }

            return false;
        }

        // 同 DeadPeople.Where(RezQuery).FindFirst(x => x is not null)，不配置列舉器。
        private static WrathPartyMember? FirstRezTarget()
        {
            foreach (var x in DeadPeople)
                if (RezQuery(x) && x is not null)
                    return x;
            return null;
        }

        // 赤魔挑人的暫存（每次重建、不跨幀保存物件）；只在框架執行緒用。
        static readonly List<RdmRaisePolicy.Member> _rdmMembers = [];
        static readonly List<ulong> _rdmMemberIds = [];
        static readonly HashSet<ulong> _beingRaised = [];
        static bool _rdmEmergencyLogged;
        static long _rdmReserveLogNextAt;
        // 赤魔自動復活剛選定的目標：復活重定向不可把它換成治療集合挑的人，否則 A／C 在那條路徑上失效。
        static ulong _rdmRezTarget;
        static long _rdmRezTargetAt;
        const long RdmRezTargetHoldMs = 3000;

        private static bool RdmPolicyOn(out bool reserve, out bool emergency, out bool priority)
        {
            var hs = Service.Configuration.RotationConfig.HealerSettings;
            reserve = hs.AutoRezRDMReserveLastForTankHealer;
            emergency = hs.AutoRezRDMEmergency;
            priority = hs.AutoRezRDMRolePriority;
            return reserve || emergency || priority;
        }

        /// <summary> 這次赤復活的目標是不是自動復活剛選定的人（是＝不要重定向）。只在框架執行緒呼叫。 </summary>
        internal static bool IsRdmAutoRezTarget(uint actionId, ulong targetId) =>
            actionId == RDM.Verraise && _rdmRezTarget != 0 && targetId == _rdmRezTarget &&
            Environment.TickCount64 - _rdmRezTargetAt < RdmRezTargetHoldMs;

        /// <returns> 與 <see cref="RezParty" /> 相同：true＝這一節拍被復活佔用（含規則 B 等排隊窗時先不讓輸出出招）。 </returns>
        private static bool RdmRez(uint resSpell, long now, bool reserve, bool emergency, bool priority)
        {
            var targetId = PickRdmRaise(resSpell, reserve, emergency, priority, out var d);
            if (targetId == 0)
                return false;

            if (ActionReady(RoleActions.Magic.Swiftcast) && !HasStatusEffect(RDM.Buffs.Dualcast))
                return SendRez(RoleActions.Magic.Swiftcast, null, now);

            if (ActionManager.GetAdjustedCastTime(ActionType.Action, resSpell) == 0)
            {
                _rdmRezTarget = targetId;
                _rdmRezTargetAt = now;
                return SendRez(resSpell, targetId, now) || (d.Emergency && WaitingForQueueWindow(resSpell));
            }

            if (!d.Emergency)
                return false;

            // 沒有即刻詠唱也沒有連續魔法：照「復活功能」的赤療傷慣例先放一發短詠唱拿連續魔法；刻意不硬詠唱 10 秒的赤復活。
            if (IsMoving() || !LevelChecked(RDM.Vercure) || !ActionReady(RDM.Vercure) ||
                Player.Object.CurrentMp < GetResourceCost(RDM.Vercure) + GetResourceCost(resSpell))
                return false;
            return SendRez(RDM.Vercure, Player.Object.GameObjectId, now) || WaitingForQueueWindow(RDM.Vercure);
        }

        // BMR 接管佇列時 GCD 只能在排隊窗內送；窗外先擋住輸出，免得近戰連擊或輸出 GCD 搶在復活前面排進去。
        private static bool WaitingForQueueWindow(uint action) =>
            BossModRebornQueueTakeover && !AutoRotationHelper.InQueueWindow(action);

        /// <returns> 要拉的人的 GameObjectId；0＝這一輪不拉。 </returns>
        private static ulong PickRdmRaise(uint resSpell, bool reserve, bool emergency, bool priority, out RdmRaisePolicy.Decision decision)
        {
            decision = new(-1, false, false);
            var dead = DeadPeople;
            if (dead.Count == 0)
            {
                _rdmEmergencyLogged = false;
                return 0;
            }

            _rdmMembers.Clear();
            _rdmMemberIds.Clear();
            CollectBeingRaised();
            var self = Player.Object.GameObjectId;
            var party = GetPartyMembers();
            foreach (var x in party)
                if (x.GameObjectId != self)
                    AddRdmMember(x, inParty: true);
            foreach (var x in dead)
                if (x.GameObjectId != self && !ContainsId(party, x.GameObjectId))
                    AddRdmMember(x, inParty: false);

            var mp = Player.Object.CurrentMp;
            var cost = GetResourceCost(resSpell);
            decision = RdmRaisePolicy.Decide(CollectionsMarshal.AsSpan(_rdmMembers), mp, cost, reserve, emergency, priority);
            var targetId = decision.Index >= 0 ? _rdmMemberIds[decision.Index] : 0;
            NoteRdmDecision(decision, targetId, mp, cost);
            return targetId;
        }

        private static void AddRdmMember(WrathPartyMember x, bool inParty)
        {
            if (x.BattleChara is not { } bc)
                return;
            var role = x.GetRole() switch
            {
                CombatRole.Tank => RdmRaisePolicy.Role.Tank,
                CombatRole.Healer => RdmRaisePolicy.Role.Healer,
                _ => RdmRaisePolicy.Role.Dps,
            };
            var isDead = bc.IsDead;
            var beingRaised = isDead && _beingRaised.Contains(x.GameObjectId);
            var raisable = isDead && !beingRaised && RezQuery(x);
            var pending = isDead && !raisable &&
                          (beingRaised || RaiseStatuses.HasAny(bc, RaiseStatuses.Raised) ||
                           RezThrottle.SentWithin(UsedOnDict, RezThrottle.RaiseActions, x.GameObjectId,
                               Environment.TickCount64, out _, out _));
            _rdmMembers.Add(new(role, inParty, !isDead, raisable, pending));
            _rdmMemberIds.Add(x.GameObjectId);
        }

        // 別的玩家正在對誰詠唱復活（不含自己）；詠唱中斷了下一輪就不在名單裡。
        private static void CollectBeingRaised()
        {
            _beingRaised.Clear();
            var self = Player.Object.GameObjectId;
            foreach (var o in Svc.Objects)
                if (o is IPlayerCharacter { IsCasting: true } c && c.GameObjectId != self &&
                    Array.IndexOf(RezThrottle.RaiseActions, c.CastActionId) >= 0)
                    _beingRaised.Add(c.CastTargetObjectId);
        }

        private static bool ContainsId(List<WrathPartyMember> members, ulong id)
        {
            foreach (var m in members)
                if (m.GameObjectId == id)
                    return true;
            return false;
        }

        private static void NoteRdmDecision(RdmRaisePolicy.Decision d, ulong targetId, uint mp, int cost)
        {
            if (!d.Emergency)
                _rdmEmergencyLogged = false;
            else if (!_rdmEmergencyLogged)
            {
                _rdmEmergencyLogged = true;
                var role = _rdmMembers[d.Index].Role is RdmRaisePolicy.Role.Healer ? "治療職業" : "坦克";
                PluginLog.Information($"[AutoRez] 赤魔：小隊{role}全倒，先拉 0x{targetId:X}（{role}），拉起來之前暫停輸出循環。MP {mp}。");
            }

            if (!d.LastShot || Environment.TickCount64 < _rdmReserveLogNextAt)
                return;
            foreach (var m in _rdmMembers)
                if (m.Raisable && m.Role is RdmRaisePolicy.Role.Dps)
                {
                    _rdmReserveLogNextAt = Environment.TickCount64 + 30_000;
                    PluginLog.Information($"[AutoRez] 赤魔：MP {mp} 放完這一發（{cost}）就不夠下一發，留給坦克與治療職業，暫不拉 DPS。30 秒內不再記。");
                    break;
                }
        }

        // 只在這次真的要自己送復活時才清遊戲佇列裡的同一招：不送卻清掉＝吃掉玩家剛手動排的復活。
        private static void ClearQueuedRez(uint resSpell)
        {
            if (ActionManager.Instance()->QueuedActionId != resSpell)
                return;
            ManualPressDiag.NoteQueueCleared("自動復活", resSpell);
            ActionManager.Instance()->QueuedActionId = 0;
        }

        /// <returns> 送出被接受（含被 BMR 收進手動佇列）時為 true，並上鎖到放出或鎖到期。 </returns>
        private static bool SendRez(uint action, ulong? targetId, long now)
        {
            var isSwift = action == RoleActions.Magic.Swiftcast;
            // BMR 只收 GCD 剩 1 秒內的 GCD；早送會被雙方拒絕卻被記成「已排入」，白鎖一段。
            if (!isSwift && BossModRebornQueueTakeover && !AutoRotationHelper.InQueueWindow(action))
                return false;

            if (!isSwift)
                ClearQueuedRez(action);

            var ret = targetId is { } target
                ? ActionManager.Instance()->UseAction(ActionType.Action, action, target)
                : ActionManager.Instance()->UseAction(ActionType.Action, action);
            if (!ActionAccepted(ret))
                return false;

            _rezSentId = action;
            _rezSentAt = now;
            _rezLockUntil = now + ActionManager.GetAdjustedCastTime(ActionType.Action, action) + CleanseLockMs;
            DiagNoteFired();
            return true;
        }

        /// <returns> true＝這一節拍已被康復佔用（剛送出，或仍在送出後的短鎖內），呼叫端不可再推別的動作。 </returns>
        private static bool CleanseParty(bool lethalOnly)
        {
            var now = Environment.TickCount64;
            if (now < _cleanseLockUntil)
                return true;

            // 送出後沒有真的放出來（佇列被丟、目標跑掉）連兩次就暫停清除，免得輸出一直被鎖。
            if (_cleanseSentAt != 0)
            {
                if (LastSuccessfulUseTime.TryGetValue(RoleActions.Healer.Esuna, out var castAt) && castAt >= _cleanseSentAt)
                    _cleanseMisses = 0;
                else if (++_cleanseMisses >= 2)
                {
                    _cleanseMisses = 0;
                    _cleanseBackoffUntil = now + CleanseBackoffMs;
                }
                _cleanseSentAt = 0;
            }

            if (now < _cleanseBackoffUntil || HasStatusEffect(418)) return false;

            // 致命狀態優先；lethalOnly 時沒有就整個不動（含不清掉已排入的復原）。
            WrathPartyMember? member = null;
            foreach (var x in GetPartyMembers())
            {
                if (!HasCleansableDebuff(x.BattleChara) || x.GameObject?.IsFriendly() != true)
                    continue;
                if (HasLethalCleansableDebuff(x.BattleChara))
                {
                    member = x;
                    break;
                }
                if (!lethalOnly && member is null)
                    member = x;
            }

            if (member is null
                || !InActionRange(RoleActions.Healer.Esuna, member.BattleChara) || !IsInLineOfSight(member.BattleChara)
                || !AutoRotationHelper.InQueueWindow(RoleActions.Healer.Esuna)
                || Player.Object.CurrentMp < GetResourceCost(RoleActions.Healer.Esuna))
                return false;

            // 只在這次真的要自己送康復時才清遊戲佇列裡的同一招（理由同 ClearQueuedRez）。
            if (ActionManager.Instance()->QueuedActionId == RoleActions.Healer.Esuna)
            {
                ManualPressDiag.NoteQueueCleared("自動康復", RoleActions.Healer.Esuna);
                ActionManager.Instance()->QueuedActionId = 0;
            }

            var ret = ActionManager.Instance()->UseAction(ActionType.Action, RoleActions.Healer.Esuna, member.BattleChara.GameObjectId);
            if (!ActionAccepted(ret))
                return false;

            var castTime = ActionManager.GetAdjustedCastTime(ActionType.Action, RoleActions.Healer.Esuna);
            _cleanseSentAt = now;
            _cleanseLockUntil = now + castTime + CleanseLockMs;
            DiagNoteFired();
            return true;
        }

        private static void UpdateKardiaTarget()
        {
            if (HasStatusEffect(418)) return;
            if (!LevelChecked(SGE.Kardia)) return;
            if (CombatEngageDuration().TotalSeconds < 3) return;

            foreach (var member in GetPartyMembers().Where(x => !x.BattleChara.IsDead).OrderByDescending(x => x.BattleChara?.GetRole() is CombatRole.Tank))
            {
                if (cfg.HealerSettings.KardiaTanksOnly && member.BattleChara?.GetRole() is not CombatRole.Tank &&
                    !HasStatusEffect(3615, member.BattleChara, true)) continue;

                var enemiesTargeting = Svc.Objects.Count(x => x.IsTargetable && x.IsHostile() && x.TargetObjectId == member.BattleChara.GameObjectId);
                if (enemiesTargeting > 0 && !HasStatusEffect(SGE.Buffs.Kardion, member.BattleChara))
                {
                    ActionManager.Instance()->UseAction(ActionType.Action, SGE.Kardia, member.BattleChara.GameObjectId);
                    return;
                }
            }

        }

        private static bool AutomateDPS(CustomComboPreset preset, Presets.PresetAttributes attributes, uint gameAct)
        {
            var mode = Boxed(cfg.DPSRotationMode);
            if (attributes.AutoAction!.IsAoE)
            {
                return AutoRotationHelper.ExecuteAoE(mode, preset, attributes, gameAct);
            }
            else
            {
                return AutoRotationHelper.ExecuteST(mode, preset, attributes, gameAct);
            }
        }

        private static bool AutomateTanking(CustomComboPreset preset, Presets.PresetAttributes attributes, uint gameAct)
        {
            var mode = Boxed(cfg.DPSRotationMode);
            if (attributes.AutoAction!.IsAoE)
            {
                return AutoRotationHelper.ExecuteAoE(mode, preset, attributes, gameAct);
            }
            else
            {
                return AutoRotationHelper.ExecuteST(mode, preset, attributes, gameAct);
            }
        }

        private static bool AutomateHealing(CustomComboPreset preset, Presets.PresetAttributes attributes, uint gameAct)
        {
            var mode = Boxed(cfg.HealerRotationMode);
            if (Player.Object.IsCasting()) return false;
            if (Environment.TickCount64 < LastHealAt + 1200) return false;

            if (attributes.AutoAction!.IsAoE)
            {
                var ret = AutoRotationHelper.ExecuteAoE(mode, preset, attributes, gameAct);
                return ret;
            }
            else
            {
                var ret = AutoRotationHelper.ExecuteST(mode, preset, attributes, gameAct);
                return ret;
            }
        }

        public static class AutoRotationHelper
        {
            internal static bool InQueueWindow(uint outAct) =>
                QueueTiming.CanSend(outAct.ActionAttackType() is ActionAttackType.Ability, RemainingGCD,
                    ActionManager.Instance()->AnimationLock, cfg.QueueWindow);

            // 排隊窗內 GCD 的重鑄還在跑；只對重鑄放寬，其他不能放的原因（MP、狀態）照舊擋。
            private static bool StatusAllowsSend(uint outAct) =>
                ActionManager.Instance()->GetActionStatus(ActionType.Action, outAct,
                    checkRecastActive: cfg.QueueWindow <= 0) == 0;

            public static IGameObject? GetSingleTarget(Enum rotationMode)
            {
                if (rotationMode is DPSRotationMode dpsmode)
                {
                    if (Player.Object.GetRole() is CombatRole.Tank)
                    {
                        IGameObject? target = dpsmode switch
                        {
                            DPSRotationMode.Manual => Svc.Targets.Target,
                            DPSRotationMode.Highest_Max => TankTargeting.GetHighestMaxTarget(),
                            DPSRotationMode.Lowest_Max => TankTargeting.GetLowestMaxTarget(),
                            DPSRotationMode.Highest_Current => TankTargeting.GetHighestCurrentTarget(),
                            DPSRotationMode.Lowest_Current => TankTargeting.GetLowestCurrentTarget(),
                            DPSRotationMode.Tank_Target => Svc.Targets.Target,
                            DPSRotationMode.Nearest => DPSTargeting.GetNearestTarget(),
                            DPSRotationMode.Furthest => DPSTargeting.GetFurthestTarget(),
                            DPSRotationMode.ManualNonPlayer => CustomTargeting.GetManualNonPlayerTarget(),
                            _ => Svc.Targets.Target,
                        };
                        return target;
                    }
                    else
                    {
                        IGameObject? target = dpsmode switch
                        {
                            DPSRotationMode.Manual => Svc.Targets.Target,
                            DPSRotationMode.Highest_Max => DPSTargeting.GetHighestMaxTarget(),
                            DPSRotationMode.Lowest_Max => DPSTargeting.GetLowestMaxTarget(),
                            DPSRotationMode.Highest_Current => DPSTargeting.GetHighestCurrentTarget(),
                            DPSRotationMode.Lowest_Current => DPSTargeting.GetLowestCurrentTarget(),
                            DPSRotationMode.Tank_Target => DPSTargeting.GetTankTarget(),
                            DPSRotationMode.Nearest => DPSTargeting.GetNearestTarget(),
                            DPSRotationMode.Furthest => DPSTargeting.GetFurthestTarget(),
                            DPSRotationMode.ManualNonPlayer => CustomTargeting.GetManualNonPlayerTarget(),
                            _ => Svc.Targets.Target,
                        };
                        return target;
                    }
                }
                if (rotationMode is HealerRotationMode healermode)
                {
                    if (Player.Object.GetRole() != CombatRole.Healer) return null;
                    IGameObject? target = healermode switch
                    {
                        HealerRotationMode.Manual => HealerTargeting.ManualTarget(),
                        HealerRotationMode.Highest_Current => HealerTargeting.GetHighestCurrent(),
                        HealerRotationMode.Lowest_Current => HealerTargeting.GetLowestCurrent(),
                        _ => HealerTargeting.ManualTarget(),
                    };
                    return target;
                }

                return null;
            }

            public static bool ExecuteAoE(Enum mode, CustomComboPreset preset, Presets.PresetAttributes attributes, uint gameAct)
            {
                var entryAct = gameAct;
                if (attributes.AutoAction!.IsHeal)
                {
                    LockedAoE = false;
                    LockedST = false;

                    uint outAct = OriginalHook(InvokeCombo(preset, attributes, ref gameAct, Player.Object));
                    if (!StatusAllowsSend(outAct) || !InQueueWindow(outAct)) return false;
                    if (!ActionReady(outAct))
                        return false;

                    if (HealerTargeting.CanAoEHeal(outAct))
                    {
                        var castTime = ActionManager.GetAdjustedCastTime(ActionType.Action, outAct);
                        bool orbwalking = cfg.OrbwalkerIntegration && OrbwalkerIPC.CanOrbwalk;
                        if (TimeMoving.TotalMilliseconds > 0 && castTime > 0 && !orbwalking)
                            return false;
                        var healStep = CastStep(castTime, outAct);
                        if (healStep == CastWindowStep.RetryInstant)
                            return RetryForInstant(true, mode, preset, attributes, entryAct, outAct, castTime);
                        if (healStep == CastWindowStep.Block)
                            return false;

                        NoteUsePreset(preset);
                        var ret = ActionManager.Instance()->UseAction(ActionType.Action, SendId(gameAct, outAct));
                        var accepted = ActionAccepted(ret);

                        if (accepted)
                        {
                            LastHealAt = Environment.TickCount64 + castTime;
                            NoteAccepted(castTime, outAct);
                        }

                        return accepted;
                    }
                }
                else
                {

                    var manualTarget = !cfg.DPSSettings.AoEIgnoreManual && cfg.DPSRotationMode == DPSRotationMode.Manual;
                    var target = manualTarget ? Svc.Targets.Target : MostAoeTargets(gameAct);

                    // 總閘門的 CombatBypass 不看目標；FATE 繞過要這一招的目標本身是 FATE 怪。
                    if (cfg.InCombatOnly && NotInCombat && !CombatBypassFor(target))
                        return DiagCombatGate(true, target);

                    // 治療職業選中隊友：要選目標的範圍技以隊友的目標為中心算數量；自身範圍技照舊。
                    var countCenter = manualTarget ? AllysTargetForHealer(target, OriginalHook(gameAct)) ?? target : target;
                    var numEnemies = DeepDungeonAoeSpare.ThresholdCount(OriginalHook(gameAct), countCenter);
                    if (!NinjaMudraHeldByAoE)
                    {
                        // 生效值可能來自 IPC 租約／目前職業的覆寫／全域設定
                        // (解析在 DPSSettingsIPCWrapper.ResolveAoETargets)。
                        // 取一次存起來，同一格內不重複解析。
                        var aoeTargets = cfg.DPSSettings.DPSAoETargets;
                        if (aoeTargets == null || numEnemies < aoeTargets)
                        {
                            LockedAoE = false;
                            return false;
                        }
                        else
                        {
                            LockedAoE = true;
                            LockedST = false;
                        }
                    }

                    uint outAct = OriginalHook(InvokeCombo(preset, attributes, ref gameAct));
                    if (outAct is All.SavageBlade) return true;
                    // 上面已先上鎖：送不出去的若是還沒學會的技能，鎖要放掉，否則單體被擋到 3 秒沒出招為止。
                    if (!CanQueue(outAct) || !ActionReady(outAct, true, true))
                    {
                        if (AoeLockPolicy.ReleaseForUnlearned(true, false, false, ActionLearnedNow(outAct)))
                            LockedAoE = false;
                        return false;
                    }

                    if (!StatusAllowsSend(outAct) || !InQueueWindow(outAct))
                        return false;

                    var sheet = ActionSheet[outAct];
                    var mustTarget = sheet.CanTargetHostile;

                    var selectedTarget = target;
                    bool switched = SwitchOnDChole(attributes, outAct, ref target);
                    // 補血預設在上面的 IsHeal 分支就返回，走到這裡一定是輸出模式。
                    // 深宮遠程打斷改打被標記的施放者：只換送出的目標，玩家選中的目標照舊是 target。
                    var actTarget = target is not null &&
                                    DeepDungeonInterruptFilter.ActionTargetOverride(outAct) is { } ddCaster
                        ? ddCaster
                        : target;
                    // 治療職業選中隊友、這一招對隊友放不出去：送給隊友的目標；玩家選中的目標照舊是隊友（selectedTarget）。
                    IGameObject? redirectedFrom = null;
                    if (manualTarget && !switched && ReferenceEquals(actTarget, target) &&
                        AllysTargetForHealer(target, outAct) is { } allysTarget)
                    {
                        redirectedFrom = target;
                        actTarget = allysTarget;
                    }
                    var castTime = ActionManager.GetAdjustedCastTime(ActionType.Action, outAct);
                    bool orbwalking = cfg.OrbwalkerIntegration && OrbwalkerIPC.CanOrbwalk;
                    if (TimeMoving.TotalMilliseconds > 0 && castTime > 0 && !orbwalking)
                    {
                        // 範圍預設多半沒有移動段：不放鎖＝單體裡的瞬發被擋到 3 秒沒出招為止。
                        if (AoeLockPolicy.ReleaseForMovingCast(true, NinjaMudraHeldByAoE))
                            LockedAoE = false;
                        return DiagMovingCaster(true, outAct, preset);
                    }

                    // 唸不完：先重問一次挑瞬發；仍唸不完同移動中，鎖要放掉，單體裡的瞬發才接得上。
                    var aoeStep = CastStep(castTime, outAct);
                    if (aoeStep == CastWindowStep.RetryInstant && RetryForInstant(true, mode, preset, attributes, entryAct, outAct, castTime))
                        return true;
                    if (aoeStep != CastWindowStep.Send)
                    {
                        if (AoeLockPolicy.ReleaseForMovingCast(true, NinjaMudraHeldByAoE))
                            LockedAoE = false;
                        // 重問過的不再記：診斷留重問那一輪的結果。
                        return aoeStep == CastWindowStep.Block && DiagCastWindow(true, outAct, preset);
                    }

                    // 深層迷宮會開打不安全的敵人 ⇒ 這一招不放、解除 AoE 鎖，讓單體預設（會改挑已在戰鬥中的目標）接手。
                    if (!DeepDungeonPullSafety.AllowsAction(outAct, actTarget, mustTarget))
                    {
                        LockedAoE = false;
                        return false;
                    }

                    // 深層迷宮裡會順手打到目標以外還沒開打的敵人 ⇒ 同上。忍術印到一半不擋：擋了會斷在半途。
                    if (!NinjaMudraHeldByAoE && !DeepDungeonAoeSpare.AllowsAction(outAct, actTarget))
                    {
                        LockedAoE = false;
                        return false;
                    }

                    // 會波及 BMR 標成不可波及的敵人（寶物庫還沒輪到的曼德拉）⇒ 同上，交給單體預設。
                    if (!BossModAoeAvoid.AllowsAction(outAct, actTarget, mustTarget, exemptTarget: false))
                    {
                        LockedAoE = false;
                        return false;
                    }

                    // 選中的目標用賢者轉給隊友之前的那個：選成隊友＝手動模式下一輪就沒有敵人可打。
                    if (mustTarget || cfg.DPSSettings.AlwaysSelectTarget)
                        Svc.Targets.Target = selectedTarget;

                    if (mustTarget && actTarget is not null)
                    {
                        Svc.GameConfig.TryGet(Dalamud.Game.Config.UiControlOption.AutoFaceTargetOnAction, out uint original);
                        Svc.GameConfig.Set(Dalamud.Game.Config.UiControlOption.AutoFaceTargetOnAction, 1);
                        Vector3 pos = new(Player.Object.Position.X, Player.Object.Position.Y, Player.Object.Position.Z);
                        ActionManager.Instance()->AutoFaceTargetPosition(&pos, actTarget.GameObjectId);
                        Svc.GameConfig.Set(Dalamud.Game.Config.UiControlOption.AutoFaceTargetOnAction, original);
                    }

                    NoteUsePreset(preset);
                    //Chance target of target.GameObjectID can be null
                    var ret = ActionManager.Instance()->UseAction(
                        ActionType.Action,
                        SendId(gameAct, outAct),
                        (mustTarget && actTarget != null) || switched ? actTarget.GameObjectId : Player.Object.GameObjectId);

                    SetNinjaMudraOwner(AoeLockPolicy.OwnerAfterSend(true, NIN.MudraSigns.Contains(outAct), ActionAccepted(ret)));

                    if (ActionAccepted(ret))
                    {
                        NoteAccepted(castTime, outAct);
                        if (switched)
                            DiagDrucholeSwitch(outAct, actTarget, selectedTarget);
                        if (redirectedFrom is not null)
                            DiagAllyRedirect(outAct, redirectedFrom, actTarget);
                    }

                    return true;

                }
                return false;
            }

            // 拆出來：lambda 捕獲 gameAct 會讓 ExecuteAoE 每次一進入就配置閉包（治療與手動模式也付）。
            private static IGameObject? MostAoeTargets(uint gameAct) =>
                DPSTargeting.BaseSelection.MaxBy(x => DeepDungeonAoeSpare.ThresholdCount(OriginalHook(gameAct), x));

            public static bool ExecuteST(Enum mode, CustomComboPreset preset, Presets.PresetAttributes attributes, uint gameAct)
            {
                var entryAct = gameAct;
                var diag = mode is DPSRotationMode;
                if (AoeLockPolicy.YieldsToMudraOwner(_ninjaMudraOwner, false)) return DiagSt(diag, NoActStOutcome.Transient);
                var target = GetSingleTarget(mode);
                var pullBlocked = false;
                if (mode is DPSRotationMode dpsMode && !DeepDungeonPullSafety.AllowsTarget(target))
                {
                    // 有替代目標就改打它；沒有就保留原目標，但下面不對它出手、也不選它。
                    var fallback = PullFallback(dpsMode);
                    if (fallback is null)
                        pullBlocked = true;
                    else
                        target = fallback;
                }

                var outAct = OriginalHook(InvokeCombo(preset, attributes, ref gameAct, target));
                if (!CanQueue(outAct))
                {
                    return DiagSt(diag, NoActStOutcome.Transient);
                }

                // 「目標是不是 FATE 怪」看選出來的目標，不看賢者把治療轉給隊友之後的目標。
                var selectedTarget = target;
                bool switched = SwitchOnDChole(attributes, outAct, ref target);
                // 深宮遠程打斷改打被標記的施放者：下面的可用／射程／送出都對它算，玩家選中的目標照舊是 target。
                var actTarget = mode is DPSRotationMode && target is not null &&
                                DeepDungeonInterruptFilter.ActionTargetOverride(outAct) is { } ddCaster
                    ? ddCaster
                    : target;
                // 治療職業選中隊友、這一招對隊友放不出去：可用／射程／送出都對隊友的目標算；玩家選中的目標照舊是隊友（selectedTarget）。
                IGameObject? redirectedFrom = null;
                if (mode is DPSRotationMode.Manual && !switched && ReferenceEquals(actTarget, target) &&
                    AllysTargetForHealer(target, outAct) is { } allysTarget)
                {
                    redirectedFrom = target;
                    actTarget = allysTarget;
                }
                // 單體詠唱的目標活不過這一發：只換這一發送出的目標（下面的檢查都對它算），玩家選中的目標照舊是 target。
                // 移動中（沒有 Orbwalker 接手）詠唱反正會被下面擋下：先判掉，不做候選掃描的視線射線。
                IGameObject? dyingFrom = null;
                if (mode is DPSRotationMode && !switched && redirectedFrom is null && ReferenceEquals(actTarget, target) &&
                    !(TimeMoving.TotalMilliseconds > 0 && !(cfg.OrbwalkerIntegration && OrbwalkerIPC.CanOrbwalk)) &&
                    CastRetarget.ActionTargetOverride(outAct, target) is { } longerLived)
                {
                    dyingFrom = target;
                    actTarget = longerLived;
                }

                var canUseSelf = NIN.MudraSigns.Contains(outAct)
                    ? target is not null && target.IsHostile()
                    : ActionManager.CanUseActionOnTarget(outAct, Player.GameObject);

                var blockedSelfBuffs = GetCooldown(outAct).CooldownTotal >= 5;

                // 治療模式的目標是隊友，FATE 繞過不看目標。
                if (cfg.InCombatOnly && NotInCombat && !(mode is DPSRotationMode ? CombatBypassFor(selectedTarget) : CombatBypass) && !(canUseSelf && cfg.BypassBuffs && !blockedSelfBuffs))
                    return DiagCombatGate(diag, selectedTarget);

                if (target is null && !canUseSelf)
                    return DiagSt(diag, NoActStOutcome.NoTarget);

                var areaTargeted = ActionSheet[outAct].TargetArea;
                var canUseTarget = actTarget is not null && ActionManager.CanUseActionOnTarget(outAct, actTarget.Struct());

                var lineOfSight = actTarget is null || IsInLineOfSight(actTarget);
                var inRange = actTarget is null
                    ? canUseSelf
                    : lineOfSight && (NIN.MudraSigns.Contains(outAct)
                        ? GetTargetDistance(actTarget) <= 20f
                        : InActionRange(outAct, actTarget));

                var canUse = (canUseSelf || canUseTarget || areaTargeted) && InQueueWindow(outAct);

                // IPC 只在真的要送出時問（目標本身上面已問過、走快取）；自用技不打目標，照常放。
                var hitsTarget = canUseTarget || areaTargeted;
                if (mode is DPSRotationMode && (pullBlocked && hitsTarget ||
                    canUse && (inRange || areaTargeted) && !DeepDungeonPullSafety.AllowsAction(outAct, actTarget, hitsTarget)))
                    return DiagSt(diag, NoActStOutcome.Transient);

                // 單體預設裡的範圍技（跳彈射擊之類）會連帶波及 BMR 標成不可波及的敵人 ⇒ 這一招先不放；目標本身照舊可打。
                if (mode is DPSRotationMode && canUse && (inRange || areaTargeted) &&
                    !BossModAoeAvoid.AllowsAction(outAct, actTarget, hitsTarget, exemptTarget: true))
                    return DiagSt(diag, NoActStOutcome.Transient);

                // 選中的目標用賢者轉給隊友之前的那個：選成隊友＝手動模式下一輪就沒有敵人可打。
                if ((canUse || cfg.DPSSettings.AlwaysSelectTarget) && !pullBlocked)
                {
                    if (mode is HealerRotationMode && canUse && (inRange || areaTargeted))
                        NoteHealRetarget(selectedTarget);
                    Svc.Targets.Target = selectedTarget;
                }

                // 放在「移動中不起詠唱」之前：被 BMR 帶著走時詠唱技會先被那裡擋下，要求仍要續約。
                // 走過去之後才會送出的這一招，先過與射程內相同的拉怪／不可波及檢查，不通過就不請 BMR 帶過去。
                // 重問挑到射程外的瞬發不請 BMR 帶過去：被擋下的原招本來就在射程內，只是唸不完。
                if (mode is DPSRotationMode && canUse && canUseTarget && !inRange && !areaTargeted && BossModApproach.Enabled &&
                    !CastWindow.InstantRetryActive &&
                    DeepDungeonPullSafety.AllowsAction(outAct, actTarget, true) &&
                    BossModAoeAvoid.AllowsAction(outAct, actTarget, true, exemptTarget: true))
                    BossModApproach.NoteOutOfReach(actTarget!, outAct, lineOfSight);

                var castTime = ActionManager.GetAdjustedCastTime(ActionType.Action, outAct);
                bool orbwalking = cfg.OrbwalkerIntegration && OrbwalkerIPC.CanOrbwalk;
                if (TimeMoving.TotalMilliseconds > 0 && castTime > 0 && !orbwalking)
                    return DiagMovingCaster(diag, outAct, preset);
                var stStep = canUse && (inRange || areaTargeted)
                    ? CastStep(castTime, outAct)
                    : CastWindowStep.Send;
                // 重問的結果與診斷都以重問那一輪為準。
                if (stStep == CastWindowStep.RetryInstant)
                    return RetryForInstant(false, mode, preset, attributes, entryAct, outAct, castTime);
                if (stStep == CastWindowStep.Block)
                    return DiagCastWindow(diag, outAct, preset);

                if (canUse && (inRange || areaTargeted))
                {
                    NoteUsePreset(preset);
                    var ret = ActionManager.Instance()->UseAction(ActionType.Action, SendId(gameAct, outAct), canUseTarget || areaTargeted ? actTarget.GameObjectId : Player.Object.GameObjectId);
                    var accepted = ActionAccepted(ret);
                    if (mode is DPSRotationMode)
                        SetNinjaMudraOwner(AoeLockPolicy.OwnerAfterSend(false, NIN.MudraSigns.Contains(outAct), accepted));
                    if (mode is HealerRotationMode && accepted)
                        LastHealAt = Environment.TickCount64 + castTime;

                    if (accepted)
                    {
                        NoteAccepted(castTime, outAct);
                        if (canUseTarget)
                            BossModApproach.NoteHit(actTarget!.GameObjectId);
                        if (switched)
                            DiagDrucholeSwitch(outAct, actTarget, selectedTarget);
                        if (redirectedFrom is not null)
                            DiagAllyRedirect(outAct, redirectedFrom, actTarget);
                        if (dyingFrom is not null)
                            CastRetarget.NoteSent(outAct, dyingFrom, actTarget!);
                    }
                    else
                        DiagSt(diag, NoActStOutcome.Transient);

                    return accepted;
                }

                if (canUse)
                    return DiagOutOfRange(diag, outAct, actTarget, lineOfSight);

                return DiagSt(diag, canUseSelf || canUseTarget || areaTargeted
                    ? NoActStOutcome.Transient
                    : NoActStOutcome.TargetNotAttackable);
            }

            /// <summary>
            ///     唸不完被擋下時，把同一個預設當成「移動中」重問一次（各職業既有的移動分支挑瞬發），重問出來的照一般流程檢查與送出；
            ///     重問出來的仍唸不完就擋下、不再重問。回傳值同 <see cref="ExecuteST" />／<see cref="ExecuteAoE" />。
            /// </summary>
            private static bool RetryForInstant(bool aoe, Enum mode, CustomComboPreset preset, Presets.PresetAttributes attributes,
                uint entryAct, uint blockedAct, int castMs)
            {
                CastWindow.BeginInstantRetry(blockedAct, castMs);
                try
                {
                    return aoe ? ExecuteAoE(mode, preset, attributes, entryAct) : ExecuteST(mode, preset, attributes, entryAct);
                }
                finally
                {
                    CastWindow.EndInstantRetry();
                }
            }

            private static CastWindowStep CastStep(int castMs, uint outAct)
            {
                var blocked = CastWindow.Blocks(castMs);
                var retrying = CastWindow.InstantRetryActive;
                return CastWindowPolicy.Step(blocked, retrying, retrying && !blocked && RetryPickRebinds(outAct));
            }

            // 遊戲收下送出的招之後三條送招路徑共同的記錄，順序固定：不出招診斷→詠唱上限摘要→改放瞬發。
            private static void NoteAccepted(int castMs, uint outAct)
            {
                DiagNoteFired();
                CastWindow.NoteCastSent(castMs);
                if (CastWindow.InstantRetryActive)
                    CastWindow.NoteInstantSwap(outAct);
            }

            private static uint SendId(uint gameAct, uint outAct) =>
                CastWindowPolicy.SendId(gameAct, outAct, Service.ActionReplacer.getActionHook?.IsEnabled == true, CastWindow.InstantRetryActive);

            // 連段按鈕只看 ReplaceSkill 宣告；Invoke 自己認、沒宣告的按鈕靠快捷列替換的上次結果補（按鈕在快捷列上才有）。
            private static bool RetryPickRebinds(uint picked)
            {
                var replacer = Service.ActionReplacer;
                uint? last = replacer.LastActionInvokeFor.TryGetValue(picked, out var l) ? l : null;
                var comboButton = false;
                foreach (var combo in replacer.CustomCombos)
                {
                    if (combo.Preset.Attributes() is { ReplaceSkill: { } rs } && rs.ActionIDs.Contains(picked) &&
                        IsEnabled(combo.Preset) && global::WrathCombo.Core.ActionReplacer.IsForCurrentJob(combo))
                    {
                        comboButton = true;
                        break;
                    }
                }
                if (!CastWindowPolicy.PickRebinds(picked, OriginalHook(picked), last, comboButton))
                    return false;
                CastWindow.NoteRebound(picked);
                return true;
            }

            /// <summary> 深層迷宮裡 BMR 擋下選到的目標時的替代：可選目標裡已在戰鬥中、最近的一隻。 </summary>
            /// <returns> null＝沒有替代，或目標是玩家自己選的（手動類模式不替玩家換目標）。 </returns>
            private static IGameObject? PullFallback(DPSRotationMode mode)
            {
                if (mode is DPSRotationMode.Manual or DPSRotationMode.ManualNonPlayer ||
                    mode is DPSRotationMode.Tank_Target && Player.Object.GetRole() is CombatRole.Tank)
                    return null;

                var priority = DPSTargeting.AnyPriority();
                IGameObject? best = null;
                var bestDistance = float.MaxValue;
                foreach (var x in Svc.Objects)
                {
                    if (x is not IBattleChara c || !c.Struct()->InCombat || !DPSTargeting.InBaseSelection(x, priority))
                        continue;
                    var distance = GetTargetDistance(x);
                    if (distance < bestDistance)
                    {
                        best = x;
                        bestDistance = distance;
                    }
                }

                return best;
            }

            /// <summary>
            ///     治療職業選中的是隊友、<paramref name="actionId" /> 對隊友放不出去但對那位隊友的目標放得出去時，回那個目標；
            ///     其餘（選項關、PvP、不是治療職業、目標不是隊友、隊友的目標不可攻擊）回 null＝照舊用選中的目標。
            /// </summary>
            /// <remarks> 回傳的是物件表共用包裝：只在同一次呼叫內用，不存起來。 </remarks>
            internal static IGameObject? AllysTargetForHealer(IGameObject? selected, uint actionId)
            {
                var optionOn = Service.Configuration.RotationConfig.HealerSettings.AttackAllysTarget;
                if (!optionOn || selected is not IBattleChara ally || Player.Object is not { } me)
                    return null;
                var inPvP = InPvP();
                var isHealer = me.GetRole() is CombatRole.Healer;
                var isAlly = !inPvP && isHealer && ally.GameObjectId != me.GameObjectId && ally.IsFriendly();
                if (!isAlly)
                    return null;
                var usableOnAlly = ActionManager.CanUseActionOnTarget(actionId, selected.Struct());
                var allysTarget = usableOnAlly ? null : ally.TargetObject;
                var attackable = allysTarget is not null && DPSTargeting.IsAttackable(allysTarget);
                var usableOnTarget = attackable && ActionManager.CanUseActionOnTarget(actionId, allysTarget!.Struct());
                return HealerAllyTargetPolicy.ShouldRedirect(optionOn, inPvP, isHealer, isAlly, usableOnAlly, attackable, usableOnTarget)
                    ? allysTarget
                    : null;
            }

            private static readonly HealerAllyTargetPolicy.LogGate AllyRedirectLog = new();

            // 要使用者回報的診斷：選中隊友時改打其目標。不寫玩家名（隊友只記種類）。
            private static void DiagAllyRedirect(uint outAct, IGameObject ally, IGameObject? sentTo)
            {
                if (!AllyRedirectLog.Offer(CombatEngageDuration().TotalSeconds))
                    return;
                var to = sentTo is null ? "無"
                    : sentTo.ObjectKind == ObjectKind.Player ? $"玩家 0x{sentTo.GameObjectId:X}"
                    : $"「{sentTo.Name.TextValue}」（{sentTo.ObjectKind}）";
                PluginLog.Information($"[AutoRotation][治療轉打] 選中的目標是隊友（{ally.ObjectKind}），{outAct.ActionName()}（{outAct}）改打其目標 {to}；" +
                                      $"選中的目標不變。每場戰鬥最多記 {HealerAllyTargetPolicy.MaxLogsPerCombat} 行。");
            }

            private static long _drucholeLogNextAt;

            // 要使用者回報的診斷：靈橡清汁送給隊友之後，玩家選中的目標應該還是轉之前那個。
            private static void DiagDrucholeSwitch(uint outAct, IGameObject? sentTo, IGameObject? selected)
            {
                var now = Environment.TickCount64;
                if (!LogThrottle.Due(ref _drucholeLogNextAt, now, 30_000))
                    return;
                var after = Svc.Targets.Target?.GameObjectId ?? 0;
                var before = selected?.GameObjectId ?? 0;
                PluginLog.Information($"[AutoRotation][賢者] {outAct.ActionName()} 改給隊友 0x{sentTo?.GameObjectId ?? 0:X}；" +
                                      $"選中的目標 0x{before:X} → 0x{after:X}（{(after == before ? "維持" : "被換掉")}）。30 秒內不再記。");
            }

            private static bool SwitchOnDChole(Presets.PresetAttributes attributes, uint outAct, ref IGameObject? newtarget)
            {
                if (outAct is SGE.Druochole && !attributes.AutoAction!.IsHeal)
                {
                    if (GetPartyMembers()
                        .Where(x => !x.BattleChara.IsDead &&
                            x.BattleChara.IsTargetable &&
                            GetTargetDistance(x.BattleChara) <= QueryRange &&
                            IsInLineOfSight(x.BattleChara))
                        .OrderBy(x => GetTargetHPPercent(x.BattleChara))
                        .Select(x => x.BattleChara)
                        .TryGetFirst(out newtarget))
                    {
                        return true;
                    }
                }

                return false;
            }

            public static uint InvokeCombo(CustomComboPreset preset, Presets.PresetAttributes attributes, ref uint originalAct, IGameObject? optionalTarget = null)
            {
                if (attributes.ReplaceSkill is null) return originalAct;
                var outAct = attributes.ReplaceSkill.ActionIDs.FirstOrDefault();
                foreach (var actToCheck in attributes.ReplaceSkill.ActionIDs)
                {
                    var customCombo = FindCombo(preset);
                    if (customCombo != null)
                    {
                        if (customCombo.TryInvoke(actToCheck, out var changedAct, optionalTarget))
                        {
                            originalAct = actToCheck;
                            outAct = changedAct;
                            break;
                        }
                    }
                }

                return outAct;
            }

            // 同 CustomCombos.FirstOrDefault(x => x.Preset == preset)，不配置閉包與委派。
            private static CustomComboNS.CustomCombo? FindCombo(CustomComboPreset preset)
            {
                foreach (var combo in Service.ActionReplacer.CustomCombos)
                    if (combo.Preset == preset)
                        return combo;
                return null;
            }
        }

        public class DPSTargeting
        {
            private static bool Query(IGameObject x) =>
                x is IBattleChara chara &&
                !chara.IsDead &&
                chara.IsTargetable &&
                chara.IsHostile() &&
                IsInRange(chara, cfg.DPSSettings.MaxDistance) &&
                GetTargetHeightDifference(chara) <= cfg.DPSSettings.MaxDistance &&
                !TargetIsInvincible(chara) &&
                !Service.Configuration.IgnoredNPCs.ContainsKey(chara.BaseId) &&
                ((cfg.DPSSettings.OnlyAttackInCombat && chara.Struct()->InCombat) || !cfg.DPSSettings.OnlyAttackInCombat) &&
                IsInLineOfSight(chara) &&
                !BossModAoeAvoid.IsFlagged(chara);

            /// <summary> 自動循環會把它當可打的目標（同 <see cref="BaseSelection" /> 的篩選，不看優先目標）。 </summary>
            internal static bool IsAttackable(IGameObject x) => Query(x);

            public static IEnumerable<IGameObject> BaseSelection => Svc.Objects.Any(x => Query(x) && IsPriority(x))
                                                                        ? Svc.Objects.Where(x => Query(x) && IsPriority(x))
                                                                        : Svc.Objects.Where(x => Query(x));

            /// <summary> <see cref="BaseSelection" /> 的前半：有沒有優先目標（同樣的判斷順序，不配置）。 </summary>
            internal static bool AnyPriority()
            {
                foreach (var x in Svc.Objects)
                    if (Query(x) && IsPriority(x))
                        return true;
                return false;
            }

            /// <summary> <see cref="BaseSelection" /> 的篩選條件；<paramref name="anyPriority" /> 取同一幀 <see cref="AnyPriority" /> 的結果。 </summary>
            internal static bool InBaseSelection(IGameObject x, bool anyPriority) =>
                anyPriority ? Query(x) && IsPriority(x) : Query(x);

            private static bool IsPriority(IGameObject x)
            {
                if (x is IBattleChara chara)
                {
                    bool isFate = cfg.DPSSettings.FATEPriority && x.Struct()->FateId != 0 && InFATE();
                    bool isQuest = cfg.DPSSettings.QuestPriority && IsQuestMob(x);

                    return isFate || isQuest;
                }
                return false;
            }

            public static bool IsCombatPriority(IGameObject x)
            {
                if (x is IBattleChara chara)
                {
                    if (!cfg.DPSSettings.PreferNonCombat) return true;
                    bool inCombat = cfg.DPSSettings.PreferNonCombat && !chara.Struct()->InCombat;
                    return inCombat;
                }
                return false;
            }

            public static IGameObject? GetTankTarget()
            {
                var tank = GetPartyMembers().FirstOrDefault(x => x.BattleChara?.GetRole() == CombatRole.Tank || HasStatusEffect(3615, x.BattleChara, true));
                if (tank == null)
                    return null;

                return tank.BattleChara.TargetObject;
            }

            public static IGameObject? GetNearestTarget()
            {
                return BaseSelection
                    .OrderByDescending(x => IsCombatPriority(x))
                    .ThenBy(x => GetTargetDistance(x))
                    .FirstOrDefault();
            }

            public static IGameObject? GetFurthestTarget()
            {
                return BaseSelection
                    .OrderByDescending(x => IsCombatPriority(x))
                    .ThenByDescending(x => GetTargetDistance(x))
                    .FirstOrDefault();
            }

            public static IGameObject? GetLowestCurrentTarget()
            {
                return BaseSelection
                    .OrderByDescending(x => IsCombatPriority(x))
                    .ThenBy(x => GetTargetCurrentHP(x))
                    .FirstOrDefault();
            }

            public static IGameObject? GetHighestCurrentTarget()
            {
                return BaseSelection
                    .OrderByDescending(x => IsCombatPriority(x))
                    .ThenByDescending(x => GetTargetCurrentHP(x))
                    .FirstOrDefault();
            }

            public static IGameObject? GetLowestMaxTarget()
            {

                return BaseSelection
                    .OrderByDescending(x => IsCombatPriority(x))
                    .ThenBy(x => GetTargetMaxHP(x))
                    .ThenBy(x => GetTargetHPPercent(x))
                    .ThenBy(x => GetTargetDistance(x))
                    .FirstOrDefault();
            }

            public static IGameObject? GetHighestMaxTarget()
            {
                return BaseSelection
                    .OrderByDescending(x => IsCombatPriority(x))
                    .ThenByDescending(x => GetTargetMaxHP(x))
                    .ThenBy(x => GetTargetHPPercent(x))
                    .FirstOrDefault();
            }
        }

        public static class HealerTargeting
        {
            internal static IGameObject? ManualTarget()
            {
                if (Svc.Targets.Target == null) return null;
                var t = Svc.Targets.Target;
                bool goodToHeal = GetTargetHPPercent(t) <= (TargetHasRegen(t) ? cfg.HealerSettings.SingleTargetRegenHPP : cfg.HealerSettings.SingleTargetHPP);
                if (goodToHeal && !t.IsHostile())
                {
                    return t;
                }
                return null;
            }
            // 自動循環每一輪都跑：不用 LINQ（Where／OrderBy 每次各配置一個列舉器）。
            // 挑法同 OrderBy(...).FirstOrDefault()：鍵值以 float.CompareTo 比、同值取名單中較前面的。
            internal static IGameObject? GetHighestCurrent()
            {
                if (GetPartyMembers().Count == 0) return Player.Object;
                WrathPartyMember? target = null;
                float best = 0;
                foreach (var x in GetPartyMembers())
                {
                    if (!SingleHealCandidate(x)) continue;
                    var hp = GetTargetHPPercent(x.BattleChara);
                    if (target is null || best.CompareTo(hp) < 0)
                    {
                        target = x;
                        best = hp;
                    }
                }
                return target?.BattleChara;
            }

            internal static IGameObject? GetLowestCurrent()
            {
                if (GetPartyMembers().Count == 0) return Player.Object;
                WrathPartyMember? target = null;
                float best = 0;
                foreach (var x in GetPartyMembers())
                {
                    if (!SingleHealCandidate(x)) continue;
                    var hp = GetTargetHPPercent(x.BattleChara);
                    if (target is null || hp.CompareTo(best) < 0)
                    {
                        target = x;
                        best = hp;
                    }
                }
                return target?.BattleChara;
            }

            private static bool SingleHealCandidate(WrathPartyMember x) =>
                !x.BattleChara.IsDead &&
                x.BattleChara.IsTargetable &&
                GetTargetDistance(x.BattleChara) <= QueryRange &&
                GetTargetHPPercent(x.BattleChara) <= (TargetHasRegen(x.BattleChara) ? cfg.HealerSettings.SingleTargetRegenHPP : cfg.HealerSettings.SingleTargetHPP) &&
                IsInLineOfSight(x.BattleChara);

            // outAct 不進 lambda：被捕獲的參數會讓閉包在方法入口就配置。
            internal static bool CanAoEHeal(uint outAct = 0)
            {
                int memberCount;
                try
                {
                    memberCount = 0;
                    foreach (var x in GetPartyMembers())
                        if (AoEHealCandidate(x, outAct))
                            memberCount++;
                }
                catch { memberCount = 0; }

                if (memberCount < cfg.HealerSettings.AoEHealTargetCount)
                    return false;

                return true;
            }

            private static bool AoEHealCandidate(WrathPartyMember x, uint outAct) =>
                x.BattleChara is not null &&
                !x.BattleChara.IsDead &&
                x.BattleChara.IsTargetable &&
                (outAct == 0
                    ? GetTargetDistance(x.BattleChara) <= 15f
                    : InActionRange(outAct, x.BattleChara)) &&
                GetTargetHPPercent(x.BattleChara) <= cfg.HealerSettings.AoETargetHPP;

            private static bool TargetHasRegen(IGameObject? target)
            {
                if (target is null) return false;
                return JobID switch
                {
                    AST.JobID => HasStatusEffect(AST.Buffs.AspectedBenefic, target, true),
                    WHM.JobID => HasStatusEffect(WHM.Buffs.Regen, target, true),
                    _ => false,
                };
            }
        }

        public static class TankTargeting
        {
            public static IGameObject? GetLowestCurrentTarget()
            {
                return DPSTargeting.BaseSelection
                    .OrderByDescending(x => DPSTargeting.IsCombatPriority(x))
                    .ThenByDescending(x => x.TargetObject?.GameObjectId != Player.Object?.GameObjectId)
                    .ThenBy(x => GetTargetCurrentHP(x))
                    .ThenBy(x => GetTargetHPPercent(x)).FirstOrDefault();
            }

            public static IGameObject? GetHighestCurrentTarget()
            {
                return DPSTargeting.BaseSelection
                    .OrderByDescending(x => DPSTargeting.IsCombatPriority(x))
                    .ThenByDescending(x => x.TargetObject?.GameObjectId != Player.Object?.GameObjectId)
                    .ThenByDescending(x => GetTargetCurrentHP(x))
                    .ThenBy(x => GetTargetHPPercent(x)).FirstOrDefault();
            }

            public static IGameObject? GetLowestMaxTarget()
            {
                var t = DPSTargeting.BaseSelection
                    .OrderByDescending(x => DPSTargeting.IsCombatPriority(x))
                    .ThenByDescending(x => x.TargetObject?.GameObjectId != Player.Object?.GameObjectId)
                    .ThenBy(x => GetTargetMaxHP(x))
                    .ThenBy(x => GetTargetHPPercent(x)).FirstOrDefault();

                return t;
            }

            public static IGameObject? GetHighestMaxTarget()
            {
                return DPSTargeting.BaseSelection
                    .OrderByDescending(x => DPSTargeting.IsCombatPriority(x))
                    .ThenByDescending(x => x.TargetObject?.GameObjectId != Player.Object?.GameObjectId)
                    .ThenByDescending(x => GetTargetMaxHP(x))
                    .ThenBy(x => GetTargetHPPercent(x)).FirstOrDefault();
            }
        }

        public static class CustomTargeting
        {
            /// <summary>
            /// 获取手动选择的非玩家目标。
            /// </summary>
            public static IGameObject? GetManualNonPlayerTarget()
            {
                IGameObject? target = Svc.Targets.Target;

                if (IsValidNonPlayerTarget(target))
                {
                    return target;
                }

                return null;
            }

            /// <summary>
            /// 检查目标是否为有效的非玩家目标。
            /// </summary>
            private static bool IsValidNonPlayerTarget(IGameObject? target)
            {
                if (target == null)
                    return false;

                if (target.ObjectKind == ObjectKind.Player)
                    return false;

                if (target is not IBattleChara chara || chara.IsDead || !chara.IsTargetable)
                    return false;

                if (GetTargetDistance(target) > 25)
                    return false;

                if (cfg.DPSSettings.OnlyAttackInCombat && !chara.Struct()->InCombat)
                    return false;

                return true;
            }

            /// <summary>
            /// 获取目标与玩家的距离。
            /// </summary>
            private static float GetTargetDistance(IGameObject target)
            {
                var targetStruct = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)target.Address;
                float centerDistance = Vector3.Distance(Player.Object.Position, target.Position);
                return Math.Max(0, centerDistance - targetStruct->HitboxRadius);
            }
        }

    }
}