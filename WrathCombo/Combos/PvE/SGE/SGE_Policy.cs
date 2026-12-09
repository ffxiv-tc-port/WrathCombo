namespace WrathCombo.Combos.PvE;

/// <summary> 賢者循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。 </summary>
internal static class SgePolicy
{
    /// <summary> 心關目標的最後退路：隊伍清單（含自己）不到 2 人＝單人，給自己；有隊伍但沒坦克照舊不放。 </summary>
    internal static bool KardiaFallsBackToSelf(int partyMemberCount) => partyMemberCount < 2;

    /// <summary> 移動中用均衡補 DoT 的時機：目標身上沒有均衡注藥／均衡失衡，或任一剩餘 ≤ <paramref name="refreshAt"/> 秒。 </summary>
    internal static bool MovementEukrasiaDue(float? dosisRemaining, float? dyskrasiaRemaining, float refreshAt) =>
        (dosisRemaining is null && dyskrasiaRemaining is null) ||
        dosisRemaining <= refreshAt ||
        dyskrasiaRemaining <= refreshAt;

    /// <summary> 「發炎配心神風息」選項：心神風息好了或剛放過才放；滿層一律放（扣著＝充能白走，最多 40 秒）。 </summary>
    internal static bool PhlegmaWithPsyche(bool maxPhlegma, bool psycheReady, bool justUsedPsyche) =>
        maxPhlegma || psycheReady || justUsedPsyche;
}
