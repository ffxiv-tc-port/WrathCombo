using System;
using System.Collections.Concurrent;
using ECommons.LanguageHelpers;

namespace WrathCombo;

/// <summary>
///     與 ECommons <c>Loc(this string, params object[])</c> 同名：放在 <c>WrathCombo</c> 命名空間，
///     底下各檔的 <c>"…".Loc(參數)</c> 會先找到這裡（比檔頭 using 的 ECommons 近一層），呼叫端不必改。
///     全是字串參數時結果只由（原文, 參數, 目前的語言表）決定 ⇒ 以原文與參數當鍵記住，語言換了整份清掉；
///     其他型別一律原樣交給 ECommons（例如可變物件的 ToString 會變，不能記）。
/// </summary>
internal static class LocMemo
{
    private const int CacheLimit = 8192;
    private static ConcurrentDictionary<(string, string), string>? _one;
    private static ConcurrentDictionary<(string, string, string), string>? _two;
    private static ConcurrentDictionary<(string, string, string, string), string>? _three;
    private static ConcurrentDictionary<(string, string, string, string, string), string>? _four;
    private static string? _language;

    public static string Loc(this string s, string a)
    {
        if (s is null || a is null)
            return LocalizationExtensions.Loc(s!, a);
        var map = Fresh(ref _one);
        if (!map.TryGetValue((s, a), out var r))
            Put(map, (s, a), r = LocalizationExtensions.Loc(s, a));
        return r;
    }

    public static string Loc(this string s, string a, string b)
    {
        if (s is null || a is null || b is null)
            return LocalizationExtensions.Loc(s!, a, b);
        var map = Fresh(ref _two);
        if (!map.TryGetValue((s, a, b), out var r))
            Put(map, (s, a, b), r = LocalizationExtensions.Loc(s, a, b));
        return r;
    }

    public static string Loc(this string s, string a, string b, string c)
    {
        if (s is null || a is null || b is null || c is null)
            return LocalizationExtensions.Loc(s!, a, b, c);
        var map = Fresh(ref _three);
        if (!map.TryGetValue((s, a, b, c), out var r))
            Put(map, (s, a, b, c), r = LocalizationExtensions.Loc(s, a, b, c));
        return r;
    }

    public static string Loc(this string s, string a, string b, string c, string d)
    {
        if (s is null || a is null || b is null || c is null || d is null)
            return LocalizationExtensions.Loc(s!, a, b, c, d);
        var map = Fresh(ref _four);
        if (!map.TryGetValue((s, a, b, c, d), out var r))
            Put(map, (s, a, b, c, d), r = LocalizationExtensions.Loc(s, a, b, c, d));
        return r;
    }

    // 非字串參數：比上面的字串版更貼合（不經使用者定義轉換），照原本的 params 繫結交給 ECommons。
    public static string Loc<T>(this string s, T a) =>
        a is object[] values ? LocalizationExtensions.Loc(s, values) : LocalizationExtensions.Loc(s, a);

    public static string Loc<T1, T2>(this string s, T1 a, T2 b) => LocalizationExtensions.Loc(s, a, b);

    public static string Loc<T1, T2, T3>(this string s, T1 a, T2 b, T3 c) => LocalizationExtensions.Loc(s, a, b, c);

    public static string Loc<T1, T2, T3, T4>(this string s, T1 a, T2 b, T3 c, T4 d) =>
        LocalizationExtensions.Loc(s, a, b, c, d);

    /// <summary>別處依語言表組字串的快取用：語言換過（與 <paramref name="seen" /> 記的不同）回 true 並記下新的。</summary>
    internal static bool LanguageChanged(ref string? seen)
    {
        var lang = Localization.CurrentLanguage;
        if (ReferenceEquals(lang, seen))
            return false;
        seen = lang;
        return true;
    }

    private static ConcurrentDictionary<TKey, string> Fresh<TKey>(ref ConcurrentDictionary<TKey, string>? map)
        where TKey : notnull
    {
        // Localization.Init 會換掉整份語言表；WrathCombo 只在建構子呼叫一次，這裡仍以語言名判斷換過就全清。
        var lang = Localization.CurrentLanguage;
        if (!ReferenceEquals(lang, _language))
        {
            _one?.Clear();
            _two?.Clear();
            _three?.Clear();
            _four?.Clear();
            _language = lang;
        }

        return map ??= new ConcurrentDictionary<TKey, string>();
    }

    private static void Put<TKey>(ConcurrentDictionary<TKey, string> map, TKey key, string value) where TKey : notnull
    {
        if (map.Count >= CacheLimit)
            map.Clear();
        map.TryAdd(key, value);
    }
}
