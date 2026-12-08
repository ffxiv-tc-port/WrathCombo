using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using WrathCombo.Core;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Services;

namespace WrathCombo.Window.Functions;

/// <summary>
///     各職業進階單體預設底下的「爆發控制」區：參與首領血量窗、兩個門檻、保留期間扣住的勾選。
///     勾選陣列只在使用者改動時寫回（長度不足先在複本補到槽數），讀取不寫設定。
/// </summary>
internal static class BurstJobSettingsUi
{
    /// <param name="Available"> 假＝這一項目前沒作用，改畫灰字 <paramref name="UnavailableNote" />、不畫勾選框。 </param>
    internal readonly record struct HoldRow(int Slot, string Name, string Tooltip, bool Available = true, string? UnavailableNote = null);

    private const string RowTooltip =
        "死者宮殿 180 層首領：血量到「保留起點」以下時一般循環照打（持續傷害、連擊、會過期的觸發照放），只扣住下面勾選的技能；\n" +
        "血量到「爆發門檻」以下時把扣住的一口氣打出去，並無視「目標血量低於多少不放」「等團輔對齊」這類設定。\n" +
        "保留期間換打雜兵也繼續保留，爆發只對首領本身。關掉＝這個職業在 180 層照一般循環（手動指令 /wrath burstmode 仍有效）。\n\n預設：開";

    internal static void Draw(UserBool rowOn, UserInt holdFrom, UserInt burstAt, UserBoolArray hold, int slotCount,
        ReadOnlySpan<HoldRow> rows, string? footnote = null)
    {
        ImGui.Spacing();
        ImGui.TextColored(ImGuiColors.DalamudYellow, "爆發控制（死者宮殿 180 層首領、/wrath burstmode 指令）");
        if (!Service.Configuration.BurstControlEnabled)
            ImGui.TextColored(ImGuiColors.DalamudGrey, "設定分頁的「爆發控制」總開關關著：以下設定目前都沒有作用。");

        ImGui.Indent();
        bool on = rowOn;
        if (ImGui.Checkbox($"參與首領血量窗（死者宮殿 180 層）##{rowOn.pName}", ref on))
        {
            PluginConfiguration.SetCustomBoolValue(rowOn, on);
            Service.Configuration.Save();
        }

        Tooltip(RowTooltip);
        ImGui.Unindent();

        if (on)
        {
            UserConfig.DrawSliderInt(0, 100, holdFrom, "首領血量 ≤ 此 % 起保留（預設 40）");
            UserConfig.DrawSliderInt(0, 100, burstAt, "首領血量 ≤ 此 % 起爆發（預設 15）");
            if ((int)holdFrom <= (int)burstAt)
            {
                ImGui.Indent();
                ImGui.TextColored(ImGuiColors.DalamudGrey, "保留起點不高於爆發門檻：沒有保留期，到爆發門檻直接爆發。");
                ImGui.Unindent();
            }
        }

        ImGui.Indent();
        ImGui.TextUnformatted("保留期間扣住（手動 /wrath burstmode hold 也照這裡）：");
        bool[] options = (bool[])PluginConfiguration.GetCustomBoolArrayValue(hold).Clone();
        if (options.Length < slotCount)
            Array.Resize(ref options, slotCount);
        foreach (var row in rows)
        {
            if (!row.Available)
            {
                ImGui.TextColored(ImGuiColors.DalamudGrey, $"{row.Name}：{row.UnavailableNote}");
                Tooltip(row.Tooltip);
                continue;
            }

            if (ImGui.Checkbox($"{row.Name}##{hold.pName}{row.Slot}", ref options[row.Slot]))
            {
                PluginConfiguration.SetCustomBoolArrayValue(hold, options);
                Service.Configuration.Save();
            }

            Tooltip(row.Tooltip);
        }

        if (footnote is not null)
            ImGui.TextColored(ImGuiColors.DalamudGrey, footnote);
        ImGui.Unindent();
    }

    private static void Tooltip(string text)
    {
        if (!ImGui.IsItemHovered())
            return;
        ImGui.BeginTooltip();
        ImGui.TextUnformatted(text);
        ImGui.EndTooltip();
    }
}
