using Dalamud.Configuration;
using ECommons.DalamudServices;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using ECommons.Logging;
using WrathCombo.AutoRotation;
using WrathCombo.Combos;
using WrathCombo.Extensions;
using WrathCombo.Services;
using WrathCombo.Window;
using Debug = WrathCombo.Window.Tabs.Debug;

namespace WrathCombo.Core
{
    /// <summary> Plugin configuration. </summary>
    [Serializable]
    public class PluginConfiguration : IPluginConfiguration
    {
        #region Version

        /// <summary> Gets or sets the configuration version. </summary>
        public int Version { get; set; } = 5;

        #endregion

        #region EnabledActions

        /// <summary>
        ///     🔴 保護 <see cref="enabledActions" /> 與 <see cref="autoActions" /> 的鎖。
        ///     <b>只在「換掉整份集合」時取</b>，讀取端完全不需要它。
        /// </summary>
        /// <remarks>
        ///     這把鎖是葉節點：鎖內只做集合複製與參考指派就出來，不呼叫 ImGui、
        ///     不做檔案 I/O、不呼叫別的外掛、不呼叫 IPC。
        /// </remarks>
        [JsonIgnore]
        private readonly object collectionGate = new();

        /// <summary>
        ///     The backing store for <see cref="EnabledActions" />.
        /// </summary>
        /// <remarks>
        ///     <b>永遠不要就地增修這一份</b>（Add／Remove／Clear／RemoveWhere）：它被三種執行緒同時讀——繪製執行緒（設定視窗）、
        ///     framework 執行緒（每一幀的戰鬥判斷式，<see cref="PresetStorage.IsEnabled" />）、<b>承租外掛自己的執行緒</b>（<c>[EzIPC]</c> 端點 →
        ///     <see cref="Services.IPC.Search.PresetStates" /> → <c>CustomComboFunctions.IsEnabled</c>）。裸 <see cref="HashSet{T}" /> 零同步，失敗形式是<b>集合本身壞掉</b>。<br />
        ///     所以走 <b>copy-on-write</b>：改動一律在鎖內複製一份新的、改完再一次把參考指派回來；參考指派是原子的，
        ///     讀取端拿到的永遠是一份完整、不會再被改動的快照，<b>完全不必取鎖</b>。
        /// </remarks>
        [JsonProperty("EnabledActionsV6")]
        private HashSet<CustomComboPreset> enabledActions = [];

        /// <summary> Gets the collection of enabled combos. </summary>
        /// <remarks>
        ///     這是一份唯讀快照。要改請用 <see cref="EnableAction" />、
        ///     <see cref="DisableAction" />、<see cref="ClearEnabledActions" />、
        ///     <see cref="RemoveEnabledActionsWhere" />。
        /// </remarks>
        [JsonIgnore]
        public IReadOnlySet<CustomComboPreset> EnabledActions => enabledActions;

        /// <summary> 把一個 preset 加進已啟用清單。 </summary>
        /// <returns>是不是真的加了（同 <c>HashSet.Add</c> 的回傳語意）。</returns>
        public bool EnableAction(CustomComboPreset preset)
        {
            lock (collectionGate)
            {
                if (enabledActions.Contains(preset))
                    return false;
                var rebuilt = new HashSet<CustomComboPreset>(enabledActions)
                    { preset };
                enabledActions = rebuilt;
                return true;
            }
        }

        /// <summary> 把一個 preset 從已啟用清單移除。 </summary>
        /// <returns>是不是真的移除了（同 <c>HashSet.Remove</c> 的回傳語意）。</returns>
        public bool DisableAction(CustomComboPreset preset)
        {
            lock (collectionGate)
            {
                if (!enabledActions.Contains(preset))
                    return false;
                var rebuilt = new HashSet<CustomComboPreset>(enabledActions);
                rebuilt.Remove(preset);
                enabledActions = rebuilt;
                return true;
            }
        }

        /// <summary> 清空已啟用清單。 </summary>
        public void ClearEnabledActions()
        {
            lock (collectionGate)
                enabledActions = [];
        }

