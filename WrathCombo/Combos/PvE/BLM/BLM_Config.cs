using Dalamud.Interface.Colors;
using ECommons.LanguageHelpers;
using Dalamud.Bindings.ImGui;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using WrathCombo.Window.Functions;
using static WrathCombo.Window.Functions.UserConfig;
namespace WrathCombo.Combos.PvE;

internal partial class BLM
{
    internal static class Config
    {
        private static void DrawLeyLinesGate(UserInt hpStop, UserInt? hpScope, UserFloat stillSeconds)
        {
            DrawSliderInt(0, 50, hpStop,
                $"目標血量低於此值（%）就不放{LeyLines.ActionName()}（0＝不檢查）");
            if (hpScope is not null)
            {
                ImGui.Indent();
                DrawHorizontalRadioButton(hpScope, "只對非首領", "首領戰照常放，只在雜兵戰檢查血量。", 0);
                DrawHorizontalRadioButton(hpScope, "所有敵人", "首領戰也檢查血量。", 1);
                ImGui.Unindent();
            }

            DrawSliderFloat(0, 3, stillSeconds,
                "站定滿幾秒才放（0＝不檢查，移動中也放）", decimals: 1);
        }

        private static void DrawBurstOptions() =>
            BurstJobSettingsUi.Draw(BLM_Burst_Participate, BLM_Burst_HoldFrom, BLM_Burst_BurstAt, BLM_Burst_Hold,
                BlmBurstPolicy.Profile.Slots.Length,
                [
                    new((int)BlmBurstPolicy.Slot.LeyLines, LeyLines.ActionName(),
                        "兩次都扣住（爆發時兩次都用，不留「保留次數」）。爆發時不套「目標血量低於多少不放」；站定秒數照舊。"),
                    new((int)BlmBurstPolicy.Slot.Manafont, Manafont.ActionName(),
                        "火階段尾聲不放，照常進冰；扣住期間尾聲的即刻詠唱／三連詠唱不再等魔泉。爆發時照現行在火階段尾聲放。"),
                    new((int)BlmBurstPolicy.Slot.Polyglot, $"{Xenoglossy.ActionName()}／{Foul.ActionName()}",
                        "通曉存到滿層，滿了照放一發；溢出保護（滿層、計時剩 5 秒內）與移動中的通曉照常（70 級起）。\n" +
                        "爆發時不留「保留層數」。"),
                    new((int)BlmBurstPolicy.Slot.Amplifier, Amplifier.ActionName(),
                        "整段扣住（86 級起）；扣住時不再為了它先放一發通曉。"),
                ],
                "黑魔道士：冰火循環、雷電、悖論、火苗、耀星、絕望、三連詠唱與即刻詠唱照常，保留不會打斷屬性。\n" +
                "死者宮殿 51 層以上同步 60 級：能扣的是黑魔紋與魔泉（通曉、詳述學不到）。咒術士沿用黑魔道士的設定；簡易模式照各項預設勾選。");

        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                case CustomComboPreset.BLM_ST_AdvancedMode:
                    DrawBurstOptions();
                    break;

                case CustomComboPreset.BLM_ST_Opener:
                    DrawHorizontalRadioButton(BLM_SelectedOpener,
                        "Standard opener", "Uses Standard opener",
                        0);

                    DrawHorizontalRadioButton(BLM_SelectedOpener,
                        "?? opener".Loc(Flare.ActionName()), "Uses ?? opener".Loc(Flare.ActionName()),
                        1);

                    DrawBossOnlyChoice(BLM_Balance_Content);
                    break;

                case CustomComboPreset.BLM_ST_LeyLines:
                    DrawSliderInt(0, 1, BLM_ST_LeyLinesCharges,
                        "How many charges of ?? to keep ready?".Loc(LeyLines.ActionName()));
                    DrawChargePoolNote(LeyLines, BLM_ST_LeyLinesCharges);
                    DrawLeyLinesGate(BLM_ST_LeyLines_HPStop, BLM_ST_LeyLines_HPScope, BLM_ST_LeyLines_StillSec);
                    break;

                case CustomComboPreset.BLM_ST_Movement:
                    DrawHorizontalMultiChoice(BLM_ST_MovementOption,
                        $"Use {Triplecast.ActionName()}", "", 4, 0);

                    DrawPriorityInput(BLM_ST_Movement_Priority,
                        4, 0, $"{Triplecast.ActionName()} Priority: ");

                    DrawHorizontalMultiChoice(BLM_ST_MovementOption,
                        $"Use {Paradox.ActionName()}", "", 4, 1);

