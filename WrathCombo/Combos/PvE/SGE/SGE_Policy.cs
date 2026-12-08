namespace WrathCombo.Combos.PvE;

/// <summary> 賢者循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。 </summary>
internal static class SgePolicy
{
    /// <summary> 心關目標的最後退路：隊伍清單（含自己）不到 2 人＝單人，給自己；有隊伍但沒坦克照舊不放。 </summary>
    internal static bool KardiaFallsBackToSelf(int partyMemberCount) => partyMemberCount < 2;
}
