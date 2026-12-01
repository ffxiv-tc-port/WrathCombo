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

    #region Energy Drain

    /// <summary>
    ///     乙太超流剩餘冷卻低於此值就開始用吸取能量清層：設定值與「剩餘層數 × GCD」取大，
    ///     因為讀條 GCD 之間只插得下一個能力技。GCD 讀不到（≤0、NaN）時只看設定值。
    /// </summary>
    internal static float EnergyDrainThreshold(float configured, int stacks, float gcdSeconds) =>
        gcdSeconds > 0 ? MathF.Max(configured, stacks * gcdSeconds) : configured;

    /// <summary>
    ///     爆發保留：連環計 10 秒內轉好、而且現在的目標接得到時，吸取能量先留著。
    ///     接不到（別的學者的連環計還在、目標血量低於門檻…）就不留，否則乙太超流會跟著卡住。
    /// </summary>
    internal static bool HoldEnergyDrainForChain(bool burstOption, bool chainLearned, float chainCooldown, bool chainCanLand) =>
        burstOption && chainLearned && chainCooldown <= 10f && chainCanLand;

    #endregion
}
