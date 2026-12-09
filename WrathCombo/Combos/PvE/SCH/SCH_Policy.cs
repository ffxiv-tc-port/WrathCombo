using System;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     學者自動循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
/// </summary>
internal static class SchPolicy
{
    #region Sacred Soil placement

    /// <param name="X"> 世界座標 X（水平面）。 </param>
    /// <param name="Z"> 世界座標 Z（水平面）。 </param>
    /// <param name="Placeable"> 可以當落點：在技能射程內、看得到（自己恆為真）。 </param>
    internal readonly record struct SoilMember(float X, float Z, float HitboxRadius, bool IsSelf, bool Placeable);

    /// <param name="Index"> 落點成員索引；-1＝沒有可用落點。 </param>
    /// <param name="Covered"> 該落點罩到的存活隊員數（含落點本人）。 </param>
    /// <param name="Required"> 這個隊伍人數下至少要罩到幾人。 </param>
    internal readonly record struct SoilPick(int Index, int Covered, int Required)
    {
        internal bool Use => Index >= 0 && Covered >= Required;
    }

    /// <summary>
    ///     至少要罩到的人數：單人＝1；2 人＝2；3 人＝2；4 人以上＝3。
    ///     罩不到這麼多人就不放，乙太超流的層數留給吸取能量。
    /// </summary>
    internal static int RequiredSoilCoverage(int aliveMembers) =>
        aliveMembers <= 1 ? 1 : Math.Min(3, Math.Max(2, aliveMembers - 1));

    /// <summary>
    ///     在存活隊員（含自己）腳下挑一個落點，使半徑內的存活隊員最多。
    ///     平手時先取自己，再取到被罩隊員距離總和較小者（較置中）。
    /// </summary>
    /// <param name="members"> 只放存活的隊員；清單空＝回 -1。 </param>
    /// <param name="effectRange"> 技能效果半徑；隊員的命中圈加在上面。 </param>
    internal static SoilPick PickSacredSoil(ReadOnlySpan<SoilMember> members, float effectRange)
    {
        var required = RequiredSoilCoverage(members.Length);
        int best = -1, bestCovered = 0;
        var bestSpread = float.MaxValue;
        var bestIsSelf = false;

        for (var c = 0; c < members.Length; c++)
        {
            var center = members[c];
            if (!center.Placeable)
                continue;

            var covered = 0;
            var spread = 0f;
            foreach (var m in members)
            {
                var d = MathF.Sqrt((m.X - center.X) * (m.X - center.X) + (m.Z - center.Z) * (m.Z - center.Z));
                if (d > effectRange + m.HitboxRadius)
                    continue;
                covered++;
                spread += d;
            }

            var better = covered > bestCovered ||
                         covered == bestCovered && best >= 0 && !bestIsSelf &&
                         (center.IsSelf || spread < bestSpread);
            if (best < 0 || better)
            {
                best = c;
                bestCovered = covered;
                bestSpread = spread;
                bestIsSelf = center.IsSelf;
            }
        }

        return new SoilPick(best, bestCovered, required);
    }

    #endregion

    #region Art of War (46～53)

    /// <summary>
    ///     破陣法（自身周圍 <paramref name="radius" /> 米）會順手拉到這隻：還沒開打、不是本來要打的目標（<paramref name="targetId" />，0＝沒有），
    ///     而且命中圈碰到範圍。距離用三維平方距離，同 <c>NumberOfObjectsInRange</c> 的自身圓形判定。
    /// </summary>
    internal static bool PullsStray(bool engaged, ulong objectId, ulong targetId, float distanceSquared, float radius,
        float hitboxRadius) =>
        !engaged && (targetId == 0 || objectId != targetId) &&
        distanceSquared <= (radius + hitboxRadius) * (radius + hitboxRadius);

    #endregion

    #region Bio (time to kill)

    /// <summary>
    ///     毒化系要目標再活多少秒才比拿這個 GCD 打一發主力技划算：每 3 秒一跳 ⇒ 3 × 主力威力 ÷ 每跳威力。
    ///     威力取台服 7.30 EXD（技能與特性說明）；傷害特性倍率兩邊相同、互相抵銷。
    ///     72～93 級的每跳威力用 94 級特性後的 80（說明只寫最終值；較低的真值只會讓門檻更高）。
    /// </summary>
    internal static float BioBreakevenSeconds(int level) => level switch
    {
        < 26 => 3f * 150 / 20,
        < 54 => 3f * 150 / 40,
        < 64 => 3f * 220 / 40,
        < 72 => 3f * 240 / 40,
        < 82 => 3f * 255 / 80,
        < 94 => 3f * 310 / 80,
        _ => 3f * 320 / 80,
    };

    /// <summary> 上不上毒化：估不出來（<paramref name="ttkKnown" /> 為假）照舊上；估得出來時預計活到回本秒數才上。 </summary>
    internal static bool BioPaysOff(bool ttkKnown, float ttkSeconds, int level) =>
        !ttkKnown || ttkSeconds >= BioBreakevenSeconds(level);

    #endregion

    #region Energy Drain

