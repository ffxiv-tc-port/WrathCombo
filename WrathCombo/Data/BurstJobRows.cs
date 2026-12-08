// 本檔只放純函式、不參考遊戲與 Dalamud（離線探針直接 Compile Include）。
namespace WrathCombo.Data;

/// <summary> 各職業「參與首領血量窗」的共用判斷（職業自己的設定鍵由呼叫端讀好傳進來）。 </summary>
internal static class BurstJobRows
{
    /// <summary>
    ///     <paramref name="rowOn" /> 關＝不參與（回 false，手動指令照樣有效）。死者宮殿 180 層用職業自己的門檻覆寫，
    ///     其他列（之後追加的首領）用表上的預設。
    /// </summary>
    internal static bool RowSettings(bool rowOn, in BossHpWindowRow row, int jobHoldFrom, int jobBurstAt, out int holdFrom,
        out int burstAt)
    {
        holdFrom = burstAt = 0;
        if (!rowOn)
            return false;
        bool own = row.Key == BossHpWindow.PotD180Boss;
        holdFrom = own ? jobHoldFrom : row.HoldFrom;
        burstAt = own ? jobBurstAt : row.BurstAt;
        return true;
    }
}
