using Dalamud.Bindings.ImGui;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Extensions;
using WrathCombo.Window.Functions;

namespace WrathCombo.Combos.PvE;

internal partial class PCT
{
    internal static class Config
    {
        public static UserInt
            CombinedAetherhueChoices = new("CombinedAetherhueChoices"),
            PCT_ST_AdvancedMode_LucidOption = new("PCT_ST_AdvancedMode_LucidOption", 6500),
            PCT_AoE_AdvancedMode_HolyinWhiteOption = new("PCT_AoE_AdvancedMode_HolyinWhiteOption", 0),
            PCT_AoE_AdvancedMode_LucidOption = new("PCT_AoE_AdvancedMode_LucidOption", 6500),
            PCT_VariantCure = new("PCT_VariantCure"),
            PCT_ST_CreatureStop = new("PCT_ST_CreatureStop"),
            PCT_AoE_CreatureStop = new("PCT_AoE_CreatureStop"),
            PCT_ST_WeaponStop = new("PCT_ST_WeaponStop"),
            PCT_AoE_WeaponStop = new("PCT_AoE_WeaponStop"),
            PCT_ST_LandscapeStop = new("PCT_ST_LandscapeStop"),
            PCT_AoE_LandscapeStop = new("PCT_AoE_LandscapeStop"),
            PCT_Opener_Choice = new("PCT_Opener_Choice"),
            PCT_Balance_Content = new("PCT_Balance_Content", 1),
            PCT_ST_ScenicHPStop = new("PCT_ST_ScenicHPStop", 0),
            PCT_ST_ScenicHPScope = new("PCT_ST_ScenicHPScope", 0),
            PCT_AoE_ScenicHPStop = new("PCT_AoE_ScenicHPStop", 0),
            PCT_AoE_ScenicHPScope = new("PCT_AoE_ScenicHPScope", 0);

        public static UserBool
            WhiteHyperphantasiaOption = new("WhiteHyperphantasiaOption"),
            BlackHyperphantasiaOption = new("BlackHyperphantasiaOption"),
            CombinedMotifsMog = new("CombinedMotifsMog"),
            CombinedMotifsMadeen = new("CombinedMotifsMadeen"),
            CombinedMotifsWeapon = new("CombinedMotifsWeapon"),
            CombinedMotifsLandscape = new("CombinedMotifsLandscape");


        private static void DrawScenicHpStop(UserInt stop, UserInt scope, bool singleTarget)
        {
            UserConfig.DrawSliderInt(0, 50, stop,
                $"目標血量低於此值（%）就不放{ScenicMuse.ActionName()}（0＝不檢查）");
            if (singleTarget)
                ImGui.TextDisabled("100 級開著「爆發階段」時由爆發階段決定，不套用此門檻。");
            ImGui.Indent();
            UserConfig.DrawHorizontalRadioButton(scope, "只對非首領", "首領戰照常放，只在雜兵戰檢查血量。", 0);
            UserConfig.DrawHorizontalRadioButton(scope, "所有敵人", "首領戰也檢查血量。", 1);
            ImGui.Unindent();
        }

        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                case CustomComboPreset.PCT_ST_Advanced_Openers:
                    ImGui.Indent();
                    UserConfig.DrawHorizontalRadioButton(PCT_Opener_Choice, $"2nd GCD {StarryMuse.ActionName()}", "", 0);
                    UserConfig.DrawHorizontalRadioButton(PCT_Opener_Choice, $"3rd GCD {StarryMuse.ActionName()}", "", 1);

                    ImGui.NewLine();
                    UserConfig.DrawBossOnlyChoice(PCT_Balance_Content);
                    ImGui.Unindent();
                    break;
                case CustomComboPreset.CombinedAetherhues:
                    UserConfig.DrawRadioButton(CombinedAetherhueChoices, "Both Single Target & AoE",
                        $"Replaces both {FireInRed.ActionName()} & {FireIIinRed.ActionName()}", 0);

                    UserConfig.DrawRadioButton(CombinedAetherhueChoices, "Single Target Only",
                        $"Replace only {FireInRed.ActionName()}", 1);

                    UserConfig.DrawRadioButton(CombinedAetherhueChoices, "AoE Only",
                        $"Replace only {FireIIinRed.ActionName()}", 2);