                    DrawPriorityInput(BLM_ST_Movement_Priority,
                        4, 1, $"{Paradox.ActionName()} Priority: ");

                    DrawHorizontalMultiChoice(BLM_ST_MovementOption,
                        $"Use {Role.Swiftcast.ActionName()}", "", 4, 2);

                    DrawPriorityInput(BLM_ST_Movement_Priority,
                        4, 2, $"{Role.Swiftcast.ActionName()} Priority: ");

                    DrawHorizontalMultiChoice(BLM_ST_MovementOption,
                        $"Use {Foul.ActionName()} / {Xenoglossy.ActionName()}", "", 4, 3);

                    DrawPriorityInput(BLM_ST_Movement_Priority,
                        4, 3, $"{Xenoglossy.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.BLM_ST_UsePolyglot:
                    if (DrawSliderInt(0, 3, BLM_ST_Polyglot_Save,
                        "How many charges to save for manual use?"))
                        if (BLM_ST_Polyglot_Movement > 3 - BLM_ST_Polyglot_Save)
                            BLM_ST_Polyglot_Movement.Value = 3 - BLM_ST_Polyglot_Save;

                    if (DrawSliderInt(0, 3, BLM_ST_Polyglot_Movement,
                        "How many charges to save for movement?"))
                        if (BLM_ST_Polyglot_Save > 3 - BLM_ST_Polyglot_Movement)
                            BLM_ST_Polyglot_Save.Value = 3 - BLM_ST_Polyglot_Movement;

                    ImGui.TextDisabled("通曉上限較少的等級，兩個保留數各自最多算到「上限減 1」：\n70～79 級（1 層）不保留；80～97 級（2 層）最多留 1。");
                    break;

                case CustomComboPreset.BLM_ST_Triplecast:
                    DrawHorizontalRadioButton(BLM_ST_Triplecast_SubOption,
                        "Always", "Use always.", 0);

                    DrawHorizontalRadioButton(BLM_ST_Triplecast_SubOption,
                        "Not under Leylines", "處於黑魔紋效果下時不使用三連詠唱。\n推薦此選項。", 1);

                    if (BLM_ST_MovementOption[0])
                    {
                        DrawSliderInt(1, 2, BLM_ST_Triplecast_Movement,
                            "為移動保留三連詠唱充能數");
                        DrawChargePoolNote(Triplecast, BLM_ST_Triplecast_Movement);
                    }
                    break;


                case CustomComboPreset.BLM_ST_Thunder:

                    DrawSliderInt(0, 50, BLM_ST_ThunderOption,
                        "Stop using at Enemy HP %. Set to Zero to disable this check.");

                    ImGui.Indent();

                    ImGui.TextColored(ImGuiColors.DalamudYellow,
                        "請選擇HP檢測應應用於哪些型別的敵人：");

                    DrawHorizontalRadioButton(BLM_ST_Thunder_SubOption,
                        "Non-Bosses", "Only applies the HP check above to non-bosses.\nAllows you to only stop DoTing early when it's not a boss.", 0);

                    DrawHorizontalRadioButton(BLM_ST_Thunder_SubOption,
                        "All Enemies", "Applies the HP check above to all enemies.", 1);

                    DrawSliderInt(0, 5, BLM_ST_ThunderUptime_Threshold,
                        "Seconds remaining before reapplying the DoT. Set to Zero to disable this check.");

                    ImGui.Unindent();
                    break;

                case CustomComboPreset.BLM_ST_Manaward:
                    DrawSliderInt(0, 100, BLM_ST_Manaward_Threshold,
                        $"{Manaward.ActionName()} HP percentage threshold");
                    break;

                case CustomComboPreset.BLM_AoE_LeyLines:
                    DrawSliderInt(0, 1, BLM_AoE_LeyLinesCharges,
                        "How many charges of ?? to keep ready? (0 = Use all)".Loc(LeyLines.ActionName()));
                    DrawChargePoolNote(LeyLines, BLM_AoE_LeyLinesCharges);
                    DrawLeyLinesGate(BLM_AoE_LeyLines_HPStop, null, BLM_AoE_LeyLines_StillSec);
                    break;

                case CustomComboPreset.BLM_AoE_Triplecast:
                    DrawSliderInt(0, 1, BLM_AoE_Triplecast_HoldCharges,
                        "How many charges of ?? to keep ready? (0 = Use all)".Loc(Triplecast.ActionName()));
                    DrawChargePoolNote(Triplecast, BLM_AoE_Triplecast_HoldCharges);
                    break;

                case CustomComboPreset.BLM_AoE_Thunder:
                    DrawSliderInt(0, 50, BLM_AoE_ThunderHP,
                        "Stop Using ?? When Target HP% is at or Below (Set to 0 to Disable This Check) [BLM]".Loc(Thunder2.ActionName()));
                    break;

                case CustomComboPreset.BLM_Variant_Cure:
                    DrawSliderInt(1, 100, BLM_VariantCure,
                        "HP% to be at or under", 200);
                    break;

                case CustomComboPreset.BLM_Blizzard1to3:
                    DrawRadioButton(BLM_B1to3,
                        $"Replaces {Blizzard.ActionName()}", "Replaces ?? with ?? when out of Umbral Ice III.".Loc(Blizzard.ActionName(), Blizzard3.ActionName()), 0);

                    DrawRadioButton(BLM_B1to3,
                        $"Replaces {Blizzard3.ActionName()}", "Replaces ?? with ?? when in Umbral Ice III.".Loc(Blizzard3.ActionName(), Blizzard.ActionName()), 1);
                    break;

                case CustomComboPreset.BLM_Fire1to3:
                    DrawRadioButton(BLM_F1to3,
                        $"Replaces {Fire.ActionName()}", "Replaces ?? with ?? when out of Astral Fire III or not in combat.".Loc(Fire.ActionName(), Fire3.ActionName()), 0);

                    DrawRadioButton(BLM_F1to3,
                        $"Replaces {Fire3.ActionName()}", "Replaces ?? with ?? when in Astral Fire III.".Loc(Fire3.ActionName(), Fire.ActionName()), 1);
                    break;
            }
        }

