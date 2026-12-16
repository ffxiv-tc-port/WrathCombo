#region

using System;
using ECommons;
using ECommons.EzIpcManager;
using ECommons.Logging;
using ECommons.Reflection;
using EZ = ECommons.Throttlers.EzThrottler;
using TS = System.TimeSpan;

// ReSharper disable InlineTemporaryVariable

#endregion

namespace WrathCombo.Services.IPC_Subscriber;

/// <summary>
///     訂閱 BossMod / BossModReborn 的 IPC，外加少量反射查詢。
/// </summary>
/// <remarks>
///     注意：<b>IPC 標籤前綴與「外掛安裝偵測用名」是兩件事，不可混用。</b>
///     所以本類別的每個訂閱都寫「完整標籤名 + <c>applyPrefix: false</c>」，
///     把「安裝偵測用名」和「IPC 前綴」徹底脫鉤。
/// </remarks>
internal sealed class BossModIPC(
    string pluginName,
    Version validVersion)
    : ReusableIPC(pluginName, validVersion)
{
    public bool HasAutomaticActionsQueued()
    {
        if (!IsEnabled)
        {
            PluginLog.Verbose($"[ConflictingPlugins] [{PluginName}] " +
                            $"IPC is not enabled.");
            return false;
        }

        if (!_hasEntries.TryInvoke(out var hasEntries))
        {
            PluginLog.Verbose($"[ConflictingPlugins] [{PluginName}] " +
                            $"`ActionQueue.HasEntries` IPC not ready yet.");
            return false;
        }

        PluginLog.Verbose(
            $"[ConflictingPlugins] [{PluginName}] `ActionQueue.HasEntries`: " +
            hasEntries);
        return hasEntries;
    }

    /// <summary>
    ///     BossMod(Reborn) 的「手動動作佇列」接管是否啟用。
    /// </summary>
    /// <returns>
    ///     對方有註冊 <c>BossMod.ActionQueue.UseManualQueueEnabled</c> 且回報啟用時為
    ///     <c>true</c>；沒安裝、版本太舊（還沒有這個端點）或 IPC 尚未就緒時一律回
    ///     <c>false</c> —— 也就是<b>優雅退回「照 <c>UseAction</c> 回傳值辦事」的現行行為</b>。
    /// </returns>
    /// <remarks>
    ///     用途見 <c>AutoRotation/AutoRotationController.cs</c>：BossMod(Reborn) 攔下
    ///     <c>ActionManager::UseAction</c> 並把技能收進自己的佇列時，detour 會回傳
    ///     <c>false</c> —— 我們收到的是「失敗」，但技能其實已排隊、稍後會由對方送出。
    /// </remarks>
    public bool IsManualQueueTakeoverEnabled()
    {
        if (!IsEnabled)
            return false;

        if (!_useManualQueueEnabled.TryInvoke(out var enabled))
        {
            PluginLog.Verbose($"[ConflictingPlugins] [{PluginName}] " +
                              "`ActionQueue.UseManualQueueEnabled` IPC not " +
                              "available (older BossMod build?).");
            return false;
        }

        PluginLog.Verbose(
            $"[ConflictingPlugins] [{PluginName}] " +
            $"`ActionQueue.UseManualQueueEnabled`: {enabled}");
        return enabled;
    }

    /// <summary>
    ///     對方的 AI 是不是正在自己挑目標（＝會和 Wrath 的自動選目標打架）。
    /// </summary>
    /// <remarks>
    ///     判準（對照 <c>AIBehaviour.Execute</c>）：AI 要真的在跑（<c>Beh != null</c>）、
    ///     沒有 <c>ForbidActions</c>（那會讓 <c>forbidTargeting</c> 成立、完全不挑目標）、
    ///     也沒有 <c>ManualTarget</c>（那是「沿用玩家自己的硬目標」，不算它在挑）。
    ///     已知缺口：原版 BossMod（非 Reborn）的 AI 設定不在 <c>Plugin._ai</c> 底下（要走 <c>TickService</c> → <c>_rotation</c> → <c>_aiConfig</c>），
    ///     本方法對它會在第一個判空就 return false；刻意不修（無法離線驗證）。
    /// </remarks>
    public bool IsAutoTargetingEnabled()
    {
        if (!PluginIsLoaded)
        {
            PluginLog.Verbose($"[ConflictingPlugins] [{PluginName}] " +
                            $"Plugin is not loaded.");
            return false;
        }

        var ai = Plugin.GetFoP("_ai");
        if (ai == null)
        {
            PluginLog.Verbose(
                $"[ConflictingPlugins] [{PluginName}] Could not access _ai field");
            return false;
        }

        if (ai.GetFoP("Beh") == null)
        {
            PluginLog.Verbose(
                $"[ConflictingPlugins] [{PluginName}] AI is idle (`Beh` is null)");
            return false;
        }

        var aiConfig = ai.GetFoP("_config");
        if (aiConfig == null)
        {
            PluginLog.Verbose(
                $"[ConflictingPlugins] [{PluginName}] Could not access AI._config field");
            return false;
        }

        // 用非泛型 GetFoP + 模式比對：泛型版是 (T)GetFoP(...)，欄位不存在時會在
        // 拆箱 null 時擲 NullReferenceException，對上游改名毫無抵抗力。
        if (aiConfig.GetFoP("ForbidActions") is not bool aiForbidActions ||
            aiConfig.GetFoP("ManualTarget") is not bool aiManualTarget)
        {
            PluginLog.Verbose(
                $"[ConflictingPlugins] [{PluginName}] Could not read " +
                $"`AIConfig.ForbidActions` / `AIConfig.ManualTarget`");
            return false;
        }

        PluginLog.Verbose(
            $"[ConflictingPlugins] [{PluginName}] `AI.Running`: true, " +
            $"`AI.ForbidActions`: {aiForbidActions}, " +
            $"`AI.ManualTarget`: {aiManualTarget}");

        return !aiForbidActions && !aiManualTarget;
    }

    /// <summary>
    ///     BossMod(Reborn) 目前標記為「這一發該打斷」的敵人 InstanceID 清單。
    /// </summary>
    /// <returns>
    ///     空陣列 ＝ 沒有任何標記、對方沒安裝、端點不存在、或呼叫擲了例外。<br />
    ///     呼叫端一律把空陣列當成「沒有機制資訊」，<b>退回現行行為</b>。
    /// </returns>
    /// <remarks>
    ///     🔴 對方回的是<b>模組的原始標記</b>，刻意不含 InCombat／是否正在詠唱之類的
    ///     策略過濾（BMR 自己的消費端是在旗標之外另外加的）。所以這份清單只能當
    ///     「優先名單」跟 Wrath 既有的過濾條件<b>取交集</b>，不可以拿來取代既有過濾。
    /// </remarks>
    public ulong[] ShouldInterruptTargets() =>
        SafeHintList(_shouldInterruptTargets, "Hints.ShouldInterruptTargets");

    /// <summary>
    ///     BossMod(Reborn) 目前標記為「這一發該暈眩」的敵人 InstanceID 清單。
    /// </summary>
    /// <inheritdoc cref="ShouldInterruptTargets" />
    public ulong[] ShouldStunTargets() =>
        SafeHintList(_shouldStunTargets, "Hints.ShouldStunTargets");

    /// <summary>
    ///     BossMod(Reborn) 的模組是否宣告「本場眩暈只留給標記的讀條」。
    /// </summary>
    /// <returns>端點不存在（舊版）、未就緒或擲例外一律 <see langword="false" />＝沒有保留、照現行行為。</returns>
    public bool StunsReserved() => SafeHintFlag(_stunsReserved, "Hints.StunsReserved");

    /// <summary>同 <see cref="StunsReserved" />，對象是打斷。</summary>
    public bool InterruptsReserved() => SafeHintFlag(_interruptsReserved, "Hints.InterruptsReserved");

    private bool SafeHintFlag(Func<bool> ipc, string tag)
    {
        try
        {
            return ipc.TryInvoke(out var value) && value;
        }
        catch (Exception e)
        {
            if (EZ.Throttle($"MechanicHintsFailure_{tag}", TS.FromMinutes(1)))
                PluginLog.Information(
                    $"[MechanicHints] [{PluginName}] `{tag}` 呼叫失敗，本次視同沒有保留：" +
                    e.ToStringFull());
            return false;
        }
    }

    /// <summary>
    ///     取一份提示清單，任何失敗都降級成「沒有機制資訊」（空陣列）。
    /// </summary>
    /// <remarks>
    ///     若執行期型別對不上，Dalamud 會擲出的<b>不是</b>
    ///     <c>IpcNotReadyError</c> —— 而 ECommons 的 <c>TryInvoke</c>
    ///     <b>只攔 <c>IpcNotReadyError</c></b>，其餘例外會一路穿到連段裡。
    ///     所以這裡另外包一層 <see langword="try" />：任何例外都吃掉並回空陣列，
    ///     ＝功能降級成「BMR 不在」，不是壞掉。
    /// </remarks>
    private ulong[] SafeHintList(Func<ulong[]> ipc, string tag)
    {
        // 刻意不判 IsEnabled（每次都反射走訪已安裝插件清單，而這裡每幀被問兩次）：
        // 可用性由呼叫端的 BossModCheck.IpcAvailable（2 秒快取）把關；對方不在時 TryInvoke 回 false。
        try
        {
            if (!ipc.TryInvoke(out var hints))
            {
                PluginLog.Verbose($"[MechanicHints] [{PluginName}] " +
                                  $"`{tag}` IPC not available.");
                return [];
            }

            return hints ?? [];
        }
        catch (Exception e)
        {
            // 要使用者回報的診斷：這條是「功能悄悄不動」時唯一查得到的線索。
            if (EZ.Throttle($"MechanicHintsFailure_{tag}", TS.FromMinutes(1)))
                PluginLog.Information(
                    $"[MechanicHints] [{PluginName}] `{tag}` 呼叫失敗，" +
                    $"本次視同「沒有機制資訊」並退回現行的打斷／暈眩目標選擇：" +
                    e.ToStringFull());
            return [];
        }
    }

    /// <summary>
    ///     <c>BossMod.Hints.IsActionDashSafe</c>：(技能 id, 目標 GameObjectId) → 0 不知道／1 安全／2 危險。
    /// </summary>
    /// <remarks>
    ///     刻意不包 try、也不判 <see cref="ReusableIPC.IsEnabled" />（每次都反射掃外掛清單）：
    ///     呼叫端 <c>DashSafety</c> 用 2 秒快取的可用性判斷，並自己攔所有例外與退避。
    /// </remarks>
    internal Func<uint, ulong, int> IsActionDashSafe => _isActionDashSafe;

    /// <summary>
    ///     <c>BossMod.DeepDungeon.IsPullSafe</c>：(目標 GameObjectId) → true＝可以安全開打、false＝會一次拉太多隻。
    /// </summary>
    /// <remarks> 不包 try：呼叫端 <c>DeepDungeonPullSafety</c> 攔所有例外並退避，失敗一律當 true。 </remarks>
    internal Func<ulong, bool> IsPullSafe => _isPullSafe;

    /// <summary> <c>BossMod.Hints.AoeAvoidTargets</c>：模組宣告範圍技不可波及的敵人 InstanceID（＝EntityId）。原始委派，不吞例外。 </summary>
    /// <remarks> 呼叫端 <c>BossModAoeAvoid</c> 攔所有例外並退避，失敗一律當沒有標記。 </remarks>
    internal Func<ulong[]> AoeAvoidTargets => _aoeAvoidTargets;

    /// <summary>
    ///     <c>BossMod.Hints.ForbiddenTargets</c>：BMR 不要選來打的敵人 InstanceID（＝EntityId；優先度 ≤ Undesirable，含還沒跟我方開打的）。
    ///     原始委派，不吞例外。
    /// </summary>
    /// <remarks> 呼叫端 <c>CastRetarget</c> 攔所有例外並退避，讀不到一律不換目標。 </remarks>
    internal Func<ulong[]> ForbiddenTargets => _forbiddenTargets;

    /// <summary> <c>BossMod.Hints.ShouldInterruptTargets</c> 的原始委派（不吞例外，失敗與「沒有標記」才分得開）。 </summary>
    /// <remarks> 呼叫端 <c>DeepDungeonInterruptFilter</c> 攔所有例外並退避，失敗一律照舊全打。 </remarks>
    internal Func<ulong[]> ShouldInterruptTargetsQuery => _shouldInterruptTargets;

    /// <summary> <c>BossMod.DeepDungeon.SelectiveInterruptActive</c> 的原始委派（不吞例外：端點不存在才分得出來）。 </summary>
    /// <remarks> 呼叫端 <c>DeepDungeonInterruptFilter</c> 攔所有例外並退避，失敗一律照舊全打。 </remarks>
    internal Func<bool> SelectiveInterruptActive => _selectiveInterruptActive;

    /// <summary> <c>BossMod.Hints.SpecialModeType</c>：BMR <c>AIHints.SpecialMode</c> 的整數值（0＝沒有）。原始委派，不吞例外。 </summary>
    /// <remarks> 呼叫端 <c>BossModHold</c> 攔所有例外並退避，失敗一律當不暫停。 </remarks>
    internal Func<int> SpecialModeType => _specialModeType;

    /// <summary> <c>BossMod.Hints.SpecialModeIn</c>：上面那個模式離生效還有幾秒（負值＝已生效；沒有時 <see cref="float.MaxValue" />）。 </summary>
    /// <remarks> 同 <see cref="SpecialModeType" />。 </remarks>
    internal Func<float> SpecialModeIn => _specialModeIn;

    /// <summary> <c>BossMod.Hints.MaxCastTime</c>：還能站著唸多久才必須動身（秒；<see cref="float.MaxValue" />＝不限制）。原始委派，不吞例外。 </summary>
    /// <remarks> 呼叫端 <c>CastWindow</c> 攔所有例外並退避，失敗一律當不限制。 </remarks>
    internal Func<float> MaxCastTime => _maxCastTime;

    /// <summary> <c>BossMod.Hints.MaxCastTimeSource</c>：0 這幀沒限制／1 至少一個危險類寫入／2 只有預設策略寫入。原始委派，不吞例外。 </summary>
    /// <remarks> 呼叫端 <c>CastWindow</c> 攔所有例外並退避，失敗一律交回釘死偵測。 </remarks>
    internal Func<int> MaxCastTimeSource => _maxCastTimeSource;

    /// <summary> <c>BossMod.AI.RequestApproach</c>(擁有者, 目標 GameObjectId, 射程, 要不要看得到, 租約秒數)：true＝收下、下一幀生效。原始委派，不吞例外。 </summary>
    /// <remarks> 呼叫端 <c>BossModApproach</c> 攔所有例外並退避。 </remarks>
    internal Func<string, ulong, float, bool, float, bool> RequestApproach => _requestApproach;

    /// <summary> <c>BossMod.AI.ReleaseApproach</c>(擁有者)。原始委派，不吞例外。 </summary>
    internal Func<string, bool> ReleaseApproach => _releaseApproach;

    /// <summary> <c>BossMod.AI.ApproachState</c>(擁有者)：BMR <c>ExternalApproachRequest.State</c> 的整數值。原始委派，不吞例外。 </summary>
    internal Func<string, int> ApproachState => _approachState;

    /// <summary> <c>BossMod.AI.IsNavigating</c>：BMR 的 AI 這一刻有沒有在帶路。原始委派，不吞例外；只給診斷行用。 </summary>
    internal Func<bool> AiIsNavigating => _aiIsNavigating;

    private long _raidwideFailureLoggedAt;

    /// <summary>
    ///     <c>BossMod.Hints.NextRaidwideDamageIn</c>：下一次全體傷害還有幾秒（對方沒有預告時回 <see cref="float.MaxValue" />）。
    /// </summary>
    /// <returns>
    ///     <see langword="null" />＝端點沒就緒、型別對不上或擲了任何例外，呼叫端一律當「沒有預告」。
    /// </returns>
    /// <remarks>
    ///     只能在框架執行緒呼叫：對方把這個端點包在主執行緒閘門裡，別的執行緒呼叫會阻塞最多 5 秒。
    /// </remarks>
    public float? NextRaidwideDamageIn() =>
        TryHint(_nextRaidwideDamageIn, ref _raidwideFailureLoggedAt, "[WrathCombo][自動減傷]",
            "Hints.NextRaidwideDamageIn", "本次視同沒有預告、退回敵方詠唱判斷");

    private long _tankbusterFailureLoggedAt;

    /// <summary>
    ///     <c>BossMod.Hints.NextTankbusterOnPlayerIn</c>：下一發打本機玩家的死刑還有幾秒（沒有預告時回 <see cref="float.MaxValue" />）。
    /// </summary>
    /// <returns><see langword="null" />＝端點不存在（舊版）、沒就緒、型別對不上或擲了任何例外，呼叫端一律當「沒有預告」。</returns>
    /// <remarks>只能在框架執行緒呼叫，理由同 <see cref="NextRaidwideDamageIn" />。</remarks>
    public float? NextTankbusterOnPlayerIn() =>
        TryHint(_nextTankbusterOnPlayerIn, ref _tankbusterFailureLoggedAt, "[WrathCombo][死刑預判減傷]",
            "Hints.NextTankbusterOnPlayerIn", "本次視同沒有預告、照舊只看血量");

    private long _severityFailureLoggedAt;

    /// <summary>
    ///     <c>BossMod.Hints.NextRaidwideSeverity</c>：下一筆全體傷害預測的危險度（0 未知、1 低、2 中、3 高）。
    /// </summary>
    /// <returns><see langword="null" />＝端點不存在（舊版）、沒就緒、型別對不上或擲了任何例外＝沒有危險度資訊。</returns>
    /// <remarks>只能在框架執行緒呼叫，理由同 <see cref="NextRaidwideDamageIn" />。</remarks>
    public int? NextRaidwideSeverity() =>
        TrySeverityHint(_nextRaidwideSeverity, "Hints.NextRaidwideSeverity");

    /// <summary>
    ///     <c>BossMod.Hints.NextRaidwideSourceAction</c>：下一筆全體傷害預測的來源技能 id（0＝不知道）。
    /// </summary>
    /// <returns><see langword="null" />＝端點不存在、沒就緒或呼叫失敗。</returns>
    public uint? NextRaidwideSourceAction() =>
        TrySeverityHint(_nextRaidwideSourceAction, "Hints.NextRaidwideSourceAction");

    /// <summary>
    ///     <c>BossMod.Hints.NextMitigableRaidwide*</c>：下一筆值得考慮減傷的全體傷害（低危散開排在前面時不會擋住後面那發），
    ///     秒數、危險度、來源技能指向同一筆預告。
    /// </summary>
    /// <returns><see langword="null" />＝端點不存在（舊版 BMR）、沒就緒、呼叫失敗或沒有預告；呼叫端退回 <see cref="NextRaidwideSeverity" /> 那組。</returns>
    /// <remarks>只能在框架執行緒呼叫，理由同 <see cref="NextRaidwideDamageIn" />。</remarks>
    public (float Seconds, int Severity, uint SourceAction)? NextMitigableRaidwide()
    {
        try
        {
            if (!_nextMitigableRaidwideIn.TryInvoke(out var seconds) || !float.IsFinite(seconds) || seconds >= float.MaxValue ||
                !_nextMitigableRaidwideSeverity.TryInvoke(out var severity) ||
                !_nextMitigableRaidwideSourceAction.TryInvoke(out var action))
                return null;
            return (seconds, severity, action);
        }
        catch (Exception e)
        {
            LogHintFailure(ref _severityFailureLoggedAt, e, SeverityArea, "Hints.NextMitigableRaidwide", SeverityFallback);
            return null;
        }
    }

    /// <summary>
    ///     <c>BossMod.Hints.NextHighRaidwideIn</c>：下一次高危全體傷害還有幾秒（本幀預告＋沿首領時間軸往後找）。
    /// </summary>
    /// <returns><see langword="null" />＝端點不存在（舊版 BMR）、沒就緒、呼叫失敗或找不到下一次高危。</returns>
    /// <remarks>只能在框架執行緒呼叫，理由同 <see cref="NextRaidwideDamageIn" />。</remarks>
    public float? NextHighRaidwideIn() =>
        TrySeverityHint(_nextHighRaidwideIn, "Hints.NextHighRaidwideIn") is { } seconds &&
        float.IsFinite(seconds) && seconds < float.MaxValue
            ? seconds
            : null;

    private T? TrySeverityHint<T>(Func<T> ipc, string tag) where T : struct =>
        TryHint(ipc, ref _severityFailureLoggedAt, SeverityArea, tag, SeverityFallback);

    // TryInvoke 只攔 IpcNotReadyError；型別對不上與對方擲出的例外在這裡吃掉，一律回 null＝沒有預告。
    private T? TryHint<T>(Func<T> ipc, ref long loggedAt, string area, string tag, string fallback) where T : struct
    {
        try
        {
            return ipc.TryInvoke(out var value) ? value : null;
        }
        catch (Exception e)
        {
            LogHintFailure(ref loggedAt, e, area, tag, fallback);
            return null;
        }
    }

    // 危險度這組端點共用一個節流欄位（一分鐘一行）。
    private const string
        SeverityArea = "[MitPolicy]",
        SeverityFallback = "本次視同沒有危險度資訊、團減照舊";

    // 每個節流欄位一分鐘記一行。
    private void LogHintFailure(ref long loggedAt, Exception e, string area, string tag, string fallback)
    {
        var now = Environment.TickCount64;
        if (now - loggedAt < 60_000)
            return;
        loggedAt = now;
        PluginLog.Information($"{area} [{PluginName}] `{tag}` 呼叫失敗，{fallback}：" + e.ToStringFull());
    }

    public DateTime LastModified()
    {
        if (!IsEnabled) return DateTime.MinValue;

        try
        {
            return _lastModified();
        }
        catch (Exception e)
        {
            PluginLog.Warning($"[ConflictingPlugins] [{PluginName}] " +
                              $"`Configuration.LastModified` failed: " +
                              e.ToStringFull());
            return DateTime.MinValue;
        }
    }

    // 下面每個標籤都寫全名並關掉前綴（applyPrefix: false）—— 原因見類別註解。
#pragma warning disable CS0649, CS8618 // Complaints of the method
    [EzIPC("BossMod.Rotation.ActionQueue.HasEntries", false)]
    private readonly Func<bool> _hasEntries = null!;

    [EzIPC("BossMod.Configuration.LastModified", false)]
    private readonly Func<DateTime> _lastModified = null!;

    [EzIPC("BossMod.ActionQueue.UseManualQueueEnabled", false)]
    private readonly Func<bool> _useManualQueueEnabled = null!;

    [EzIPC("BossMod.Hints.ShouldInterruptTargets", false)]
    private readonly Func<ulong[]> _shouldInterruptTargets = null!;

    [EzIPC("BossMod.Hints.ShouldStunTargets", false)]
    private readonly Func<ulong[]> _shouldStunTargets = null!;

    [EzIPC("BossMod.Hints.StunsReserved", false)]
    private readonly Func<bool> _stunsReserved = null!;

    [EzIPC("BossMod.Hints.InterruptsReserved", false)]
    private readonly Func<bool> _interruptsReserved = null!;

    [EzIPC("BossMod.Hints.IsActionDashSafe", false)]
    private readonly Func<uint, ulong, int> _isActionDashSafe = null!;

    [EzIPC("BossMod.DeepDungeon.IsPullSafe", false)]
    private readonly Func<ulong, bool> _isPullSafe = null!;

    // 明寫 None：端點不存在（舊版 BMR）要擲 IpcNotReadyError，呼叫端才分得出來並退避。
    [EzIPC("BossMod.Hints.AoeAvoidTargets", false, wrapper: SafeWrapper.None)]
    private readonly Func<ulong[]> _aoeAvoidTargets = null!;

    [EzIPC("BossMod.Hints.ForbiddenTargets", false, wrapper: SafeWrapper.None)]
    private readonly Func<ulong[]> _forbiddenTargets = null!;

    [EzIPC("BossMod.Hints.NextRaidwideDamageIn", false)]
    private readonly Func<float> _nextRaidwideDamageIn = null!;

    [EzIPC("BossMod.Hints.NextTankbusterOnPlayerIn", false)]
    private readonly Func<float> _nextTankbusterOnPlayerIn = null!;

    // 明寫 None（本類 EzIPC.Init 沒給包裝，預設已是 None；寫出來防日後改預設）：0 是合法的「未知」危險度，
    // 若改成會吞例外的包裝，「端點不存在」也回 0，舊版 BMR 就分不出來。
    [EzIPC("BossMod.Hints.NextRaidwideSeverity", false, wrapper: SafeWrapper.None)]
    private readonly Func<int> _nextRaidwideSeverity = null!;

    [EzIPC("BossMod.Hints.NextRaidwideSourceAction", false, wrapper: SafeWrapper.None)]
    private readonly Func<uint> _nextRaidwideSourceAction = null!;

    // 同上明寫 None：端點不存在才分得出舊版 BMR，好退回上面那組。
    [EzIPC("BossMod.Hints.NextMitigableRaidwideIn", false, wrapper: SafeWrapper.None)]
    private readonly Func<float> _nextMitigableRaidwideIn = null!;

    [EzIPC("BossMod.Hints.NextMitigableRaidwideSeverity", false, wrapper: SafeWrapper.None)]
    private readonly Func<int> _nextMitigableRaidwideSeverity = null!;

    [EzIPC("BossMod.Hints.NextMitigableRaidwideSourceAction", false, wrapper: SafeWrapper.None)]
    private readonly Func<uint> _nextMitigableRaidwideSourceAction = null!;

    [EzIPC("BossMod.Hints.NextHighRaidwideIn", false, wrapper: SafeWrapper.None)]
    private readonly Func<float> _nextHighRaidwideIn = null!;

    // SafeWrapper.IPCException 會把 IpcNotReadyError 吞成 false，舊版 BMR 就分不出來。
    [EzIPC("BossMod.DeepDungeon.SelectiveInterruptActive", false, wrapper: SafeWrapper.None)]
    private readonly Func<bool> _selectiveInterruptActive = null!;

    // 型別照提供端 IPCProvider 的 Register（float／int）；明寫 None 讓呼叫端分得出端點不存在。
    [EzIPC("BossMod.Hints.SpecialModeType", false, wrapper: SafeWrapper.None)]
    private readonly Func<int> _specialModeType = null!;

    [EzIPC("BossMod.Hints.SpecialModeIn", false, wrapper: SafeWrapper.None)]
    private readonly Func<float> _specialModeIn = null!;

    // 明寫 None：端點不存在（舊版 BMR）要擲 IpcNotReadyError，呼叫端 CastWindow 才分得出來並退避。型別照提供端 Register。
    [EzIPC("BossMod.Hints.MaxCastTime", false, wrapper: SafeWrapper.None)]
    private readonly Func<float> _maxCastTime = null!;

    [EzIPC("BossMod.AI.IsNavigating", false, wrapper: SafeWrapper.None)]
    private readonly Func<bool> _aiIsNavigating = null!;

    // 以下明寫 None：端點不存在（舊版 BMR）要擲 IpcNotReadyError，呼叫端才分得出來並退避。型別照提供端 Register。
    [EzIPC("BossMod.Hints.MaxCastTimeSource", false, wrapper: SafeWrapper.None)]
    private readonly Func<int> _maxCastTimeSource = null!;

    [EzIPC("BossMod.AI.RequestApproach", false, wrapper: SafeWrapper.None)]
    private readonly Func<string, ulong, float, bool, float, bool> _requestApproach = null!;

    [EzIPC("BossMod.AI.ReleaseApproach", false, wrapper: SafeWrapper.None)]
    private readonly Func<string, bool> _releaseApproach = null!;

    [EzIPC("BossMod.AI.ApproachState", false, wrapper: SafeWrapper.None)]
    private readonly Func<string, int> _approachState = null!;
#pragma warning restore CS8618, CS0649
}