        /// <summary> 移除所有符合條件的 preset。 </summary>
        /// <returns>移除了幾個（同 <c>HashSet.RemoveWhere</c> 的回傳語意）。</returns>
        public int RemoveEnabledActionsWhere(Predicate<CustomComboPreset> match)
        {
            lock (collectionGate)
            {
                var rebuilt = new HashSet<CustomComboPreset>(enabledActions);
                var removed = rebuilt.RemoveWhere(match);
                if (removed > 0)
                    enabledActions = rebuilt;
                return removed;
            }
        }

        #endregion

        #region Settings Options

        /// <summary> Gets or sets a value indicating whether to output combat log to the chatbox. </summary>
        public bool EnabledOutputLog { get; set; } = false;

        /// <summary> Gets or sets a value indicating whether to hide combos which conflict with enabled presets. </summary>
        public bool HideConflictedCombos { get; set; } = false;

        /// <summary> Gets or sets a value indicating whether to hide the children of a feature if it is disabled. </summary>
        public bool HideChildren { get; set; } = false;

        /// <summary> 功能清單的說明全部攤開（舊畫法）；關著時說明收進名稱那一行的說明圖示。 </summary>
        public bool ShowAllPresetDescriptions { get; set; } = false;

        /// <summary> Gets or sets the offset of the melee range check. Default is 0. </summary>
        public double MeleeOffset { get; set; } = 0;

        public bool BlockSpellOnMove = false;

        public Vector4 TargetHighlightColor { get; set; } = new() { W = 1, X = 0.5f, Y = 0.5f, Z = 0.5f };

        public bool OutputOpenerLogs;

        public float MovementLeeway = 0f;

        public float OpenerTimeout = 4f;

        public bool PerformanceMode = false;

        public int Throttle = 50;

        public double InterruptDelay  = 0.0f;
        
        public int MaximumWeavesPerWindow = 2;

        public bool OpenToPvE = false;

        public bool OpenToPvP = false;

        public bool OpenToCurrentJob = false;

        public bool OpenToCurrentJobOnSwitch = false;

        #region Target Settings

        public bool RetargetHealingActionsToStack = false;

        public bool AddOutOfPartyNPCsToRetargeting = false;

        public bool UseUIMouseoverOverridesInDefaultHealStack = false;

        public bool UseFieldMouseoverOverridesInDefaultHealStack = false;

        public bool UseFocusTargetOverrideInDefaultHealStack = false;

        public bool UseLowestHPOverrideInDefaultHealStack = false;

        public bool UseCustomHealStack = false;

        #region Mechanic-Aware Enemy Targeting

        /// <summary>
        ///     打斷／暈眩的目標選擇要不要參考 BossMod(Reborn) 的機制標記。
        /// </summary>
        /// <remarks>
        ///     預設 <see langword="false" /> ＝ 完全維持現行行為。<br />
        ///     開啟後只是把 BMR 標記過的敵人<b>排到前面</b>，仍然要通過既有的
        ///     敵對／可選取／距離／可打斷／ICD 判斷。BMR 缺席或沒標記任何東西時，
        ///     排序沒有東西可排，結果與關閉時相同。
        /// </remarks>
        public bool MechanicAwareTargeting = false;

        /// <summary>
        ///     嚴格模式：只把 BMR 標記過的敵人列入候選。
        /// </summary>
        /// <remarks>
        ///     🔴 這一條會<b>減少</b>出手：BMR 缺席或清單為空時，打斷／暈眩的目標
        ///     選擇一律回 <see langword="null" />（＝不出手）。
        ///     只在 <see cref="MechanicAwareTargeting" /> 開啟時有效。
        /// </remarks>
        public bool MechanicAwareTargetingStrictOnly = false;

        /// <summary>
        ///     深層迷宮非首領層：打斷技只打 BossMod(Reborn) 標記為該打斷的詠唱。
        /// </summary>
        /// <remarks>
        ///     預設 <see langword="false" />＝現行行為。BMR 不在或 IPC 失敗時照舊全打；見 <c>Data/DeepDungeonInterruptFilter.cs</c>。
        /// </remarks>
        public bool DeepDungeonSelectiveInterrupt = false;

