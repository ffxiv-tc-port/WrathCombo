using Dalamud.Bindings.ImGui;
using ECommons.LanguageHelpers;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Window.Functions;
using WrathCombo.Extensions;
using static WrathCombo.Window.Functions.UserConfig;
namespace WrathCombo.Combos.PvE;

internal partial class DRG
{
    internal static class Config
    {
        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                case CustomComboPreset.DRG_ST_AdvancedMode:
                    DrawBurstOptions();
                    break;

                case CustomComboPreset.DRG_AOE_AdvancedMode:
                    DrawAdditionalBoolChoice(DRG_AoE_LowLevelST, "40 級前改走單體循環",
                        $"{DoomSpike.ActionName()}（40 級）學會前範圍沒有範圍技：整段改走簡易模式的單體循環（連擊、增益、{LifeSurge.ActionName()}、跳躍、{PiercingTalon.ActionName()}）。\n" +
                        $"爆發控制照進階的勾選。關掉＝照舊，40 級前範圍只打開膛槍那一段與增益。");
                    break;

                case CustomComboPreset.DRG_ST_Opener:
                    DrawHorizontalRadioButton(DRG_SelectedOpener,
                        "Standard opener", "Uses Standard opener",
                        0);

                    DrawHorizontalRadioButton(DRG_SelectedOpener,
                        "?? opener".Loc(PiercingTalon.ActionName()), "Uses ?? opener".Loc(PiercingTalon.ActionName()),
                        1);

                    ImGui.NewLine();
                    DrawBossOnlyChoice(DRG_Balance_Content);
                    break;

                case CustomComboPreset.DRG_ST_Litany:
                    DrawHorizontalRadioButton(DRG_ST_Litany_SubOption,
                        "All content", $"Uses {BattleLitany.ActionName()} regardless of content.", 0);

                    DrawHorizontalRadioButton(DRG_ST_Litany_SubOption,
                        "Boss encounters Only", $"Only uses {BattleLitany.ActionName()} when in Boss encounters.", 1);
                    break;

                case CustomComboPreset.DRG_ST_Lance:

                    DrawHorizontalRadioButton(DRG_ST_Lance_SubOption,
                        "All content", $"Uses {LanceCharge.ActionName()} regardless of content.", 0);

                    DrawHorizontalRadioButton(DRG_ST_Lance_SubOption,
                        "Boss encounters Only", $"Only uses {LanceCharge.ActionName()} when in Boss encounters.", 1);
                    break;

                case CustomComboPreset.DRG_ST_HighJump:
                    DrawHorizontalMultiChoice(DRG_ST_Jump_Options,
                        "No movement", "Only uses ?? when not moving.".Loc(Jump.ActionName()), 2, 0);

                    DrawHorizontalMultiChoice(DRG_ST_Jump_Options,
                        "In Melee range", "Only uses ?? when in melee range.".Loc(Jump.ActionName()), 2, 1);
                    break;

                case CustomComboPreset.DRG_ST_Mirage:
                    DrawAdditionalBoolChoice(DRG_ST_DoubleMirage,
                        "Burst Mirage Dive During LotD", "Adds Mirage Dive to the rotation when under Life of the Dragon.");
                    break;

                case CustomComboPreset.DRG_ST_DragonfireDive:
                    DrawHorizontalMultiChoice(DRG_ST_DragonfireDive_Options,
                        "No movement", "Only uses ?? when not moving.".Loc(DragonfireDive.ActionName()), 2, 0);

                    DrawHorizontalMultiChoice(DRG_ST_DragonfireDive_Options,
                        "In Melee range", "Only uses ?? when in melee range.".Loc(DragonfireDive.ActionName()), 2, 1);
                    break;

                case CustomComboPreset.DRG_ST_Stardiver:
                    DrawHorizontalMultiChoice(DRG_ST_Stardiver_Options,
                        "No movement", "Only uses ?? when not moving.".Loc(Stardiver.ActionName()), 2, 0);

