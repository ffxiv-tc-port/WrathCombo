using Dalamud.Interface.Colors;
using ECommons.ImGuiMethods;
using Dalamud.Bindings.ImGui;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using WrathCombo.Window.Functions;
using BossAvoidance = WrathCombo.Combos.PvE.All.Enums.BossAvoidance;
using PartyRequirement = WrathCombo.Combos.PvE.All.Enums.PartyRequirement;

namespace WrathCombo.Combos.PvE;

internal partial class PLD
{
    internal static class Config
    {
        private const int numberMitigationOptions = 9;

        private const string FoFTrashFloorLabel =
            "非首領戰時，目標血量低於此值（%）就不開戰逃反應。\n首領戰不套用；設為 0＝不檢查";

        public static UserInt
            PLD_ST_FoF_Trigger = new("PLD_ST_FoF_Trigger", 0),
            PLD_AoE_FoF_Trigger = new("PLD_AoE_FoF_Trigger", 0),
            PLD_ST_SheltronOption = new("PLD_ST_SheltronOption", 50),
            PLD_ST_Sheltron_SubOption = new("PLD_ST_Sheltron_SubOption", 1),
            PLD_ST_Rampart_Health = new("PLD_ST_Rampart_Health", 80),
            PLD_ST_Rampart_SubOption = new("PLD_ST_Rampart_SubOption", 1),
            PLD_ST_Sentinel_Health = new("PLD_ST_Sentinel_Health", 60),
            PLD_ST_Sentinel_SubOption = new("PLD_ST_Sentinel_SubOption", 1),
            PLD_ST_HallowedGround_Health = new("PLD_ST_HallowedGround_Health", 30),
            PLD_ST_HallowedGround_SubOption = new("PLD_ST_HallowedGround_SubOption", 1),
            PLD_AoE_SheltronOption = new("PLD_AoE_SheltronOption", 50),
            PLD_AoE_Sheltron_SubOption = new("PLD_AoE_Sheltron_SubOption", 1),
            PLD_AoE_Rampart_Health = new("PLD_AoE_Rampart_Health", 80),
            PLD_AoE_Rampart_SubOption = new("PLD_AoE_Rampart_SubOption", 1),
            PLD_AoE_Sentinel_Health = new("PLD_AoE_Sentinel_Health", 60),
            PLD_AoE_Sentinel_SubOption = new("PLD_AoE_Sentinel_SubOption", 1),
            PLD_AoE_HallowedGround_Health = new("PLD_AoE_HallowedGround_Health", 30),
            PLD_AoE_HallowedGround_SubOption = new("PLD_AoE_HallowedGround_SubOption", 1),
            PLD_Intervene_HoldCharges = new("PLD_Intervene_HoldCharges", 1),
            PLD_AoE_Intervene_HoldCharges = new("PLD_AoE_Intervene_HoldCharges", 1),
            PLD_Intervene_MeleeOnly = new("PLD_Intervene_MeleeOnly", 1),
            PLD_AoE_Intervene_MeleeOnly = new("PLD_AoE_Intervene_MeleeOnly", 1),
            PLD_ST_MP_Reserve = new("PLD_ST_MP_Reserve", 1000),
            PLD_AoE_MP_Reserve = new("PLD_AoE_MP_Reserve", 1000),
            PLD_ShieldLob_SubOption = new("PLD_ShieldLob_SubOption", 1),
            PLD_Requiescat_SubOption = new("PLD_Requiescat_SubOption", 1),
            PLD_SpiritsWithin_SubOption = new("PLD_SpiritsWithin_SubOption", 1),
            PLD_RetargetClemency_Health = new("PLD_RetargetClemency_Health", 30),
            PLD_VariantCure = new("PLD_VariantCure"),
            PLD_Balance_Content = new("PLD_Balance_Content", 1),
            PLD_ST_MitsOptions = new("PLD_ST_MitsOptions", 0),
            PLD_AoE_MitsOptions = new("PLD_AoE_MitsOptions", 0),
            PLD_ST_Simple_FoFTrashFloor = new("PLD_ST_Simple_FoFTrashFloor", 25),
            PLD_AoE_Simple_FoFTrashFloor = new("PLD_AoE_Simple_FoFTrashFloor", 25),
            PLD_RetargetShieldBash_Strength = new("PLD_RetargetShieldBash_Strength", 3),
            PLD_ST_Adv_FoFTrashFloor = new("PLD_ST_Adv_FoFTrashFloor", 25),
            PLD_AoE_Adv_FoFTrashFloor = new("PLD_AoE_Adv_FoFTrashFloor", 25),
            PLD_ST_Mit_Reprisal_Health = new("PLD_ST_Mit_Reprisal_Health", 90),
            PLD_AoE_Mit_Reprisal_Health = new("PLD_AoE_Mit_Reprisal_Health", 90),
            PLD_ST_Mit_Bulwark_Health = new("PLD_ST_Mit_Bulwark_Health", 70),
            PLD_AoE_Mit_Bulwark_Health = new("PLD_AoE_Mit_Bulwark_Health", 70),

