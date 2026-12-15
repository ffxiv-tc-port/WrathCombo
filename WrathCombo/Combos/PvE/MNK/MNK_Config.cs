using Dalamud.Bindings.ImGui;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Window.Functions;
using WrathCombo.Extensions;
using static WrathCombo.Window.Functions.UserConfig;
namespace WrathCombo.Combos.PvE;

internal partial class MNK
{
    internal static class Config
    {
        #region Variables

        public static UserInt
            MNK_SelectedOpener = new("MNK_SelectedOpener", 0),
            MNK_Balance_Content = new("MNK_Balance_Content", 1),
            MNK_ST_Brotherhood_SubOption = new("MNK_ST_Brotherhood_SubOption", 1),
            MNK_ST_RiddleOfFire_SubOption = new("MNK_ST_RiddleOfFire_SubOption", 1),
            MNK_ST_RiddleOfWind_SubOption = new("MNK_ST_RiddleOfWind_SubOption", 1),
            MNK_ST_SecondWind_Threshold = new("MNK_ST_SecondWindThreshold", 40),
            MNK_ST_Bloodbath_Threshold = new("MNK_ST_BloodbathThreshold", 30),
            MNK_AoE_Brotherhood_HP = new("MNK_AoE_Brotherhood_HP", 20),
            MNK_AoE_RiddleOfWind_HP = new("MNK_AoE_RiddleOfWind_HP", 20),
            MNK_AoE_RiddleOfFire_HP = new("MNK_AoE_RiddleOfFire_HP", 20),
            MNK_AoE_SecondWind_Threshold = new("MNK_AoE_SecondWindThreshold", 40),
            MNK_AoE_Bloodbath_Threshold = new("MNK_AoE_BloodbathThreshold", 30),
            MNK_VariantCure = new("MNK_Variant_Cure", 50),
            MNK_Burst_HoldFrom = new("MNK_Burst_HoldFrom", 40),
            MNK_Burst_BurstAt = new("MNK_Burst_BurstAt", 15);

        public static UserBool
            MNK_Burst_Participate = new("MNK_Burst_Participate", true);

        public static UserBoolArray
            MNK_Burst_Hold = new("MNK_Burst_Hold", BurstJobKit.DefaultMask(MnkBurstPolicy.Profile));

        #endregion
        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                case CustomComboPreset.MNK_ST_AdvancedMode:
                    DrawBurstOptions();
                    break;

                case CustomComboPreset.MNK_ST_ComboHeals:
                    DrawSliderInt(0, 100, MNK_ST_SecondWind_Threshold,
                        $"{Role.SecondWind.ActionName()} HP percentage threshold");

                    DrawSliderInt(0, 100, MNK_ST_Bloodbath_Threshold,
                        $"{Role.Bloodbath.ActionName()} HP percentage threshold");
                    break;

                case CustomComboPreset.MNK_AoE_ComboHeals:
                    DrawSliderInt(0, 100, MNK_AoE_SecondWind_Threshold,
                        $"{Role.SecondWind.ActionName()} HP percentage threshold");

                    DrawSliderInt(0, 100, MNK_AoE_Bloodbath_Threshold,
                        $"{Role.Bloodbath.ActionName()} HP percentage threshold");
                    break;

                case CustomComboPreset.MNK_STUseBrotherhood:
                    DrawHorizontalRadioButton(MNK_ST_Brotherhood_SubOption,
                        "All content", $"Uses {Brotherhood.ActionName()} regardless of content.", 0);

                    DrawHorizontalRadioButton(MNK_ST_Brotherhood_SubOption,
                        "Boss encounters Only", $"Only uses {Brotherhood.ActionName()} when in Boss encounters.", 1);
                    break;

                case CustomComboPreset.MNK_STUseROF:
                    DrawHorizontalRadioButton(MNK_ST_RiddleOfFire_SubOption,
                        "All content", $"Uses {RiddleOfFire.ActionName()}  regardless of content.", 0);