        /// <summary>
        ///     承上：目前目標不該打斷時，傷頭改打被標記的施放者（只換技能目標，不換玩家選中的目標）。
        ///     只在 <see cref="DeepDungeonSelectiveInterrupt" /> 開啟時有效。
        /// </summary>
        public bool DeepDungeonInterruptRetarget = false;

        /// <summary>
        ///     暈眩目標選擇要不要跳過 MonsterDex 明確標示為「不吃暈眩」的敵人。
        /// </summary>
        /// <remarks>
        ///     🔴 只有在 MonsterDex <b>明確回報 bit0 ＝ 0</b> 時才排除。
        ///     沒安裝、端點不存在、查無資料（回 <c>-1</c>）一律<b>放行</b>，
        ///     絕不把「不知道」當成「免疫」。
        /// </remarks>
        public bool MonsterDexStunGate = false;

        /// <summary>
        ///     照 BossMod(Reborn) 的危險讀條標記眩暈／打斷：標記該眩暈的那一刻越過自動眩暈的首領排除，
        ///     模組宣告保留時不對沒標記的讀條用眩暈／打斷。
        /// </summary>
        /// <remarks>
        ///     預設 <see langword="true" />：BMR 不在、舊版或沒標記時行為與關閉相同，只有模組明確標記才改變出手；
        ///     既有設定檔沒有這個鍵＝吃這個初始值。見 <c>Data/MechanicHints.cs</c>。
        /// </remarks>
        public bool BossModControlMarks = true;

        /// <summary>
        ///     近戰職業在 BossMod(Reborn) 標記「該眩暈」的目前目標讀條上自動用掃腿（需 <see cref="BossModControlMarks" />）。
        /// </summary>
        /// <remarks>
        ///     預設 <see langword="true" />：只對模組明確標記的讀條出手、從不對一般讀條；BMR 不在或沒標記時從不放掃腿。
        ///     見 <c>RoleActions.Melee.CanLegSweepMarkedCast</c>。
        /// </remarks>
        public bool BossModMeleeLegSweep = true;

        /// <summary>
        ///     坦克在 BossMod(Reborn) 預告「下一發死刑打你」且剩餘秒數在 <see cref="BossModTankbusterLeadSeconds" /> 內時開一個短減傷。
        /// </summary>
        /// <remarks>
        ///     預設 <see langword="true" />：只看模組標成死刑且指向本機玩家的預告，只用冷卻短的那一格；
        ///     BMR 不在、舊版或沒有預告時照舊只看血量。見 <c>Data/TankbusterForecast.cs</c>。
        /// </remarks>
        public bool BossModTankbusterMitigation = true;

        /// <summary>死刑預告提前量（秒）：剩餘秒數 ≤ 這個值才開短減傷。</summary>
        public float BossModTankbusterLeadSeconds = 2.5f;

        /// <summary>
        ///     依 BossMod(Reborn) 預告的全體傷害危險度安排團減：高才用大招、低就不放。
        /// </summary>
        /// <remarks>
        ///     預設 <see langword="true" />（使用者已授權改變行為；既有設定檔沒有這個鍵＝吃初始值）。
        ///     BMR 不在、舊版沒有危險度端點或沒有預告時，團減照舊看敵方詠唱。見 <c>Data/RaidwideMitigationPolicy.cs</c>。
        /// </remarks>
        public bool BossModRaidwideSeverity = true;

        /// <summary>中危（含未知）也用冷卻 90 秒以上的團減與 GCD 團盾。預設關＝中危只用冷卻 ≤60 秒的。</summary>
        public bool BossModRaidwideMediumUsesMajor = false;

        /// <summary>
        ///     中危（含未知）的團減，若 BMR 預告下一次高危會在冷卻轉好之前到，就留給那一次。
        ///     預設開（使用者裁定「只對高危、低危省冷卻」）；BMR 沒有 <c>Hints.NextHighRaidwideIn</c> 時不起作用。
        /// </summary>
        public bool BossModRaidwideReserveForHigh = true;

