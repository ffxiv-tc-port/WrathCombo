namespace WrathCombo.Combos.PvE;

/// <summary>
///     暗黑騎士自動循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
/// </summary>
internal static class DrkPolicy
{
    /// <summary>
    ///     插言／下踢的門檻：可以插能力技、開戰超過 5 秒。
    ///     不看暗黑：10～29 級還沒有暗黑，30 級後暗黑一斷也照樣要打斷。
    /// </summary>
    internal static bool InterruptWindowOpen(bool canWeave, double engageSeconds) =>
        canWeave && engageSeconds > 5;

    /// <summary> 爆發類能力技（掠影示現、血亂、腐穢大地等）的門檻：可以插能力技、暗黑還在。 </summary>
    internal static bool DarksideWindowOpen(bool canWeave, float darksideRemaining) =>
        canWeave && darksideRemaining > 1;

    /// <summary>
    ///     暗黑鋒／暗黑波動要先留下的 MP。至黑之夜還沒學會（70 級前或同步到 70 級以下）時一律 0，
    ///     不然要 6000 MP 才補得了暗黑。
    /// </summary>
    internal static int ManaPool(bool blackestNightLearned, int configuredPool) =>
        blackestNightLearned ? configuredPool : 0;

    /// <summary>
    ///     範圍模式的吸血深淵：3 隻以上當輸出用；不到 3 隻照舊只在自身血量 ≤ 門檻時放。
    /// </summary>
    internal static bool AbyssalDrainDue(int enemiesInRange, float playerHpPercent, int selfHpThreshold) =>
        enemiesInRange >= 3 || playerHpPercent <= selfHpThreshold;

    /// <summary>
    ///     掠影示現／血亂的目標血量條件。
    ///     簡易：只在首領戰以外看 <paramref name="simpleTrashFloor" />（目標血量要高於它）。
    ///     進階：照既有設定，只在設定的內容裡看 <paramref name="advThreshold" />。
    /// </summary>
    internal static bool BurstTargetHpOk(bool simple, bool inBossEncounter, float targetHpPercent,
        int simpleTrashFloor, bool advInConfiguredContent, int advThreshold) =>
        simple
            ? inBossEncounter || targetHpPercent > simpleTrashFloor
            : !advInConfiguredContent || targetHpPercent > advThreshold;

    /// <summary>
    ///     血亂（嗜血）該排進下一個能力技窗：選項開著、血量條件成立、已學會、冷卻在 1.5 個 GCD 內。
    ///     每次重算，不留跨幀旗標（舊旗標一旦立起，之後血量掉到門檻下也照放）。
    /// </summary>
    internal static bool DeliriumDue(bool enabled, bool targetHpOk, bool learned, float cooldownRemaining, float gcd) =>
        enabled && targetHpOk && learned && cooldownRemaining < gcd * 1.5f;

    /// <summary> 血亂沒學會（68 級前）時直接送嗜血，不靠遊戲把血亂換回嗜血。 </summary>
    internal static uint DeliriumOrBloodWeapon(bool deliriumLearned, uint deliriumHooked, uint bloodWeapon) =>
        deliriumLearned ? deliriumHooked : bloodWeapon;

    internal enum RangedChoice
    {
        None,
        Unmend,
        Disesteem,
    }

    /// <summary>
    ///     近戰外的那一招：有掠影的蔑視可放而且在射程內就放它，否則傷殘。
    ///     呼叫端要排在減傷之後，近戰外時行屍走肉與減傷才不會被擋掉。
    /// </summary>
    internal static RangedChoice OutOfMelee(bool inMelee, bool hasBattleTarget, bool unmendReady, bool disesteemReadyInRange)
    {
        if (inMelee || !hasBattleTarget)
            return RangedChoice.None;
        if (disesteemReadyInRange)
            return RangedChoice.Disesteem;
        return unmendReady ? RangedChoice.Unmend : RangedChoice.None;
    }

    /// <summary> 範圍主技能（釋放 6 級）還沒學會時，範圍連段改回傳單體連擊。 </summary>
    internal static bool AoEFallsBackToSingle(bool aoeStarterLearned) => !aoeStarterLearned;
}
