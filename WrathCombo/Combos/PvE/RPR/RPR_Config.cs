using Dalamud.Bindings.ImGui;
using ECommons.LanguageHelpers;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using WrathCombo.Window.Functions;
using static WrathCombo.Window.Functions.UserConfig;
namespace WrathCombo.Combos.PvE;

internal partial class RPR
{
    internal static class Config
    {
        private static void DrawBurstOptions() =>
            BurstJobSettingsUi.Draw(RPR_Burst_Participate, RPR_Burst_HoldFrom, RPR_Burst_BurstAt, RPR_Burst_Hold,
                RprBurstPolicy.Profile.Slots.Length,
                [
                    new((int)RprBurstPolicy.Slot.ArcaneCircle, ArcaneCircle.ActionName(),
                        "整段扣住；扣住期間夜遊魂衣、死亡之影、祭牲不再等它。爆發時不管「只在首領戰」設定、不等死亡之影。"),
                    new((int)RprBurstPolicy.Slot.Gluttony, Gluttony.ActionName(),
                        "整段扣住；扣住期間不為它留靈魂、不為它交真北（靈魂由下面兩項管）。"),
                    new((int)RprBurstPolicy.Slot.Enshroud, Enshroud.ActionName(),
                        "魂衣存起來；魂衣 ≥ 90 或夜遊魂衣預備剩 10 秒內照放。爆發時魂衣夠就開，不等神秘環的對齊。夜遊魂衣裡的連段永不扣。"),
                    new((int)RprBurstPolicy.Slot.BloodStalk, BloodStalk.ActionName(),
                        "靈魂存起來；靈魂 ≥ 90，或靈魂 > 50 擋住了快溢出的靈魂切片時照放。範圍循環 55 級前改放這一發也照這一項。"),
                    new((int)RprBurstPolicy.Slot.GrimSwathe, GrimSwathe.ActionName(), "範圍循環，規則同上。"),
                    new((int)RprBurstPolicy.Slot.SoulSlice, SoulSlice.ActionName(),
                        "只扣最後一次：78 級起滿 2 次照放一次；78 級前只有 1 次時不扣（扣了靈魂會停止累積）。"),
                    new((int)RprBurstPolicy.Slot.SoulScythe, SoulScythe.ActionName(), "範圍循環，規則同上（與靈魂切片共用次數）。"),
                    new((int)RprBurstPolicy.Slot.HarvestMoon, HarvestMoon.ActionName(),
                        "離開近戰時平常改打勾刃，收穫月留到爆發（播魂種不會過期）。"),
                ],
                "奪魂者：連擊、死亡之影、絞決／縊殺／斷首、夜遊魂衣內的連段照常；大豐收跟著神秘環走、不扣。\n" +
                "死者宮殿 51 層以上是 60 級：能扣的只有隱匿揮割（靈魂），其餘技能還沒學會。簡易模式照各項預設勾選。");

        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                case CustomComboPreset.RPR_ST_Opener:

                    if (DrawHorizontalRadioButton(RPR_Opener_StartChoice,
                        "Normal Opener", "Starts opener with ??".Loc(Harpe.ActionName()), 0))
                    {
                        if (!CustomComboFunctions.InCombat())
                            Opener().OpenerStep = 1;
                    }

                    DrawHorizontalRadioButton(RPR_Opener_StartChoice,
                        "Early Opener", "Starts opener with ?? instead, skipping ??".Loc(ShadowOfDeath.ActionName(), Harpe.ActionName()), 1);

                    ImGui.Spacing();

                    DrawBossOnlyChoice(RPR_Balance_Content);
                    break;

                case CustomComboPreset.RPR_ST_ArcaneCircle:
                    DrawHorizontalRadioButton(RPR_ST_ArcaneCircle_SubOption,
                        "All content", $"Uses {ArcaneCircle.ActionName()} regardless of content.", 0);

                    DrawHorizontalRadioButton(RPR_ST_ArcaneCircle_SubOption,
                        "Boss encounters Only", $"Only uses {ArcaneCircle.ActionName()} when in Boss encounters.", 1);
                    break;

                case CustomComboPreset.RPR_ST_AdvancedMode:
                    DrawHorizontalRadioButton(RPR_Positional, "Rear First",
                        $"First positional: {Gallows.ActionName()}.", 0);

                    DrawHorizontalRadioButton(RPR_Positional, "Flank First",
                        $"First positional: {Gibbet.ActionName()}.", 1);

                    DrawBurstOptions();
                    break;

                case CustomComboPreset.RPR_ST_SoD:
                    DrawSliderInt(0, 10, RPR_SoDRefreshRange,
                        "Seconds remaining before refreshing ??.\nRecommended is 6.".Loc(ShadowOfDeath.ActionName()));

                    DrawSliderInt(0, 100, RPR_SoDThreshold,
                        "Set a HP% Threshold for when ?? will not be automatically applied to the target.".Loc(ShadowOfDeath.ActionName()));
                    break;