        #region Variables

        public static UserInt
            BLM_SelectedOpener = new("BLM_SelectedOpener", 0),
            BLM_Balance_Content = new("BLM_Balance_Content", 1),
            BLM_ST_LeyLinesCharges = new("BLM_ST_LeyLinesCharges", 1),
            BLM_ST_ThunderOption = new("BLM_ST_ThunderOption", 10),
            BLM_ST_Thunder_SubOption = new("BLM_ST_Thunder_SubOption", 0),
            BLM_ST_Triplecast_SubOption = new("BLM_ST_Triplecast_SubOption", 1),
            BLM_ST_ThunderUptime_Threshold = new("BLM_ST_ThunderUptime_Threshold", 5),
            BLM_ST_Triplecast_Movement = new("BLM_ST_Triplecast_Movement", 1),
            BLM_ST_Polyglot_Movement = new("BLM_ST_Polyglot_Movement", 1),
            BLM_ST_Polyglot_Save = new("BLM_ST_Polyglot_Save", 0),
            BLM_ST_Manaward_Threshold = new("BLM_ST_Manaward_Threshold", 40),
            BLM_AoE_Triplecast_HoldCharges = new("BLM_AoE_Triplecast_HoldCharges", 0),
            BLM_AoE_LeyLinesCharges = new("BLM_AoE_LeyLinesCharges", 1),
            BLM_AoE_ThunderHP = new("BLM_AoE_ThunderHP", 20),
            BLM_VariantCure = new("BLM_VariantCure", 50),
            BLM_B1to3 = new("BLM_B1to3", 0),
            BLM_F1to3 = new("BLM_F1to3", 0),
            BLM_ST_LeyLines_HPStop = new("BLM_ST_LeyLines_HPStop", 0),
            BLM_ST_LeyLines_HPScope = new("BLM_ST_LeyLines_HPScope", 0),
            BLM_AoE_LeyLines_HPStop = new("BLM_AoE_LeyLines_HPStop", 0),
            BLM_Burst_HoldFrom = new("BLM_Burst_HoldFrom", 40),
            BLM_Burst_BurstAt = new("BLM_Burst_BurstAt", 15);

        public static UserBool
            BLM_Burst_Participate = new("BLM_Burst_Participate", true);

        public static UserFloat
            BLM_ST_LeyLines_StillSec = new("BLM_ST_LeyLines_StillSec", 0f),
            BLM_AoE_LeyLines_StillSec = new("BLM_AoE_LeyLines_StillSec", 0f);

        public static UserBoolArray
            BLM_ST_MovementOption = new("BLM_ST_MovementOption"),
            BLM_Burst_Hold = new("BLM_Burst_Hold", BurstJobKit.DefaultMask(BlmBurstPolicy.Profile));

        public static UserIntArray
            BLM_ST_Movement_Priority = new("BLM_ST_Movement_Priority");

        #endregion
    }
}
