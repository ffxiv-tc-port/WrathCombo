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

    /// <summary>
    ///     進階雪仇的血量門檻（判斷式是「血量 ≤ 門檻」）：出廠 0 在滑桿 1～100 之外，打開過設定的人被滑桿改寫成 1，
    ///     兩者都等於永遠不放 ⇒ ≤ 1 一律當成沒設過，用簡易模式的 90。
    /// </summary>
    internal static int ReprisalHealth(int stored) => stored <= 1 ? 90 : stored;

    /// <summary> 進階親疏自行的血量門檻：同上的出廠 0；≤ 1 改用戰士進階的出廠值 80。 </summary>
    internal static int ArmsLengthHealth(int stored) => stored <= 1 ? 80 : stored;

    /// <summary> 「全部敵人＝0／只對首領＝1」單選：1 以外一律當全部敵人（範圍鐵壁的出廠值 10 不是任何一個選項）。 </summary>
    internal static bool BossOnlyOptionAllows(int subOption, bool targetIsBoss) => subOption != 1 || targetIsBoss;

    /// <summary> 進階單體無情的距離：選項開＝與簡易相同，目標 5 米內才開。 </summary>
    internal static bool AdvancedNoMercyRangeOk(bool rangeCheckOn, float targetDistance) =>
        !rangeCheckOn || targetDistance <= 5f;

    /// <summary> 範圍「一轉好就開」的無情（簡易的時機）：冷卻好、爆發控制此刻不扣。 </summary>
    internal static bool AoENoMercyReadyNow(bool actionReady, bool held) => actionReady && !held;

    /// <summary>
    ///     範圍 72 級（命運之環）前快溢出時打爆發擊（簡易的行為）：選項開、溢出保護開、下一下連擊會溢出晶壤。
    /// </summary>
    internal static bool AoEPreFatedCircleOvercapBurstStrike(bool optionOn, bool overcapProtectionOn, bool fatedCircleLearned,
        bool overcapNext) =>
        optionOn && overcapProtectionOn && !fatedCircleLearned && overcapNext;

    /// <summary> 異聞治療門檻：出廠 0／被滑桿改寫成的 1 都等於永不放，≤ 1 改用暗黑騎士的出廠值 30。 </summary>
    internal static int VariantCureHealth(int stored) => stored <= 1 ? 30 : stored;
}
