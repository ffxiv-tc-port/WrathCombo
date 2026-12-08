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

    /// <summary>
    ///     進階的雷遁蓄層：選項關＝有層就放；開＝照 <see cref="RaitonMaySpendCharge" />（含滿層照放），活殺自在被保留時照放。
    /// </summary>
    internal static bool AdvancedRaitonPoolOk(bool poolOption, int charges, int maxCharges, float nextChargeIn, bool trickDebuff,
        bool inMudra, bool inTrickSaveWindow, bool kassatsuFree) =>
        !poolOption || RaitonMaySpendCharge(charges, maxCharges, nextChargeIn, trickDebuff, inMudra, inTrickSaveWindow) || kassatsuFree;

    /// <summary>
    ///     隱遁只能在戰鬥外開，衝刺以外的任何技能都會取消它：帶著隱遁進戰鬥、在近戰距離內時第一發就是攻其不備。
    /// </summary>
    internal static bool HiddenTrickAttack(bool hidden, bool trickLearned, bool trickOffCooldown, bool inCombat, bool inMelee,
        bool trickHeld) =>
        hidden && trickLearned && trickOffCooldown && inCombat && inMelee && !trickHeld;

    /// <summary>
    ///     攻其不備保存窗擋不擋斷絕、奪取、命水、忍氣、天地人：水遁（45 級）學會前戰鬥中拿不到忍隱、
    ///     攻其不備冷卻停在 0，窗恆成立＝那些技能永遠不放，所以不擋。
    /// </summary>
    internal static bool TrickSaveWindowBlocks(bool inTrickSaveWindow, bool suitonLearned) =>
        inTrickSaveWindow && suitonLearned;

    internal enum RaijuChoice
    {
        None,
        Fleeting,
        Forked,
    }

    /// <summary>
    ///     範圍的月影雷獸：血雨飛花、八卦無刃殺是近戰戰技，會清掉預備 ⇒ 先用掉；近戰內牙，近戰外能衝時爪，都不行就交給範圍連擊。
    /// </summary>
    internal static RaijuChoice AoERaiju(bool raijuReady, bool inMelee, bool dashAllowed) =>
        !raijuReady ? RaijuChoice.None
        : inMelee ? RaijuChoice.Fleeting
        : dashAllowed ? RaijuChoice.Forked
        : RaijuChoice.None;
}
