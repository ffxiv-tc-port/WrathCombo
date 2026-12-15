using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using ECommons.ImGuiMethods;
using WrathCombo.Attributes;
using WrathCombo.Combos;
using WrathCombo.Core;
using WrathCombo.Services;

namespace WrathCombo.Window.Functions;

/// <summary>
///     PvE／PvP 職業頁的 preset 搜尋。與上游 PvEFeatures 搜尋同源，跟上游時以上游版為準。
/// </summary>
/// <remarks>
///     只在框架執行緒用。搜尋字只放記憶體；換職業、換頁籤、切 PvE／PvP 就清空（同上游）。
///     名稱與說明比對畫面上顯示的那份（已換成中文的 <see cref="CustomComboInfoAttribute.Name" />／<see cref="CustomComboInfoAttribute.Description" />），
///     另比對英文原文與 preset 內部名稱；只比英文＝打中文搜不到也不報錯。
///     比對結果只在搜尋字、「比對說明」、隱藏功能設定或所在頁改變時重算，每幀只畫快取好的結果。
/// </remarks>
internal static class PresetSearch
{
    internal enum Page
    {
        PvENormal,
        PvEVariant,
        PvEBozja,
        PvPNormal,
    }

    private readonly record struct Token(string Text, int Number, bool NumberOnly);

    private sealed record Hit(CustomComboPreset Preset, CustomComboInfoAttribute Info, string? Lineage);

    // ImGui 直接寫這塊；只在內容改變那幀解碼成字串，不用 ref string 多載（它每幀解碼配置一次）。
    private static readonly byte[] SearchBytes = new byte[256];
    private static string _text = string.Empty;
    private static bool _matchDescription = true;
    private static string? _tokenizedText;
    private static Token[] _tokens = [];

    private static Page? _page;
    private static string? _job;

    private static bool _resultsValid;
    private static bool _resultsMatchDescription;
    private static bool _resultsShowHidden;
    private static readonly List<Hit> Results = new();

    // 不搜尋時每幀由 DrawPreset 填入畫面上的編號；搜尋中凍結，給 #數字 比對、結果沿用原編號。
    private static readonly Dictionary<CustomComboPreset, int> ShownNumbers = new();
    private static readonly Dictionary<CustomComboPreset, (string Name, string Description)> Haystacks = new();

    /// <summary> 本幀所在頁是否正在搜尋；由 <see cref="DrawResults" /> 每幀更新。 </summary>
    internal static bool IsSearching { get; private set; }

