namespace WrathCombo.Combos.PvE;

/// <summary> 絕槍戰士自動循環的純判斷（不碰遊戲物件，離線探針直接編譯本檔）。 </summary>
internal static class GnbPolicy
{
    /// <summary> 進階單體無情：目標血量要高於 <paramref name="stopBelow" />；子選項 1＝首領戰不看血量。 </summary>
    internal static bool AdvancedNoMercyHpOk(int subOption, bool inBossEncounter, float targetHpPercent, int stopBelow) =>
        (subOption == 1 && inBossEncounter) || targetHpPercent > stopBelow;

    /// <summary> 範圍主技能（惡魔切 10 級）還沒學會時，範圍連段改回傳單體連擊。 </summary>
    internal static bool AoEFallsBackToSingle(bool aoeStarterLearned) => !aoeStarterLearned;
}
