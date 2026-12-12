namespace WrathCombo.AutoRotation;

/// <summary>
///     「手動按的技能被哪個功能換掉」的歸因：純函式，離線探針直接編譯本檔。
///     功能替換時記下（換成的 id, 時間）；之後按下時只有這次的替換結果就是它、而且記錄夠新才算那個功能換的，
///     否則是遊戲自己的升級替換（例：原初的怒號→原初的怒震），不歸給任何功能。
/// </summary>
internal static class ReplaceAttribution
{
    /// <summary> 替換紀錄的有效期：快捷列每次刷新都會重算，超過這麼久沒重記＝最近一次重算沒有功能接手。 </summary>
    internal const long FreshMs = 2_000;

    internal static bool Attributable(uint adjusted, uint recordedNew, long recordedAt, long nowMs) =>
        recordedNew != 0 && adjusted == recordedNew && nowMs - recordedAt <= FreshMs;
}