                    DrawHorizontalMultiChoice(DRG_ST_Stardiver_Options,
                        "In Melee range", "Only uses ?? when in melee range.".Loc(Stardiver.ActionName()), 2, 1);
                    break;

                case CustomComboPreset.DRG_ST_ComboHeals:
                    DrawSliderInt(0, 100, DRG_ST_SecondWind_Threshold,
                        $"{Role.SecondWind.ActionName()} HP percentage threshold");

                    DrawSliderInt(0, 100, DRG_ST_Bloodbath_Threshold,
                        $"{Role.Bloodbath.ActionName()} HP percentage threshold");
                    break;

                case CustomComboPreset.DRG_AoE_Litany:
                    DrawSliderInt(0, 100, DRG_AoE_LitanyHP,
                        "Stop Using ?? When Target HP% is at or Below (Set to 0 to Disable This Check)".Loc(BattleLitany.ActionName()));
                    break;

                case CustomComboPreset.DRG_AoE_Lance:
                    DrawSliderInt(0, 100, DRG_AoE_LanceChargeHP,
                        "Stop Using ?? When Target HP% is at or Below (Set to 0 to Disable This Check)".Loc(LanceCharge.ActionName()));
                    break;

                case CustomComboPreset.DRG_AoE_HighJump:
                    DrawHorizontalMultiChoice(DRG_AoE_Jump_Options,
                        "No movement", "Only uses ?? when not moving.".Loc(Jump.ActionName()), 2, 0);

                    DrawHorizontalMultiChoice(DRG_AoE_Jump_Options,
                        "In Melee range", "Only uses ?? when in melee range.".Loc(Jump.ActionName()), 2, 1);
                    break;

                case CustomComboPreset.DRG_AoE_DragonfireDive:
                    DrawHorizontalMultiChoice(DRG_AoE_DragonfireDive_Options,
                        "No movement", "Only uses ?? when not moving.".Loc(DragonfireDive.ActionName()), 2, 0);

                    DrawHorizontalMultiChoice(DRG_AoE_DragonfireDive_Options,
                        "In Melee range", "Only uses ?? when in melee range.".Loc(DragonfireDive.ActionName()), 2, 1);
                    break;

                case CustomComboPreset.DRG_AoE_Stardiver:
                    DrawHorizontalMultiChoice(DRG_AoE_Stardiver_Options,
                        "No movement", "Only uses ?? when not moving.".Loc(Stardiver.ActionName()), 2, 0);

                    DrawHorizontalMultiChoice(DRG_AoE_Stardiver_Options,
                        "In Melee range", "Only uses ?? when in melee range.".Loc(Stardiver.ActionName()), 2, 1);
                    break;

                case CustomComboPreset.DRG_AoE_ComboHeals:
                    DrawSliderInt(0, 100, DRG_AoE_SecondWind_Threshold,
                        $"{Role.SecondWind.ActionName()} HP percentage threshold");

                    DrawSliderInt(0, 100, DRG_AoE_Bloodbath_Threshold,
                        $"{Role.Bloodbath.ActionName()} HP percentage threshold");
                    break;

