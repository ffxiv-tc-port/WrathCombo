namespace WrathCombo.AutoRotation;

/// <summary>
///     自動循環範圍鎖的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     範圍那一輪鎖住後，單體預設（含單體治療）整輪被跳過，只有「3 秒沒出招」才解鎖。
/// </summary>
internal static class AoeLockPolicy
{
    /// <summary>
    ///     範圍預設這一輪要不要放掉範圍鎖、讓單體接手：回傳的技能送不出去，而且是目前等級還沒學會的
    ///     （低等級範圍預設常回傳還沒學的範圍技）。只是暫時送不出去（冷卻、動畫鎖）的不放鎖，免得範圍與單體來回切。
    /// </summary>
    internal static bool ReleaseForUnlearned(bool isAoE, bool isHeal, bool canQueue, bool learned) =>
        isAoE && !isHeal && !canQueue && !learned;
}