        /// <summary>
        ///     BMR 預告 10 秒內是已知固定比例大招、HP 低於 <see cref="FixedPercentSecondWindHpThreshold" /> 時，
        ///     近戰／遠程物理的主循環把內丹排在所有能力技之前。預設開（使用者指定）。見 <c>Data/FixedPercentHits.cs</c>。
        /// </summary>
        public bool FixedPercentSecondWindFirst = true;

        /// <summary>固定比例大招前優先內丹的 HP 門檻（%）：低於這個值才優先。</summary>
        public int FixedPercentSecondWindHpThreshold = 85;

        /// <summary>BMR 預告的那一發是已知固定比例大招時，自動團減一律不放（減傷無效）。預設開（使用者指定）。</summary>
        public bool FixedPercentSkipMitigation = true;

        /// <summary>
        ///     爆發控制總開關：內建首領血量表（死者宮殿 180 層）與 <c>/wrath burstmode</c> 手動指令。
        /// </summary>
        /// <remarks>
        ///     預設 <see langword="true" />：關掉＝所有職業的保留／爆發都不作用（含機工 180 層）。只在表列首領、手動指令時才改變出招。
        ///     例外：<see cref="DeepDungeonBonusNoBurst" /> 不受它影響。見 <c>Data/BurstControl.cs</c>。
        /// </remarks>
        public bool BurstControlEnabled = true;

        /// <summary>
        ///     深層迷宮裡連段的求值目標是獎勵怪（皮古邁歐、木精）＝保留：一般連段照打、扣住爆發（扣哪些照各職業的保留勾選）。
        ///     預設 <see langword="true" />；獨立於 <see cref="BurstControlEnabled" /> 與首領血量表。
        /// </summary>
        public bool DeepDungeonBonusNoBurst = true;

        /// <summary>全體傷害提前量（秒）：預告剩餘秒數 ≤ 這個值（再受效果持續時間限制）才開團減。赤魔沿用自己的提前量。</summary>
        public float BossModRaidwideLeadSeconds = 5f;

        #endregion

        // Just has value so the UI element for it is more obvious from the get-go
        public string[] CustomHealStack = [
            "FocusTarget",
            "HardTarget",
            "Self",
        ];

        public string[] RaiseStack = [
            "AnyHealer",
            "AnyTank",
            "AnyRaiser",
            "AnyDeadPartyMember",
        ];

        #endregion

        public bool ActionChanging = true;

        internal void SetActionChanging(bool? newValue = null)
        {
            if (newValue is not null && newValue != ActionChanging)
            {
                ActionChanging = newValue.Value;
                Save();
            }

            // hook 沒解到（遊戲改版）：沒有東西可以開關。
            if (Service.ActionReplacer.getActionHook is not { } getActionHook)
                return;

            // Checks if action replacing is not in line with the setting
            if (ActionChanging && !getActionHook.IsEnabled)
                getActionHook.Enable();
            if (!ActionChanging && getActionHook.IsEnabled)
                getActionHook.Disable();
        }

        public bool ShowHiddenFeatures = false;

        public bool SuppressQueuedActions = true;
        
        public bool UILeftColumnCollapsed = false;

        #endregion

        #region AutoAction Settings

        /// <summary>
        ///     The backing store for <see cref="AutoActions" />.
        /// </summary>
        /// <remarks>
        ///     與 <see cref="enabledActions" /> 同理：<b>永遠不要就地增修</b>，一律走 <see cref="SetAutoAction" />（copy-on-write）。
        ///     它同樣被 <c>[EzIPC]</c> 端點的執行緒（<see cref="Services.IPC.Search.PresetStates" /> 裡的 <c>AutoActions.TryGetValue</c>）與繪製執行緒同時碰。<br />
        ///     <b>型別必須維持 <see cref="Dictionary{TKey,TValue}" /></b>：使用者既有的設定檔裡這一份帶著 <c>$type</c> 標記
        ///     （Dalamud 存檔用 <c>TypeNameHandling.Objects</c>），換成別的具體型別會在載入時型別不合。
        /// </remarks>
        [JsonProperty("AutoActions")]
        private Dictionary<CustomComboPreset, bool> autoActions = [];