            //One-Button Mitigation
            PLD_Mit_HallowedGround_Max_Health = new("PLD_Mit_HallowedGround_Max_Health", 20),
            PLD_Mit_DivineVeil_PartyRequirement = new("PLD_Mit_DivineVeil_PartyRequirement", (int)PartyRequirement.Yes),
            PLD_Mit_Rampart_Health = new("PLD_Mit_Rampart_Health", 65),
            PLD_Mit_Sentinel_Health = new("PLD_Mit_Sentinel_Health", 60),
            PLD_Mit_ArmsLength_Boss = new("PLD_Mit_ArmsLength_Boss", (int)BossAvoidance.On),
            PLD_Mit_ArmsLength_EnemyCount = new("PLD_Mit_ArmsLength_EnemyCount", 0),
            PLD_Mit_Bulwark_Health = new("PLD_Mit_Bulwark_Health", 50),
            PLD_Mit_HallowedGround_Health = new("PLD_Mit_HallowedGround_Health", 35),
            PLD_Mit_Clemency_Health = new("PLD_Mit_Clemency_Health", 40),
            PLD_Burst_HoldFrom = new("PLD_Burst_HoldFrom", 40),
            PLD_Burst_BurstAt = new("PLD_Burst_BurstAt", 15);


        public static UserBool
            PLD_RetargetStunLockout = new("PLD_RetargetStunLockout"),
            PLD_Burst_Participate = new("PLD_Burst_Participate", true),
            PLD_ST_Mit_UrgentEarly = new("PLD_ST_Mit_UrgentEarly", true),
            PLD_AoE_Mit_UrgentEarly = new("PLD_AoE_Mit_UrgentEarly", true);

        public static UserIntArray
            PLD_Mit_Priorities = new("PLD_Mit_Priorities");

        public static UserBoolArray
            PLD_Mit_HallowedGround_Max_Difficulty = new(
                "PLD_Mit_HallowedGround_Max_Difficulty",
                [true, true]),
            PLD_Mit_HallowedGround_Difficulty = new(
                "PLD_Mit_HallowedGround_Difficulty",
                [true, false]),
            PLD_Burst_Hold = new("PLD_Burst_Hold", BurstJobKit.DefaultMask(PldBurstPolicy.Profile));

        public static readonly ContentCheck.ListSet
            PLD_Mit_HallowedGround_Max_DifficultyListSet = ContentCheck.ListSet.Halved,
            PLD_Mit_HallowedGround_DifficultyListSet = ContentCheck.ListSet.Halved;

