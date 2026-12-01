namespace WrathCombo.Combos.PvE;

/// <summary>
///     機工士自動循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
/// </summary>
internal static class MchPolicy
{
    /// <summary>
    ///     連擊第二段（獨頭彈）之後要不要先放整備給第三段：學會鑽頭後整備留給工具技；
    ///     還沒學會狙擊彈時連擊在獨頭彈就結束，下一發是分裂彈，整備會白放。
    /// </summary>
    internal static bool ReassembleForCleanShot(bool comboIsSlugShot, bool drillLearned, bool cleanShotLearned) =>
        comboIsSlugShot && !drillLearned && cleanShotLearned;
}