        /// <summary> Gets the Auto-Mode state of each preset. </summary>
        /// <remarks>這是一份唯讀快照。要改請用 <see cref="SetAutoAction" />。</remarks>
        [JsonIgnore]
        public IReadOnlyDictionary<CustomComboPreset, bool> AutoActions => autoActions;

        /// <summary> 設定一個 preset 的自動模式狀態。 </summary>
        /// <returns>值有沒有真的改變。</returns>
        public bool SetAutoAction(CustomComboPreset preset, bool state)
        {
            lock (collectionGate)
            {
                if (autoActions.TryGetValue(preset, out var current) &&
                    current == state)
                    return false;
                var rebuilt =
                    new Dictionary<CustomComboPreset, bool>(autoActions)
                        { [preset] = state };
                autoActions = rebuilt;
                return true;
            }
        }

        public AutoRotationConfig RotationConfig { get; set; } = new();

        public Dictionary<uint, uint> IgnoredNPCs { get; set; } = new();

        #endregion

        #region Custom Float Values

        [JsonProperty("CustomFloatValuesV6")]
        internal static Dictionary<string, float> CustomFloatValues { get; set; } = [];

        /// <summary> Gets a custom float value. </summary>
        public static float GetCustomFloatValue(string config, float defaultMinValue = 0)
        {
            if (!CustomFloatValues.TryGetValue(config, out float configValue))
            {
                SetCustomFloatValue(config, defaultMinValue);
                return defaultMinValue;
            }

            return configValue;
        }

        /// <summary> Sets a custom float value. </summary>
        public static void SetCustomFloatValue(string config, float value) => CustomFloatValues[config] = value;

        #endregion

        #region Custom Int Values

        [JsonProperty("CustomIntValuesV6")]
        internal static Dictionary<string, int> CustomIntValues { get; set; } = [];

        /// <summary> Gets a custom integer value. </summary>
        public static int GetCustomIntValue(string config, int defaultMinVal = 0)
        {
            if (!CustomIntValues.TryGetValue(config, out int configValue))
            {
                SetCustomIntValue(config, defaultMinVal);
                return defaultMinVal;
            }

            return configValue;
        }

        /// <summary> Sets a custom integer value. </summary>
        public static void SetCustomIntValue(string config, int value) => CustomIntValues[config] = value;

        #endregion

        #region Custom Int Array Values
        [JsonProperty("CustomIntArrayValuesV6")]
        internal static Dictionary<string, int[]> CustomIntArrayValues { get; set; } = [];

        /// <summary> Gets a custom integer array value. </summary>
        public static int[] GetCustomIntArrayValue(string config)
        {
            if (!CustomIntArrayValues.TryGetValue(config, out int[]? configValue))
            {
                SetCustomIntArrayValue(config, []);
                return [];
            }

            return configValue;
        }

        /// <summary> Sets a custom integer array value. </summary>
        public static void SetCustomIntArrayValue(string config, int[] value) => CustomIntArrayValues[config] = value;

        #endregion

        #region Custom Bool Values

        [JsonProperty("CustomBoolValuesV6")]
        internal static Dictionary<string, bool> CustomBoolValues { get; set; } = [];

        /// <summary> Gets a custom boolean value. </summary>
        public static bool GetCustomBoolValue(string config)
        {
            if (!CustomBoolValues.TryGetValue(config, out bool configValue))
            {
                SetCustomBoolValue(config, false);
                return false;
            }

            return configValue;
        }

        /// <summary> Sets a custom boolean value. </summary>
        public static void SetCustomBoolValue(string config, bool value) => CustomBoolValues[config] = value;

        #endregion

        #region Custom Bool Array Values

        [JsonProperty("CustomBoolArrayValuesV6")]
        internal static Dictionary<string, bool[]> CustomBoolArrayValues { get; set; } = [];