        private static void DrawBurstOptions() =>
            BurstJobSettingsUi.Draw(PLD_Burst_Participate, PLD_Burst_HoldFrom, PLD_Burst_BurstAt, PLD_Burst_Hold,
                PldBurstPolicy.Profile.Slots.Length,
                [
                    new((int)PldBurstPolicy.Slot.FightOrFlight, FightOrFlight.ActionName(),
                        "整段扣住，爆發時在近戰內立刻插：不等連擊位置與王權劍，也不套「目標血量低於多少不開」。"),
                    new((int)PldBurstPolicy.Slot.Requiescat, $"{Requiescat.ActionName()}／{Imperator.ActionName()}",
                        "整段扣住，爆發時接在戰逃反應之後放。\n" +
                        "沒勾而戰逃反應扣著時照冷卻放；爆發時戰逃反應不再等它轉好。"),
                    new((int)PldBurstPolicy.Slot.Intervene, Intervene.ActionName(),
                        "只有進階模式會用。次數存到滿；滿了照放一次。爆發時不留保留次數、不等戰逃反應。"),
                    new((int)PldBurstPolicy.Slot.CircleOfScorn, CircleOfScorn.ActionName(),
                        "預設不勾：冷卻 30 秒，保留 100 秒約少放 3 次，划不來。\n" +
                        "沒勾時，戰逃反應扣著的期間照冷卻放（不再等戰逃反應）。"),
                    new((int)PldBurstPolicy.Slot.SpiritsWithin, $"{SpiritsWithin.ActionName()}／{Expiacion.ActionName()}",
                        "預設不勾，理由同上。"),
                ],
                "騎士：死者宮殿 51 層以上同步 60 級，預設會扣的只有戰逃反應（安魂祈禱 68 級、調停 62 級學不到）。\n" +
                "減傷、下踢的首領防護、位移落點判定在爆發時照常生效。劍術士沿用騎士的設定；簡易模式照各項預設勾選。");

        private static void DrawAdvancedMitExtras(UserBool urgentEarly, UserInt reprisalHealth, UserInt bulwarkHealth)
        {
            UserConfig.DrawAdditionalBoolChoice(urgentEarly,
                $"{HallowedGround.ActionName()}／死刑預告{Sheltron.ActionName()}不等能力技窗",
                $"開＝與簡易模式相同：血量低於{HallowedGround.ActionName()}門檻、或 BMR 預告死刑打你時立刻放，" +
                $"不等能插能力技、不看自己是否被鎖定、沒有目標也放（兩者各自的選項仍要勾）。\n" +
                $"關＝只在下方減傷區塊裡判斷（能插能力技＋被鎖定＋有目標）。");
            UserConfig.DrawSliderInt(0, 100, reprisalHealth,
                $"被鎖定時血量 ≤ 此值（%）放{Role.Reprisal.ActionName()}。\n設為 0＝不放；有隊伍的首領戰不看血量，改配合 BMR 全體傷害預告放；單人照舊看血量", 200);
            UserConfig.DrawSliderInt(0, 100, bulwarkHealth,
                $"被鎖定時血量 < 此值（%）放{Bulwark.ActionName()}。\n設為 0＝不放", 200);
        }

        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                case CustomComboPreset.PLD_ST_AdvancedMode:
                    DrawBurstOptions();
                    break;

                case CustomComboPreset.PLD_ST_AdvancedMode_BalanceOpener:
                    UserConfig.DrawBossOnlyChoice(PLD_Balance_Content);
                    break;

                // Fight or Flight
                case CustomComboPreset.PLD_ST_AdvancedMode_FoF:
                    UserConfig.DrawSliderInt(0, 50, PLD_ST_FoF_Trigger, "Target HP%", 200);
                    UserConfig.DrawSliderInt(0, 75, PLD_ST_Adv_FoFTrashFloor, FoFTrashFloorLabel);

                    break;

                case CustomComboPreset.PLD_AoE_AdvancedMode_FoF:
                    UserConfig.DrawSliderInt(0, 50, PLD_AoE_FoF_Trigger, "Target HP%", 200);
                    UserConfig.DrawSliderInt(0, 75, PLD_AoE_Adv_FoFTrashFloor, FoFTrashFloorLabel);

                    break;

                case CustomComboPreset.PLD_ST_AdvancedMode_Mitigation:
                    DrawAdvancedMitExtras(PLD_ST_Mit_UrgentEarly, PLD_ST_Mit_Reprisal_Health, PLD_ST_Mit_Bulwark_Health);

                    break;

                case CustomComboPreset.PLD_AoE_AdvancedMode_Mitigation:
                    DrawAdvancedMitExtras(PLD_AoE_Mit_UrgentEarly, PLD_AoE_Mit_Reprisal_Health, PLD_AoE_Mit_Bulwark_Health);

                    break;

                // Sheltron
                case CustomComboPreset.PLD_ST_AdvancedMode_Sheltron:
                    UserConfig.DrawSliderInt(50, 100, PLD_ST_SheltronOption, "Oath Gauge", 200, 5);

