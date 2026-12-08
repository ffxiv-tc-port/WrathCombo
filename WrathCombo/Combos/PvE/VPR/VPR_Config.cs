using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Window.Functions;
using ECommons.LanguageHelpers;
using WrathCombo.Extensions;
using static WrathCombo.Window.Functions.UserConfig;
namespace WrathCombo.Combos.PvE;

internal partial class VPR
{
    internal static class Config
    {
        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                case CustomComboPreset.VPR_ST_AdvancedMode:
                    DrawBurstOptions();
                    break;

                case CustomComboPreset.VPR_ST_Opener:
                    DrawBossOnlyChoice(VPR_Balance_Content);

                    DrawAdditionalBoolChoice(VPR_Opener_ExcludeUF,
                        "Exclude ??".Loc(UncoiledFury.ActionName()), "");
                    break;

                case CustomComboPreset.VPR_ST_SerpentsIre:
                    DrawHorizontalRadioButton(VPR_ST_SerpentsIre_SubOption,
                        "All content", $"Uses {SerpentsIre.ActionName()} regardless of content.", 0);

                    DrawHorizontalRadioButton(VPR_ST_SerpentsIre_SubOption,
                        "Boss encounters Only", $"Only uses  {SerpentsIre.ActionName()} when in Boss encounters.", 1);
                    break;

                case CustomComboPreset.VPR_ST_Reawaken:
                    DrawHorizontalRadioButton(VPR_ST_ReAwaken_SubOption,
                        "All content", $"Uses {Reawaken.ActionName()} regardless of content.", 0);

                    DrawHorizontalRadioButton(VPR_ST_ReAwaken_SubOption,
                        "Boss encounters Only", $"Only uses {Reawaken.ActionName()} when in Boss encounters.", 1);

                    DrawSliderInt(0, 5, VPR_ST_ReAwaken_Threshold,
                        "Set a HP% threshold to use ?? whenever available. (Bosses Only)".Loc(Reawaken.ActionName()));

                    break;

                case CustomComboPreset.VPR_ST_UncoiledFury:
                    DrawSliderInt(0, 3, VPR_ST_UncoiledFury_HoldCharges,
                        "How many charges of ?? to keep ready? (0 = Use all) [VPR]".Loc(UncoiledFury.ActionName()));

                    DrawSliderInt(0, 5, VPR_ST_UncoiledFury_Threshold,
                        "Set a HP% Threshold to use all charges of ??.".Loc(UncoiledFury.ActionName()));
                    break;

                case CustomComboPreset.VPR_ST_RangedUptime:
                    DrawAdditionalBoolChoice(VPR_ST_RangedUptimeUncoiledFury,
                        "Include ?? [VPR]".Loc(UncoiledFury.ActionName()), "Adds Uncoiled Fury to the rotation when you are out of melee range and have Rattling Coil charges.");
                    break;

                case CustomComboPreset.VPR_ST_Vicewinder:
                    DrawAdditionalBoolChoice(VPR_TrueNortVicewinder,
                        $"{Role.TrueNorth.ActionName()} Option", "Adds True North when available.");
                    break;

                case CustomComboPreset.VPR_ST_ComboHeals:
                    DrawSliderInt(0, 100, VPR_ST_SecondWind_Threshold,
                        $"{Role.SecondWind.ActionName()} HP percentage threshold");

                    DrawSliderInt(0, 100, VPR_ST_Bloodbath_Threshold,
                        $"{Role.Bloodbath.ActionName()} HP percentage threshold");

                    break;

                case CustomComboPreset.VPR_AoE_UncoiledFury:
                    DrawSliderInt(0, 3, VPR_AoE_UncoiledFury_HoldCharges,
                        "How many charges of ?? to keep ready? (0 = Use all) [VPR]".Loc(UncoiledFury.ActionName()));

