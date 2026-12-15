namespace WrathCombo.Combos.PvE;

/// <summary> 占星術士循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。 </summary>
internal static class AstPolicy
{
    /// <summary> 簡易模式占卜的目標條件：血量 ≥10% 或首領戰（快死的雜兵不放）。 </summary>
    internal static bool DivinationTargetWorthIt(float targetHpPercent, bool inBossEncounter) =>
        targetHpPercent >= 10f || inBossEncounter;

    /// <summary> 進階占卜「目標血量不高於此值就不放」的門檻；單體與範圍各傳自己的鍵。 </summary>
    /// <param name="subOption"> 1＝所有敵人都檢查；0＝只檢查非首領。 </param>
    internal static int DivinationHpThreshold(int subOption, bool inBossEncounter, int option) =>
        subOption == 1 || !inBossEncounter ? option : 0;

    /// <summary> 進階移動光速的目標血量閘門：門檻 0＝不檢查（設定頁承諾的語意，沒有目標也放，同簡易）。 </summary>
    internal static bool LightspeedHpGate(float targetHpPercent, int option) =>
        option <= 0 || targetHpPercent > option;
}
