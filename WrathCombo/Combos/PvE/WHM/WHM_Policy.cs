namespace WrathCombo.Combos.PvE;

/// <summary> 白魔道士循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。 </summary>
internal static class WhmPolicy
{
    /// <summary>
    ///     百合快溢出、還沒學會狂喜之心但已學會苦難之心（74～75 級）時改放安慰之心：
    ///     74 級起安慰之心也累積血百合。血百合已滿時不放（只會白花一個 GCD）。
    /// </summary>
    internal static bool SolaceCoversLilyOvercap(bool raptureLearned, bool miseryLearned, int bloodLily) =>
        !raptureLearned && miseryLearned && bloodLily < 3;
}