        /// <summary> Gets a custom boolean array value. </summary>
        public static bool[] GetCustomBoolArrayValue(string config)
        {
            if (!CustomBoolArrayValues.TryGetValue(config, out bool[]? configValue))
            {
                SetCustomBoolArrayValue(config, Array.Empty<bool>());
                return Array.Empty<bool>();
            }

            return configValue;
        }

        /// <summary> Sets a custom boolean array value. </summary>
        public static void SetCustomBoolArrayValue(string config, bool[] value) => CustomBoolArrayValues[config] = value;

        #endregion

        #region Job-specific

        /// <summary> Gets active Blue Mage (BLU) spells. </summary>
        public List<uint> ActiveBLUSpells { get; set; } = [];

        /// <summary> Gets or sets an array of 4 ability IDs to interact with the <see cref="CustomComboPreset.DNC_CustomDanceSteps"/> combo. </summary>
        public uint[] DancerDanceCompatActionIDs { get; set; } = [ 0, 0, 0, 0, ];

        #endregion

        #region Preset Resetting

        [JsonProperty]
        private static Dictionary<string, bool> ResetFeatureCatalog { get; set; } = [];

        private static bool GetResetValues(string config)
        {
            if (ResetFeatureCatalog.TryGetValue(config, out var value)) return value;

            return false;
        }

        private static void SetResetValues(string config, bool value)
        {
            ResetFeatureCatalog[config] = value;
        }

        public void ResetFeatures(string config, int[] values)
        {
            var alreadyReset = GetResetValues(config);
            Svc.Log.Debug($"{config} {alreadyReset}");
            if (!alreadyReset)
            {
                bool needToResetMessagePrinted = false;

                var presets = Enum.GetValues<CustomComboPreset>().Cast<int>();

                foreach (int value in values)
                {
                    Svc.Log.Debug(value.ToString());
                    if (presets.Contains(value))
                    {
                        var preset = Enum.GetValues<CustomComboPreset>()
                            .Where(preset => (int)preset == value)
                            .First();

                        if (!PresetStorage.IsEnabled(preset)) continue;

                        if (!needToResetMessagePrinted)
                        {
                            DuoLog.Error($"由於內部配置更新，某些功能已被停用:");
                            needToResetMessagePrinted = !needToResetMessagePrinted;
                        }

                        var info = preset.GetComboAttribute();
                        DuoLog.Error($"- {info.JobName}: {info.Name}");
                        DisableAction(preset);
                    }
                }

                if (needToResetMessagePrinted)
                    DuoLog.Error($"請重新啟用這些功能以繼續使用。我們為造成的不便深表歉意");
            }
            SetResetValues(config, true);

            // 已經重設過的版本這一趟什麼都沒改，不存檔：每次登入都會跑到這裡，
            // 而存檔會更新設定檔的修改時間，讓 Search.PresetStates 下一輪整份重建。
            if (!alreadyReset)
                Save();
        }

        #endregion

        #region Other (SpecialEvent, MotD)

        /// <summary> Hides the message of the day. </summary>
        /// <remarks> 登入公告已停用，這個值不再被讀取；保留屬性，既有設定檔裡的值才不會在存檔時被丟掉。</remarks>
        public bool HideMessageOfTheDay { get; set; } = false;

        /// <summary>
        ///     Whether the Major Changes window was hidden for a
        ///     specific version.
        /// </summary>
        /// <seealso cref="MajorChangesWindow"/>
        public Version HideMajorChangesForVersion { get; set; } =
            System.Version.Parse("0.0.0");

        /// <summary>
        ///     If the DTR Bar text should be shortened.
        /// </summary>
        public bool ShortDTRText { get; set; } = false;

        #endregion

        #region Saving

        /// <summary>
        ///     The queue of items to be saved.
        /// </summary>
        /// <remarks>
        ///     第二個欄位是「誰要求存檔」，只在存檔失敗的錯誤訊息裡用到。
        /// </remarks>
        internal static readonly Queue<(PluginConfiguration, string)> SaveQueue = [];

        /// <summary>
        ///     Whether an item is currently being saved.
        /// </summary>
        private static bool _isSaving;

