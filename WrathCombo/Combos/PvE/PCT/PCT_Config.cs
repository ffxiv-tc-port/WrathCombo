using Dalamud.Bindings.ImGui;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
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
            PCT_AoE_ScenicHPScope = new("PCT_AoE_ScenicHPScope", 0),
            PCT_Burst_HoldFrom = new("PCT_Burst_HoldFrom", 40),
            PCT_Burst_BurstAt = new("PCT_Burst_BurstAt", 15);

        public static UserBool
            WhiteHyperphantasiaOption = new("WhiteHyperphantasiaOption"),
            BlackHyperphantasiaOption = new("BlackHyperphantasiaOption"),
            CombinedMotifsMog = new("CombinedMotifsMog"),
            CombinedMotifsMadeen = new("CombinedMotifsMadeen"),
            CombinedMotifsWeapon = new("CombinedMotifsWeapon"),
            CombinedMotifsLandscape = new("CombinedMotifsLandscape"),
            PCT_Burst_Participate = new("PCT_Burst_Participate", true);

        public static UserBoolArray
            PCT_Burst_Hold = new("PCT_Burst_Hold", BurstJobKit.DefaultMask(PctBurstPolicy.Profile));

        private static void DrawBurstOptions() =>
            BurstJobSettingsUi.Draw(PCT_Burst_Participate, PCT_Burst_HoldFrom, PCT_Burst_BurstAt, PCT_Burst_Hold,
                PctBurstPolicy.Profile.Slots.Length,
                [
                    new((int)PctBurstPolicy.Slot.StarryMuse, StarryMuse.ActionName(),
                        "整段扣住；扣住期間重錘、各構想、莫古利、減色混合不再等它。100 級的「爆發階段」也等到爆發才進。"),
                    new((int)PctBurstPolicy.Slot.LivingMuse, LivingMuse.ActionName(),
                        "滿格時才放一次（充能不停）；動物彩繪照常先畫好。"),
                    new((int)PctBurstPolicy.Slot.MogOfTheAges, MogoftheAges.ActionName(),
                        "留到爆發；動物構想滿格（下一隻構想要放、可能蓋掉標識）時先放，動物構想讓它一個能力技窗。"),
                    new((int)PctBurstPolicy.Slot.SteelMuse, SteelMuse.ActionName(),
                        "只扣最後一次：86 級起滿 2 次照放一次；86 級前只有 1 次＝整段扣住。武器彩繪照常先畫好，重錘連擊永不扣。"),
                    new((int)PctBurstPolicy.Slot.SubtractivePalette, SubtractivePalette.ActionName(),
                        "調色值存到 100 才放；有減色混合預備（免費）照放。爆發時調色值 ≥ 50 就放，不等星空構想。"),
                    new((int)PctBurstPolicy.Slot.CometInBlack, CometinBlack.ActionName(),
                        "站著時留到爆發；調色值 ≥ 75（下一個水花之藍會溢出）或白色顏料滿 5 照放。移動中照常放。"),
                ],
                "繪靈法師：彩繪是準備、保留期間照常畫好；紅綠藍、青黃紫連段、神聖之白、重錘連擊、天星棱光、彩虹點滴照常。\n" +
                "爆發時重錘、各構想、莫古利、減色混合不等星空構想；星空構想的目標血量門檻不套用。\n" +
                "死者宮殿 51 層以上是 60 級：能扣的是動物構想（滿 2 次才放）、莫古利激流、重錘構想（1 次）。簡易模式照各項預設勾選。");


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
                case CustomComboPreset.PCT_ST_AdvancedMode:
                    DrawBurstOptions();
                    break;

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
                    ImGui.TextDisabled("設為 1（出廠值）＝50");

                    break;
                
            }
        }
    }
}
