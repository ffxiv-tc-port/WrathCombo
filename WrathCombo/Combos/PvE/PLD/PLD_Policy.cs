namespace WrathCombo.Combos.PvE;

/// <summary>
///     騎士自動循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
/// </summary>
internal static class PldPolicy
{
    /// <summary>
    ///     簡易模式的戰逃反應：首領戰以外目標血量低於 <paramref name="trashFloor" /> 就不開（20 秒窗用不完）。
    ///     <paramref name="trashFloor" /> ≤ 0＝不檢查。
    /// </summary>
    internal static bool FightOrFlightTrashGate(bool inBossEncounter, float targetHpPercent, int trashFloor) =>
        trashFloor <= 0 || inBossEncounter || targetHpPercent >= trashFloor;

    /// <summary>
    ///     範圍模式在安魂祈禱中用哪一招消耗層數：72 級學會聖環前用聖靈（68～71 級），之後用聖環。
    /// </summary>
    internal static bool RequiescatSpendsWithHolySpirit(bool holyCircleLearned, bool holySpiritLearned, bool hasRequiescat, bool hasMp) =>
        !holyCircleLearned && holySpiritLearned && hasRequiescat && hasMp;

    internal enum StunChoice
    {
        None,
        ShieldBash,
        LowBlow,
    }

    /// <summary>
    ///     進階模式的眩暈：盾牌猛擊是會斷連擊的 GCD，只在沒有連擊進行中時用；連擊中改用下踢
    ///     （開了盾牌猛擊選項的人連擊中也改用下踢）。
    /// </summary>
    internal static StunChoice AdvancedStun(bool shieldBashEnabled, bool shieldBashReady, bool lowBlowEnabled,
        bool lowBlowReady, float comboTimer)
    {
        var comboRunning = comboTimer > 0;
        if (shieldBashEnabled && shieldBashReady && !comboRunning)
            return StunChoice.ShieldBash;
        if (lowBlowReady && (lowBlowEnabled || (shieldBashEnabled && comboRunning)))
            return StunChoice.LowBlow;
        return StunChoice.None;
    }

    /// <summary> 範圍主技能（日全蝕 6 級）還沒學會時，範圍連段改回傳單體連擊。 </summary>
    internal static bool AoEFallsBackToSingle(bool aoeStarterLearned) => !aoeStarterLearned;

    /// <summary>
    ///     68～89 級戰逃反應（連帶安魂祈禱）的「剛打完王權劍」：遊戲的連擊紀錄或 WC 自己的施放紀錄任一成立。
    ///     王權劍是連擊終點，遊戲若在終點後清掉連擊紀錄，只看前者兩招就永遠不放。
    /// </summary>
    internal static bool AfterRoyalAuthority(bool comboActionIsRoyalAuthority, bool justUsedRoyalAuthority) =>
        comboActionIsRoyalAuthority || justUsedRoyalAuthority;
}
