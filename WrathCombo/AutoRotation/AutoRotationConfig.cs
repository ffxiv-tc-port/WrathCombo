using System.Collections.Generic;

namespace WrathCombo.AutoRotation
{
    public class AutoRotationConfig
    {
        public bool Enabled;
        public bool InCombatOnly;
        public bool BypassQuest;
        public bool BypassFATE;
        public bool BypassBuffs;
        public int CombatDelay = 1;
        public bool EnableInInstance;
        public bool DisableAfterInstance;
        public DPSRotationMode DPSRotationMode;
        public HealerRotationMode HealerRotationMode;
        public HealerSettings HealerSettings = new();
        public DPSSettings DPSSettings = new();
        public int Throttler = 50;
        public bool OrbwalkerIntegration;
        // 秒；GCD 剩這麼多（能力技：動畫鎖剩這麼多）就先送，讓遊戲排進佇列。0＝等轉完才送。
        // 讀取一律經 AutoRotationConfigIPCWrapper（夾在 0～QueueTiming.MaxWindow）。
        public float QueueWindow = QueueTiming.DefaultWindow;
        // 深層迷宮裡開打還沒戰鬥的敵人前先問 BossMod(Reborn)；見 Data/DeepDungeonPullSafety.cs。
        public bool DeepDungeonPullSafety = true;
        // 深層迷宮裡範圍門檻只算已在戰鬥中的敵人、範圍技不打還沒開打的敵人；見 Data/DeepDungeonAoeSpare.cs。
        public bool DeepDungeonAoeSpareUnengaged = true;
        // 範圍技不波及 BossMod(Reborn) 標成不可波及的敵人（寶物庫還沒輪到的曼德拉）；見 Data/BossModAoeAvoid.cs。
        public bool BossModAoeAvoid = true;
        // BossMod(Reborn) 回報熱病類機制時整輪不出招；見 Data/BossModHold.cs。
        public bool BossModHoldPause = true;
        // BossMod(Reborn) 回報唸不完（快要閃避）時先不送詠唱技；見 Data/CastWindow.cs。
        public bool BossModCastWindow = true;
        // 射程不足或看不到目標時請 BossMod(Reborn) 的 AI 帶到可施放的位置；見 Data/BossModApproach.cs。
        public bool BossModApproach = true;
        // 單體詠唱的目標活不過這一發時，這一發改打附近活得比較久的敵人；見 Data/CastRetarget.cs。
        public bool CastRetargetDying = true;
        // DailyDuty 通緝令自動開打要求的那一隻可在戰鬥外出手；見 Services/IPC_Subscriber/DailyDuty.cs。
        public bool BypassDailyDutyHunt = true;
    }

    public class DPSSettings
    {
        public bool FATEPriority = false;
        public bool QuestPriority = false;
        public int? DPSAoETargets = 3;

        /// <summary>
        ///     逐職業覆寫「AoE 傷害功能所需目標數」。key ＝ ClassJob RowId
        ///     (已正規化成職業 id，見 <see cref="DPSSettingsIPCWrapper.NormalizeJobId" />)。
        ///     鍵不存在 ＝ 沿用全域的 <see cref="DPSAoETargets" />；
        ///     鍵存在但值為 <c>null</c> ＝ 該職業關閉 AoE 傷害功能(與全域欄位取消勾選同義)。
        ///     這兩種狀態必須分得出來，所以查詢一律看 <see cref="TryGetJobOverride" /> 的 bool 回傳值，不要用「值是不是 null」去猜。
        ///     既有使用者的設定檔沒有這個鍵時 Newtonsoft 保留欄位初始值(空字典)，也就是沒有任何職業有覆寫。
        /// </summary>
        public Dictionary<uint, int?> DPSAoETargetsPerJob = new();

        public bool PreferNonCombat = false;
        public bool OnlyAttackInCombat = false;
        public bool AlwaysSelectTarget = true;
        public float MaxDistance = 25;
        public bool AoEIgnoreManual = false;

        /// <summary>
        ///     查某個職業有沒有自己的設定。每幀會被呼叫，刻意用字典查詢而不是 LINQ。
        /// </summary>
        /// <param name="jobId">
        ///     已正規化的職業 id(呼叫端請先過
        ///     <see cref="DPSSettingsIPCWrapper.NormalizeJobId" />)。
        /// </param>
        /// <param name="value">該職業的值；<c>null</c> 代表該職業關閉 AoE。</param>
        /// <returns><c>true</c> ＝ 這個職業有自己的設定。</returns>
        public bool TryGetJobOverride(uint jobId, out int? value)
        {
            if (jobId == 0)
            {
                value = null;
                return false;
            }

            return DPSAoETargetsPerJob.TryGetValue(jobId, out value);
        }
    }

    public class HealerSettings
    {
        public int SingleTargetHPP = 70;
        public int AoETargetHPP = 80;
        public int SingleTargetRegenHPP = 60;
        public int? AoEHealTargetCount = 2;
        public int HealDelay = 1;
        public bool ManageKardia = false;
        public bool KardiaTanksOnly = false;
        public bool AutoRez = false;
        public bool AutoRezRequireSwift = false;
        public bool AutoRezDPSJobs = false;
        public bool AutoRezOutOfParty = false;
        // 自動復活前的自保門檻（％）：自己低於它且被 2 隻以上敵人選中時先不拉人；0＝不檢查（舊行為，RezSelfSafetyPolicy）。
        public int AutoRezSelfSafetyHpp = 60;
        // 自動復活與復活重定向自動挑人時，跳過帶「限制復活」的死者（改由玩家手動）。
        public bool AutoRezSkipLimitedRaise = true;
        // 自動單體治療把選中的目標換成隊友後，補完換回原本那隻敵人；關掉＝舊行為，目標停在隊友身上。
        public bool RestoreTargetAfterHeal = true;
        // 輸出目標選擇「手動」選中隊友時，攻擊技改打那位隊友的目標（HealerAllyTargetPolicy）；玩家選中的目標不動。
        public bool AttackAllysTarget = false;
        // 赤魔自動復活（RdmRaisePolicy）：A＝最後一發只給坦克與治療職業、B＝小隊坦克或治療職業全倒時中斷輸出先拉、C＝治療職業＞坦克＞DPS。
        public bool AutoRezRDMReserveLastForTankHealer = true;
        public bool AutoRezRDMEmergency = true;
        public bool AutoRezRDMRolePriority = true;
        public bool AutoCleanse = false;
        public bool PreEmptiveHoT = false;
        public bool IncludeNPCs = false;

    }

    /// <summary>
    ///     「AoE 傷害功能所需目標數」這一格的生效值是從哪裡來的。純診斷用。
    /// </summary>
    public enum AoETargetsSource
    {
        /// <summary>被其他插件用 IPC 租約接管。</summary>
        Lease,

        /// <summary>目前職業有自己的覆寫值。</summary>
        Job,

        /// <summary>沿用全域設定。</summary>
        Global,
    }
}