                    UserConfig.DrawHorizontalRadioButton(PLD_ST_Sheltron_SubOption, "All Enemies",
                        "Uses Sheltron regardless of targeted enemy type.", 1);

                    UserConfig.DrawHorizontalRadioButton(PLD_ST_Sheltron_SubOption, "Bosses Only",
                        "Only uses Sheltron when the targeted enemy is a boss.", 2);

                    break;

                case CustomComboPreset.PLD_AoE_AdvancedMode_Sheltron:
                    UserConfig.DrawSliderInt(50, 100, PLD_AoE_SheltronOption, "Oath Gauge", 200, 5);

                    UserConfig.DrawHorizontalRadioButton(PLD_AoE_Sheltron_SubOption, "All Enemies",
                        "Uses Sheltron regardless of targeted enemy type.", 1);

                    UserConfig.DrawHorizontalRadioButton(PLD_AoE_Sheltron_SubOption, "Bosses Only",
                        "Only uses Sheltron when the targeted enemy is a boss.", 2);

                    break;

                // Rampart
                case CustomComboPreset.PLD_ST_AdvancedMode_Rampart:
                    UserConfig.DrawSliderInt(1, 100, PLD_ST_Rampart_Health, "Player HP%", 200);

                    UserConfig.DrawHorizontalRadioButton(PLD_ST_Rampart_SubOption, "All Enemies",
                        "Uses Rampart regardless of targeted enemy type.", 1);

                    UserConfig.DrawHorizontalRadioButton(PLD_ST_Rampart_SubOption, "Bosses Only",
                        "Only uses Rampart when the targeted enemy is a boss.", 2);

                    break;

                case CustomComboPreset.PLD_AoE_AdvancedMode_Rampart:
                    UserConfig.DrawSliderInt(1, 100, PLD_AoE_Rampart_Health, "Player HP%", 200);

                    UserConfig.DrawHorizontalRadioButton(PLD_AoE_Rampart_SubOption, "All Enemies",
                        "Uses Rampart regardless of targeted enemy type.", 1);

                    UserConfig.DrawHorizontalRadioButton(PLD_AoE_Rampart_SubOption, "Bosses Only",
                        "Only uses Rampart when the targeted enemy is a boss.", 2);

                    break;

                // Sentinel / Guardian
                case CustomComboPreset.PLD_ST_AdvancedMode_Sentinel:
                    UserConfig.DrawSliderInt(1, 100, PLD_ST_Sentinel_Health, "Player HP%", 200);

                    UserConfig.DrawHorizontalRadioButton(PLD_ST_Sentinel_SubOption, "All Enemies",
                        "Uses Sentinel regardless of targeted enemy type.", 1);

                    UserConfig.DrawHorizontalRadioButton(PLD_ST_Sentinel_SubOption, "Bosses Only",
                        "Only uses Sentinel when the targeted enemy is a boss.", 2);

                    break;

                case CustomComboPreset.PLD_AoE_AdvancedMode_Sentinel:
                    UserConfig.DrawSliderInt(1, 100, PLD_AoE_Sentinel_Health, "Player HP%", 200);

                    UserConfig.DrawHorizontalRadioButton(PLD_AoE_Sentinel_SubOption, "All Enemies",
                        "Uses Sentinel regardless of targeted enemy type.", 1);

                    UserConfig.DrawHorizontalRadioButton(PLD_AoE_Sentinel_SubOption, "Bosses Only",
                        "Only uses Sentinel when the targeted enemy is a boss.", 2);

                    break;

                // Hallowed Ground
                case CustomComboPreset.PLD_ST_AdvancedMode_HallowedGround:
                    UserConfig.DrawSliderInt(1, 100, PLD_ST_HallowedGround_Health, "Player HP%", 200);

                    UserConfig.DrawHorizontalRadioButton(PLD_ST_HallowedGround_SubOption, "All Enemies",
                        "Uses Hallowed Ground regardless of targeted enemy type.", 1);

                    UserConfig.DrawHorizontalRadioButton(PLD_ST_HallowedGround_SubOption, "Bosses Only",
                        "Only uses Hallowed Ground when the targeted enemy is a boss.", 2);

                    break;

