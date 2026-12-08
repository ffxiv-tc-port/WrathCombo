using Dalamud.Interface.Colors;
using Dalamud.Bindings.ImGui;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Extensions;
using static WrathCombo.Window.Functions.UserConfig;

namespace WrathCombo.Combos.PvE;

internal partial class BRD
{
    internal static class Config
    {
        public static UserInt
            BRD_RagingJawsRenewTime = new("ragingJawsRenewTime"),            
            BRD_STSecondWindThreshold = new("BRD_STSecondWindThreshold"),
            BRD_AoESecondWindThreshold = new("BRD_AoESecondWindThreshold"),
            BRD_VariantCure = new("BRD_VariantCure"),
            BRD_Adv_Opener_Selection = new("BRD_Adv_Opener_Selection", 0),
            BRD_Balance_Content = new("BRD_Balance_Content", 1),
            BRD_Adv_DoT_Threshold = new("BRD_Adv_DoT_Threshold", 1),
            BRD_Adv_DoT_SubOption = new("BRD_Adv_DoT_SubOption", 1),
            BRD_Adv_Buffs_Threshold = new ("BRD_Adv_Buffs_Threshold", 1),
            BRD_Adv_Buffs_SubOption = new ("BRD_Adv_Buffs_SubOption", 1),
            BRD_AoE_Adv_Buffs_Threshold = new("BRD_AoE_Adv_Buffs_Threshold", 1),
            BRD_AoE_Adv_Buffs_SubOption = new("BRD_AoE_Adv_Buffs_SubOption", 1);

        // 已上架的鍵不改預設或語意：舊鍵 ragingJawsRenewTime 預設 0＝快照永不觸發，改讀新鍵。
        // 簡易單體的持續傷害血量門檻沿用上游鍵名與預設（首領 0、首領戰小怪 100、一般 30）。
        public static UserInt
            BRD_RagingJawsRenewTimeV2 = new("ragingJawsRenewTimeV2", 5),
            BRD_ST_DPS_DotBossOption = new("BRD_ST_DPS_DotBossOption", 0),
            BRD_ST_DPS_DotBossAddsOption = new("BRD_ST_DPS_DotBossAddsOption", 100),
            BRD_ST_DPS_DotTrashOption = new("BRD_ST_DPS_DotTrashOption", 30);

        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                case CustomComboPreset.BRD_ST_SimpleMode:
                    ImGui.TextUnformatted($"目標血量降到下列百分比（含）以下就不再上或刷新{VenomousBite.ActionName()}／{Windbite.ActionName()}（0＝一直上、100＝不上）：");
                    DrawSliderInt(0, 100, BRD_ST_DPS_DotBossOption, "首領");
                    DrawSliderInt(0, 100, BRD_ST_DPS_DotBossAddsOption, "首領戰中的其他敵人");
                    DrawSliderInt(0, 100, BRD_ST_DPS_DotTrashOption, "首領戰以外的敵人");
                    break;

                case CustomComboPreset.BRD_ST_Adv_Balance_Standard:
                    DrawRadioButton(BRD_Adv_Opener_Selection, "Standard Opener", "", 0);
                    DrawRadioButton(BRD_Adv_Opener_Selection, "2.48 Adjusted Standard Opener", "", 1);
                    DrawRadioButton(BRD_Adv_Opener_Selection, "2.49 Standard Comfy", "", 2);

                    ImGui.Indent();
                    DrawBossOnlyChoice(BRD_Balance_Content);
                    ImGui.Unindent();
                    break;

                case CustomComboPreset.BRD_Adv_RagingJaws:
                    DrawSliderInt(3, 10, BRD_RagingJawsRenewTimeV2,
                        $"{RagingStrikes.ActionName()}剩餘秒數低於此值時用{IronJaws.ActionName()}快照持續傷害（建議 5；刷新落在光明神的最終樂章窗外時再逐步調高）");

                    break;

                case CustomComboPreset.BRD_Adv_DoT:

                    DrawSliderInt(0, 100, BRD_Adv_DoT_Threshold,
                        $"Stop using Dots on targets below this HP % (0% = always use, 100% = never use).");

                    ImGui.Indent();

                    ImGui.TextColored(ImGuiColors.DalamudYellow, "選擇HP檢查可應用於哪種型別的敵人：");

                    DrawHorizontalRadioButton(BRD_Adv_DoT_SubOption,
                        "僅非Boss敵人", $"Applies HP check to Non-Boss Encounters only", 0);

                    DrawHorizontalRadioButton(BRD_Adv_DoT_SubOption,
                        "All Content", $"Applies HP Check to All Content", 1);

                    ImGui.Unindent();

                    break;

                case CustomComboPreset.BRD_Adv_Buffs:

                    DrawSliderInt(0, 100, BRD_Adv_Buffs_Threshold,
                       $"Stop using Buffs on targets below this HP % (0% = always use, 100% = never use).");

                    ImGui.Indent();

                    ImGui.TextColored(ImGuiColors.DalamudYellow, "選擇HP檢查可應用於哪種型別的敵人：");

                    DrawHorizontalRadioButton(BRD_Adv_Buffs_SubOption,
                        "僅非Boss敵人", $"Applies HP check to Non-Boss Encounters only", 0);

                    DrawHorizontalRadioButton(BRD_Adv_Buffs_SubOption,
                        "All Content", $"Applies HP Check to All Content", 1);

                    ImGui.Unindent();

                    break;

                case CustomComboPreset.BRD_AoE_Adv_Buffs:

                    DrawSliderInt(0, 100, BRD_AoE_Adv_Buffs_Threshold,
                        $"Stop using Buffs on targets below this HP % (0% = always use, 100% = never use).");

                    ImGui.Indent();

                    ImGui.TextColored(ImGuiColors.DalamudYellow, "選擇HP檢查可應用於哪種型別的敵人：");

                    DrawHorizontalRadioButton(BRD_AoE_Adv_Buffs_SubOption,
                        "僅非Boss敵人", $"Applies HP check to Non-Boss Encounters only", 0);

                    DrawHorizontalRadioButton(BRD_AoE_Adv_Buffs_SubOption,
                        "All Content", $"Applies HP Check to All Content", 1);

                    ImGui.Unindent();

                    break;

                case CustomComboPreset.BRD_ST_SecondWind:
                    DrawSliderInt(0, 100, BRD_STSecondWindThreshold,
                        "HP percent threshold to use Second Wind below.");

                    break;

                case CustomComboPreset.BRD_AoE_SecondWind:
                    DrawSliderInt(0, 100, BRD_AoESecondWindThreshold,
                        "HP percent threshold to use Second Wind below.");

                    break;

                case CustomComboPreset.BRD_Variant_Cure:
                    DrawSliderInt(1, 100, BRD_VariantCure, "HP% to be at or under", 200);

                    break;
            }
        }
    }
}
