using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility.Raii;
using ECommons.LanguageHelpers;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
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
            SMN_Balance_Content = new("SMN_Balance_Content", 1),

            SMN_Burst_HoldFrom = new("SMN_Burst_HoldFrom", 40),
            SMN_Burst_BurstAt = new("SMN_Burst_BurstAt", 15),

            SMN_SelfDefense_AegisHp = new("SMN_SelfDefense_AegisHp", 50),
            SMN_SelfDefense_PhysickHp = new("SMN_SelfDefense_PhysickHp", 40);

        public static UserBoolArray
            SMN_ST_Egi_AstralFlow = new("SMN_ST_Egi_AstralFlow"),
            SMN_AoE_Egi_AstralFlow = new("SMN_AoE_Egi_AstralFlow"),
            SMN_Burst_Hold = new("SMN_Burst_Hold", BurstJobKit.DefaultMask(SmnBurstPolicy.Profile));

        public static UserBool
            SMN_ST_Searing_Any = new("SMN_ST_Searing_Any"),
            SMN_AoE_Searing_Any = new("SMN_AoE_Searing_Any"),
            SMN_ST_SwiftcastHoldForRaise = new("SMN_ST_SwiftcastHoldForRaise"),
            SMN_AoE_SwiftcastHoldForRaise = new("SMN_AoE_SwiftcastHoldForRaise"),
            SMN_Burst_Participate = new("SMN_Burst_Participate", true),
            SMN_SelfDefense = new("SMN_SelfDefense", true);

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

        private static void DrawBurstOptions() =>
            BurstJobSettingsUi.Draw(SMN_Burst_Participate, SMN_Burst_HoldFrom, SMN_Burst_BurstAt, SMN_Burst_Hold,
                SmnBurstPolicy.Profile.Slots.Length,
                [
                    new((int)SmnBurstPolicy.Slot.SearingLight, SearingLight.ActionName(),
                        "整段扣住，爆發時立刻放（不等亞靈神）。\n扣住期間吸取能量、潰爛爆發、亞靈神能力技不再等它，照一般循環放。"),
                    new((int)SmnBurstPolicy.Slot.SearingFlash, SearingFlash.ActionName(),
                        "灼熱之閃預備剩 10 秒內照放，不扣到過期。"),
                    new((int)SmnBurstPolicy.Slot.Fester, $"{Fester.ActionName()}／{Painflare.ActionName()}",
                        "留住乙太超流層數到爆發；吸取能量一個 GCD 內就轉好時先放掉，免得吸取能量被拖延。"),
                    new((int)SmnBurstPolicy.Slot.Demi, $"{Aethercharge.ActionName()}（亞靈神）",
                        "預設不勾：亞靈神是三神的唯一來源（固定 60 秒節奏），扣住會讓之後每一輪都往後延，\n" +
                        "保留 100 秒約少 1～2 整輪。只建議配合短時間的 /wrath burstmode hold 使用。"),
                ],
                "召喚：死者宮殿 51 層以上同步 60 級，學不到灼熱之光與灼熱之閃，能扣的只有潰爛爆發。\n" +
                "秘術師沿用召喚的設定；簡易模式照各項預設勾選。");

        // 四個主循環共用同一組鍵；單體與範圍同時開著時兩處都畫，用 preset 隔開 ImGui ID。
        private static void DrawSelfDefense(CustomComboPreset preset)
        {
            using var id = ImRaii.PushId((int)preset);
            ImGui.NewLine();
            DrawAdditionalBoolChoice(SMN_SelfDefense, "低血量自保",
                $"血量低於門檻時：寶石獸在場就放{RadiantAegis.ActionName()}（不等層數快溢出）；\n" +
                $"單人或隊伍裡沒有活著的治療職業時，站著不動就用{Physick.ActionName()}補自己（移動中不詠唱）。\n" +
                $"單體與範圍、簡易與進階共用這組設定；門檻設 0＝不放該招。");
            if (!SMN_SelfDefense)
                return;
            DrawSliderInt(0, 100, SMN_SelfDefense_AegisHp, $"{RadiantAegis.ActionName()}：血量低於（%）");
            DrawSliderInt(0, 100, SMN_SelfDefense_PhysickHp, $"{Physick.ActionName()}：血量低於（%）");
        }

        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                case CustomComboPreset.SMN_ST_Simple_Combo:
                    DrawHorizontalRadioButton(SMN_ST_Simple_Combo_Gapclose, "Safe Mode (Will not gap close)", "Will only use Crimson Cyclone when in Melee Range", 0);
                    DrawHorizontalRadioButton(SMN_ST_Simple_Combo_Gapclose, "Standard Rotation", "Will gap close with Crimson Cyclone.", 1);
                    DrawSelfDefense(preset);
                    break;

                case CustomComboPreset.SMN_AoE_Simple_Combo:
                    DrawHorizontalRadioButton(SMN_AoE_Simple_Combo_Gapclose, "Safe Mode (Will not gap close)", "Will only use Crimson Cyclone when in Melee Range", 0);
                    DrawHorizontalRadioButton(SMN_AoE_Simple_Combo_Gapclose, "Standard Rotation", "Will gap close with Crimson Cyclone.", 1);
                    DrawSelfDefense(preset);
                    break;

                case CustomComboPreset.SMN_ST_Advanced_Combo:
                    DrawRadioButton(SMN_ST_Advanced_Combo_AltMode, "On Ruin 1, 2, and 3", "", 0);
                    DrawRadioButton(SMN_ST_Advanced_Combo_AltMode, "On Ruin 1 and 2 Only", "Alternative DPS Mode. Leaves Ruin 3 alone for pure DPS.", 1);
                    DrawBurstOptions();
                    DrawSelfDefense(preset);
                    break;

                case CustomComboPreset.SMN_AoE_Advanced_Combo:
                    DrawSelfDefense(preset);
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
                    ImGui.TextDisabled("設為 1（出廠值）＝50");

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
