using Dalamud.Bindings.ImGui;
using ECommons.LanguageHelpers;
using WrathCombo.Core;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using WrathCombo.Services;
using WrathCombo.Window.Functions;
using static WrathCombo.Window.Functions.UserConfig;
namespace WrathCombo.Combos.PvE;

internal partial class SAM
{
    internal static class Config
    {
        private static void DrawBurstOptions() =>
            BurstJobSettingsUi.Draw(SAM_Burst_Participate, SAM_Burst_HoldFrom, SAM_Burst_BurstAt, SAM_Burst_Hold,
                SamBurstPolicy.Profile.Slots.Length,
                [
                    new((int)SamBurstPolicy.Slot.Shinten, Shinten.ActionName(),
                        "劍氣存起來；劍氣 ≥ 85（下一個雪風會溢出）照放一發。\n" +
                        "準備放意氣衝天前倒劍氣、範圍循環 62 級前改放震天的那一發照這一項。\n" +
                        "爆發時不管「目標血量低於多少才把劍氣倒光」：劍氣 ≥ 25 就放。"),
                    new((int)SamBurstPolicy.Slot.Kyuten, Kyuten.ActionName(), "範圍循環，規則同上。"),
                    new((int)SamBurstPolicy.Slot.Meikyo, MeikyoShisui.ActionName(),
                        "只扣最後一次：76 級起滿 2 次照放一次；76 級前只有 1 次＝整段扣住，爆發時打出 3 個免連擊的終結技。\n" +
                        "爆發時不等 7 輪計數與首領判斷（剛打完終結技這類前置照舊）。"),
                    new((int)SamBurstPolicy.Slot.Ikishoten, Ikishoten.ActionName(), "整段扣住（奧義斬浪預備、殘心預備都還沒給，不會過期）。"),
                    new((int)SamBurstPolicy.Slot.Senei, $"{Senei.ActionName()}／{Guren.ActionName()}",
                        "整段扣住（共用冷卻）；扣住期間震天不再為它留劍氣。"),
                    new((int)SamBurstPolicy.Slot.OgiNamikiri, OgiNamikiri.ActionName(),
                        "預備剩 10 秒內照放；回返斬浪永不扣。爆發時不等彼岸花。"),
                    new((int)SamBurstPolicy.Slot.Zanshin, Zanshin.ActionName(),
                        "殘心預備剩 8 秒內或劍氣 ≥ 85 照放。爆發時不等彼岸花／奧義斬浪。"),
                ],
                "武士：連擊、居合術（含彼岸花）、燕回返、回返斬浪、葉隱照常；照破平常就是 3 層才放，沒有可扣的。\n" +
                "爆發時燕回返預備在身上就放，不等 3 閃或閃影冷卻。\n" +
                "死者宮殿 51 層以上是 60 級：能扣的只有震天（劍氣）與明鏡止水（1 次）。簡易模式照各項預設勾選。");

        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                case CustomComboPreset.SAM_ST_AdvancedMode:
                    DrawBurstOptions();
                    break;

                case CustomComboPreset.SAM_ST_Opener:
                    DrawBossOnlyChoice(SAM_Balance_Content);
                    ImGui.NewLine();
                    DrawSliderInt(0, 13, SAM_Opener_PrePullDelay,
                        "Delay from first ?? to next step. (seconds)\nDelay is enforced by replacing your button with Savage Blade.".Loc(MeikyoShisui.ActionName()));
                    break;