                case CustomComboPreset.DRG_Variant_Cure:
                    DrawSliderInt(1, 100, DRG_Variant_Cure,
                        "HP% to be at or under", 200);
                    break;
            }
        }

        private static void DrawBurstOptions() =>
            BurstJobSettingsUi.Draw(DRG_Burst_Participate, DRG_Burst_HoldFrom, DRG_Burst_BurstAt, DRG_Burst_Hold,
                DrgBurstPolicy.Profile.Slots.Length,
                [
                    new((int)DrgBurstPolicy.Slot.LanceCharge, LanceCharge.ActionName(),
                        "整段扣住，爆發時立刻放；爆發時也不管「只在首領戰」與目標血量門檻。"),
                    new((int)DrgBurstPolicy.Slot.BattleLitany, BattleLitany.ActionName(),
                        "整段扣住，爆發時立刻放；爆發時也不管「只在首領戰」與目標血量門檻。"),
                    new((int)DrgBurstPolicy.Slot.LifeSurge, LifeSurge.ActionName(),
                        "只扣最後一次：88 級前只有 1 次＝整段扣住，88 級起滿 2 次照放一次。\n" +
                        "爆發時不等猛槍／戰鬥連禱，招式位置的條件照舊。"),
                    new((int)DrgBurstPolicy.Slot.Geirskogul, Geirskogul.ActionName(),
                        "整段扣住（紅蓮龍血跟著留到爆發）。扣住期間龍炎衝不再等紅蓮龍血。\n" +
                        "紅蓮龍血期間的技能（死者之岸、墜星衝等）與各種預備永不保留。"),
                    new((int)DrgBurstPolicy.Slot.DragonfireDive, DragonfireDive.ActionName(),
                        "整段扣住，爆發時不等紅蓮龍血；位移安全判斷照舊。"),
                    new((int)DrgBurstPolicy.Slot.Jump, $"{Jump.ActionName()}／{HighJump.ActionName()}",
                        "預設不扣：30 秒冷卻，扣了只多 1 發。勾了也照舊判位移安全，幻象衝預備永不保留。"),
                ],
                "龍騎士：死者宮殿 51 層以上同步 60 級，這六項都已學會（紅蓮龍血 70 級起才有，60 級武神槍給的是蒼天龍血）。\n" +
                "連擊、龍槍與櫻花怒放維持照一般循環；簡易模式照各項預設勾選。");

        #region Variables

        public static UserInt
            DRG_SelectedOpener = new("DRG_SelectedOpener", 0),
            DRG_Balance_Content = new("DRG_Balance_Content", 1),
            DRG_ST_Litany_SubOption = new("DRG_ST_Litany_SubOption", 1),
            DRG_ST_Lance_SubOption = new("DRG_ST_Lance_SubOption", 1),
            DRG_ST_SecondWind_Threshold = new("DRG_STSecondWindThreshold", 40),
            DRG_ST_Bloodbath_Threshold = new("DRG_STBloodbathThreshold", 30),
            DRG_AoE_LitanyHP = new("DRG_AoE_LitanyHP", 20),
            DRG_AoE_LanceChargeHP = new("DRG_AoE_LanceChargeHP", 20),
            DRG_AoE_SecondWind_Threshold = new("DRG_AoE_SecondWindThreshold", 40),
            DRG_AoE_Bloodbath_Threshold = new("DRG_AoE_BloodbathThreshold", 30),
            DRG_Variant_Cure = new("DRG_Variant_Cure", 50),
            DRG_Burst_HoldFrom = new("DRG_Burst_HoldFrom", 40),
            DRG_Burst_BurstAt = new("DRG_Burst_BurstAt", 15);

        public static UserBool
            DRG_ST_DoubleMirage = new("DRG_ST_DoubleMirage"),
            DRG_AoE_LowLevelST = new("DRG_AoE_LowLevelST", true),
            DRG_Burst_Participate = new("DRG_Burst_Participate", true);

        public static UserBoolArray
            DRG_ST_Jump_Options = new("DRG_ST_Jump_Options"),
            DRG_ST_DragonfireDive_Options = new("DRG_ST_DragonfireDive_Options"),
            DRG_ST_Stardiver_Options = new("DRG_ST_Stardiver_Options"),
            DRG_AoE_Jump_Options = new("DRG_AoE_Jump_Options"),
            DRG_AoE_DragonfireDive_Options = new("DRG_AoE_DragonfireDive_Options"),
            DRG_AoE_Stardiver_Options = new("DRG_AoE_Stardiver_Options"),
            DRG_Burst_Hold = new("DRG_Burst_Hold", BurstJobKit.DefaultMask(DrgBurstPolicy.Profile));

        #endregion
    }
}
