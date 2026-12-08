#region

using ECommons.ImGuiMethods;
using Dalamud.Bindings.ImGui;
using System.Numerics;
using Dalamud.Interface.Colors;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using WrathCombo.Window.Functions;
using BossAvoidance = WrathCombo.Combos.PvE.All.Enums.BossAvoidance;
using PartyRequirement = WrathCombo.Combos.PvE.All.Enums.PartyRequirement;

// ReSharper disable AccessToStaticMemberViaDerivedType
// ReSharper disable once GrammarMistakeInComment
// ReSharper disable SwitchStatementMissingSomeEnumCasesNoDefault
// ReSharper disable InconsistentNaming
// ReSharper disable CheckNamespace
// ReSharper disable ClassNeverInstantiated.Global

#endregion

namespace WrathCombo.Combos.PvE;

internal partial class DRK
{
    /// <summary>
    ///     Configuration options for Dark Knight.<br />
    ///     <see cref="UserInt" />s and GUI for options.
    /// </summary>
    internal static class Config
    {
        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                case CustomComboPreset.DRK_ST_Adv:
                    DrawBurstOptions();
                    break;

                #region Simple

                case CustomComboPreset.DRK_ST_Simple:
                    UserConfig.DrawHorizontalRadioButton(DRK_ST_SimpleMitigation,
                        "Include Mitigations",
                        "Enables the use of mitigations in Simple Mode.",
                        (int)SimpleMitigation.On);

                    UserConfig.DrawHorizontalRadioButton(DRK_ST_SimpleMitigation,
                        "Exclude Mitigations",
                        "Disables the use of mitigations in Simple Mode.",
                        (int)SimpleMitigation.Off);
                    break;

                case CustomComboPreset.DRK_AoE_Simple:
                    UserConfig.DrawHorizontalRadioButton(DRK_AoE_SimpleMitigation,
                        "Include Mitigations",
                        "Enables the use of mitigations in Simple Mode.",
                        (int)SimpleMitigation.On);

                    UserConfig.DrawHorizontalRadioButton(DRK_AoE_SimpleMitigation,
                        "Exclude Mitigations",
                        "Disables the use of mitigations in Simple Mode.",
                        (int)SimpleMitigation.Off);
                    break;

                #endregion

                #region Adv Single Target

                case CustomComboPreset.DRK_ST_BalanceOpener:
                    ImGui.Indent();
                    UserConfig.DrawBossOnlyChoice(DRK_ST_OpenerDifficulty);
                    ImGui.Unindent();
                    ImGui.NewLine();
                    ImGui.Indent();
                    ImGui.Text("選擇開怪技能:     (懸停檢視詳細資訊)");
                    ImGui.Unindent();
                    ImGui.NewLine();
                    UserConfig.DrawRadioButton(DRK_ST_OpenerAction,
                        "傷殘 (標準)",
                        "如果選擇，將使用傷殘開怪。\n" +
                        "應該在-1.0秒時開始。\n\n" +
                        "The Balance推薦。",
                        outputValue: (int) PullAction.Unmend,
                        descriptionAsTooltip: true);
                    UserConfig.DrawRadioButton(DRK_ST_OpenerAction,
                        "暗影步",
                        "如果選擇，將使用暗影步開怪。\n" +
                        "在掠影的蔑視前會額外使用一次重斬。\n" +
                        "應該在-0.7秒時開始。",
                        outputValue: (int) PullAction.Shadowstride,
                        descriptionAsTooltip: true);
                    UserConfig.DrawRadioButton(DRK_ST_OpenerAction,
                        "重斬 (面向或手動開怪)",
                        "如果選擇，將不使用任何技能開怪，直接使用重斬。\n" +
                        "在掠影的蔑視前會額外使用一次重斬。\n" +
                        "應該在0.0秒時開始。",
                        outputValue: (int) PullAction.HardSlash,
                        descriptionAsTooltip: true);
                    break;

                case CustomComboPreset.DRK_ST_CDs:
                    UserConfig.DrawHorizontalRadioButton(
                        DRK_ST_CDsBossRequirement, "All Enemies",
                        "Will use Cooldowns regardless of the type of enemy.",
                        outputValue: (int) BossRequirement.Off, itemWidth: 125f);
                    UserConfig.DrawHorizontalRadioButton(
                        DRK_ST_CDsBossRequirement, "Only Bosses",
                        "Will try to use Cooldowns only when you're in a boss fight.\n" +
                        "(Note: don't rely on this 100%, square sometimes marks enemies inconsistently)",
                        outputValue: (int) BossRequirement.On, itemWidth: 125f);

                    break;

                case CustomComboPreset.DRK_ST_CD_Delirium:
                    UserConfig.DrawSliderInt(0, 25, DRK_ST_DeliriumThreshold,
                        stopUsingAtDescription,
                        itemWidth: little, sliderIncrement: SliderIncrements.Fives);
                    UserConfig.DrawDifficultyMultiChoice(
                        DRK_ST_DeliriumThresholdDifficulty,
                        DRK_ST_DeliriumThresholdDifficultyListSet
                    );

                    break;

                case CustomComboPreset.DRK_ST_CD_Shadow:
                    UserConfig.DrawSliderInt(0, 30, DRK_ST_LivingShadowThreshold,
                        stopUsingAtDescription,
                        itemWidth: little, sliderIncrement: SliderIncrements.Fives);
                    UserConfig.DrawDifficultyMultiChoice(
                        DRK_ST_LivingShadowThresholdDifficulty,
                        DRK_ST_LivingShadowThresholdDifficultyListSet
                    );

                    break;

                case CustomComboPreset.DRK_ST_Sp_BloodOvercap:
                    UserConfig.DrawSliderInt(50, 100, DRK_ST_BloodOvercapThreshold,
                        startUsingAboveDescription,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Fives);
                    break;

                case CustomComboPreset.DRK_ST_Sp_Edge:
                    UserConfig.DrawSliderInt(0, 3000, DRK_ST_ManaSpenderPooling,
                        "為黑盾保留的魔力值（0 = 全部使用；學會至黑之夜前一律不保留）",
                        itemWidth: biggest,
                        sliderIncrement: SliderIncrements.Thousands);
                    UserConfig.DrawDifficultyMultiChoice(
                        DRK_ST_ManaSpenderPoolingDifficulty,
                        DRK_ST_ManaSpenderPoolingDifficultyListSet
                    );