                case CustomComboPreset.SAM_ST_CDs_Iaijutsu:
                    DrawHorizontalMultiChoice(SAM_ST_CDs_IaijutsuOption_v2, $"Add {Higanbana.ActionName()}", "Will use Higanbana depending on suboptions.", 4, 0);
                    DrawHorizontalMultiChoice(SAM_ST_CDs_IaijutsuOption_v2, $"Add {TenkaGoken.ActionName()}", "Will Use Tenka Goken when lvlsynched below lvl 50.", 4, 1);
                    DrawHorizontalMultiChoice(SAM_ST_CDs_IaijutsuOption_v2, $"Use {MidareSetsugekka.ActionName()}", "Will use Midare Setsugekka and Tendo Setsugekka.", 4, 2);
                    DrawHorizontalMultiChoice(SAM_ST_CDs_IaijutsuOption_v2, $"Use {TsubameGaeshi.ActionName()}", "Will use Tsubame-gaeshi and Tendo Kaeshi Setsugekka.", 4, 3);

                    if (SAM_ST_CDs_IaijutsuOption_v2[0])
                    {
                        ImGui.Indent();
                        DrawHorizontalRadioButton(SAM_ST_Higanbana_Suboption,
                            "All Enemies", $"Uses {Higanbana.ActionName()} regardless of targeted enemy type.", 0);

                        DrawHorizontalRadioButton(SAM_ST_Higanbana_Suboption,
                            "Bosses Only", $"Only uses {Higanbana.ActionName()} when the targeted enemy is a boss.", 1);
                        ImGui.Unindent();

                        DrawSliderInt(0, 10, SAM_ST_Higanbana_HP_Threshold,
                            "Stop using ?? on targets below this HP % (0% = always use).".Loc(Higanbana.ActionName()));

                        DrawSliderInt(0, 15, SAM_ST_Higanbana_Refresh,
                            "Seconds remaining before reapplying ??. Set to Zero to disable this check.".Loc(Higanbana.ActionName()));
                    }
                    break;

                case CustomComboPreset.SAM_ST_CDs_MeikyoShisui:
                    DrawHorizontalRadioButton(SAM_ST_Meikyo_Suboption,
                        "Use The Balance Logic in all content", "Uses ?? logic regardless of content. [SAM]".Loc(MeikyoShisui.ActionName()), 0);

                    DrawHorizontalRadioButton(SAM_ST_Meikyo_Suboption,
                        "Use The Balance logic only in Boss encounters", "Only uses ?? logic when in Boss encounters.".Loc(MeikyoShisui.ActionName()) +
                                                                         "\nWill use Meikyo every minute regardless of sen count outside of boss encounters.".Loc(), 1);
                    break;

                case CustomComboPreset.SAM_ST_ComboHeals:
                    DrawSliderInt(0, 100, SAM_STSecondWindThreshold,
                        $"{Role.SecondWind.ActionName()} HP percentage threshold");

                    DrawSliderInt(0, 100, SAM_STBloodbathThreshold,
                        $"{Role.Bloodbath.ActionName()} HP percentage threshold");
                    break;

                case CustomComboPreset.SAM_AoE_ComboHeals:
                    DrawSliderInt(0, 100, SAM_AoESecondWindThreshold,
                        $"{Role.SecondWind.ActionName()} HP percentage threshold");

                    DrawSliderInt(0, 100, SAM_AoEBloodbathThreshold,
                        $"{Role.Bloodbath.ActionName()} HP percentage threshold");
                    break;

                case CustomComboPreset.SAM_ST_CDs_Senei:
                    DrawAdditionalBoolChoice(SAM_ST_CDs_Guren,
                        "Guren Option", "Adds Guren to the rotation if Senei is not unlocked.");
                    break;

                case CustomComboPreset.SAM_ST_CDs_OgiNamikiri:
                    DrawAdditionalBoolChoice(SAM_ST_CDs_OgiNamikiri_Movement,
                        "Movement Option", "Adds Ogi Namikiri and Kaeshi: Namikiri when you're not moving.");

                    DrawAdditionalBoolChoice(SAM_ST_CDs_OgiNamikiri_MovementLastChance, "快到期時移動中也排",
                        $"上面的移動選項開著時才有作用：{OgiNamikiri.ActionName()}預備剩不到 2 個 GCD 時，移動中也照排，不讓預備過期（同簡易模式）。");
                    break;

