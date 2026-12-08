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

    /// <summary>
    ///     範圍輸出／坦克預設的起手技（ReplaceSkill 第一個）還沒學會：整個預設不跑、不上鎖，交給單體。
    ///     起手技沒學會時送出的就是一個遊戲可能拒絕的 ID，先擋掉就不必管遊戲接不接受。治療預設不在此列。
    /// </summary>
    internal static bool SkipForUnlearnedTrigger(bool isAoE, bool isHeal, bool triggerLearned) =>
        isAoE && !isHeal && !triggerLearned;

    /// <summary>
    ///     範圍預設回傳詠唱技、被「移動中」擋下：放掉範圍鎖，讓單體這一輪出瞬發。
    ///     範圍正在結忍術印時不放（印斷在半途比少打一發更糟）。
    /// </summary>
    internal static bool ReleaseForMovingCast(bool blockedByMovement, bool mudraHeldByAoE) =>
        blockedByMovement && !mudraHeldByAoE;

    /// <summary> 忍術印由哪一個預設開始結的；結印中只有它能出招。 </summary>
    internal enum MudraOwner : byte
    {
        None,
        AoE,
        ST,
    }

    /// <summary>
    ///     已經不在結印中（送出紀錄與身上的結印狀態都說結束了）＝沒有持有者。
    ///     送出後 1 秒內不判：排進佇列的印還沒真的送出時，兩者都還看不到。
    /// </summary>
    internal static MudraOwner HeldMudraOwner(MudraOwner owner, bool inMudra, long msSinceSign) =>
        inMudra || msSinceSign < 1000 ? owner : MudraOwner.None;

    /// <summary> 這個預設要讓位：有持有者，而且印是另一個預設開始的。 </summary>
    internal static bool YieldsToMudraOwner(MudraOwner owner, bool isAoE) =>
        owner != MudraOwner.None && owner != (isAoE ? MudraOwner.AoE : MudraOwner.ST);

    /// <summary> 送出之後的持有者：被接受的印＝送出的這一邊；其他（忍術本體、一般技能、被拒絕）＝放掉。 </summary>
    internal static MudraOwner OwnerAfterSend(bool isAoE, bool sentMudraSign, bool accepted) =>
        sentMudraSign && accepted ? (isAoE ? MudraOwner.AoE : MudraOwner.ST) : MudraOwner.None;
}
