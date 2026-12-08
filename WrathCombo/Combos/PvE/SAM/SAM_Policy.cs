namespace WrathCombo.Combos.PvE;

/// <summary>
///     武士自動循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     剩餘時間一律以秒計、狀態不在時傳 0。
/// </summary>
internal static class SamPolicy
{
    internal enum SecondStep
    {
        None,
        Yukikaze,
        Jinpu,
        Shifu,
    }

    /// <summary> <c>ActionManager.GetAdjustedRecastTime</c> 回的是毫秒，換成明鏡止水判斷用的秒。 </summary>
    internal static float RecastMsToSeconds(int recastMs) => recastMs / 1000f;

    /// <summary> 單體閃的上限＝已學會的月光、花車、雪風個數（50 級前不到 3）。 </summary>
    internal static int SenCap(bool gekkoLearned, bool kashaLearned, bool yukikazeLearned) =>
        (gekkoLearned ? 1 : 0) + (kashaLearned ? 1 : 0) + (yukikazeLearned ? 1 : 0);

    /// <summary>
    ///     刃風／曉風之後的第二段。<c>use*</c>＝進階模式的子項開關（簡易模式全傳 true）。
    ///     士風未學＝一律陣風；月光已學、花車未學＝士風只在風花沒了或剩不到 2 個 GCD 時接，其餘接陣風；
    ///     18～29 級照「誰剩得少補誰」輪流；40 級起「閃滿」以 <see cref="SenCap" /> 判。
    ///     回 <see cref="SecondStep.None" />＝呼叫端照舊回傳原按鈕（重起連擊）。
    /// </summary>
    internal static SecondStep AfterHakaze(
        bool jinpuLearned, bool shifuLearned, bool gekkoLearned, bool kashaLearned, bool yukikazeLearned,
        bool useGekko, bool useKasha, bool useYukikaze,
        bool hasGetsu, bool hasKa, bool hasSetsu,
        float fugetsuRemain, float fukaRemain, float gcd)
    {
        if (!jinpuLearned)
            return SecondStep.None;

        bool fugetsu = fugetsuRemain > 0;
        bool fuka = fukaRemain > 0;
        bool refreshFugetsu = fugetsuRemain < fukaRemain;
        bool refreshFuka = fukaRemain < fugetsuRemain;

        if (useYukikaze && yukikazeLearned && !hasSetsu && fugetsu && fuka)
            return SecondStep.Yukikaze;

        if (!shifuLearned)
            return useGekko ? SecondStep.Jinpu : SecondStep.None;

        if (!kashaLearned)
        {
            if (gekkoLearned && useGekko)
                return useKasha && (!fuka || fukaRemain < 2 * gcd) ? SecondStep.Shifu : SecondStep.Jinpu;

            if (useGekko && (refreshFugetsu || !fugetsu))
                return SecondStep.Jinpu;
            if (useKasha && (refreshFuka || !fuka))
                return SecondStep.Shifu;
            return SecondStep.None;
        }

        int sen = (hasGetsu ? 1 : 0) + (hasKa ? 1 : 0) + (hasSetsu ? 1 : 0);
        bool senFull = sen >= SenCap(gekkoLearned, kashaLearned, yukikazeLearned);

        if (useGekko && (!fugetsu || fuka && !hasGetsu || senFull && refreshFugetsu))
            return SecondStep.Jinpu;
        if (useKasha && (!fuka || fugetsu && !hasKa || senFull && refreshFuka))
            return SecondStep.Shifu;
        return SecondStep.None;
    }

    /// <summary> 燕回返預備的退路：剩不到 1 個 GCD、或不在首領戰，就不等 3 閃／閃影。 </summary>
    internal static bool TsubameFallback(bool tsubameReady, float readyRemain, float gcd, bool inBossEncounter) =>
        tsubameReady && (!inBossEncounter || readyRemain < gcd);

    /// <summary>
    ///     明鏡止水溢出保護（94 級起首領戰）：下一格在 2 個 GCD 內回來（滿格時剩餘為 0）就先用。
    ///     閃影 10 秒內是 7 輪計數窗的範圍，交給計數處理、這裡不搶。
    /// </summary>
    internal static bool MeikyoOvercap(bool twoCharges, float chargeRemain, float gcd, float seneiRemain) =>
        twoCharges && chargeRemain <= gcd * 2 && seneiRemain > 10;

    /// <summary> 奧義斬浪（讀條）在移動中只在預備剩不到 2 個 GCD 時才排；靜止時一律可排。 </summary>
    internal static bool OgiMovementOk(bool moving, float readyRemain, float gcd) =>
        !moving || readyRemain < 2 * gcd;

    /// <summary>
    ///     進階單體的奧義斬浪移動判斷：移動選項關＝移動中照排；開＋「快到期仍排」＝同簡易（<see cref="OgiMovementOk" />）；
    ///     開＋「快到期仍排」關＝移動中一律不排。
    /// </summary>
    internal static bool AdvancedOgiMovementOk(bool movementOption, bool lastChanceOption, bool moving, float readyRemain, float gcd) =>
        !movementOption || (lastChanceOption ? OgiMovementOk(moving, readyRemain, gcd) : !moving);

    /// <summary> 葉隱：範圍分支上 3 閃都在（雪月花或 100 級的天道雪月花）時把閃換成劍氣。 </summary>
    internal static bool HagakureReady(uint iaijutsuHook, uint midare, uint tendoMidare) =>
        iaijutsuHook == midare || iaijutsuHook == tendoMidare;

    /// <summary>
    ///     居合術子項（4 格：彼岸花、天下五劍、雪月花、燕回返）新鍵的首次初值。
    ///     舊鍵有任何一格勾著＝使用者選過，照抄（缺的補 false）；舊鍵是空或全空＝沒選過（開設定頁會被補成全 false），回 null＝用新鍵預設（全勾）。
    /// </summary>
    internal static bool[]? MigrateIaijutsuOption(bool[]? old)
    {
        if (old is null || System.Array.IndexOf(old, true) < 0)
            return null;

        var v = new bool[4];
        System.Array.Copy(old, v, System.Math.Min(4, old.Length));
        return v;
    }
}