                    DrawHorizontalRadioButton(MNK_ST_RiddleOfFire_SubOption,
                        "Boss encounters Only", $"Only uses {RiddleOfFire.ActionName()}  when in Boss encounters.", 1);
                    break;

                case CustomComboPreset.MNK_STUseROW:
                    DrawHorizontalRadioButton(MNK_ST_RiddleOfWind_SubOption,
                        "All content", $"Uses {RiddleOfWind.ActionName()}  regardless of content.", 0);

                    DrawHorizontalRadioButton(MNK_ST_RiddleOfWind_SubOption,
                        "Boss encounters Only", $"Only uses {RiddleOfWind.ActionName()} when in Boss encounters.", 1);
                    break;

                case CustomComboPreset.MNK_AoEUseBrotherhood:
                    DrawSliderInt(0, 100, MNK_AoE_Brotherhood_HP,
                        $"Stop Using {Brotherhood.ActionName()} When Target HP% is at or Below (Set to 0 to Disable This Check)");
                    break;

                case CustomComboPreset.MNK_AoEUseROF:
                    DrawSliderInt(0, 100, MNK_AoE_RiddleOfFire_HP,
                        $"Stop Using {RiddleOfFire.ActionName()} When Target HP% is at or Below (Set to 0 to Disable This Check)");
                    break;

                case CustomComboPreset.MNK_AoEUseROW:
                    DrawSliderInt(0, 100, MNK_AoE_RiddleOfWind_HP,
                        $"Stop Using {RiddleOfWind.ActionName()} When Target HP% is at or Below (Set to 0 to Disable This Check)");
                    break;

                case CustomComboPreset.MNK_STUseOpener:
                    DrawHorizontalRadioButton(MNK_SelectedOpener,
                        "Double Lunar", "Uses Lunar/Lunar opener",
                        0);

                    DrawHorizontalRadioButton(MNK_SelectedOpener,
                        "Solar Lunar", "Uses Solar/Lunar opener",
                        1);

                    ImGui.NewLine();
                    DrawBossOnlyChoice(MNK_Balance_Content);
                    break;

                case CustomComboPreset.MNK_Variant_Cure:
                    DrawSliderInt(1, 100, MNK_VariantCure,
                        "HP% to be at or under", 200);
                    break;
            }
        }

        private static void DrawBurstOptions() =>
            BurstJobSettingsUi.Draw(MNK_Burst_Participate, MNK_Burst_HoldFrom, MNK_Burst_BurstAt, MNK_Burst_Hold,
                MnkBurstPolicy.Profile.Slots.Length,
                [
                    new((int)MnkBurstPolicy.Slot.PerfectBalance, PerfectBalance.ActionName(),
                        "存到滿層：滿 2 次時照放一次，充能不停；放的時機照舊（剛打完魔猿系，不打斷身形）。\n" +
                        "紅蓮極意被扣住時不再等紅蓮窗。爆發時不等紅蓮極意／義結金蘭窗。"),
                    new((int)MnkBurstPolicy.Slot.Brotherhood, Brotherhood.ActionName(),
                        "整段扣住，爆發時立刻放；爆發時也不管「只在首領戰」與目標血量門檻。"),
                    new((int)MnkBurstPolicy.Slot.RiddleOfFire, RiddleOfFire.ActionName(),
                        "整段扣住，爆發時不等義結金蘭冷卻對齊。扣住期間疾風極意的追擊與震腳不再等紅蓮窗。"),
                    new((int)MnkBurstPolicy.Slot.RiddleOfWind, RiddleOfWind.ActionName(),
                        "預設不扣：只加快自動攻擊，扣了收益小。"),
                ],
                "武僧：60 級只有震腳可扣（紅蓮極意 68、義結金蘭 70、疾風極意 72 級），死者宮殿 51 層以上同步 60 級。\n" +
                "身形連擊、震腳中的三發、必殺技、鬥氣消耗永不保留；簡易模式照各項預設勾選。");
    }
}
