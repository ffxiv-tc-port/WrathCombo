namespace WrathCombo.Data;

/// <summary> 玩家錐形範圍技（Action 表 CastType 3）的半角，單位是度。 </summary>
/// <remarks>
///     EXD 沒有角度欄位；值錯了只會讓計數偏差、不會擲例外。
///     赤魔劃圓斬系的 60° 是錄影實測；武士、鐮刀、舞者的值未證實＝BMR 作者值。
///     沒列出的技能（機工、詩人、忍者、青魔、博茲雅、新月島等）走預設 45°。
/// </remarks>
internal static class ConeShapes
{
    internal const float DefaultHalfAngleDeg = 45f;

    internal static float HalfAngleDeg(uint actionId) => actionId switch
    {
        // 赤魔：劃圓斬、魔劃圓斬・一～三段
        7513 or 7530 or 37002 or 37003 => 60f,
        // 武士：風雅、奧義斬浪、回返斬浪、殘心
        7483 or 25781 or 25782 or 36964 => 60f,
        // 鐮刀：斷首、束縛揮割、陰冷收割、夜遊魂收割、斷首處刑
        24384 or 24392 or 24397 or 24400 or 36972 => 90f,
        // 舞者：扇舞・終
        25791 => 60f,
        _ => DefaultHalfAngleDeg,
    };
}
