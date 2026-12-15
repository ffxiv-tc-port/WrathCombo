using System;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     戰士自動循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     威力與獸魂量取自台服 7.30 ActionTransient（74／94 級特性前的值見各方法）。
/// </summary>
internal static class WarPolicy
{
    // 與 WAR 的技能 id 相同；本檔不引用 WAR 以便單獨編譯。
    internal const uint Maim = 37, StormsPath = 42, StormsEye = 45, MythrilTempest = 16462;

    /// <summary>
    ///     下一個連擊技命中後會加多少獸魂：凶殘裂 10、暴風斬 20、暴風碎 10（35 級起）；秘銀暴風 20（74 級起）。
    /// </summary>
    internal static int NextComboGauge(uint nextAction, bool beastLearned, bool masteringTheBeast)
    {
        if (!beastLearned)
            return 0;

        return nextAction switch
        {
            Maim => 10,
            StormsPath => 20,
            StormsEye => 10,
            MythrilTempest => masteringTheBeast ? 20 : 0,
            _ => 0,
        };
    }

    /// <summary>
    ///     戰場風暴不在時照樣消耗獸魂：下一個連擊會讓獸魂超過 100。
    ///     斷檔中先放裂石飛環只少 10% 傷害，溢出的獸魂則整份丟掉。
    /// </summary>
    internal static bool OvercapSpendWithoutTempest(bool spenderLearned, bool hasTempest, int gauge, int nextComboGauge) =>
        spenderLearned && !hasTempest && gauge >= 50 && gauge + nextComboGauge > 100;

    /// <summary> 戰嚎（+50）不會讓獸魂溢出：有戰場風暴（消耗技不被擋），或加完還留得下下一個連擊的增量。 </summary>
    internal static bool InfuriateGaugeSafe(bool hasTempest, int gauge, int nextComboGauge) =>
        hasTempest || gauge + 50 <= 100 - nextComboGauge;

    /// <summary>
    ///     戰嚎次數快溢出：已經滿了，或差一次就滿、而且下一次在 <paramref name="window" /> 秒內轉好。
    ///     使用者設定的保留次數照守（<paramref name="keepCharges" />）。
    /// </summary>
    internal static bool InfuriateNearCap(uint charges, ushort maxCharges, float nextChargeIn, float window, int keepCharges) =>
        maxCharges > 0 && charges > keepCharges &&
        (charges >= maxCharges || charges + 1 == maxCharges && nextChargeIn <= window);

    internal enum AoESpender
    {
        None,
        SingleTarget,
        SteelCyclone,
        Decimate,
    }

    /// <summary>
    ///     範圍循環的獸魂消耗技：範圍技總威力（每隻 × <paramref name="enemies" />）嚴格大於單體技才用範圍技。
    ///     單體：原初之魂 330、裂石飛環 520（54）／580（94）、狂魂 660（80，原初的混沌中）。
    ///     範圍：鋼鐵旋風 160（45～59）、地毀人亡 180（60）、混沌旋風 200（72，原初的混沌中）。
    ///     72～79 級原初的混沌中：裂石飛環不會吃掉原初的混沌、混沌旋風必暴擊必直擊 ⇒ 2 隻以上就用混沌旋風。
    /// </summary>
    internal static AoESpender ChooseAoESpender(int enemies, bool nascentChaos,
        bool innerBeastLearned, bool steelCycloneLearned, bool fellCleaveLearned, bool decimateLearned,
        bool chaoticCycloneLearned, bool innerChaosLearned, bool meleeMastery2)
    {
        if (!innerBeastLearned)
            return AoESpender.None;
        if (!steelCycloneLearned)
            return AoESpender.SingleTarget;

        var aoe = decimateLearned ? AoESpender.Decimate : AoESpender.SteelCyclone;

        if (nascentChaos && chaoticCycloneLearned && !innerChaosLearned)
            return enemies >= 2 ? aoe : AoESpender.SingleTarget;

        int st = nascentChaos && innerChaosLearned ? 660
            : meleeMastery2 ? 580
            : fellCleaveLearned ? 520
            : 330;
        int perTarget = !decimateLearned ? 160
            : nascentChaos && chaoticCycloneLearned ? 200
            : 180;

        return perTarget * enemies > st ? aoe : AoESpender.SingleTarget;
    }

    /// <summary>
    ///     蠻荒崩裂預備快到期（剩 ≤ 5 秒或 ≤ 2 個 GCD，取大者）：不看距離與靜止設定，只要在射程 20 米內。
    /// </summary>
    internal static bool PrimalRendLastChance(bool hasReady, float readyRemain, float gcd, float distance) =>
        hasReady && readyRemain > 0 && readyRemain <= Math.Max(5f, 2f * gcd) && distance <= 20f;

    /// <summary>
    ///     解放／狂暴的雜兵血量門檻：首領戰不套；<paramref name="floor" /> ≤ 0＝不檢查。
    /// </summary>
    internal static bool InnerReleaseTrashGate(bool inBossEncounter, float targetHpPercent, int floor) =>
        floor <= 0 || inBossEncounter || targetHpPercent >= floor;

    /// <summary> 猛攻次數已滿（停止充能）：不等解放窗，先用一次。距離、靜止、保留次數照使用者設定，由呼叫端判。 </summary>
    internal static bool OnslaughtAtCap(bool optionOn, uint charges, ushort maxCharges) =>
        optionOn && maxCharges > 0 && charges >= maxCharges;

    /// <summary> 解放層數還在、人在近戰外：用猛攻衝回去（射程 20 米），不出飛斧。 </summary>
    internal static bool DashBackForInnerRelease(bool hasReleaseStacks, bool inMelee, bool onslaughtReady, float distance) =>
        hasReleaseStacks && !inMelee && onslaughtReady && distance <= 20f;

    /// <summary>
    ///     減傷只在能插能力技時放，免得把 GCD 往後推。例外：打本機玩家的死刑在 1 個 GCD 內（含）就會打到。
    ///     死鬥不經過這裡（呼叫端自己放行）。
    /// </summary>
    internal static bool MitigationTimingOk(bool canWeave, float? tankbusterIn, float gcd) =>
        canWeave || tankbusterIn is { } s && s >= 0f && s <= gcd;

    /// <summary> 異聞治療門檻：出廠 0／被滑桿改寫成的 1 都等於永不放，≤ 1 改用暗黑騎士的出廠值 30。 </summary>
    internal static int VariantCureHealth(int stored) => stored <= 1 ? 30 : stored;
}