                case CustomComboPreset.PLD_AoE_AdvancedMode_HallowedGround:
                    UserConfig.DrawSliderInt(1, 100, PLD_AoE_HallowedGround_Health, "Player HP%", 200);

                    UserConfig.DrawHorizontalRadioButton(PLD_AoE_HallowedGround_SubOption, "All Enemies",
                        "Uses Hallowed Ground regardless of targeted enemy type.", 1);

                    UserConfig.DrawHorizontalRadioButton(PLD_AoE_HallowedGround_SubOption, "Bosses Only",
                        "Only uses Hallowed Ground when the targeted enemy is a boss.", 2);

                    break;

                // Intervene
                case CustomComboPreset.PLD_ST_AdvancedMode_Intervene:
                    UserConfig.DrawSliderInt(0, 1, PLD_Intervene_HoldCharges, "Charges", 200);
                    UserConfig.DrawChargePoolNote(Intervene, PLD_Intervene_HoldCharges);

                    UserConfig.DrawHorizontalRadioButton(PLD_Intervene_MeleeOnly, "Melee Range",
                        "Uses Intervene while within melee range.\n- May result in minor movement.", 1);

                    UserConfig.DrawHorizontalRadioButton(PLD_Intervene_MeleeOnly, "No Movement",
                        "Only uses Intervene when it would not result in movement.\n- Requires target to be within zero distance.", 2);

                    break;

                case CustomComboPreset.PLD_AoE_AdvancedMode_Intervene:
                    UserConfig.DrawSliderInt(0, 1, PLD_AoE_Intervene_HoldCharges, "Charges", 200);
                    UserConfig.DrawChargePoolNote(Intervene, PLD_AoE_Intervene_HoldCharges);

                    UserConfig.DrawHorizontalRadioButton(PLD_AoE_Intervene_MeleeOnly, "Melee Range",
                        "Uses Intervene while within melee range.\n- May result in minor movement.", 1);

                    UserConfig.DrawHorizontalRadioButton(PLD_AoE_Intervene_MeleeOnly, "No Movement",
                        "Only uses Intervene when it would not result in movement.\n- Requires target to be within zero distance.", 2);

                    break;

                // Shield Lob
                case CustomComboPreset.PLD_ST_AdvancedMode_ShieldLob:
                    UserConfig.DrawHorizontalRadioButton(PLD_ShieldLob_SubOption, "Shield Lob Only",
                        "", 1);

                    UserConfig.DrawHorizontalRadioButton(PLD_ShieldLob_SubOption, "Add Holy Spirit",
                        "Attempts to hardcast Holy Spirit when not moving.\n- Requires sufficient MP to cast.", 2);

                    break;

                // MP Reservation
                case CustomComboPreset.PLD_ST_AdvancedMode_MP_Reserve:
                    UserConfig.DrawSliderInt(1000, 5000, PLD_ST_MP_Reserve, "Minimum MP", sliderIncrement: 100);

                    break;

                case CustomComboPreset.PLD_AoE_AdvancedMode_MP_Reserve:
                    UserConfig.DrawSliderInt(1000, 5000, PLD_AoE_MP_Reserve, "Minimum MP", sliderIncrement: 100);

                    break;

                // Requiescat Spender Feature
                case CustomComboPreset.PLD_Requiescat_Options:
                    UserConfig.DrawHorizontalRadioButton(PLD_Requiescat_SubOption, "Normal Behavior",
                        "", 1);

                    UserConfig.DrawHorizontalRadioButton(PLD_Requiescat_SubOption, "Add Fight or Flight",
                        "Adds Fight or Flight to the normal logic.\n- Requires Requiescat to be ready.", 2);

                    break;

                // Spirits Within / Circle of Scorn Feature
                case CustomComboPreset.PLD_SpiritsWithin:
                    UserConfig.DrawHorizontalRadioButton(PLD_SpiritsWithin_SubOption, "Normal Behavior",
                        "", 1);

                    UserConfig.DrawHorizontalRadioButton(PLD_SpiritsWithin_SubOption, "Add Drift Prevention",
                        "Prevents Spirits Within and Circle of Scorn from drifting.\n- Actions must be used within 5 seconds of each other.", 2);

                    break;