                    DrawSliderInt(0, 5, VPR_AoE_UncoiledFury_Threshold,
                        "Set a HP% Threshold to use all charges of ??.".Loc(UncoiledFury.ActionName()));

                    break;

                case CustomComboPreset.VPR_AoE_Reawaken:
                    DrawHorizontalRadioButton(VPR_AoE_Reawaken_SubOption,
                        "In range", "Adds range check for ??, so it is used only when in range.".Loc(Reawaken.ActionName()), 0);

                    DrawHorizontalRadioButton(VPR_AoE_Reawaken_SubOption,
                        "Disable range check", "Disables the range check for ??, so it will be used even without a target selected.".Loc(Reawaken.ActionName()), 1);

                    DrawSliderInt(0, 100, VPR_AoE_Reawaken_Usage,
                        $"Stop using {Reawaken.ActionName()} at Enemy HP %. Set to Zero to disable this check.");
                    break;

                case CustomComboPreset.VPR_AoE_Vicepit:
                    DrawHorizontalRadioButton(VPR_AoE_Vicepit_SubOption,
                        "In range", "Adds range check for ??, so it is used only when in range.".Loc(Vicepit.ActionName()), 0);

                    DrawHorizontalRadioButton(VPR_AoE_Vicepit_SubOption,
                        "Disable range check", "Disables the range check for ??, so it will be used even without a target selected.".Loc(Vicepit.ActionName()), 1);
                    break;

                case CustomComboPreset.VPR_AoE_VicepitCombo:
                    DrawHorizontalRadioButton(VPR_AoE_VicepitCombo_SubOption,
                        "In range", "Adds range check for ?? and ??, so it is used only when in range.".Loc(HuntersDen.ActionName(), SwiftskinsDen.ActionName()), 0);

                    DrawHorizontalRadioButton(VPR_AoE_VicepitCombo_SubOption,
                        "Disable range check", "Disables the range check for ?? and ??, so it will be used even without a target selected.".Loc(HuntersDen.ActionName(), SwiftskinsDen.ActionName()), 1);
                    break;

                case CustomComboPreset.VPR_AoE_ComboHeals:
                    DrawSliderInt(0, 100, VPR_AoE_SecondWind_Threshold,
                        $"{Role.SecondWind.ActionName()} HP percentage threshold");

                    DrawSliderInt(0, 100, VPR_AoE_Bloodbath_Threshold,
                        $"{Role.Bloodbath.ActionName()} HP percentage threshold");

                    break;

                case CustomComboPreset.VPR_ReawakenLegacy:
                    DrawRadioButton(VPR_ReawakenLegacyButton,
                        $"Replaces {Reawaken.ActionName()}", $"Replaces {Reawaken.ActionName()} with Full Generation - Legacy combo.", 0);

                    DrawRadioButton(VPR_ReawakenLegacyButton,
                        $"Replaces {ReavingFangs.ActionName()}", "Replaces ?? with Full Generation - Legacy combo.".Loc(ReavingFangs.ActionName()), 1);

                    break;

                case CustomComboPreset.VPR_Variant_Cure:
                    DrawSliderInt(1, 100, VPR_VariantCure,
                        "HP% to be at or under", 200);

