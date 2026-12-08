namespace WrathCombo.Combos.PvE;

/// <summary> 忍者的純判斷：不碰遊戲物件，離線探針直接編譯本檔。 </summary>
internal static class NinPolicy
{
    /// <summary>
    ///     雷遁可以用層數：快回滿的那一層、攻其不備窗、結印中；或已經滿層而且不在攻其不備的保存窗（滿層不放＝充能白白停住）。
    ///     最大層數讀不到（0）時不認滿層。
    /// </summary>
    internal static bool RaitonMaySpendCharge(int charges, int maxCharges, float nextChargeIn, bool trickDebuff,
        bool inMudra, bool inTrickSaveWindow) =>
        charges == 1 && nextChargeIn < 2 ||
        maxCharges > 0 && charges >= maxCharges && !inTrickSaveWindow ||
        trickDebuff || inMudra;

    /// <summary> 百雷銃 20 秒內好、身上還沒有忍隱：火遁不用掉最後一層，留給風遁。 </summary>
    internal static bool HoldKatonForKunaisBane(bool kunaisLearned, float kunaisCooldown, bool hasShadowWalker, int tenCharges) =>
        kunaisLearned && kunaisCooldown < 20 && !hasShadowWalker && tenCharges <= 1;

    /// <summary> 命水會吃掉忍隱：百雷銃在忍隱到期前就會好時先留著（沒學百雷銃＝範圍用不到忍隱）。 </summary>
    internal static bool MeisuiKeepsShadowWalkerFree(bool kunaisLearned, float kunaisCooldown, float shadowWalkerLeft) =>
        !kunaisLearned || kunaisCooldown > shadowWalkerLeft;
}
