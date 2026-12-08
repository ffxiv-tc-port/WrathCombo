using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Components;
using ECommons.LanguageHelpers;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Extensions;
using WrathCombo.Window.Functions;
using static WrathCombo.Window.Functions.UserConfig;

namespace WrathCombo.Combos.PvE;

internal partial class SMN
{
    internal static class Config
    {
        public static UserInt
            SMN_ST_Simple_Combo_Gapclose = new("SMN_ST_Simple_Combo_Gapclose"),
            SMN_AoE_Simple_Combo_Gapclose = new("SMN_AoE_Simple_Combo_Gapclose"),

            SMN_ST_Advanced_Combo_AltMode = new("SMN_ST_Advanced_Combo_AltMode"),
            SMN_ST_Lucid = new("SMN_ST_Lucid", 8000),
            SMN_ST_BurstPhase = new("SMN_ST_BurstPhase", 1),
            SMN_ST_SwiftcastPhase = new("SMN_SwiftcastPhase", 1),
            SMN_ST_Burst_Delay = new("SMN_Burst_Delay", 0),
            SMN_ST_CrimsonCycloneMeleeDistance = new("SMN_ST_CrimsonCycloneMeleeDistance", 25),
            SMN_Opener_SkipSwiftcast = new("SMN_Opener_SkipSwiftcast", 1),
            
            SMN_AoE_Lucid = new("SMN_AoE_Lucid", 8000),
            SMN_AoE_BurstPhase = new("SMN_AoE_BurstPhase", 1),
            SMN_AoE_CrimsonCycloneMeleeDistance = new("SMN_AoE_CrimsonCycloneMeleeDistance", 25),
            SMN_AoE_SwiftcastPhase = new("SMN_AoE_SwiftcastPhase", 1),
            SMN_AoE_Burst_Delay = new("SMN_AoE_Burst_Delay", 0),
            
            SMN_VariantCure = new("SMN_VariantCure"),
            SMN_Balance_Content = new("SMN_Balance_Content", 1);

        public static UserBoolArray
            SMN_ST_Egi_AstralFlow = new("SMN_ST_Egi_AstralFlow"),
            SMN_AoE_Egi_AstralFlow = new("SMN_AoE_Egi_AstralFlow");

        public static UserBool
            SMN_ST_Searing_Any = new("SMN_ST_Searing_Any"),
            SMN_AoE_Searing_Any = new("SMN_AoE_Searing_Any"),
            SMN_ST_SwiftcastHoldForRaise = new("SMN_ST_SwiftcastHoldForRaise"),
            SMN_AoE_SwiftcastHoldForRaise = new("SMN_AoE_SwiftcastHoldForRaise");

        internal static UserIntArray
            SMN_ST_Egi_Priority = new("SMN_ST_Egi_Priority"),
            SMN_AoE_Egi_Priority = new("SMN_AoE_Egi_Priority");

        private const string SwiftcastHoldForRaiseLabel = "有可復活的隊友時先留給復活";

        private const string SwiftcastHoldForRaiseDescription =
            "彈性模式下，復活集合挑得到倒地的隊友時，三神期間不放即刻詠唱，留給復生。\n" +
            "沒有人倒地時照舊用在第一個可用的三神。";

        private const string Ruin3EmeraldTooltip =
            "台服 7.30 的威力：大毀滅 300（複唱 2.5 秒）、綠寶石大毀滅 180（複唱 1.5 秒），每秒輸出相同。\n" +
            "開著時風神期間站著會一直打大毀滅，綠寶石的層數用不掉，\n" +
            "要等風神附加的 30 秒跑完才能召喚下一隻；推算 54～71 級每輪召喚會晚約 24 秒。\n" +
            "72 級起（寶石耀變為之儀）這個選項不再生效。\n" +
            "要不要關掉由你決定，插件不會自動更改。";

        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                case CustomComboPreset.SMN_ST_Simple_Combo:
                    DrawHorizontalRadioButton(SMN_ST_Simple_Combo_Gapclose, "Safe Mode (Will not gap close)", "Will only use Crimson Cyclone when in Melee Range", 0);
                    DrawHorizontalRadioButton(SMN_ST_Simple_Combo_Gapclose, "Standard Rotation", "Will gap close with Crimson Cyclone.", 1);
                    break;

