using System;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     騎士、戰士、絕槍戰士自動循環的雪仇首領戰分流（純判斷，離線探針直接編譯本檔）。
/// </summary>
/// <remarks>
///     契約：只有「有隊伍的首領戰」不看自身血量、放不放只由全體傷害時機決定；單人（不論首領）與雜兵完全照呼叫端原本的血量門檻。
///     單人照舊的理由：BMR 不會替單人開團減，沒有互搶，改看預告只會少放。
///     被鎖定、能插能力技、剛放過減傷等結構閘門不在這裡，呼叫端照舊。
/// </remarks>
internal static class TankReprisalPolicy
{
    /// <summary>單人：隊員數（<c>GetPartyMembers().Count</c>，含自己）&lt; 2，與賢者心關退回自己同一判準。</summary>
    internal static bool IsSolo(int partyMemberCount) => partyMemberCount < 2;

    /// <summary>這一次判斷是否改看全體傷害時機：首領戰且不是單人。</summary>
    internal static bool UsesRaidwideTiming(bool bossEncounter, int partyMemberCount) =>
        bossEncounter && !IsSolo(partyMemberCount);

    /// <summary>傳給 <c>CanReprisal</c> 的血量門檻（判斷式是「血量 ≤ 門檻」）：看時機時 100＝不看血量。</summary>
    internal static int HealthThreshold(bool raidwideTiming, int legacyThreshold) =>
        raidwideTiming ? 100 : legacyThreshold;

    /// <summary>條件鏈最後一環：看時機時才問 <paramref name="raidwideDue" />（跳過時會寫 log），否則恆真且不呼叫。</summary>
    internal static bool TimingAllows(bool raidwideTiming, Func<bool> raidwideDue) =>
        !raidwideTiming || raidwideDue();
}
