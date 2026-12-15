namespace WrathCombo.Combos.PvE;

/// <summary> 輸出職業異聞治療門檻的解讀；純函式，探針以 Compile Include 直接編譯本檔。 </summary>
internal static class VariantCurePolicy
{
    /// <summary> 其餘輸出職業 *_VariantCure 的出廠門檻（血量 %）。 </summary>
    internal const int DpsDefault = 50;

    /// <summary> 存值 ≤ 1（出廠 0、或被下限 1 的滑桿改寫成 1）＝沒設過，改用 <paramref name="fallback"/>；2 以上照用。 </summary>
    internal static int Health(int stored, int fallback = DpsDefault) => stored <= 1 ? fallback : stored;
}