    /// <summary>
    ///     乙太超流剩餘冷卻低於此值就開始用吸取能量清層：設定值與「(剩餘層數 + 1) × GCD」取大，
    ///     因為讀條 GCD 之間只插得下一個能力技，多留的一格給治療 GCD（自動循環那一輪只跑治療預設、插不了吸取能量）。
    ///     GCD 讀不到（≤0、NaN）或 0 層時只看設定值。
    /// </summary>
    internal static float EnergyDrainThreshold(float configured, int stacks, float gcdSeconds) =>
        gcdSeconds > 0 && stacks > 0 ? MathF.Max(configured, (stacks + 1) * gcdSeconds) : configured;

    /// <summary>
    ///     爆發保留：連環計 10 秒內轉好、而且現在的目標接得到時，吸取能量先留著。
    ///     接不到（別的學者的連環計還在、目標血量低於門檻…）就不留，否則乙太超流會跟著卡住。
    /// </summary>
    internal static bool HoldEnergyDrainForChain(bool burstOption, bool chainLearned, float chainCooldown, bool chainCanLand) =>
        burstOption && chainLearned && chainCooldown <= 10f && chainCanLand;

    #endregion

    #region Dissipation

    /// <summary> 轉化當輸出技時，乙太超流至少還要這麼多個 GCD 才轉好；否則等乙太超流就好，不必收走小仙女。 </summary>
    internal const int DissipationMinAetherflowGcds = 3;

    /// <summary>
    ///     轉化當輸出技（拿 3 層去打吸取能量）：戰鬥中、0 層、乙太超流還要超過 3 個 GCD、小仙女在場且沒在放技能、
    ///     隊伍不需要補。連環計已經在目標身上就立刻放；連環計 10 秒內轉好而且接得到時先等它。
    /// </summary>
    /// <param name="fairyReady"> 小仙女在場、而且這 2 秒內沒放過小仙女技能。 </param>
    /// <param name="partyNeedsHeal"> 見 <see cref="PartyNeedsHeal" />。 </param>
    /// <param name="chainLearned"> 已學會、而且循環會放連環計（子選項開著）。 </param>
    internal static bool DissipationForDps(bool inCombat, int aetherflowStacks, float aetherflowCooldown, float gcdSeconds,
        bool fairyReady, bool partyNeedsHeal, bool chainLearned, bool chainOnTarget, float chainCooldown, bool chainCanLand)
    {
        if (!inCombat || aetherflowStacks > 0 || !fairyReady || partyNeedsHeal)
            return false;

        var gcd = gcdSeconds > 0 ? gcdSeconds : 2.5f;
        if (aetherflowCooldown <= DissipationMinAetherflowGcds * gcd)
            return false;

        return chainOnTarget || !HoldEnergyDrainForChain(true, chainLearned, chainCooldown, chainCanLand);
    }

    /// <summary> 隊伍裡最低血量 ≤ 單體治療門檻，或平均血量 ≤ 範圍治療門檻＝需要補（門檻取自動循環的治療設定）。 </summary>
    internal static bool PartyNeedsHeal(float lowestHpPercent, float averageHpPercent, int singleTargetThreshold,
        int aoeThreshold) =>
        lowestHpPercent <= singleTargetThreshold || averageHpPercent <= aoeThreshold;

    /// <summary>
    ///     治療分支的轉化：輸出分支的「轉化當輸出技」開著時一律讓給它；否則乙太超流剩餘冷卻 ≥ 設定秒數、
    ///     而且血量 ≤ 設定 % 才放（預設 0 秒、100%＝與舊版相同、不限；血量含護盾時可能超過 100）。
    /// </summary>
    internal static bool HealDissipationAllowed(bool dpsBranchOwns, float aetherflowCooldown, int minAetherflowCooldown,
        float hpPercent, int maxHpPercent) =>
        !dpsBranchOwns && aetherflowCooldown >= minAetherflowCooldown &&
        (maxHpPercent >= 100 || hpPercent <= maxHpPercent);

    /// <summary> 「轉化當輸出技」開著、身上有轉化效果、手上有層數：不等乙太超流快轉好，直接用吸取能量清層。 </summary>
    internal static bool SpendDissipationStacks(bool dpsOptionOn, bool hasDissipationBuff, int aetherflowStacks) =>
        dpsOptionOn && hasDissipationBuff && aetherflowStacks > 0;

    /// <summary>
    ///     替轉化騰出 0 層：轉化可以放、乙太超流還要超過「層數 + 3」個 GCD 時，先用吸取能量把層數打掉。
    ///     平常吸取能量留到乙太超流快轉好才清層，手上幾乎一直有層數，不先清的話轉化永遠等不到 0 層。
    /// </summary>
    internal static bool PreDumpForDissipation(int aetherflowStacks, bool dissipationReady, float aetherflowCooldown,
        float gcdSeconds)
    {
        var gcd = gcdSeconds > 0 ? gcdSeconds : 2.5f;
        return aetherflowStacks > 0 && dissipationReady &&
               aetherflowCooldown > (aetherflowStacks + DissipationMinAetherflowGcds) * gcd;
    }

    #endregion
}
