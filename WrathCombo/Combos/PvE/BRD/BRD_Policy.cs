namespace WrathCombo.Combos.PvE;

/// <summary>
///     吟遊詩人自動循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
/// </summary>
internal static class BrdPolicy
{
    /// <summary>
    ///     目標血量 ≤ 這個百分比就不再上／刷新持續傷害。首領戰中：首領用 <paramref name="bossPct" />、
    ///     其他敵人用 <paramref name="bossAddsPct" />；不在首領戰：一律 <paramref name="trashPct" />。
    /// </summary>
    internal static int DotHpThreshold(bool inBossEncounter, bool targetIsBoss, int bossPct, int bossAddsPct,
        int trashPct)
    {
        if (inBossEncounter)
            return targetIsBoss ? bossPct : bossAddsPct;
        return trashPct;
    }

    /// <summary> 持續傷害血量閘門：目標血量高於門檻才上。沒有目標（血量 0）恆不上。 </summary>
    internal static bool DotHpGate(float targetHpPercent, bool inBossEncounter, bool targetIsBoss, int bossPct,
        int bossAddsPct, int trashPct) =>
        targetHpPercent > DotHpThreshold(inBossEncounter, targetIsBoss, bossPct, bossAddsPct, trashPct);

    /// <summary>
    ///     絕峰箭：靈魂之聲 ≥80 時在爆發窗或猛者強擊冷卻 50～62 秒時放；
    ///     滿 100 且猛者強擊不會在兩個 GCD 內轉好也放（再等只會溢出）。
    /// </summary>
    internal static bool PooledApex(int soulVoice, bool buffWindow, float ragingStrikesRemain, float ragingCd,
        float gcd)
    {
        if (soulVoice >= 80 && (buffWindow && ragingStrikesRemain < 18 || ragingCd >= 50 && ragingCd <= 62))
            return true;
        return soulVoice == 100 && ragingCd > 2 * gcd;
    }

    /// <summary> 死亡箭雨學會前，範圍循環以失血箭代替：要已學會、有層數，且上一個技能不是失血箭。 </summary>
    internal static bool AoeBloodletterBeforeRainOfDeath(bool rainOfDeathLearned, bool bloodletterLearned,
        bool lastWasBloodletter, uint bloodletterCharges) =>
        !rainOfDeathLearned && bloodletterLearned && !lastWasBloodletter && bloodletterCharges > 0;
}
