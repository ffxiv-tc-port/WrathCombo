using System;

namespace WrathCombo.Data;

/// <summary>
///     「留 N 層給手動」的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     最大層數會隨等級變（低等級只有 1～2 層），保留數 ≥ 目前上限時照字面比＝永遠不放；
///     這裡把保留數夾到「上限 − 1」，等於「層數多於保留數，或已經滿層（再留就溢出）就放」。
/// </summary>
internal static class ChargePoolPolicy
{
    /// <summary> 實際生效的保留層數：介於 0 與 <c>maxCharges − 1</c> 之間。 </summary>
    internal static int Effective(int pool, int maxCharges) =>
        Math.Max(0, Math.Min(pool, maxCharges - 1));

    /// <summary> 這一層能不能用（取代 <c>層數 &gt; pool</c>）；0 層一律不行。 </summary>
    internal static bool Allows(uint charges, int pool, int maxCharges) =>
        charges > (uint)Effective(pool, maxCharges);

    /// <summary> 設定值被夾過（保留數 ≥ 目前上限）：診斷與介面提示用。 </summary>
    internal static bool Clamped(int pool, int maxCharges) =>
        pool > Effective(pool, maxCharges);
}