                case CustomComboPreset.SMN_AoE_Simple_Combo:
                    DrawHorizontalRadioButton(SMN_AoE_Simple_Combo_Gapclose, "Safe Mode (Will not gap close)", "Will only use Crimson Cyclone when in Melee Range", 0);
                    DrawHorizontalRadioButton(SMN_AoE_Simple_Combo_Gapclose, "Standard Rotation", "Will gap close with Crimson Cyclone.", 1);
                    break;

                case CustomComboPreset.SMN_ST_Advanced_Combo:
                    DrawRadioButton(SMN_ST_Advanced_Combo_AltMode, "On Ruin 1, 2, and 3", "", 0);
                    DrawRadioButton(SMN_ST_Advanced_Combo_AltMode, "On Ruin 1 and 2 Only", "Alternative DPS Mode. Leaves Ruin 3 alone for pure DPS.", 1);
                    break;

                case CustomComboPreset.SMN_ST_Advanced_Combo_Balance_Opener:

                    DrawBossOnlyChoice(SMN_Balance_Content);

                    ImGui.NewLine();

                    DrawHorizontalRadioButton(SMN_Opener_SkipSwiftcast, "Use Swiftcast",
                        "Will use Swiftcast in opener to try and snapshot in pots for lower gcds", 1);

                    DrawHorizontalRadioButton(SMN_Opener_SkipSwiftcast, "Skip Swiftcast",
                        "Will not use swiftcast in opener for higher gcds", 2);
                    break;