        /// <summary>
        ///     Process the <see cref="SaveQueue"/>, trying to save each item.
        /// </summary>
        /// <seealso cref="Save"/>
        internal static void ProcessSaveQueue()
        {
            if (_isSaving || SaveQueue.Count == 0) return;

            _isSaving = true;
            (PluginConfiguration config, string trace) dequeued;

            // 鎖內只做佇列操作：序列化與寫檔（SavePluginConfig）一律在鎖外，
            // 否則每一個排存檔的執行緒都得跟著在磁碟上排隊。
            // 上面的 Count 檢查與這裡的取出不在同一段臨界區，所以用
            // TryDequeue 而不是 Dequeue：佇列被別人先清空時不會擲例外。
            lock (SaveQueue)
            {
                if (!SaveQueue.TryDequeue(out dequeued))
                {
                    _isSaving = false;
                    return;
                }
            }

            var (config, trace) = dequeued;

            try
            {
                Svc.PluginInterface.SavePluginConfig(config);
                _isSaving = false;
            }
            catch (Exception)
            {
                ScheduleRetrySave(config, trace);
            }
        }

        // 閉包類別會在捕獲它的方法入口就配置；拆出來，每幀都會走到的早退路徑（佇列空）才不配置。
        private static void ScheduleRetrySave(PluginConfiguration config, string trace) =>
            Svc.Framework.Run(() => RetrySave(config, trace));

        internal static void RetrySave
            (PluginConfiguration config, string trace)
        {
            var success = false;
            var retryCount = 0;

            while (!success)
            {
                try
                {
                    Svc.PluginInterface.SavePluginConfig(config);
                    success = true;
                }
                catch (Exception e)
                {
                    retryCount++;
                    if (retryCount < 3)
                    {
                        Task.Delay(20).Wait();
                        continue;
                    }

                    PluginLog.Error(
                        "Failed to save configuration after 3 retries.\n" +
                        e.Message + "\n" + trace);
                    _isSaving = false;
                    return;
                }
            }

            _isSaving = false;
        }

        /// <summary> Set the configuration to be saved to disk. </summary>
        /// <remarks>
        ///     Configurations set to be saved will be processed in the order they
        ///     were added, each frame.
        ///     同一份設定在佇列裡最多只會排一筆：序列化是在出列時才做，已經排隊的那一筆本來就會寫入「當下最新」的內容；
        ///     每個 tick 只處理一筆，重複排隊只會讓同一份檔案被重寫好幾次、佇列越積越長。
        /// </remarks>
        /// <seealso cref="SaveQueue"/>
        public void Save
            ([CallerMemberName] string caller = "",
             [CallerFilePath] string callerFile = "",
             [CallerLineNumber] int callerLine = 0)
        {
            if (Debug.DebugConfig)
                return;

            lock (SaveQueue)
            {
                foreach (var (queued, _) in SaveQueue)
                    if (ReferenceEquals(queued, this))
                        return;

                SaveQueue.Enqueue(
                    (this, $"{caller} ({Path.GetFileName(callerFile)}:{callerLine})"));
            }
        }

        /// <summary>
        ///     卸載時把佇列裡待存的項目收斂成「只存這一份設定一次」。
        /// </summary>
        /// <remarks>
        ///     鎖內只做佇列操作（清空佇列、排入這一份設定），真正的序列化與
        ///     寫檔由鎖外的 <see cref="ProcessSaveQueue"/> 執行 —— 存檔留在
        ///     鎖內會讓每一個排存檔的執行緒都跟著在磁碟上排隊。
        /// </remarks>
        /// <seealso cref="SaveQueue"/>
        /// <seealso cref="Save"/>
        internal void FlushQueuedSavesOnDispose
            ([CallerMemberName] string caller = "",
             [CallerFilePath] string callerFile = "",
             [CallerLineNumber] int callerLine = 0)
        {
            lock (SaveQueue)
            {
                SaveQueue.Clear();
                if (!Debug.DebugConfig)
                    SaveQueue.Enqueue(
                        (this, $"{caller} ({Path.GetFileName(callerFile)}:{callerLine})"));
            }

            ProcessSaveQueue();
        }

        #endregion
    }
}