    internal static void DrawSearchBar()
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted("搜尋：");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(280f * ImGui.GetFontSize() / 16f);
        if (ImGui.InputTextWithHint("##WrathPresetSearch", "中文或英文名稱、#編號、說明文字",
                SearchBytes, ImGuiInputTextFlags.AutoSelectAll))
            _text = DecodeSearchBytes();
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("以空白分隔多個關鍵字，全部符合才列出（不分大小寫，忽略空白與標點）。\n" +
                             "#數字：比對畫面上的編號，或 /wrath list 印出的 preset 編號。\n" +
                             "子選項符合時單獨列出，上方標出它所屬的功能。\n" +
                             "只搜目前這個職業、這個頁籤；換職業或頁籤會清空。");
        ImGui.SameLine();
        ImGui.Checkbox("比對說明##WrathPresetSearchDescription", ref _matchDescription);
        ImGui.SameLine();
        var showAllDescriptions = Service.Configuration.ShowAllPresetDescriptions;
        if (ImGui.Checkbox("顯示全部說明##WrathPresetShowAllDescriptions", ref showAllDescriptions))
        {
            Service.Configuration.ShowAllPresetDescriptions = showAllDescriptions;
            Service.Configuration.Save();
        }
        ImGui.Spacing();
    }

    /// <summary>
    ///     沒在搜尋時回 false，呼叫端照原本的方式畫；正在搜尋時畫出結果並回 true。
    /// </summary>
    /// <param name="roots"> 該職業的最上層 preset，順序即顯示順序。 </param>
    /// <param name="onPage"> 該頁原本挑最上層 preset 的條件。 </param>
    internal static bool DrawResults(Page page, string job,
        List<(CustomComboPreset Preset, CustomComboInfoAttribute Info)> roots,
        Func<CustomComboPreset, bool> onPage,
        float borderThickness, float curveRadius, float contentsOffset)
    {
        if (_page != page || !string.Equals(_job, job, StringComparison.Ordinal))
        {
            _page = page;
            _job = job;
            Array.Clear(SearchBytes);
            _text = string.Empty;
            _resultsValid = false;
        }

        if (!ReferenceEquals(_tokenizedText, _text))
        {
            _tokens = Tokenize(_text);
            _tokenizedText = _text;
            _resultsValid = false;
        }

        IsSearching = _tokens.Length > 0;
        if (!IsSearching)
        {
            ShownNumbers.Clear();
            return false;
        }

        var showHidden = Service.Configuration.ShowHiddenFeatures;
        if (!_resultsValid || _resultsMatchDescription != _matchDescription ||
            _resultsShowHidden != showHidden)
        {
            Results.Clear();
            foreach (var (preset, info) in roots)
                if (onPage(preset))
                    Collect(preset, info);
            _resultsValid = true;
            _resultsMatchDescription = _matchDescription;
            _resultsShowHidden = showHidden;
        }

        foreach (var hit in Results)
        {
            if (hit.Lineage is not null)
                ImGui.TextColored(ImGuiColors.DalamudGrey, hit.Lineage);
            Presets.GetPresetBox(hit.Preset, hit.Info, Colors.Grey, borderThickness, curveRadius,
                contentsOffset, false).Draw();
            ImGuiEx.Spacing(new Vector2(0, 12));
        }

        if (Results.Count == 0)
            ImGui.TextColored(ImGuiColors.DalamudGrey, "沒有符合的項目。");

        return true;
    }

    /// <summary> <see cref="Presets.DrawPreset" /> 要顯示的編號；-1＝不顯示。 </summary>
    internal static int ShownNumber(CustomComboPreset preset, int currentPreset)
    {
        if (!IsSearching)
        {
            ShownNumbers[preset] = currentPreset;
            return currentPreset;
        }

        return ShownNumbers.TryGetValue(preset, out var shown) ? shown : -1;
    }

    // 符合的連同子項整個列出、不再往下找（同上游：不會重複畫同一個 preset）；不符合才往子項找。
    private static void Collect(CustomComboPreset preset, CustomComboInfoAttribute info)
    {
        if (Matches(preset, info))
        {
            Results.Add(new Hit(preset, info, Lineage(preset)));
            return;
        }

        if (!ConfigWindow.presetChildren.TryGetValue(preset, out var children))
            return;
        foreach (var (child, childInfo) in children)
            if (!PresetStorage.ShouldBeHidden(child))
                Collect(child, childInfo);
    }

    private static bool Matches(CustomComboPreset preset, CustomComboInfoAttribute info)
    {
        if (!Haystacks.TryGetValue(preset, out var hay))
        {
            hay = (Normalize(info.Name) + "\n" + Normalize(info.InternalName) + "\n" + Normalize(preset.ToString()),
                Normalize(info.Description) + "\n" + Normalize(info.OriginalDescription));
            Haystacks[preset] = hay;
        }

        foreach (var token in _tokens)
        {
            if (token.Number >= 0 && NumberMatches(preset, token.Number))
                continue;
            if (token.NumberOnly)
                return false;
            if (hay.Name.Contains(token.Text, StringComparison.Ordinal))
                continue;
            if (_matchDescription && hay.Description.Contains(token.Text, StringComparison.Ordinal))
                continue;
            return false;
        }

        return true;
    }

    private static bool NumberMatches(CustomComboPreset preset, int number) =>
        (int)preset == number || (ShownNumbers.TryGetValue(preset, out var shown) && shown == number);

    private static string? Lineage(CustomComboPreset preset)
    {
        var parent = PresetStorage.GetParent(preset);
        if (parent is null)
            return null;

        var names = new List<string>();
        for (var p = parent; p is not null; p = PresetStorage.GetParent(p.Value))
            names.Add(Presets.Attributes.TryGetValue(p.Value, out var attributes) &&
                      attributes.CustomComboInfo is { } parentInfo
                ? parentInfo.Name
                : p.Value.ToString());
        names.Reverse();
        return "所屬：" + string.Join(" -> ", names);
    }

    private static Token[] Tokenize(string text)
    {
        var tokens = new List<Token>();
        foreach (var raw in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var folded = FoldWidth(raw);
            if (folded.Length > 1 && folded[0] == '#' &&
                int.TryParse(folded.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var id))
            {
                tokens.Add(new Token(string.Empty, id, true));
                continue;
            }

            var normalized = Normalize(folded);
            if (normalized.Length == 0)
                continue;
            var number = int.TryParse(normalized, NumberStyles.None, CultureInfo.InvariantCulture, out var n)
                ? n
                : -1;
            tokens.Add(new Token(normalized, number, false));
        }

        return tokens.ToArray();
    }

    // 拿掉空白與標點（含底線、全形標點）並轉小寫：「Aero II」「aero_ii」「aeroii」視為相同，對應上游的去空白／去標點比對。
    private static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;
        var sb = new StringBuilder(text.Length);
        foreach (var c in FoldWidth(text))
            if (!char.IsWhiteSpace(c) && !char.IsPunctuation(c))
                sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }

    // 中文輸入法常打出全形的「＃」與數字，折成半形再比。
    private static string FoldWidth(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var c in text)
            sb.Append(c >= (char)0xFF01 && c <= (char)0xFF5E ? (char)(c - 0xFEE0) : c);
        return sb.ToString();
    }

    private static string DecodeSearchBytes()
    {
        var end = Array.IndexOf(SearchBytes, (byte)0);
        return Encoding.UTF8.GetString(SearchBytes, 0, end < 0 ? SearchBytes.Length : end);
    }
}