                case CustomComboPreset.SAM_ST_Shinten:
                    DrawSliderInt(25, 85, SAM_ST_KenkiOvercapAmount,
                        "Set the Kenki overcap amount for ST combos.");

                    DrawSliderInt(0, 100, SAM_ST_ExecuteThreshold,
                        "HP percent threshold to not save Kenki");
                    break;

                case CustomComboPreset.SAM_AoE_Kyuten:
                    DrawSliderInt(25, 85, SAM_AoE_KenkiOvercapAmount,
                        "Set the Kenki overcap amount for AOE combos.");
                    break;

                case CustomComboPreset.SAM_ST_GekkoCombo:
                    DrawAdditionalBoolChoice(SAM_Gekko_KenkiOvercap,
                        "Kenki Overcap Protection", "Spends Kenki when at the set value or above.");

                    if (SAM_Gekko_KenkiOvercap)
                        DrawSliderInt(25, 100, SAM_Gekko_KenkiOvercapAmount,
                            "Kenki Amount", sliderIncrement: SliderIncrements.Fives);
                    break;

                case CustomComboPreset.SAM_ST_KashaCombo:
                    DrawAdditionalBoolChoice(SAM_Kasha_KenkiOvercap,
                        "Kenki Overcap Protection", "Spends Kenki when at the set value or above.");

                    if (SAM_Kasha_KenkiOvercap)
                        DrawSliderInt(25, 100, SAM_Kasha_KenkiOvercapAmount,
                            "Kenki Amount", sliderIncrement: SliderIncrements.Fives);
                    break;

                case CustomComboPreset.SAM_ST_YukikazeCombo:
                    DrawAdditionalBoolChoice(SAM_Yukaze_KenkiOvercap,
                        "Kenki Overcap Protection", "Spends Kenki when at the set value or above.");

                    if (SAM_Yukaze_KenkiOvercap)
                        DrawSliderInt(25, 100, SAM_Yukaze_KenkiOvercapAmount,
                            "Kenki Amount", sliderIncrement: SliderIncrements.Fives);
                    break;

                case CustomComboPreset.SAM_AoE_OkaCombo:
                    DrawAdditionalBoolChoice(SAM_Oka_KenkiOvercap,
                        "Kenki Overcap Protection", "Spends Kenki when at the set value or above.");

                    if (SAM_Oka_KenkiOvercap)
                        DrawSliderInt(25, 100, SAM_Oka_KenkiOvercapAmount,
                            "Kenki Amount", sliderIncrement: SliderIncrements.Fives);
                    break;

                case CustomComboPreset.SAM_AoE_MangetsuCombo:
                    DrawAdditionalBoolChoice(SAM_Mangetsu_KenkiOvercap,
                        "Kenki Overcap Protection", "Spends Kenki when at the set value or above.");

                    if (SAM_Mangetsu_KenkiOvercap)
                        DrawSliderInt(25, 100, SAM_Mangetsu_KenkiOvercapAmount,
                            "Kenki Amount", sliderIncrement: SliderIncrements.Fives);
                    break;