                    break;

                case CustomComboPreset.CombinedMotifs:
                    UserConfig.DrawAdditionalBoolChoice(CombinedMotifsMog, $"{MogoftheAges.ActionName()} Feature",
                        $"Add {MogoftheAges.ActionName()} when fully drawn and off cooldown.");

                    UserConfig.DrawAdditionalBoolChoice(CombinedMotifsMadeen,
                        $"{RetributionoftheMadeen.ActionName()} Feature",
                        $"Add {RetributionoftheMadeen.ActionName()} when fully drawn and off cooldown.");

                    UserConfig.DrawAdditionalBoolChoice(CombinedMotifsWeapon, $"{HammerStamp.ActionName()} Feature",
                        $"Add {HammerStamp.ActionName()} when under the effect of {Buffs.HammerTime.StatusName()}.");

                    UserConfig.DrawAdditionalBoolChoice(CombinedMotifsLandscape, $"{StarPrism.ActionName()} Feature",
                        $"Add {StarPrism.ActionName()} when under the effect of {Buffs.Starstruck.StatusName()}.");
                    break;

                case CustomComboPreset.PCT_ST_AdvancedMode_LucidDreaming:
                    UserConfig.DrawSliderInt(0, 10000, PCT_ST_AdvancedMode_LucidOption,
                        "Add Lucid Dreaming when below this MP", sliderIncrement: SliderIncrements.Hundreds);

                    break;

                case CustomComboPreset.PCT_AoE_AdvancedMode_HolyinWhite:
                    UserConfig.DrawSliderInt(0, 5, PCT_AoE_AdvancedMode_HolyinWhiteOption,
                        "How many charges to keep ready? (0 = Use all)");

                    break;

                case CustomComboPreset.PCT_AoE_AdvancedMode_LucidDreaming:
                    UserConfig.DrawSliderInt(0, 10000, PCT_AoE_AdvancedMode_LucidOption,
                        "Add Lucid Dreaming when below this MP", sliderIncrement: SliderIncrements.Hundreds);

                    break;

                case CustomComboPreset.PCT_ST_AdvancedMode_LandscapeMotif:
                    UserConfig.DrawSliderInt(0, 10, PCT_ST_LandscapeStop, "Health % to stop Drawing Motif");

                    break;

                case CustomComboPreset.PCT_ST_AdvancedMode_CreatureMotif:
                    UserConfig.DrawSliderInt(0, 10, PCT_ST_CreatureStop, "Health % to stop Drawing Motif");

                    break;

                case CustomComboPreset.PCT_ST_AdvancedMode_WeaponMotif:
                    UserConfig.DrawSliderInt(0, 10, PCT_ST_WeaponStop, "Health % to stop Drawing Motif");

                    break;

                case CustomComboPreset.PCT_AoE_AdvancedMode_LandscapeMotif:
                    UserConfig.DrawSliderInt(0, 10, PCT_AoE_LandscapeStop, "Health % to stop Drawing Motif");

                    break;

                case CustomComboPreset.PCT_AoE_AdvancedMode_CreatureMotif:
                    UserConfig.DrawSliderInt(0, 10, PCT_AoE_CreatureStop, "Health % to stop Drawing Motif");

                    break;

                case CustomComboPreset.PCT_AoE_AdvancedMode_WeaponMotif:
                    UserConfig.DrawSliderInt(0, 10, PCT_AoE_WeaponStop, "Health % to stop Drawing Motif");

                    break;

                case CustomComboPreset.PCT_ST_AdvancedMode_ScenicMuse:
                    DrawScenicHpStop(PCT_ST_ScenicHPStop, PCT_ST_ScenicHPScope, true);

                    break;

                case CustomComboPreset.PCT_AoE_AdvancedMode_ScenicMuse:
                    DrawScenicHpStop(PCT_AoE_ScenicHPStop, PCT_AoE_ScenicHPScope, false);

                    break;

                case CustomComboPreset.PCT_Variant_Cure:
                    UserConfig.DrawSliderInt(1, 100, PCT_VariantCure, "HP% to be at or under", 200);

                    break;
                
            }
        }
    }
}