                    break;

                case CustomComboPreset.DRK_ST_Sp_ManaOvercap:
                    UserConfig.DrawSliderInt(0, 30, DRK_ST_BurstSoonThreshold,
                        "爆發前多少秒保留（允許溢位）",
                        itemWidth: little, sliderIncrement: SliderIncrements.Fives);

                    break;

                case CustomComboPreset.DRK_ST_Mitigation:
                    UserConfig.DrawDifficultyMultiChoice(
                        DRK_ST_MitDifficulty,
                        DRK_ST_MitDifficultyListSet,
                        "Select what difficulties mitigation should be used in:"
                    );
                    ImGuiEx.Spacing(new Vector2(0, 15));

                    break;

                case CustomComboPreset.DRK_ST_Mit_TBN:
                    UserConfig.DrawSliderInt(5, 100, DRK_ST_TBNThreshold,
                        startUsingAtDescriptionPlusDisable,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Fives);

                    ImGui.Indent();
                    UserConfig.DrawHorizontalRadioButton(
                        DRK_ST_TBNBossRestriction, "All Enemies",
                        "Will use The Blackest Night regardless of the type of enemy.",
                        outputValue: (int) BossAvoidance.Off, itemWidth: 125f);
                    UserConfig.DrawHorizontalRadioButton(
                        DRK_ST_TBNBossRestriction, "Avoid Bosses",
                        "Will try not to use Blackest Night when in a boss fight.\n" +
                        "(Note: don't rely on this 100%, square sometimes marks enemies inconsistently)",
                        outputValue: (int) BossAvoidance.On, itemWidth: 125f);
                    ImGui.Unindent();

                    break;

                case CustomComboPreset.DRK_ST_Mit_Oblation:
                    UserConfig.DrawSliderInt(10, 100, DRK_ST_Mit_OblationThreshold,
                        startUsingAtDescriptionPlusDisable,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Fives);
                    UserConfig.DrawSliderInt(0, 1, DRK_ST_OblationCharges,
                        chargesToKeepDescription,
                        itemWidth: little, sliderIncrement: SliderIncrements.Ones);
                    UserConfig.DrawChargePoolNote(Oblation, DRK_ST_OblationCharges);

                    break;

                case CustomComboPreset.DRK_ST_Mit_Missionary:
                    UserConfig.DrawSliderInt(10, 100, DRK_ST_Mit_MissionaryThreshold,
                        startUsingAtDescriptionPlusDisable,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Fives);
                    break;

                case CustomComboPreset.DRK_ST_Mit_Vigil:
                    UserConfig.DrawSliderInt(5, 100, DRK_ST_ShadowedVigilThreshold,
                        startUsingAtDescriptionPlusDisable,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Fives);

                    break;

                case CustomComboPreset.DRK_ST_Mit_LivingDead:
                    UserConfig.DrawSliderInt(5, 100, DRK_ST_LivingDeadSelfThreshold,
                        startUsingAtDescriptionPlusDisable,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Fives);
                    UserConfig.DrawSliderInt(0, 10, DRK_ST_LivingDeadTargetThreshold,
                        stopUsingAtDescription,
                        itemWidth: little, sliderIncrement: SliderIncrements.Ones);

                    ImGui.Indent();
                    UserConfig.DrawHorizontalRadioButton(
                        DRK_ST_LivingDeadBossRestriction, "All Enemies",
                        "Will use Living Dead regardless of the type of enemy.",
                        outputValue: (int) BossAvoidance.Off, itemWidth: 125f);
                    UserConfig.DrawHorizontalRadioButton(
                        DRK_ST_LivingDeadBossRestriction, "Avoid Bosses",
                        "Will try not to use Living Dead when in a boss fight.\n" +
                        "(Note: don't rely on this 100%, square sometimes marks enemies inconsistently)",
                        outputValue: (int) BossAvoidance.On, itemWidth: 125f);
                    ImGui.Unindent();

                    break;

                #endregion

                #region Adv AoE

                case CustomComboPreset.DRK_AoE_CD_Delirium:
                    UserConfig.DrawSliderInt(0, 60, DRK_AoE_DeliriumThreshold,
                        stopUsingAtDescription,
                        itemWidth: bigger, sliderIncrement: SliderIncrements.Fives);
                    UserConfig.DrawDifficultyMultiChoice(
                        DRK_AoE_DeliriumThresholdDifficulty,
                        DRK_AoE_DeliriumThresholdDifficultyListSet
                    );

                    break;

                case CustomComboPreset.DRK_AoE_CD_Shadow:
                    UserConfig.DrawSliderInt(0, 60, DRK_AoE_LivingShadowThreshold,
                        stopUsingAtDescription,
                        itemWidth: bigger, sliderIncrement: SliderIncrements.Fives);
                    UserConfig.DrawDifficultyMultiChoice(
                        DRK_AoE_LivingShadowThresholdDifficulty,
                        DRK_AoE_LivingShadowThresholdDifficultyListSet
                    );

                    break;

                case CustomComboPreset.DRK_AoE_CD_Salt:
                    UserConfig.DrawSliderInt(0, 60, DRK_AoE_SaltThreshold,
                        stopUsingAtDescription,
                        itemWidth: bigger, sliderIncrement: SliderIncrements.Fives);

                    break;

                case CustomComboPreset.DRK_AoE_CD_Drain:
                    UserConfig.DrawSliderInt(20, 100, DRK_AoE_DrainThreshold,
                        startUsingAtDescriptionPlusDisable,
                        itemWidth: bigger, sliderIncrement: SliderIncrements.Fives);
                    ImGuiEx.TextWrapped(ImGuiColors.DalamudGrey,
                        "目標周圍有 3 隻以上敵人時不看這個血量，直接當輸出技用。");

                    break;

                case CustomComboPreset.DRK_AoE_Sp_BloodOvercap:
                    UserConfig.DrawSliderInt(50, 100, DRK_AoE_BloodOvercapThreshold,
                        startUsingAboveDescription,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Fives);

                    break;