                case CustomComboPreset.SMN_ST_Advanced_Combo_Titan:
                    DrawPriorityInput(SMN_ST_Egi_Priority, 3, 0,
                        $"{SummonTopaz.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SMN_ST_Advanced_Combo_Garuda:
                    DrawPriorityInput(SMN_ST_Egi_Priority, 3, 1,
                        $"{SummonEmerald.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SMN_ST_Advanced_Combo_Ifrit:
                    DrawPriorityInput(SMN_ST_Egi_Priority, 3, 2,
                        $"{SummonRuby.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SMN_AoE_Advanced_Combo_Titan:
                    DrawPriorityInput(SMN_AoE_Egi_Priority, 3, 0,
                        $"{SummonTopaz.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SMN_AoE_Advanced_Combo_Garuda:
                    DrawPriorityInput(SMN_AoE_Egi_Priority, 3, 1,
                        $"{SummonEmerald.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SMN_AoE_Advanced_Combo_Ifrit:
                    DrawPriorityInput(SMN_AoE_Egi_Priority, 3, 2,
                        $"{SummonRuby.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SMN_ST_Advanced_Combo_DemiEgiMenu_SwiftcastEgi:
                    DrawHorizontalRadioButton(SMN_ST_SwiftcastPhase, "Garuda", "Swiftcasts Slipstream", 1);

                    DrawHorizontalRadioButton(SMN_ST_SwiftcastPhase, "Ifrit", "Swiftcasts Ruby Ruin/Ruby Rite",
                        2);

                    DrawHorizontalRadioButton(SMN_ST_SwiftcastPhase, "Flexible (SpS) Option",
                        "Swiftcasts the first available Egi when Swiftcast is ready.", 3);

                    if (SMN_ST_SwiftcastPhase == 3)
                        DrawAdditionalBoolChoice(SMN_ST_SwiftcastHoldForRaise, SwiftcastHoldForRaiseLabel, SwiftcastHoldForRaiseDescription);

                    break;

                case CustomComboPreset.SMN_AoE_Advanced_Combo_DemiEgiMenu_SwiftcastEgi:
                    DrawHorizontalRadioButton(SMN_AoE_SwiftcastPhase, "Garuda", "Swiftcasts Slipstream", 1);

                    DrawHorizontalRadioButton(SMN_AoE_SwiftcastPhase, "Ifrit", "Swiftcasts Ruby Ruin/Ruby Rite",
                        2);

                    DrawHorizontalRadioButton(SMN_AoE_SwiftcastPhase, "Flexible (SpS) Option",
                        "Swiftcasts the first available Egi when Swiftcast is ready.", 3);

                    if (SMN_AoE_SwiftcastPhase == 3)
                        DrawAdditionalBoolChoice(SMN_AoE_SwiftcastHoldForRaise, SwiftcastHoldForRaiseLabel, SwiftcastHoldForRaiseDescription);

                    break;

                case CustomComboPreset.SMN_ST_Ruin3_Emerald_Ruin3:
                    ImGui.Indent();
                    ImGui.TextDisabled("台服 7.30：這個選項沒有輸出收益（滑鼠移到問號看說明）");
                    ImGui.SameLine();
                    ImGuiComponents.HelpMarker(Ruin3EmeraldTooltip);
                    ImGui.Unindent();
                    break;

                case CustomComboPreset.SMN_ST_Advanced_Combo_Lucid:
                    DrawSliderInt(4000, 9500, SMN_ST_Lucid,
                        "Set value for your MP to be at or under for this feature to take effect.", 150,
                        SliderIncrements.Hundreds);

                    break;

                case CustomComboPreset.SMN_AoE_Advanced_Combo_Lucid:
                    DrawSliderInt(4000, 9500, SMN_AoE_Lucid,
                        "Set value for your MP to be at or under for this feature to take effect.", 150,
                        SliderIncrements.Hundreds);

                    break;

                case CustomComboPreset.SMN_Variant_Cure:
                    DrawSliderInt(1, 100, SMN_VariantCure, "HP% to be at or under", 200);

                    break;

                case CustomComboPreset.SMN_ST_Advanced_Combo_Egi_AstralFlow:
                {
                    DrawHorizontalMultiChoice(SMN_ST_Egi_AstralFlow, "Add Mountain Buster", "", 4, 0);
                    DrawHorizontalMultiChoice(SMN_ST_Egi_AstralFlow, "Add Crimson Cyclone", "", 4, 1);
                    DrawHorizontalMultiChoice(SMN_ST_Egi_AstralFlow, "Add Crimson Strike", "", 4, 3);
                    DrawHorizontalMultiChoice(SMN_ST_Egi_AstralFlow, "Add Slipstream", "", 4, 2);

                    if (SMN_ST_Egi_AstralFlow[1])
                        DrawSliderInt(0, 25, SMN_ST_CrimsonCycloneMeleeDistance, " Maximum range to use ??.".Loc(CrimsonCyclone.ActionName()));

                    break;
                }

                case CustomComboPreset.SMN_AoE_Advanced_Combo_Egi_AstralFlow:
                {
                    DrawHorizontalMultiChoice(SMN_AoE_Egi_AstralFlow, "Add Mountain Buster", "", 4, 0);
                    DrawHorizontalMultiChoice(SMN_AoE_Egi_AstralFlow, "Add Crimson Cyclone", "", 4, 1);
                    DrawHorizontalMultiChoice(SMN_AoE_Egi_AstralFlow, "Add Crimson Strike", "", 4, 3);
                    DrawHorizontalMultiChoice(SMN_AoE_Egi_AstralFlow, "Add Slipstream", "", 4, 2);

                    if (SMN_AoE_Egi_AstralFlow[1])
                        DrawSliderInt(0, 25, SMN_AoE_CrimsonCycloneMeleeDistance, " Maximum range to use ??.".Loc(CrimsonCyclone.ActionName()));

                    break;
                }
            }
        }
    }
}