                // Retarget Clemency Feature
                case CustomComboPreset.PLD_RetargetClemency_LowHP:
                    UserConfig.DrawSliderInt(1, 100, PLD_RetargetClemency_Health, "Player HP%", 200);

                    break;

                // Variant Cure Feature
                case CustomComboPreset.PLD_Variant_Cure:
                    UserConfig.DrawSliderInt(1, 100, PLD_VariantCure, "Player HP%", 200);
                    ImGui.TextDisabled("設為 1（出廠值）＝30");

                    break;

                // Simple ST Mitigations Option
                case CustomComboPreset.PLD_ST_SimpleMode:
                    UserConfig.DrawHorizontalRadioButton(PLD_ST_MitsOptions,
                        "Include Mitigations",
                        "Enables the use of mitigations in Simple Mode.", 0);

                    UserConfig.DrawHorizontalRadioButton(PLD_ST_MitsOptions,
                        "Exclude Mitigations",
                        "Disables the use of mitigations in Simple Mode.", 1);
                    UserConfig.DrawSliderInt(0, 75, PLD_ST_Simple_FoFTrashFloor, FoFTrashFloorLabel);
                    break;

                // Simple AoE Mitigations Option
                case CustomComboPreset.PLD_AoE_SimpleMode:
                    UserConfig.DrawHorizontalRadioButton(PLD_AoE_MitsOptions,
                        "Include Mitigations",
                        "Enables the use of mitigations in Simple Mode.", 0);

                    UserConfig.DrawHorizontalRadioButton(PLD_AoE_MitsOptions,
                        "Exclude Mitigations",
                        "Disables the use of mitigations in Simple Mode.", 1);
                    UserConfig.DrawSliderInt(0, 75, PLD_AoE_Simple_FoFTrashFloor, FoFTrashFloorLabel);
                    break;

                case CustomComboPreset.PLD_RetargetSheltron_TT:
                    ImGui.Indent();
                    ImGuiEx.TextWrapped(ImGuiColors.DalamudGrey,
                        "注意：如果你是副坦，並希望對自己使用盾陣，建議透過“一鍵減傷”功能或循環中的盾陣選項來實現。\n" +
                        "你也可以在隊伍列表中滑鼠懸停自己來釋放盾陣。\n" +
                        "如果不這樣做，干預將會替換連擊，並施放到主坦克身上。\n" +
                        "如果你不打算用這些功能來進行個人減傷，建議不要啟用此選項。");
                    ImGui.Unindent();
                    break;
                case CustomComboPreset.PLD_RetargetShieldBash:
                    UserConfig.DrawAdditionalBoolChoice(Config.PLD_RetargetStunLockout, "鎖定技能", "如果沒有可被眩暈的目標，則用狂怒劍鎖定該技能");
                    if (Config.PLD_RetargetStunLockout)
                        UserConfig.DrawSliderInt(1, 3, Config.PLD_RetargetShieldBash_Strength, "在眩暈已被施加指定次數後鎖定", 200);
                    break;

                #region One-Button Mitigation

                case CustomComboPreset.PLD_Mit_HallowedGround_Max:
                    UserConfig.DrawDifficultyMultiChoice(
                        PLD_Mit_HallowedGround_Max_Difficulty,
                        PLD_Mit_HallowedGround_Max_DifficultyListSet,
                        "Select what difficulties Hallowed Ground should be used in:"
                    );

                    UserConfig.DrawSliderInt(1, 100, PLD_Mit_HallowedGround_Max_Health,
                        "Player HP% to be \nless than or equal to:",
                        200, SliderIncrements.Fives);
                    break;

                case CustomComboPreset.PLD_Mit_Sheltron:
                    UserConfig.DrawPriorityInput(PLD_Mit_Priorities,
                        numberMitigationOptions, 0,
                        "Sheltron Priority:");
                    break;

                case CustomComboPreset.PLD_Mit_Reprisal:
                    UserConfig.DrawPriorityInput(PLD_Mit_Priorities,
                        numberMitigationOptions, 1,
                        "Reprisal Priority:");
                    break;