                case CustomComboPreset.DRK_AoE_Sp_Flood:
                    UserConfig.DrawSliderInt(0, 3000, DRK_AoE_ManaSpenderPooling,
                        "為黑盾保留的魔力值（0 = 全部使用；學會至黑之夜前一律不保留）",
                        itemWidth: biggest,
                        sliderIncrement: SliderIncrements.Thousands);

                    break;

                case CustomComboPreset.DRK_AoE_Mit_Oblation:
                    UserConfig.DrawSliderInt(10, 100, DRK_AoE_Mit_OblationThreshold,
                        startUsingAtDescriptionPlusDisable,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Fives);
                    UserConfig.DrawSliderInt(0, 1, DRK_AoE_OblationCharges,
                        chargesToKeepDescription,
                        itemWidth: little, sliderIncrement: SliderIncrements.Ones);
                    UserConfig.DrawChargePoolNote(Oblation, DRK_AoE_OblationCharges);

                    break;

                case CustomComboPreset.DRK_AoE_Mit_Reprisal:
                    UserConfig.DrawSliderInt(20, 100, DRK_AoE_Mit_ReprisalThreshold,
                        startUsingAtDescriptionPlusDisable,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Fives);
                    UserConfig.DrawSliderInt(1, 10, DRK_AoE_ReprisalEnemyCount,
                        "# enemies in range",
                        itemWidth: little, sliderIncrement: SliderIncrements.Ones);

                    break;

                case CustomComboPreset.DRK_AoE_Mit_DarkMind:
                    UserConfig.DrawSliderInt(10, 100, DRK_AoE_Mit_DarkMindThreshold,
                        startUsingAtDescriptionPlusDisable,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Fives);
                    break;

                case CustomComboPreset.DRK_AoE_Mit_Rampart:
                    UserConfig.DrawSliderInt(10, 100, DRK_AoE_Mit_RampartThreshold,
                        startUsingAtDescriptionPlusDisable,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Fives);

                    break;

                case CustomComboPreset.DRK_AoE_Mit_ArmsLength:
                    UserConfig.DrawSliderInt(1, 10, DRK_AoE_ArmsLengthEnemyCount,
                        "# enemies in range",
                        itemWidth: little, sliderIncrement: SliderIncrements.Ones);

                    break;

                case CustomComboPreset.DRK_AoE_Mit_Vigil:
                    UserConfig.DrawSliderInt(5, 100, DRK_AoE_ShadowedVigilThreshold,
                        startUsingAtDescriptionPlusDisable,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Fives);

                    break;

                case CustomComboPreset.DRK_AoE_Mit_LivingDead:
                    UserConfig.DrawSliderInt(5, 100, DRK_AoE_LivingDeadSelfThreshold,
                        startUsingAtDescriptionPlusDisable,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Fives);
                    UserConfig.DrawSliderInt(0, 40,
                        DRK_AoE_LivingDeadTargetThreshold,
                        stopUsingAtDescription,
                        itemWidth: little, sliderIncrement: SliderIncrements.Tens);

                    ImGui.Indent();
                    UserConfig.DrawHorizontalRadioButton(
                        DRK_AoE_LivingDeadBossRestriction, "All Enemies",
                        "Will use Living Dead regardless of the type of enemy.",
                        outputValue: (int) BossAvoidance.Off, itemWidth: 125f);
                    UserConfig.DrawHorizontalRadioButton(
                        DRK_AoE_LivingDeadBossRestriction, "Avoid Bosses",
                        "Will try not to use Living Dead when in a boss fight.\n" +
                        "(Note: don't rely on this 100%, square sometimes marks enemies inconsistently)",
                        outputValue: (int) BossAvoidance.On, itemWidth: 125f);
                    ImGui.Unindent();

                    break;

                #endregion

                case CustomComboPreset.DRK_Var_Cure:
                    UserConfig.DrawSliderInt(5, 70, DRK_VariantCure,
                        startUsingAtDescription,
                        itemWidth: biggest, sliderIncrement: SliderIncrements.Fives);

                    break;               

                #region One-Button Mitigation

                case CustomComboPreset.DRK_Mit_LivingDead_Max:
                    UserConfig.DrawDifficultyMultiChoice(
                        DRK_Mit_EmergencyLivingDead_Difficulty,
                        DRK_Mit_EmergencyLivingDead_DifficultyListSet,
                        "Select what difficulties Emergency Living Dead should be used in:"
                    );

                    UserConfig.DrawSliderInt(1, 100, DRK_Mit_LivingDead_Health,
                        startUsingAtDescription,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Ones);

                    break;

                case CustomComboPreset.DRK_Mit_TheBlackestNight:
                    UserConfig.DrawSliderInt(1, 100, DRK_Mit_TBN_Health,
                        startUsingAtDescriptionPlusDisable,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Tens);

                    UserConfig.DrawPriorityInput(DRK_Mit_Priorities,
                        numberMitigationOptions, 0,
                        "The Blackest Night Priority:");

                    break;

                case CustomComboPreset.DRK_Mit_Oblation:
                    UserConfig.DrawSliderInt(0, 1, DRK_Mit_Oblation_Charges,
                        "How many charges to keep ready? (0 = Use All)",
                        itemWidth: little, sliderIncrement: SliderIncrements.Ones);
                    UserConfig.DrawChargePoolNote(Oblation, DRK_Mit_Oblation_Charges);

                    UserConfig.DrawPriorityInput(DRK_Mit_Priorities,
                        numberMitigationOptions, 1,
                        "Oblation Priority:");

                    break;

                case CustomComboPreset.DRK_Mit_Reprisal:
                    UserConfig.DrawPriorityInput(DRK_Mit_Priorities,
                        numberMitigationOptions, 2,
                        "Reprisal Priority:");

                    break;

                case CustomComboPreset.DRK_Mit_DarkMissionary:
                    ImGui.Indent();
                    UserConfig.DrawHorizontalRadioButton(
                        DRK_Mit_DarkMissionary_PartyRequirement,
                        "Require party",
                        "Will not use Dark Missionary unless there are 2 or more party members.",
                        outputValue: (int) PartyRequirement.Yes, itemWidth: medium);
                    UserConfig.DrawHorizontalRadioButton(
                        DRK_Mit_DarkMissionary_PartyRequirement,
                        "Use Always",
                        "Will not require a party for Dark Missionary.",
                        outputValue: (int) PartyRequirement.No, itemWidth: medium);
                    ImGui.Unindent();

