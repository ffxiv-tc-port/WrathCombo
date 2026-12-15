namespace WrathCombo.Combos.PvE;

/// <summary> 武僧的純判斷：不碰遊戲物件，離線探針直接編譯本檔。 </summary>
internal static class MnkPolicy
{
    /// <summary> 範圍的鬥氣技：空鳴鬥氣（40 級）學會前用鐵山鬥氣，鬥氣才不會卡在 5 階。 </summary>
    internal static uint AoEMeditation(bool inspiritedLearned, uint inspirited, uint steeled) =>
        inspiritedLearned ? inspirited : steeled;

    /// <summary> 破壞神衝（26 級）學會前範圍沒有身形技：改打單體身形連擊。 </summary>
    internal static bool AoEUsesSingleTargetForms(bool armOfTheDestroyerLearned) =>
        !armOfTheDestroyerLearned;
}