                case CustomComboPreset.RPR_ST_TrueNorthDynamic:
                    DrawAdditionalBoolChoice(RPR_ST_TrueNorthDynamic_HoldCharge,
                        "Hold True North for Gluttony Option", "Will hold the last charge of True North for use with Gluttony, even when out of position for Gibbet/Gallows.");
                    break;

                case CustomComboPreset.RPR_ST_RangedFiller:
                    DrawAdditionalBoolChoice(RPR_ST_RangedFillerHarvestMoon,
                        "Add Harvest Moon", "Adds Harvest Moon if available, when outside of melee range. Will not override Communio.");
                    break;

                case CustomComboPreset.RPR_AoE_WoD:
                    DrawSliderInt(0, 100, RPR_WoDThreshold,
                        "Set a HP% Threshold for when ?? will not be automatically applied to the target.".Loc(WhorlOfDeath.ActionName()));
                    break;

                case CustomComboPreset.RPR_ST_ComboHeals:
                    DrawSliderInt(0, 100, RPR_STSecondWindThreshold,
                        $"{Role.SecondWind.ActionName()} HP percentage threshold");

                    DrawSliderInt(0, 100, RPR_STBloodbathThreshold,
                        $"{Role.Bloodbath.ActionName()} HP percentage threshold");
                    break;

                case CustomComboPreset.RPR_AoE_ComboHeals:
                    DrawSliderInt(0, 100, RPR_AoESecondWindThreshold,
                        $"{Role.SecondWind.ActionName()} HP percentage threshold");

                    DrawSliderInt(0, 100, RPR_AoEBloodbathThreshold,
                        $"{Role.Bloodbath.ActionName()} HP percentage threshold");
                    break;

                case CustomComboPreset.RPR_Soulsow:
                    DrawHorizontalMultiChoice(RPR_SoulsowOptions,
                        $"{Harpe.ActionName()}", $"Adds {Soulsow.ActionName()} to {Harpe.ActionName()}.",
                        5, 0);

                    DrawHorizontalMultiChoice(RPR_SoulsowOptions,
                        $"{Slice.ActionName()}", $"Adds {Soulsow.ActionName()} to {Slice.ActionName()}.",
                        5, 1);

                    DrawHorizontalMultiChoice(RPR_SoulsowOptions,
                        $"{SpinningScythe.ActionName()}", $"Adds {Soulsow.ActionName()} to {SpinningScythe.ActionName()}", 5, 2);

                    DrawHorizontalMultiChoice(RPR_SoulsowOptions,
                        $"{ShadowOfDeath.ActionName()}", $"Adds {Soulsow.ActionName()} to {ShadowOfDeath.ActionName()}.", 5, 3);

                    DrawHorizontalMultiChoice(RPR_SoulsowOptions,
                        $"{BloodStalk.ActionName()}", $"Adds {Soulsow.ActionName()} to {BloodStalk.ActionName()}.", 5, 4);
                    break;

                case CustomComboPreset.RPR_Variant_Cure:
                    DrawSliderInt(1, 100, RPR_VariantCure,
                        "HP% to be at or under", 200);
                    break;
            }
        }

        #region Variables

        public static UserInt
            RPR_Positional = new("RPR_Positional", 0),
            RPR_Opener_StartChoice = new("RPR_Opener_StartChoice", 0),
            RPR_Balance_Content = new("RPR_Balance_Content", 1),
            RPR_SoDRefreshRange = new("RPR_SoDRefreshRange", 6),
            RPR_SoDThreshold = new("RPR_SoDThreshold", 0),
            RPR_ST_ArcaneCircle_SubOption = new("RPR_ST_ArcaneCircle_SubOption", 1),
            RPR_STSecondWindThreshold = new("RPR_STSecondWindThreshold", 40),
            RPR_STBloodbathThreshold = new("RPR_STBloodbathThreshold", 30),
            RPR_WoDThreshold = new("RPR_WoDThreshold", 20),
            RPR_AoESecondWindThreshold = new("RPR_AoESecondWindThreshold", 40),
            RPR_AoEBloodbathThreshold = new("RPR_AoEBloodbathThreshold", 30),
            RPR_VariantCure = new("RPRVariantCure", 50),
            RPR_Burst_HoldFrom = new("RPR_Burst_HoldFrom", 40),
            RPR_Burst_BurstAt = new("RPR_Burst_BurstAt", 15);

        public static UserBool
            RPR_ST_TrueNorthDynamic_HoldCharge = new("RPR_ST_TrueNorthDynamic_HoldCharge"),
            RPR_ST_RangedFillerHarvestMoon = new("RPR_ST_RangedFillerHarvestMoon"),
            RPR_Burst_Participate = new("RPR_Burst_Participate", true);

        public static UserBoolArray
            RPR_SoulsowOptions = new("RPR_SoulsowOptions"),
            RPR_Burst_Hold = new("RPR_Burst_Hold", BurstJobKit.DefaultMask(RprBurstPolicy.Profile));

        #endregion
    }
}