                    ImGui.NewLine();
                    UserConfig.DrawPriorityInput(DRK_Mit_Priorities,
                        numberMitigationOptions, 3,
                        "Dark Missionary Priority:");

                    break;

                case CustomComboPreset.DRK_Mit_Rampart:
                    UserConfig.DrawSliderInt(1, 100, DRK_Mit_Rampart_Health,
                        startUsingAtDescriptionPlusDisable,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Ones);

                    UserConfig.DrawPriorityInput(DRK_Mit_Priorities,
                        numberMitigationOptions, 4,
                        "Rampart Priority:");

                    break;

                case CustomComboPreset.DRK_Mit_DarkMind:
                    UserConfig.DrawPriorityInput(DRK_Mit_Priorities,
                        numberMitigationOptions, 5,
                        "Dark Mind Priority:");

                    break;

                case CustomComboPreset.DRK_Mit_ArmsLength:
                    ImGui.Indent();
                    UserConfig.DrawHorizontalRadioButton(
                        DRK_Mit_ArmsLength_Boss, "All Enemies",
                        "Will use Arm's Length regardless of the type of enemy.",
                        outputValue: (int) BossAvoidance.Off, itemWidth: 125f);
                    UserConfig.DrawHorizontalRadioButton(
                        DRK_Mit_ArmsLength_Boss, "Avoid Bosses",
                        "Will try not to use Arm's Length when in a boss fight.",
                        outputValue: (int) BossAvoidance.On, itemWidth: 125f);
                    ImGui.Unindent();

                    ImGui.NewLine();
                    UserConfig.DrawSliderInt(0, 3, DRK_Mit_ArmsLength_EnemyCount,
                        "How many enemies should be nearby? (0 = No Requirement)",
                        itemWidth: little, sliderIncrement: SliderIncrements.Ones);

                    UserConfig.DrawPriorityInput(DRK_Mit_Priorities,
                        numberMitigationOptions, 6,
                        "Arm's Length Priority:");

                    break;

                case CustomComboPreset.DRK_Mit_ShadowWall:
                    UserConfig.DrawSliderInt(1, 100, DRK_Mit_ShadowWall_Health,
                        startUsingAtDescriptionPlusDisable,
                        itemWidth: medium, sliderIncrement: SliderIncrements.Ones);

                    UserConfig.DrawPriorityInput(DRK_Mit_Priorities,
                        numberMitigationOptions, 7,
                        "Shadow Wall / Vigil Priority:");

                    break;

                #endregion

                #region Standalones

                case CustomComboPreset.DRK_Retarget_TBN_TT:
                    ImGui.Indent(34f.Scale());
                    ImGuiEx.TextWrapped(ImGuiColors.DalamudGrey,
                        "注意：如果你是副T，並且希望將該技能用於自己，建議透過一鍵減傷功能或你的循環中的減傷選項來實現。\n" +
                        "否則，該技能會施放到主T身上。\n" +
                        "如果你不使用這些功能來進行個人減傷，建議不要啟用此選項。");
                    ImGui.Unindent(34f.Scale());
                    break;

                case CustomComboPreset.DRK_Retarget_Oblation_TT:
                    ImGui.Indent(34f.Scale());
                    ImGuiEx.TextWrapped(ImGuiColors.DalamudGrey,
                        "注意：如果你是副T，並且希望將該技能用於自己，建議透過一鍵減傷功能或你的循環中的減傷選項來實現。\n" +
                        "否則，該技能會施放到主T身上。\n" +
                        "如果你不使用這些功能來進行個人減傷，建議不要啟用此選項。");
                    ImGui.Unindent(34f.Scale());
                    break;