                    break;
            }
        }

        private static void DrawBurstOptions() =>
            BurstJobSettingsUi.Draw(VPR_Burst_Participate, VPR_Burst_HoldFrom, VPR_Burst_BurstAt, VPR_Burst_Hold,
                VprBurstPolicy.Profile.Slots.Length,
                [
                    new((int)VprBurstPolicy.Slot.SerpentsIre, SerpentsIre.ActionName(),
                        "整段扣住，爆發時立刻放；爆發時也不管「只在首領戰」設定。"),
                    new((int)VprBurstPolicy.Slot.Reawaken, Reawaken.ActionName(),
                        "靈力值留到爆發；靈力值 ≥ 90（下一個參之牙會溢出）或祖靈降臨預備剩 8 秒內照放。\n" +
                        "爆發時靈力值夠就開，不等 1 分鐘／2 分鐘的對齊窗；連擊、狀態快到期的前置照舊。"),
                    new((int)VprBurstPolicy.Slot.UncoiledFury, UncoiledFury.ActionName(),
                        "飛蛇之魂存到上限，滿了照放；離開近戰時也只在滿層才放，平常改用飛蛇之牙。爆發時不留保留層數。"),
                    new((int)VprBurstPolicy.Slot.Vicewinder, Vicewinder.ActionName(),
                        "只扣最後一次：滿 2 次時照放一次，充能不會停。爆發時不等蛇靈氣。"),
                    new((int)VprBurstPolicy.Slot.Vicepit, Vicepit.ActionName(),
                        "範圍循環，規則同上（與壹之蛇共用次數）。"),
                ],
                "毒蛇：65 級前這些技能都還沒學會，保留期間照一般循環打、什麼都不扣。\n" +
                "死者宮殿 51 層以上同步 60 級，所以在 180 層這一列不會改變出招；簡易模式照各項預設勾選。");

        #region Variables

        public static UserInt
            VPR_Balance_Content = new("VPR_Balance_Content", 1),
            VPR_ST_SerpentsIre_SubOption = new("VPR_ST_SerpentsIre_SubOption", 1),
            VPR_ST_UncoiledFury_HoldCharges = new("VPR_ST_UncoiledFury_HoldCharges", 1),
            VPR_ST_UncoiledFury_Threshold = new("VPR_ST_UncoiledFury_Threshold", 1),
            VPR_ST_ReAwaken_SubOption = new("VPR_ST_ReAwaken_SubOption", 0),
            VPR_ST_ReAwaken_Threshold = new("VPR_ST_ReAwaken_Threshold", 1),
            VPR_ST_SecondWind_Threshold = new("VPR_ST_SecondWindThreshold", 40),
            VPR_ST_Bloodbath_Threshold = new("VPR_ST_BloodbathThreshold", 30),
            VPR_AoE_UncoiledFury_Threshold = new("VPR_AoE_UncoiledFury_Threshold", 1),
            VPR_AoE_UncoiledFury_HoldCharges = new("VPR_AoE_UncoiledFury_HoldCharges", 0),
            VPR_AoE_Vicepit_SubOption = new("VPR_AoE_Vicepit_SubOption", 0),
            VPR_AoE_VicepitCombo_SubOption = new("VPR_AoE_VicepitCombo_SubOption", 0),
            VPR_AoE_Reawaken_Usage = new("VPR_AoE_Reawaken_Usage", 20),
            VPR_AoE_Reawaken_SubOption = new("VPR_AoE_Reawaken_SubOption", 0),
            VPR_AoE_SecondWind_Threshold = new("VPR_AoE_SecondWindThreshold", 40),
            VPR_AoE_Bloodbath_Threshold = new("VPR_AoE_BloodbathThreshold", 30),
            VPR_ReawakenLegacyButton = new("VPR_ReawakenLegacyButton", 0),
            VPR_VariantCure = new("VPR_VariantCure", 50),
            VPR_Burst_HoldFrom = new("VPR_Burst_HoldFrom", 40),
            VPR_Burst_BurstAt = new("VPR_Burst_BurstAt", 15);

        public static UserBool
            VPR_Opener_ExcludeUF = new("VPR_Opener_ExcludeUF"),
            VPR_ST_RangedUptimeUncoiledFury = new("VPR_ST_RangedUptimeUncoiledFury"),
            VPR_TrueNortVicewinder = new("VPR_TrueNortVicewinder"),
            VPR_Burst_Participate = new("VPR_Burst_Participate", true);

        public static UserBoolArray
            VPR_Burst_Hold = new("VPR_Burst_Hold", BurstJobKit.DefaultMask(VprBurstPolicy.Profile));

        #endregion
    }
}
