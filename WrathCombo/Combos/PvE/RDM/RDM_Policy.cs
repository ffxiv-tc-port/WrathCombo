using System.Collections.Generic;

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

    /// <summary> 詠唱 5 秒的招：赤雷電、赤勁風、赤大雷電、赤大勁風、散碎、衝擊（台服 EXD <c>Cast100ms</c>＝50）。 </summary>
    internal static bool IsLongCast(uint actionId) => actionId is 7505 or 7507 or 25855 or 25856 or 7509 or 16526;

    /// <summary> 起手 5 秒招那一步沒看到瞬發時，等狀態送到本機的寬限（從上一招結束算）。 </summary>
    internal const double OpenerInstantGraceSeconds = 1.0;

    internal enum OpenerStepVerdict : byte
    {
        Go = 0,
        Hold,
        Abort,
    }

    /// <summary>
    ///     起手這一步能不能照排：不是 5 秒招、身上有連續魔法／促進／即刻詠唱、或正在詠唱（排進遊戲佇列，唸完才放）＝照排；
    ///     否則寬限內先不出招（<see cref="OpenerStepVerdict.Hold" />），過了寬限仍沒有＝起手失敗、回一般循環先打 2 秒招。
    /// </summary>
    internal static OpenerStepVerdict OpenerLongCastVerdict(bool longCastStep, bool canInstant, bool casting,
        double secondsSinceLastAction, double graceSeconds) =>
        !longCastStep || canInstant || casting ? OpenerStepVerdict.Go :
        secondsSinceLastAction < graceSeconds ? OpenerStepVerdict.Hold :
        OpenerStepVerdict.Abort;

    /// <summary> 起手第 2 步起送出的招算不算「別的預設出的 GCD」：GCD、而且不是起手排定的招，也不是起手期間刻意插入的招。 </summary>
    internal static bool IsForeignOpenerGcd(uint actionId, bool isGcd, IReadOnlySet<uint> openerActions) =>
        isGcd && !openerActions.Contains(actionId);

    /// <summary> 近戰連段（魔回刺 1.5＋魔交擊斬 1.5＋魔連攻 2.2）加寬限要站在近戰內的秒數。 </summary>
    internal const float StMeleeComboSeconds = 5.7f;

    /// <summary> 魔劃圓斬三段（各 1.5）加寬限。 </summary>
    internal const float AoeMeleeComboSeconds = 5.0f;

    /// <summary>
    ///     BossMod(Reborn) 回報的「還能站多久」夠不夠打完整段近戰：不知道（<see langword="null" />）＝照開；
    ///     魔法劍術（魔元化給的免費三段）由呼叫端另外放行。
    /// </summary>
    internal static bool MeleeStartAllowed(float? standSeconds, float comboSeconds) =>
        standSeconds is not { } s || s >= comboSeconds;

    /// <summary>
    ///     單體近戰連段停在回刺／交擊斬（<paramref name="nextStep" /> 是交擊斬 7512 或連攻 7516、已學會）、連擊計時還在、魔元夠接下一段，
    ///     人卻在近戰外、這個 GCD 也不會用短兵相接衝回去 ⇒ 請 BossMod(Reborn) 帶回近戰；這一招照舊走遠程。
    /// </summary>
    internal static bool MidComboApproach(bool comboLive, uint nextStep, bool nextLearned, bool manaOk, bool hasTarget,
        bool inMelee, bool dashThisGcd) =>
        comboLive && (nextStep is 7512 or 7516) && nextLearned && manaOk && hasTarget && !inMelee && !dashThisGcd;

    internal enum TightWindowPick : byte
    {
        None = 0,
        GrandImpact,
        Instant,
        Acceleration,
        Swiftcast,
    }

    /// <summary>
    ///     唸不完詠唱時挑瞬發的順序：顯貴衝擊 → 已有的瞬發（連續魔法下的詠唱招本來就瞬發）→ 促進 → 即刻詠唱；都沒有＝不挑，
    ///     交給自動循環擋下詠唱。<paramref name="allyDown" />＝有隊友倒地：即刻詠唱留給復活。
    /// </summary>
    internal static TightWindowPick PickForTightWindow(bool grandImpact, bool hasInstant, bool accelerationReady,
        bool swiftcastReady, bool allyDown) =>
        grandImpact ? TightWindowPick.GrandImpact :
        hasInstant ? TightWindowPick.Instant :
        accelerationReady ? TightWindowPick.Acceleration :
        swiftcastReady && !allyDown ? TightWindowPick.Swiftcast :
        TightWindowPick.None;

    /// <summary> 單純移動也要在 GCD 區換瞬發的最短移動時間：碎步不吃掉促進。 </summary>
    internal const double MovingInstantMinMs = 300;

    /// <summary>
    ///     移動中、GCD 已轉好（能力技區的「移動中促進／即刻」此時進不去）且移動滿 <see cref="MovingInstantMinMs" />：
    ///     這個 GCD 只剩詠唱招時改在 GCD 區挑瞬發，不必等 BMR 回報唸不完。
    ///     只在戰鬥中而且有敵對目標時：戰鬥外跑步或沒目標時 GCD 恆轉好，不可把促進當成空放。
    /// </summary>
    internal static bool MovingInstantWanted(bool moving, double movingMs, float remainingGcd, bool inCombat, bool hostileTarget) =>
        inCombat && hostileTarget && moving && movingMs >= MovingInstantMinMs && remainingGcd <= 0;

    /// <summary> 唸得完嗎：不知道上限（<see langword="null" />）＝唸得完。 </summary>
    internal static bool CastFits(float? maxCastSeconds, float castSeconds) =>
        maxCastSeconds is not { } m || castSeconds <= m;

    /// <summary> BMR 回報唸不完時先換瞬發；同 <see cref="MovingInstantWanted" /> 只在戰鬥中且有敵對目標（戰鬥外 BMR 照樣回報上限）。 </summary>
    internal static bool TightWindowWanted(float? maxCastSeconds, float castSeconds, bool inCombat, bool hostileTarget) =>
        inCombat && hostileTarget && !CastFits(maxCastSeconds, castSeconds);

    /// <summary>
    ///     促進／即刻詠唱送出後這段時間內視為瞬發已在路上：狀態要等伺服器回應才上身，這段空窗裡再挑一次會被遊戲排進佇列、
    ///     動畫鎖解除時照送＝疊放。要涵蓋送出到狀態上身（錄影最慢約 0.27 秒），也不可長到擋下用掉之後的下一次。
    /// </summary>
    internal const float InstantSentGraceSeconds = 1f;
}