                #endregion
            }
        }

        #region Constants

        /// Number of Mitigation Options
        private const int numberMitigationOptions = 8;

        /// Smallest bar width
        private const float little = 100f;

        /// 2nd smallest bar width
        private const float medium = 150f;

        /// 2nd biggest bar width
        private const float bigger = 175f;

        /// Biggest bar width
        private const float biggest = 200f;

        /// Bar Description for HP% to stop using
        private const string stopUsingAtDescription =
            "Target HP% to stop using (0 = Use Always)";

        /// Bar Description for HP% to start using
        private const string startUsingAtDescription =
            "HP% to use at or below";

        /// Bar Description for HP% to start using plus disable text
        /// <remarks>
        ///     Should only be used if the range of the option goes to <c>100</c>,
        ///     and the option is effectively disabled at <c>100</c>.
        /// </remarks>
        private const string startUsingAtDescriptionPlusDisable =
            "HP% to use at or below (100 = Disable check)";

        /// Bar Description for # to start using (above)
        private const string startUsingAboveDescription =
            "# to use at or above";

        private const string chargesToKeepDescription =
            "# charges to keep (0 = Use All)";

        /// <summary>
        ///     Whether abilities should be restricted to bosses or not.
        /// </summary>
        internal enum BossRequirement
        {
            Off = 1,
            On = 2,
        }

        /// <summary>
        ///     Whether Simple Mode should include mitigation or not.
        /// </summary>
        internal enum SimpleMitigation
        {
            Off,
            On,
        }

        internal enum PullAction
        {
            Unmend,
            Shadowstride,
            HardSlash,
        }

        #endregion

        #region Options

        #region Simple

        /// <summary>
        ///     Simple Mitigation option for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="SimpleMitigation.On" /> <br />
        ///     <b>Options</b>: <see cref="SimpleMitigation.Off" /> or
        ///     <see cref="SimpleMitigation.On" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_Simple" />
        public static readonly UserInt DRK_ST_SimpleMitigation =
            new("DRK_ST_SimpleMitigation", (int)SimpleMitigation.On);

        /// <summary>
        ///     Simple Mitigation option for AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="SimpleMitigation.On" /> <br />
        ///     <b>Options</b>: <see cref="SimpleMitigation.Off" /> or
        ///     <see cref="SimpleMitigation.On" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_Simple" />
        public static readonly UserInt DRK_AoE_SimpleMitigation =
            new("DRK_AoE_SimpleMitigation", (int)SimpleMitigation.On);

        #endregion

        #region Adv Single Target

        /// <summary>
        ///     Content type of Balance Opener for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="ContentCheck.IsInBossOnlyContent" /> <br />
        ///     <b>Options</b>: All Content or
        ///     <see cref="ContentCheck.IsInBossOnlyContent" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_BalanceOpener" />
        public static readonly UserBoolArray DRK_ST_OpenerDifficulty =
            new("DRK_ST_OpenerDifficulty", [false, true]);

        /// <summary>
        ///     What action is used to pull, in the opener.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="PullAction.Unmend" /> <br />
        ///     <b>Options</b>: <see cref="PullAction">PullAction Enum</see>
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_BalanceOpener" />
        public static readonly UserInt DRK_ST_OpenerAction =
            new("DRK_ST_OpenerAction", (int)PullAction.Unmend);

        /// <summary>
        ///     Cooldown Boss Restriction for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="BossRequirement.Off" /> <br />
        ///     <b>Options</b>: <see cref="BossRequirement">BossRequirement Enum</see>
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_CDs" />
        public static readonly UserInt DRK_ST_CDsBossRequirement =
            new("DRK_ST_CDsBossRequirement", (int) BossRequirement.Off);

        /// <summary>
        ///     Target HP% to use Delirium above for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 0<br />
        ///     <b>Range</b>: 0 - 25 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_CD_Delirium" />
        public static readonly UserInt DRK_ST_DeliriumThreshold =
            new("DRK_ST_DeliriumThreshold", 0);

        /// <summary>
        ///     Difficulty of Delirium Threshold for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="ContentCheck.BottomHalfContent" /> <br />
        ///     <b>Options</b>: <see cref="ContentCheck.BottomHalfContent" />
        ///     and/or <see cref="ContentCheck.TopHalfContent" />
        /// </value>
        /// <seealso cref="DRK_ST_DeliriumThreshold" />
        public static readonly UserBoolArray DRK_ST_DeliriumThresholdDifficulty =
            new("DRK_ST_DeliriumThresholdDifficulty", [true, false]);

        /// <summary>
        ///     What Difficulty List Set
        ///     <see cref="DRK_ST_DeliriumThresholdDifficulty" /> is set to.
        /// </summary>
        /// <seealso cref="DRK_ST_DeliriumThresholdDifficulty" />
        public static readonly ContentCheck.ListSet
            DRK_ST_DeliriumThresholdDifficultyListSet =
                ContentCheck.ListSet.Halved;

        /// <summary>
        ///     Target HP% to use Living Shadow above for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 5 <br />
        ///     <b>Range</b>: 0 - 30 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_CD_Shadow" />
        public static readonly UserInt DRK_ST_LivingShadowThreshold =
            new("DRK_ST_LivingShadowThreshold", 5);

        /// <summary>
        ///     Difficulty of Living Shadow Threshold for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="ContentCheck.BottomHalfContent" /> <br />
        ///     <b>Options</b>: <see cref="ContentCheck.BottomHalfContent" />
        ///     and/or <see cref="ContentCheck.TopHalfContent" />
        /// </value>
        /// <seealso cref="DRK_ST_LivingShadowThreshold" />
        public static readonly UserBoolArray DRK_ST_LivingShadowThresholdDifficulty =
            new("DRK_ST_LivingShadowThresholdDifficulty", [true, false]);

        /// <summary>
        ///     What Difficulty List Set
        ///     <see cref="DRK_ST_LivingShadowThresholdDifficulty" /> is set to.
        /// </summary>
        public static readonly ContentCheck.ListSet
            DRK_ST_LivingShadowThresholdDifficultyListSet =
                ContentCheck.ListSet.Halved;

        /// <summary>
        ///     Target HP% to use Blood Overcap above for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 90<br />
        ///     <b>Range</b>: 50 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_Sp_BloodOvercap" />
        public static readonly UserInt DRK_ST_BloodOvercapThreshold =
            new("DRK_ST_BloodOvercapThreshold", 90);

        /// <summary>
        ///     How much mana to save for TBN.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 3000 <br />
        ///     <b>Range</b>: 0 - 3000 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Thousands" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_Sp_Edge" />
        public static readonly UserInt DRK_ST_ManaSpenderPooling =
            new("DRK_ST_ManaSpenderPooling", 3000);

        /// <summary>
        ///     Number of seconds before burst that high mana will be allowed within,
        ///     and attempts to save Dark Arts will start working in.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 18<br />
        ///     <b>Range</b>: 0 - 45 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_Sp_ManaOvercap" />
        public static readonly UserInt DRK_ST_BurstSoonThreshold =
            new("DRK_ST_BurstSoonThreshold", 18);

        /// <summary>
        ///     Difficulty of Mana Spender Pooling for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="ContentCheck.BottomHalfContent" /> <br />
        ///     <b>Options</b>: <see cref="ContentCheck.BottomHalfContent" />
        ///     and/or <see cref="ContentCheck.TopHalfContent" />
        /// </value>
        /// <seealso cref="DRK_ST_ManaSpenderPooling" />
        public static readonly UserBoolArray DRK_ST_ManaSpenderPoolingDifficulty =
            new("DRK_ST_ManaSpenderPoolingDifficulty", [false, true]);

        /// <summary>
        ///     What Difficulty List Set
        ///     <see cref="DRK_ST_ManaSpenderPoolingDifficulty" /> is set to.
        /// </summary>
        /// <seealso cref="DRK_ST_ManaSpenderPoolingDifficulty" />
        public static readonly ContentCheck.ListSet
            DRK_ST_ManaSpenderPoolingDifficultyListSet =
                ContentCheck.ListSet.Halved;

        #region In-Rotation Mitigation

        /// <summary>
        ///     Difficulty of Mitigation for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="ContentCheck.BottomHalfContent" /> <br />
        ///     <b>Options</b>: <see cref="ContentCheck.BottomHalfContent" />
        ///     and/or <see cref="ContentCheck.TopHalfContent" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_Mitigation" />
        public static readonly UserBoolArray DRK_ST_MitDifficulty =
            new("DRK_ST_MitDifficulty", [true, false]);

        /// <summary>
        ///     What Difficulty List Set
        ///     <see cref="DRK_ST_MitDifficulty" /> is set to.
        /// </summary>
        /// <seealso cref="DRK_ST_MitDifficulty" />
        public static readonly ContentCheck.ListSet
            DRK_ST_MitDifficultyListSet =
                ContentCheck.ListSet.Halved;

        /// <summary>
        ///     Self HP% to use TBN below for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 35 <br />
        ///     <b>Range</b>: 5 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_Mit_TBN" />
        public static readonly UserInt DRK_ST_TBNThreshold =
            new("DRK_ST_TBNThreshold", 35);

        /// <summary>
        ///     TBN Boss Restriction for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="BossAvoidance.Off" /> <br />
        ///     <b>Options</b>: <see cref="BossAvoidance">BossAvoidance Enum</see>
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_Mit_TBN" />
        public static readonly UserInt DRK_ST_TBNBossRestriction =
            new("DRK_ST_TBNBossRestriction", (int) BossAvoidance.Off);

        /// <summary>
        ///     The number of Oblation charges to keep for manual use.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 0 <br />
        ///     <b>Range</b>: 0 - 1 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Ones" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_Mit_Oblation" />
        public static readonly UserInt DRK_ST_OblationCharges =
            new("DRK_ST_OblationCharges", 0);

        /// <summary>
        ///     Self HP% to use Oblation below for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 85 <br />
        ///     <b>Range</b>: 10 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_Mit_Oblation" />
        public static readonly UserInt DRK_ST_Mit_OblationThreshold =
            new("DRK_ST_Mit_OblationThreshold", 85);

        /// <summary>
        ///     Self HP% to use Dark Missionary below for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 100 <br />
        ///     <b>Range</b>: 10 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_Mit_Missionary" />
        public static readonly UserInt DRK_ST_Mit_MissionaryThreshold =
            new("DRK_ST_Mit_MissionaryThreshold", 100);

        /// <summary>
        ///     Self HP% to use Shadowed Vigil below for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 50 <br />
        ///     <b>Range</b>: 5 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_Mit_Vigil" />
        public static readonly UserInt DRK_ST_ShadowedVigilThreshold =
            new("DRK_ST_ShadowedVigilThreshold", 50);

        /// <summary>
        ///     Self HP% to use Living Dead below for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 15 <br />
        ///     <b>Range</b>: 5 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_Mit_LivingDead" />
        public static readonly UserInt DRK_ST_LivingDeadSelfThreshold =
            new("DRK_ST_LivingDeadSelfThreshold", 15);

        /// <summary>
        ///     Target HP% to use Living Dead above for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 1 <br />
        ///     <b>Range</b>: 0 - 10 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Ones" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_Mit_LivingDead" />
        public static readonly UserInt DRK_ST_LivingDeadTargetThreshold =
            new("DRK_ST_LivingDeadTargetThreshold", 1);

        /// <summary>
        ///     Living Dead Boss Restriction for Single Target.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="BossAvoidance.On" /> <br />
        ///     <b>Options</b>: <see cref="BossAvoidance">BossAvoidance Enum</see>
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_ST_Mit_LivingDead" />
        public static readonly UserInt DRK_ST_LivingDeadBossRestriction =
            new("DRK_ST_LivingDeadBossRestriction", (int) BossAvoidance.On);

        #endregion

        #endregion

        #region Adv AoE

        /// <summary>
        ///     Target HP% to use Delirium above for AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 25 <br />
        ///     <b>Range</b>: 0 - 60 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_CD_Delirium" />
        public static readonly UserInt DRK_AoE_DeliriumThreshold =
            new("DRK_AoE_DeliriumThreshold", 25);

        /// <summary>
        ///     Difficulty of Delirium Threshold for AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="ContentCheck.BottomHalfContent" /> <br />
        ///     <b>Options</b>: <see cref="ContentCheck.BottomHalfContent" />
        ///     and/or <see cref="ContentCheck.TopHalfContent" />
        /// </value>
        /// <seealso cref="DRK_AoE_DeliriumThreshold" />
        public static readonly UserBoolArray DRK_AoE_DeliriumThresholdDifficulty =
            new("DRK_AoE_DeliriumThresholdDifficulty", [true, false]);

        /// <summary>
        ///     What Difficulty List Set
        ///     <see cref="DRK_AoE_DeliriumThresholdDifficulty" /> is set to.
        /// </summary>
        /// <seealso cref="DRK_AoE_DeliriumThresholdDifficulty" />
        public static readonly ContentCheck.ListSet
            DRK_AoE_DeliriumThresholdDifficultyListSet =
                ContentCheck.ListSet.Halved;

        /// <summary>
        ///     Target HP% to use Living Shadow above for AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 40 <br />
        ///     <b>Range</b>: 0 - 60 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_CD_Shadow" />
        public static readonly UserInt DRK_AoE_LivingShadowThreshold =
            new("DRK_AoE_LivingShadowThreshold", 40);

        /// <summary>
        ///     Difficulty of Living Shadow Threshold for AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="ContentCheck.BottomHalfContent" /> <br />
        ///     <b>Options</b>: <see cref="ContentCheck.BottomHalfContent" />
        ///     and/or <see cref="ContentCheck.TopHalfContent" />
        /// </value>
        /// <seealso cref="DRK_AoE_LivingShadowThreshold" />
        public static readonly UserBoolArray
            DRK_AoE_LivingShadowThresholdDifficulty =
                new("DRK_AoE_LivingShadowThresholdDifficulty", [true, false]);

        /// <summary>
        ///     What Difficulty List Set
        ///     <see cref="DRK_AoE_LivingShadowThresholdDifficulty" /> is set to.
        /// </summary>
        /// <seealso cref="DRK_AoE_LivingShadowThresholdDifficulty" />
        public static readonly ContentCheck.ListSet
            DRK_AoE_LivingShadowThresholdDifficultyListSet =
                ContentCheck.ListSet.Halved;

        /// <summary>
        ///     Target HP% to use Salted Earth above for AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 30 <br />
        ///     <b>Range</b>: 0 - 60 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_CD_Salt" />
        public static readonly UserInt DRK_AoE_SaltThreshold =
            new("DRK_AoE_SaltThreshold", 30);

        /// <summary>
        ///     Target HP% to use Drain above for AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 20 <br />
        ///     <b>Range</b>: 20 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_CD_Drain" />
        public static readonly UserInt DRK_AoE_DrainThreshold =
            new("DRK_AoE_DrainThreshold", 60);

        /// <summary>
        ///     Target HP% to use Blood Overcap above for AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 90<br />
        ///     <b>Range</b>: 50 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_Sp_BloodOvercap" />
        public static readonly UserInt DRK_AoE_BloodOvercapThreshold =
            new("DRK_AoE_BloodOvercapThreshold", 90);

        /// <summary>
        ///     How much mana to save for TBN in AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 0 <br />
        ///     <b>Range</b>: 0 - 3000 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Thousands" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_Sp_Flood" />
        public static readonly UserInt DRK_AoE_ManaSpenderPooling =
            new("DRK_AoE_ManaSpenderPooling", 0);

        /// <summary>
        ///     The number of Oblation charges to keep for manual use in AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 0 <br />
        ///     <b>Range</b>: 0 - 1 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Ones" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_Mit_Oblation" />
        public static readonly UserInt DRK_AoE_OblationCharges =
            new("DRK_AoE_OblationCharges", 0);

        /// <summary>
        ///     Self HP% to use Oblation below for AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 85 <br />
        ///     <b>Range</b>: 10 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_Mit_Oblation" />
        public static readonly UserInt DRK_AoE_Mit_OblationThreshold =
            new("DRK_AoE_Mit_OblationThreshold", 85);

        /// <summary>
        ///     Number of enemies required to be in range before Reprisal is used.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 3 <br />
        ///     <b>Range</b>: 1 - 10 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Ones" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_Mit_Reprisal" />
        public static readonly UserInt DRK_AoE_ReprisalEnemyCount =
            new("DRK_AoE_ReprisalEnemyCount", 3);

        /// <summary>
        ///     Self HP% to use Dark Mind below for AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 75 <br />
        ///     <b>Range</b>: 10 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_Mit_DarkMind" />
        public static readonly UserInt DRK_AoE_Mit_DarkMindThreshold =
            new("DRK_AoE_Mit_DarkMindThreshold", 75);

        /// <summary>
        ///     Self HP% to use Rampart below for AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 50 <br />
        ///     <b>Range</b>: 10 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_Mit_Rampart" />
        public static readonly UserInt DRK_AoE_Mit_RampartThreshold =
            new("DRK_AoE_Mit_RampartThreshold", 50);

        /// <summary>
        ///     Self HP\% to use Reprisal below for AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 80 <br />
        ///     <b>Range</b>: 20 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_Mit_Reprisal" />
        public static readonly UserInt DRK_AoE_Mit_ReprisalThreshold =
            new("DRK_AoE_Mit_ReprisalThreshold", 80);

        /// <summary>
        ///     Number of enemies required to be in range before Arm's Length is used.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 3 <br />
        ///     <b>Range</b>: 1 - 10 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Ones" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_Mit_ArmsLength" />
        public static readonly UserInt DRK_AoE_ArmsLengthEnemyCount =
            new("DRK_AoE_ArmsLengthEnemyCount", 3);

        /// <summary>
        ///     Self HP% to use Shadowed Vigil below for AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 55 <br />
        ///     <b>Range</b>: 5 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_Mit_Vigil" />
        public static readonly UserInt DRK_AoE_ShadowedVigilThreshold =
            new("DRK_AoE_ShadowedVigilThreshold", 50);

        /// <summary>
        ///     Self HP% to use Living Dead below for AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 20 <br />
        ///     <b>Range</b>: 5 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_Mit_LivingDead" />
        public static readonly UserInt DRK_AoE_LivingDeadSelfThreshold =
            new("DRK_AoE_LivingDeadSelfThreshold", 20);

        /// <summary>
        ///     Target HP% to use Living Dead above for AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 15 <br />
        ///     <b>Range</b>: 0 - 40 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Tens" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_AoE_Mit_LivingDead" />
        public static readonly UserInt DRK_AoE_LivingDeadTargetThreshold =
            new("DRK_AoE_LivingDeadTargetThreshold", 15);

        /// <summary>
        ///     Living Dead Boss Restriction for AoE.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="BossAvoidance.On" /> <br />
        ///     <b>Options</b>: <see cref="BossAvoidance">BossAvoidance Enum</see>
        /// </value>
        /// <remarks>
        ///     缺鍵時首次寫入的是單體鍵當下的值：範圍循環原本共用單體鍵，這樣既有使用者行為不變。
        ///     必須宣告在 <see cref="DRK_ST_LivingDeadBossRestriction" /> 之後（同檔靜態初始化照文字順序）。
        /// </remarks>
        /// <seealso cref="CustomComboPreset.DRK_AoE_Mit_LivingDead" />
        public static readonly UserInt DRK_AoE_LivingDeadBossRestriction =
            new("DRK_AoE_LivingDeadBossRestriction",
                (int)DRK_ST_LivingDeadBossRestriction)
            { Default = (int) BossAvoidance.On };

        #endregion

        /// <summary>
        ///     Variant Cure.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 30 <br />
        ///     <b>Range</b>: 5 - 70 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_Var_Cure" />
        public static readonly UserInt DRK_VariantCure =
            new("DRKVariantCure", 30);

        #region One-Button Mitigation

        /// <summary>
        ///     Difficulty of Emergency Living Dead for Mitigation.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="ContentCheck.BottomHalfContent" /> <br />
        ///     <b>Options</b>: <see cref="ContentCheck.BottomHalfContent" />
        ///     and/or <see cref="ContentCheck.TopHalfContent" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_Mit_LivingDead_Max" />
        public static readonly UserBoolArray
            DRK_Mit_EmergencyLivingDead_Difficulty =
                new("DRK_Mit_EmergencyLivingDead_Difficulty", [true, false]);

        /// <summary>
        ///     What Difficulty List Set
        ///     <see cref="DRK_Mit_EmergencyLivingDead_Difficulty" /> is set to.
        /// </summary>
        /// <seealso cref="CustomComboPreset.DRK_Mit_LivingDead_Max" />
        public static readonly ContentCheck.ListSet
            DRK_Mit_EmergencyLivingDead_DifficultyListSet =
                ContentCheck.ListSet.Halved;

        /// <summary>
        ///     Self HP% to use Living Dead below in the Mitigation Rotation.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 20 <br />
        ///     <b>Range</b>: 5 - 30 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_Mit_LivingDead_Max" />
        public static UserInt DRK_Mit_LivingDead_Health =
            new("DRK_Mit_LivingDead_Health", 20);

        /// <summary>
        ///     Mitigation Ability Priority List.
        /// </summary>
        public static readonly UserIntArray
            DRK_Mit_Priorities =
                new("DRK_Mit_Priorities");

        /// <summary>
        ///     Self HP% to use The Blackest Night below in the Mitigation Rotation.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 60 <br />
        ///     <b>Range</b>: 10 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Tens" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_Mit_TheBlackestNight" />
        public static UserInt DRK_Mit_TBN_Health =
            new("DRK_Mit_TBN_Health", 60);

        /// <summary>
        ///     Party requirement for using Dark Missionary in the Mitigation Rotation.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="PartyRequirement.Yes" /> <br />
        ///     <b>Options</b>: <see cref="PartyRequirement">PartyRequirement Enum</see>
        /// </value>
        public static readonly UserInt
            DRK_Mit_DarkMissionary_PartyRequirement =
                new("DRK_Mit_DarkMissionary_PartyRequirement",
                    (int) PartyRequirement.Yes);

        /// <summary>
        ///     Self HP% to use Rampart below in the Mitigation Rotation.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 65 <br />
        ///     <b>Range</b>: 40 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_Mit_Rampart" />
        public static UserInt DRK_Mit_Rampart_Health =
            new("DRK_Mit_Rampart_Health", 65);

        /// <summary>
        ///     Arm's Length Boss Restriction for Mitigation.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: <see cref="BossAvoidance.On" /> <br />
        ///     <b>Options</b>: <see cref="BossAvoidance">BossAvoidance Enum</see>
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_Mit_ArmsLength" />
        public static readonly UserInt DRK_Mit_ArmsLength_Boss =
            new("DRK_Mit_ArmsLength_Boss", (int) BossAvoidance.On);

        /// <summary>
        ///     The number of enemies to be nearby for Arm's Length.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 0 <br />
        ///     <b>Range</b>: 0 - 3 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Ones" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_Mit_ArmsLength" />
        public static UserInt DRK_Mit_ArmsLength_EnemyCount =
            new("DRK_Mit_ArmsLength_EnemyCount", 0);

        /// <summary>
        ///     Self HP% to use Shadow Wall below in the Mitigation Rotation.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 45 <br />
        ///     <b>Range</b>: 30 - 100 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Fives" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_Mit_ShadowWall" />
        public static UserInt DRK_Mit_ShadowWall_Health =
            new("DRK_Mit_ShadowWall_Health", 45);

        /// <summary>
        ///     The number of Oblation charges to keep for manual use.
        /// </summary>
        /// <value>
        ///     <b>Default</b>: 0 <br />
        ///     <b>Range</b>: 0 - 1 <br />
        ///     <b>Step</b>: <see cref="SliderIncrements.Ones" />
        /// </value>
        /// <seealso cref="CustomComboPreset.DRK_Mit_Oblation" />
        public static UserInt DRK_Mit_Oblation_Charges =
            new("DRK_Mit_Oblation_Charges", 0);

        #endregion

        #endregion

        #region 爆發控制

        public static UserInt
            DRK_Burst_HoldFrom = new("DRK_Burst_HoldFrom", 40),
            DRK_Burst_BurstAt = new("DRK_Burst_BurstAt", 15);

        public static UserBool
            DRK_Burst_Participate = new("DRK_Burst_Participate", true);

        public static UserBoolArray
            DRK_Burst_Hold = new("DRK_Burst_Hold", BurstJobKit.DefaultMask(DrkBurstPolicy.Profile));

        private static void DrawBurstOptions() =>
            BurstJobSettingsUi.Draw(DRK_Burst_Participate, DRK_Burst_HoldFrom, DRK_Burst_BurstAt, DRK_Burst_Hold,
                DrkBurstPolicy.Profile.Slots.Length,
                [
                    new((int)DrkBurstPolicy.Slot.LivingShadow, LivingShadow.ActionName(),
                        "整段扣住，爆發時立刻放；爆發時也不套「目標血量低於多少不放」。"),
                    new((int)DrkBurstPolicy.Slot.Delirium, $"{Delirium.ActionName()}／{BloodWeapon.ActionName()}",
                        "只在學會血亂後扣（68 級前的嗜血只回 MP，扣住只會少放）。爆發時不套目標血量門檻。\n" +
                        "血亂的連段與層數照常打完。"),
                    new((int)DrkBurstPolicy.Slot.SaltedEarth, SaltedEarth.ActionName(),
                        "整段扣住；腐穢黑暗照常接在後面。爆發時不套範圍模式的目標血量門檻。"),
                    new((int)DrkBurstPolicy.Slot.CarveAndSpit, $"{CarveAndSpit.ActionName()}／{AbyssalDrain.ActionName()}",
                        "整段扣住；吸血深淵在自身血量低於門檻時是回血用，照放。爆發時不等掠影示現。"),
                    new((int)DrkBurstPolicy.Slot.Shadowbringer, Shadowbringer.ActionName(),
                        "次數存到滿；滿了照放一次。爆發時不等掠影示現。"),
                    new((int)DrkBurstPolicy.Slot.BloodSpender, $"{Bloodspiller.ActionName()}／{Quietus.ActionName()}",
                        "暗血存到爆發；快溢出（90 以上）照放。血亂給的免費層數不扣。爆發時不等血亂冷卻、照 50 消耗。"),
                    new((int)DrkBurstPolicy.Slot.ManaSpender, $"{EdgeOfDarkness.ActionName()}／{FloodOfDarkness.ActionName()}",
                        "MP 存到爆發：暗黑快斷照補、MP 9400 以上照放、至黑之夜還在時的暗技照用。爆發時把 MP 花到只剩至黑之夜那一份。"),
                ],
                "暗黑騎士：死者宮殿 51 層以上同步 60 級，會扣的是腐穢大地、精雕怒斬與 MP（掠影示現、血亂、暗影使者、暗血學不到）。\n" +
                "減傷、打斷、行屍走肉、保留給至黑之夜的 MP 在爆發時照常。掠影示現、血亂扣著時，沒勾的項目不再等它們。簡易模式照各項預設勾選。");

        #endregion
    }
}
