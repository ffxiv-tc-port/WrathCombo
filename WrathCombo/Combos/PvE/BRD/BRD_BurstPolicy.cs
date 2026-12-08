using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     吟遊詩人（含弓箭手）接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     三首歌、九天連箭、持續傷害／伶牙俐齒、鷹眼、完美音調（現行就只在滿 3 層或即將溢出時放）、
///     爆破箭／共鳴箭／返場餘音（會過期的觸發）屬一般循環，永不保留。
/// </summary>
internal static class BrdBurstPolicy
{
    /// <summary> 設定 <c>BRD_Burst_Hold</c> 的索引，只能追加。 </summary>
    internal enum Slot
    {
        RagingStrikes = 0,
        BattleVoice = 1,
        Barrage = 2,
        Sidewinder = 3,
        Bloodletter = 4,
        RadiantFinale = 5,
        ApexArrow = 6,
    }

    /// <summary> 絕峰箭：靈魂之聲滿 100 再扣就溢出。 </summary>
    internal const int SoulVoiceCap = 100;

    /// <summary> 爆發（或猛者被扣住）時絕峰箭的最低靈魂之聲，同現行「≥80 才在爆發窗放」。 </summary>
    internal const int ApexMinimum = 80;

    private static BurstProfile? _p;

    internal static BurstProfile Profile => _p ??= Build();

    private static BurstProfile Build() => new(23,
    [
        new(0, BurstCategory.SelfBuff, [101], HoldRule.Always, true),
        new(1, BurstCategory.RaidBuff, [118], HoldRule.Always, true),
        new(2, BurstCategory.SelfBuff, [107], HoldRule.Always, true),
        new(3, BurstCategory.BurstOgcd, [3562], HoldRule.Always, true),
        new(4, BurstCategory.ChargeSkill, [110, 117, 36975], HoldRule.SpendAtCap, true),
        new(5, BurstCategory.RaidBuff, [25785], HoldRule.Always, true),
        new(6, BurstCategory.GaugeSpender, [16496], HoldRule.SpendAtCap, true),
    ]);

    /// <summary>
    ///     「等另一個增益」的對齊要不要放行：爆發時、或等的那個增益被保留扣住（等不到）時放行，放行後要不要扣由各自的槽決定；
    ///     其他時候照現行。等猛者強擊的有側風誘導箭、失血箭系、絕峰箭、紛亂箭、光明神的最終樂章；
    ///     戰鬥之聲等最終樂章、猛者強擊等戰鬥之聲。
    /// </summary>
    internal static bool AlignOpen(in BurstContext ctx, bool awaitedHeld) =>
        BurstRules.GateOpen(ctx, GateKind.AlignmentWait, awaitedHeld);

    /// <summary> 失血箭／死亡箭雨／碎心箭共用層數：84 級起 3 層，之前 2 層。 </summary>
    internal static HoldFacts BloodletterFacts(uint charges, bool enhancedBloodletter) =>
        HoldFacts.ForCharges(charges, enhancedBloodletter ? 3 : 2);

    internal static HoldFacts ApexFacts(int soulVoice) => new(0, 0, 0f, soulVoice >= SoulVoiceCap);

    /// <summary> 側風誘導箭的時機：猛者剩 18 秒內的爆發窗、或猛者冷卻 &gt; 30 秒（現行），或對齊放行。 </summary>
    internal static bool SidewinderWindow(bool buffWindow, float ragingStrikesRemain, float ragingCd, bool alignOpen) =>
        buffWindow && ragingStrikesRemain < 18 || ragingCd > 30 || alignOpen;

    /// <summary> 失血箭系的「隨時可放」條件：猛者強擊的爆發窗、猛者冷卻 &gt; 30 秒（現行），或對齊放行。滿層照現行另判。 </summary>
    internal static bool BloodletterWindow(bool buffWindow, float ragingCd, bool alignOpen) =>
        buffWindow || ragingCd > 30 || alignOpen;

    /// <summary> 絕峰箭：現行判斷成立，或對齊放行且靈魂之聲 ≥ 80。 </summary>
    internal static bool ApexAllowed(bool legacy, bool alignOpen, int soulVoice) =>
        legacy || alignOpen && soulVoice >= ApexMinimum;

    /// <summary>
    ///     進階模式能力技區塊的閘門：現行是「猛者 2.7 秒內轉好就先不插能力技」（等增益區塊放猛者）。
    ///     猛者被扣住時它一直是「就緒」，照現行會整段能力技停擺，所以扣住時不擋。
    /// </summary>
    internal static bool AdvancedOgcdBlockOpen(bool buffTime, bool buffsPresetOn, bool ragingHeld) =>
        !buffTime || ragingHeld || !buffsPresetOn;
}
