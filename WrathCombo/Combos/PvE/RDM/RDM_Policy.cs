namespace WrathCombo.Combos.PvE;

/// <summary>
///     赤魔道士的純判斷：不碰遊戲物件，離線探針直接編譯本檔（技能 ID 與 RDM 常數相同，探針對 EXD 的連擊欄驗）。
/// </summary>
internal static class RdmPolicy
{
    /// <summary>
    ///     連擊停在 <paramref name="comboAction" /> 之後，下一段是哪一招；0＝這一步之後沒有後續。
    ///     魔連攻、魔劃圓斬・三段、決斷是終點；附魔與一般版共用同一條連擊。
    /// </summary>
    internal static uint NextComboStep(uint comboAction) => comboAction switch
    {
        7504 or 7527 => 7512,   // 回刺／魔回刺 → 交擊斬
        7512 or 7528 => 7516,   // 交擊斬／魔交擊斬 → 連攻
        7530 => 37002,          // 魔劃圓斬・一段 → 二段
        37002 => 37003,         // 二段 → 三段
        7525 or 7526 => 16530,  // 赤火光／赤神聖 → 焦熱
        16530 => 25858,         // 焦熱 → 決斷
        _ => 0,
    };

    /// <summary>
    ///     魔元化會中斷連擊：連擊還在、而且下一段在目前等級已學會時不放。
    ///     下一段還沒學會＝連擊本來就在這裡結束，擋了只會無故延後魔元化。
    /// </summary>
    internal static bool ManaficationBreaksCombo(bool comboLive, uint nextStep, bool nextLearned) =>
        comboLive && nextStep != 0 && nextLearned;

    /// <summary>
    ///     鼓勵／魔元化的雜兵血量門檻：目標血量低於 <paramref name="floor" />% 就不開（增益時間用不完）。
    ///     <paramref name="floor" /> ≤ 0、首領戰、沒有敵對目標＝不檢查（沒目標時照舊放，不改開怪前的行為）。
    /// </summary>
    internal static bool BuffTrashGate(int floor, bool inBossEncounter, bool hasHostileTarget, float targetHpPercent) =>
        floor <= 0 || inBossEncounter || !hasHostileTarget || targetHpPercent >= floor;

    /// <summary> 黑白魔元都到這個值以上才算快滿。 </summary>
    internal const int RepriseOvercapMana = 95;

    /// <summary>
    ///     近戰外魔元快滿時用魔續斬（選項，預設關）：黑白都 ≥<see cref="RepriseOvercapMana" />、不在近戰距離、
    ///     不在近戰連擊中途、沒有待用的瞬發或顯貴衝擊（不搶它們的 GCD）、這個 GCD 之後不會用短兵相接衝進去、魔續斬可用。
    /// </summary>
    internal static bool RepriseForOvercap(int black, int white, bool inMelee, bool comboLive, bool instantPending,
        bool gapCloseExpected, bool repriseReady) =>
        black >= RepriseOvercapMana && white >= RepriseOvercapMana && !inMelee && !comboLive && !instantPending &&
        !gapCloseExpected && repriseReady;
}