                case CustomComboPreset.PLD_Mit_DivineVeil:
                    ImGui.Indent();
                    UserConfig.DrawHorizontalRadioButton(
                        PLD_Mit_DivineVeil_PartyRequirement,
                        "Require party",
                        "Will not use Divine Veil unless there are 2 or more party members.",
                        outputValue: (int)PartyRequirement.Yes);
                    UserConfig.DrawHorizontalRadioButton(
                        PLD_Mit_DivineVeil_PartyRequirement,
                        "Use Always",
                        "Will not require a party for Divine Veil.",
                        outputValue: (int)PartyRequirement.No);
                    ImGui.Unindent();

                    ImGui.NewLine();
                    UserConfig.DrawPriorityInput(PLD_Mit_Priorities,
                        numberMitigationOptions, 2,
                        "Divine Veil Priority:");
                    break;

                case CustomComboPreset.PLD_Mit_Rampart:
                    UserConfig.DrawSliderInt(1, 100, PLD_Mit_Rampart_Health,
                        "HP% to use at or below (100 = Disable check)",
                        sliderIncrement: SliderIncrements.Ones);

                    UserConfig.DrawPriorityInput(PLD_Mit_Priorities,
                        numberMitigationOptions, 3,
                        "Rampart Priority:");
                    break;

                case CustomComboPreset.PLD_Mit_Sentinel:
                    UserConfig.DrawSliderInt(1, 100, PLD_Mit_Sentinel_Health,
                        "HP% to use at or below (100 = Disable check)",
                        sliderIncrement: SliderIncrements.Ones);

                    UserConfig.DrawPriorityInput(PLD_Mit_Priorities,
                        numberMitigationOptions, 4,
                        "Sentinel Priority:");
                    break;

                case CustomComboPreset.PLD_Mit_ArmsLength:
                    ImGui.Indent();
                    UserConfig.DrawHorizontalRadioButton(
                        PLD_Mit_ArmsLength_Boss, "All Enemies",
                        "Will use Arm's Length regardless of the type of enemy.",
                        outputValue: (int)BossAvoidance.Off, itemWidth: 125f);
                    UserConfig.DrawHorizontalRadioButton(
                        PLD_Mit_ArmsLength_Boss, "Avoid Bosses",
                        "Will try not to use Arm's Length when in a boss fight.",
                        outputValue: (int)BossAvoidance.On, itemWidth: 125f);
                    ImGui.Unindent();

                    ImGui.NewLine();
                    UserConfig.DrawSliderInt(0, 3, PLD_Mit_ArmsLength_EnemyCount,
                        "How many enemies should be nearby? (0 = No Requirement)");

                    UserConfig.DrawPriorityInput(PLD_Mit_Priorities,
                        numberMitigationOptions, 5,
                        "Arm's Length Priority:");
                    break;

                case CustomComboPreset.PLD_Mit_Bulwark:
                    UserConfig.DrawSliderInt(1, 100, PLD_Mit_Bulwark_Health,
                        "HP% to use at or below (100 = Disable check)",
                        sliderIncrement: SliderIncrements.Ones);

                    UserConfig.DrawPriorityInput(PLD_Mit_Priorities,
                        numberMitigationOptions, 6,
                        "Bulwark Priority:");
                    break;

                case CustomComboPreset.PLD_Mit_HallowedGround:
                    UserConfig.DrawDifficultyMultiChoice(
                        PLD_Mit_HallowedGround_Difficulty,
                        PLD_Mit_HallowedGround_DifficultyListSet,
                        "Select what difficulties Hallowed Ground should be used in:"
                    );

                    UserConfig.DrawSliderInt(1, 100, PLD_Mit_HallowedGround_Health,
                        "HP% to use at or below",
                        sliderIncrement: SliderIncrements.Ones);

                    UserConfig.DrawPriorityInput(PLD_Mit_Priorities,
                        numberMitigationOptions, 7,
                        "Hallowed Ground Priority:");
                    break;

                case CustomComboPreset.PLD_Mit_Clemency:
                    UserConfig.DrawSliderInt(1, 100, PLD_Mit_Clemency_Health,
                        "HP% to use at or below (100 = Disable check)",
                        sliderIncrement: SliderIncrements.Ones);

                    UserConfig.DrawPriorityInput(PLD_Mit_Priorities,
                        numberMitigationOptions, 8,
                        "Clemency Priority:");
                    break;

                    #endregion
            }
        }
    }
}
