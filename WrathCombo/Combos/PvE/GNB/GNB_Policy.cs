namespace WrathCombo.Combos.PvE;

/// <summary> 絕槍戰士自動循環的純判斷（不碰遊戲物件，離線探針直接編譯本檔）。 </summary>
internal static class GnbPolicy
{
    /// <summary> 進階單體無情：目標血量要高於 <paramref name="stopBelow" />；子選項 1＝首領戰不看血量。 </summary>
    internal static bool AdvancedNoMercyHpOk(int subOption, bool inBossEncounter, float targetHpPercent, int stopBelow) =>
        (subOption == 1 && inBossEncounter) || targetHpPercent > stopBelow;

    /// <summary>
    ///     簡易單體的無情：目標在 5 米內；首領戰以外目標血量要不低於 <paramref name="trashFloor" />（≤ 0＝不檢查）。
    /// </summary>
    internal static bool SimpleNoMercyOk(float targetDistance, bool inBossEncounter, float targetHpPercent, int trashFloor) =>
        targetDistance <= 5f && (trashFloor <= 0 || inBossEncounter || targetHpPercent >= trashFloor);

    /// <summary> 爆發擊等烈牙：烈牙已在冷卻，或還沒學會（60 級前晶壤留到無情裡打）。 </summary>
    internal static bool GnashingFangSpentOrUnlearned(bool gnashingFangOnCooldown, bool gnashingFangLearned) =>
        gnashingFangOnCooldown || !gnashingFangLearned;

    /// <summary>
    ///     範圍簡易的晶壤消耗：72 級（命運之環）前只在連擊快溢出時用爆發擊；
    ///     之後在無情爆發中、血壤前 6 秒（76 級學會後）、或快溢出時用。
    /// </summary>
    internal static bool AoESpendCartridge(bool fatedCircleLearned, bool bloodfestLearned, bool burstReady,
        float bloodfestCooldown, bool overcapNext)
    {
        if (overcapNext)
            return true;
        if (!fatedCircleLearned)
            return false;
        return burstReady || (bloodfestLearned && bloodfestCooldown < 6);
    }

    /// <summary>
    ///     範圍模式在無情中也放烈牙的敵數條件：身邊 ≤3 隻（4 隻以上命運之環較划算）。
    ///     呼叫端先判可放烈牙、在無情中，再數敵人。
    /// </summary>
    internal static bool AoEGnashingFangTargets(int enemiesInRange) => enemiesInRange <= 3;

    /// <summary> 範圍主技能（惡魔切 10 級）還沒學會時，範圍連段改回傳單體連擊。 </summary>
    internal static bool AoEFallsBackToSingle(bool aoeStarterLearned) => !aoeStarterLearned;
}
