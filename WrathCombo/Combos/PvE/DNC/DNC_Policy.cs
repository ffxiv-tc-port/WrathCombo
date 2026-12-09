namespace WrathCombo.Combos.PvE;

/// <summary>
///     舞者自動循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
/// </summary>
internal static class DncPolicy
{
    /// <summary>
    ///     要不要重設舞伴（閉式舞姿／解除）。前提是找得到理想舞伴：找不到（例如目前舞伴只是走遠）時一律不動，
    ///     免得解除後改搭別人、等原本的人回來又換回去。
    /// </summary>
    internal static bool PartnerNonOptimal(ulong? desired, ulong? current, bool hasClosedPosition,
        bool partyOrCompanion) =>
        desired is not null &&
        ((!hasClosedPosition && partyOrCompanion) ||
         (current is not null && desired != current));

    /// <summary> 技巧舞步結束窗內壓住標準舞步，只為了讓結束動作（96 級）接手；沒學會就照常放。 </summary>
    internal static bool HoldStandardForFinishingMove(bool finishingMoveLearned, bool hasTechnicalFinish) =>
        finishingMoveLearned && hasTechnicalFinish;

    /// <summary>
    ///     提拉納預備快過期：剩不到 1.5 個 GCD 而且伶俐不滿（滿 100 時先放劍舞，提拉納的伶俐才不會溢出）。
    ///     <paramref name="remaining" /> 只在 <paramref name="hasFlourishingFinish" /> 為真時有意義。
    /// </summary>
    internal static bool TillanaExpiring(bool tillanaLearned, bool hasFlourishingFinish, float remaining, float gcd,
        int esprit) =>
        tillanaLearned && hasFlourishingFinish && remaining < gcd * 1.5f && esprit < 100;

    /// <summary>
    ///     進階模式的劍舞（排在提拉納之後那一格）：子選項開著、劍舞可用，而且伶俐達門檻，
    ///     或技巧舞步結束窗內伶俐 ≥50 且技巧舞步不會在 5 秒內轉好。
    /// </summary>
    internal static bool AdvancedSaberDance(bool enabled, bool ready, int esprit, int threshold,
        bool hasTechnicalFinish, float technicalStepCd, bool technicalStepOffCd) =>
        enabled && ready &&
        (esprit >= threshold ||
         (hasTechnicalFinish && esprit >= 50 && (technicalStepCd > 5 || technicalStepOffCd)));

    /// <summary>
    ///     即興表演：8 米內友方角色（含自己）超過 2 名才放，沒人吃得到就不放。
    ///     數友方要走訪物件表，呼叫端放在「可用、戰鬥中、結束窗外」之後。
    /// </summary>
    internal static bool EnoughAlliesForImprovisation(int alliesIn8Yalms) => alliesIn8Yalms > 2;

    /// <summary> 風車（15 級）學會前範圍預設的 GCD 退路：連擊在瀑瀉之後且噴泉學會了就接噴泉，否則瀑瀉。 </summary>
    internal static bool LowLevelAoeUsesFountain(bool fountainLearned, bool comboIsCascade, float comboTimer) =>
        fountainLearned && comboIsCascade && comboTimer > 0;

    /// <summary> 自動循環送舞步收尾時依序會經過的閘門；開舞預檢問同一組。 </summary>
    internal enum DanceGate { None, PullSafety, AoeSpare, AoeAvoid }

    /// <summary> 問一道閘門此刻放不放行（實作在框架執行緒當場問，不保存遊戲物件）。 </summary>
    internal interface IDanceGateQuery
    {
        bool Allows(DanceGate gate);
    }

    /// <summary>
    ///     開舞預檢：收尾（自身 15 米圓）此刻送出會被擋的第一道閘門，<see cref="DanceGate.None" />＝放行。
    ///     單體預設與自動循環單體路徑相同（拉怪安全、不可波及），範圍預設另加「不波及還沒開打的敵人」。
    /// </summary>
    /// <remarks> 只會多擋開舞、不放寬任何閘門；不在自動循環中一律放行；已經在跳的舞步不經過這裡。 </remarks>
    internal static DanceGate FirstBlockingDanceGate<T>(bool inRotation, bool aoe, ref T query)
        where T : struct, IDanceGateQuery
    {
        if (!inRotation)
            return DanceGate.None;
        if (!query.Allows(DanceGate.PullSafety))
            return DanceGate.PullSafety;
        if (aoe && !query.Allows(DanceGate.AoeSpare))
            return DanceGate.AoeSpare;
        return query.Allows(DanceGate.AoeAvoid) ? DanceGate.None : DanceGate.AoeAvoid;
    }
}
