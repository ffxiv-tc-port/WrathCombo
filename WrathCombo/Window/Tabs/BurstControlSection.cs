using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility.Raii;
using WrathCombo.Data;
using WrathCombo.Services;

namespace WrathCombo.Window.Tabs;

/// <summary> 設定分頁的「爆發控制」區：總開關、內建首領血量窗表（唯讀）、手動指令說明。 </summary>
internal static class BurstControlSection
{
    private const string EnabledHelp =
        "首領戰的「保留→爆發」：保留期間一般循環照打（含持續傷害、連擊、會過期的觸發），扣住爆發用的技能與資源；\n" +
        "爆發時把扣住的一口氣打出去，並放行各職業「目標血量低於多少不放」「只對首領」「保留給手動的層數」等設定。\n" +
        "只在下表的首領、或你下了 /wrath burstmode 指令時才改變出招；其他時候循環一字不改（深層迷宮獎勵怪另有開關，見下方）。\n" +
        "BossMod(Reborn) 要求停手（熱病、加速度炸彈等）時照樣全停，爆發不會蓋過它。\n\n預設：開";

    private const string DeepDungeonBonusHelp =
        "在深層迷宮裡，連段正在打的目標是獎勵怪「皮古邁歐」（死者宮殿）或「木精」（天之御柱）時：\n" +
        "一般連段照打，扣住爆發用的技能與資源（扣哪些照各職業「爆發控制」的保留勾選）。\n" +
        "這兩種怪不會主動攻擊、一被攻擊就死，開爆發只是浪費。\n" +
        "不受上面的總開關與首領血量表影響；/wrath burstmode go 也蓋不過它。\n\n預設：開";

    internal static void Draw()
    {
        bool on = Service.Configuration.BurstControlEnabled;
        if (ImGui.Checkbox("啟用爆發控制##BurstControlEnabled", ref on))
        {
            Service.Configuration.BurstControlEnabled = on;
            Service.Configuration.Save();
        }

        ImGuiComponents.HelpMarker(EnabledHelp);

        ImGui.Indent();
        ImGui.TextUnformatted("內建首領血量窗（首領血量 ≤ 保留起點＝保留，≤ 爆發門檻＝爆發）：");
        DrawTable();

        ImGui.Spacing();
        ImGui.TextUnformatted("手動指令（不存檔；換區、換職業、重載插件都會清除，可放進巨集當熱鍵）：");
        ImGui.BulletText($"/wrath burstmode hold [秒]：保留，預設 {BurstArbiter.DefaultManualHoldSeconds} 秒或到戰鬥結束");
        ImGui.BulletText($"/wrath burstmode go [秒]：立刻對目前目標爆發，預設 {BurstArbiter.DefaultManualBurstSeconds} 秒");
        ImGui.BulletText("/wrath burstmode auto：取消手動指令，回到自動判斷");
        ImGui.BulletText($"秒數最多 {BurstArbiter.HoldCapSeconds}；不帶參數＝在聊天欄顯示目前狀態");
        ImGui.TextColored(ImGuiColors.DalamudGrey,
            $"保留連續超過 {BurstArbiter.HoldCapSeconds} 秒視為異常、自動取消（爆發照常）。目前已接的職業：{JobList()}；其他職業之後接上。");
        ImGui.Unindent();

        ImGui.Spacing();
        bool bonus = Service.Configuration.DeepDungeonBonusNoBurst;
        if (ImGui.Checkbox("深層迷宮獎勵怪不開爆發（皮古邁歐、木精）##DeepDungeonBonusNoBurst", ref bonus))
        {
            Service.Configuration.DeepDungeonBonusNoBurst = bonus;
            Service.Configuration.Save();
        }

        ImGuiComponents.HelpMarker(DeepDungeonBonusHelp);
    }

    private static void DrawTable()
    {
        using var table = ImRaii.Table("##BurstHpWindowTable", 5,
            ImGuiTableFlags.Borders | ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.RowBg);
        if (!table)
            return;

        ImGui.TableSetupColumn("首領");
        ImGui.TableSetupColumn("BNpcBase");
        ImGui.TableSetupColumn("保留起點");
        ImGui.TableSetupColumn("爆發門檻");
        ImGui.TableSetupColumn("各職業實際值");
        ImGui.TableHeadersRow();

        foreach (var row in BossHpWindow.Rows)
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(row.Name);
            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"0x{row.Key:X}");
            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"{row.HoldFrom}%");
            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"{row.BurstAt}%");
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(JobOverrides(row));
        }
    }

    private static string JobOverrides(in BossHpWindowRow row)
    {
        var parts = new System.Collections.Generic.List<string>();
        foreach (var job in BurstControl.RegisteredJobs)
            parts.Add(job.TryGetRowSettings(row, out var holdFrom, out var burstAt)
                ? $"{job.JobName} {holdFrom}/{burstAt}"
                : $"{job.JobName}（職業設定裡已關）");
        return parts.Count == 0 ? "?" : string.Join("、", parts);
    }

    private static string JobList()
    {
        var names = new System.Collections.Generic.List<string>();
        foreach (var job in BurstControl.RegisteredJobs)
            names.Add(job.JobName);
        return string.Join("、", names);
    }
}