                case CustomComboPreset.SAM_Variant_Cure:
                    DrawSliderInt(1, 100, SAM_VariantCure,
                        "HP% to be at or under", 200);
                    break;
            }
        }
        #region Variables

        public static UserInt
            SAM_Balance_Content = new("SAM_Balance_Content", 1),
            SAM_Opener_PrePullDelay = new("SAM_Opener_PrePullDelay", 13),
            SAM_ST_KenkiOvercapAmount = new("SAM_ST_KenkiOvercapAmount", 65),
            SAM_ST_Higanbana_Suboption = new("SAM_ST_Higanbana_Suboption", 1),
            SAM_ST_Meikyo_Suboption = new("SAM_ST_Meikyo_Suboption", 1),
            SAM_ST_Higanbana_HP_Threshold = new("SAM_ST_Higanbana_HP_Threshold", 0),
            SAM_ST_Higanbana_Refresh = new("SAM_ST_Higanbana_Refresh", 15),
            SAM_ST_ExecuteThreshold = new("SAM_ST_ExecuteThreshold", 1),
            SAM_STSecondWindThreshold = new("SAM_STSecondWindThreshold", 40),
            SAM_STBloodbathThreshold = new("SAM_STBloodbathThreshold", 30),
            SAM_AoE_KenkiOvercapAmount = new("SAM_AoE_KenkiOvercapAmount", 50),
            SAM_AoESecondWindThreshold = new("SAM_AoESecondWindThreshold", 40),
            SAM_AoEBloodbathThreshold = new("SAM_AoEBloodbathThreshold", 30),
            SAM_Gekko_KenkiOvercapAmount = new("SAM_Gekko_KenkiOvercapAmount", 65),
            SAM_Kasha_KenkiOvercapAmount = new("SAM_Kasha_KenkiOvercapAmount", 65),
            SAM_Yukaze_KenkiOvercapAmount = new("SAM_Yukaze_KenkiOvercapAmount", 65),
            SAM_Oka_KenkiOvercapAmount = new("SAM_Oka_KenkiOvercapAmount", 50),
            SAM_Mangetsu_KenkiOvercapAmount = new("SAM_Mangetsu_KenkiOvercapAmount", 50),
            SAM_VariantCure = new("SAM_VariantCure", 50),
            SAM_Burst_HoldFrom = new("SAM_Burst_HoldFrom", 40),
            SAM_Burst_BurstAt = new("SAM_Burst_BurstAt", 15);

        public static UserBool
            SAM_Gekko_KenkiOvercap = new("SAM_Gekko_KenkiOvercap"),
            SAM_Kasha_KenkiOvercap = new("SAM_Kasha_KenkiOvercap"),
            SAM_Yukaze_KenkiOvercap = new("SAM_Yukaze_KenkiOvercap"),
            SAM_ST_CDs_Guren = new("SAM_ST_CDs_Guren"),
            SAM_ST_CDs_OgiNamikiri_Movement = new("SAM_ST_CDs_OgiNamikiri_Movement"),
            SAM_ST_CDs_OgiNamikiri_MovementLastChance = new("SAM_ST_CDs_OgiNamikiri_MovementLastChance", true),
            SAM_Oka_KenkiOvercap = new("SAM_Oka_KenkiOvercap"),
            SAM_Mangetsu_KenkiOvercap = new("SAM_Mangetsu_KenkiOvercap"),
            SAM_Burst_Participate = new("SAM_Burst_Participate", true);

        // 舊鍵沒有預設值＝沒勾過的人居合術、燕回返全不放；只留著給新鍵搬值，不再讀。
        public static UserBoolArray
            SAM_ST_CDs_IaijutsuOption = new("SAM_ST_CDs_IaijutsuOption"),
            SAM_ST_CDs_IaijutsuOption_v2 = NewIaijutsuOptionV2(),
            SAM_Burst_Hold = new("SAM_Burst_Hold", BurstJobKit.DefaultMask(SamBurstPolicy.Profile));

        private static UserBoolArray NewIaijutsuOptionV2()
        {
            const string key = "SAM_ST_CDs_IaijutsuOption_v2";
            if (!PluginConfiguration.CustomBoolArrayValues.ContainsKey(key) &&
                PluginConfiguration.CustomBoolArrayValues.TryGetValue("SAM_ST_CDs_IaijutsuOption", out var old) &&
                SamPolicy.MigrateIaijutsuOption(old) is { } migrated)
            {
                PluginConfiguration.SetCustomBoolArrayValue(key, migrated);
                Service.Configuration.Save();
            }

            return new(key, [true, true, true, true]);
        }

        #endregion
    }
}
