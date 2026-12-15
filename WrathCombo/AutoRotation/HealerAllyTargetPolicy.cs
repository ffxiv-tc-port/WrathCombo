namespace WrathCombo.AutoRotation;

/// <summary>
///     治療職業輸出（自動循環、目標選擇「手動」）選中的是隊友時，改打那位隊友的目標。純函式，離線探針直接編譯本檔。
/// </summary>
internal static class HealerAllyTargetPolicy
{
    /// <summary>
    ///     只換「對隊友放不出去、對隊友的目標放得出去」的技能：治療、能力技這類對隊友有效的照舊給隊友，
    ///     兩邊都不能選的（自身範圍技）也照舊。PvP 不做。
    /// </summary>
    internal static bool ShouldRedirect(bool optionOn, bool inPvP, bool isHealer, bool selectedIsAlly,
        bool actionUsableOnAlly, bool allysTargetAttackable, bool actionUsableOnAllysTarget) =>
        optionOn && !inPvP && isHealer && selectedIsAlly && !actionUsableOnAlly &&
        allysTargetAttackable && actionUsableOnAllysTarget;

    /// <summary> 診斷每場戰鬥最多記幾行。 </summary>
    internal const int MaxLogsPerCombat = 3;

    /// <summary>
    ///     每場戰鬥最多 <see cref="MaxLogsPerCombat" /> 行的節流。<paramref name="combatSeconds" />＝本場已進行秒數；
    ///     比上次記錄時小＝換了一場（戰鬥外恆為 0，戰鬥外的記錄共用一份額度直到下一場開打）。
    /// </summary>
    internal sealed class LogGate
    {
        private double _lastSeconds;
        private int _count;

        internal bool Offer(double combatSeconds)
        {
            if (combatSeconds < _lastSeconds)
                _count = 0;
            _lastSeconds = combatSeconds;
            if (_count >= MaxLogsPerCombat)
                return false;
            _count++;
            return true;
        }
    }
}
