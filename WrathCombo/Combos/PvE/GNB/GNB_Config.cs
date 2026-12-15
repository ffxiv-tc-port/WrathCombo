using Dalamud.Bindings.ImGui;
using ECommons.LanguageHelpers;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using WrathCombo.Window.Functions;
using BossAvoidance = WrathCombo.Combos.PvE.All.Enums.BossAvoidance;
using PartyRequirement = WrathCombo.Combos.PvE.All.Enums.PartyRequirement;

namespace WrathCombo.Combos.PvE;

internal partial class GNB
{
    internal static class Config
    {
        public static UserInt
            GNB_Opener_StartChoice = new ("GNB_Opener_StartChoice", 0),
            GNB_Opener_NM = new("GNB_Opener_NM", 0),
            GNB_ST_MitsOptions = new("GNB_ST_MitsOptions", 0),
            GNB_ST_Simple_NMTrashFloor = new("GNB_ST_Simple_NMTrashFloor", 25),
            GNB_ST_Corundum_Health = new("GNB_ST_CorundumOption", 90),
            GNB_ST_Corundum_SubOption = new("GNB_ST_Corundum_Option", 0),
            GNB_ST_Aurora_Health = new("GNB_ST_Aurora_Health", 99),
            GNB_ST_Aurora_Charges = new("GNB_ST_Aurora_Charges", 0),
            GNB_ST_Aurora_SubOption = new("GNB_ST_Aurora_Option", 0),
            GNB_ST_Rampart_Health = new("GNB_ST_Rampart_Health", 80),
            GNB_ST_Rampart_SubOption = new("GNB_ST_Rampart_Option", 0),
            GNB_ST_Camouflage_Health = new("GNB_ST_Camouflage_Health", 70),
            GNB_ST_Camouflage_SubOption = new("GNB_ST_Camouflage_Option", 0),
            GNB_ST_Nebula_Health = new("GNB_ST_Nebula_Health", 60),
            GNB_ST_Nebula_SubOption = new("GNB_ST_Nebula_Option", 0),
            GNB_ST_Superbolide_Health = new("GNB_ST_Superbolide_Health", 30),
            GNB_ST_Superbolide_SubOption = new("GNB_ST_Superbolide_Option", 0),
            GNB_ST_Reprisal_Health = new("GNB_ST_Reprisal_Health", 0),
            GNB_ST_Reprisal_SubOption = new("GNB_ST_Reprisal_Option", 0),
            GNB_ST_ArmsLength_Health = new("GNB_ST_ArmsLength_Health", 0),
            GNB_ST_NoMercyStop = new("GNB_ST_NoMercyStop", 5),
            GNB_ST_NoMercy_SubOption = new("GNB_ST_NoMercy_SubOption", 1),
            GNB_ST_Overcap_Choice = new("GNB_ST_Overcap_Choice", 0),
            GNB_AoE_MitsOptions = new("GNB_AoE_MitsOptions", 0),
            GNB_AoE_Corundum_Health = new("GNB_AoE_CorundumOption", 90),
            GNB_AoE_Corundum_SubOption = new("GNB_AoE_Corundum_Option", 0),
            GNB_AoE_Aurora_Health = new("GNB_AoE_Aurora_Health", 99),
            GNB_AoE_Aurora_Charges = new("GNB_AoE_Aurora_Charges", 0),
            GNB_AoE_Aurora_SubOption = new("GNB_AoE_Aurora_Option", 0),
            GNB_AoE_Rampart_Health = new("GNB_AoE_Rampart_Health", 80),
            GNB_AoE_Rampart_SubOption = new("GNB_AoE_Rampart_Option", 10),
            GNB_AoE_Camouflage_Health = new("GNB_AoE_Camouflage_Health", 80),
            GNB_AoE_Camouflage_SubOption = new("GNB_AoE_Camouflage_Option", 0),
            GNB_AoE_Nebula_Health = new("GNB_AoE_Nebula_Health", 60),
            GNB_AoE_Nebula_SubOption = new("GNB_AoE_Nebula_Option", 0),
            GNB_AoE_Superbolide_Health = new("GNB_AoE_Superbolide_Health", 30),
            GNB_AoE_Superbolide_SubOption = new("GNB_AoE_Superbolide_Option", 0),
            GNB_AoE_Reprisal_Health = new("GNB_AoE_Reprisal_Health", 0),
            GNB_AoE_Reprisal_SubOption = new("GNB_AoE_Reprisal_Option", 0),
            GNB_AoE_ArmsLength_Health = new("GNB_AoE_ArmsLength_Health", 0),
            GNB_AoE_FatedCircle_BurstStrike = new("GNB_AoE_FatedCircle_BurstStrike", 1),
            GNB_AoE_Overcap_Choice = new("GNB_AoE_Overcap_Choice", 0),
            GNB_AoE_NoMercyStop = new("GNB_AoE_NoMercyStop", 5),
            GNB_NM_Features_Weave = new("GNB_NM_Feature_Weave", 0),
            GNB_GF_Features_Choice = new("GNB_GF_Choice", 0),
            GNB_GF_Overcap_Choice = new("GNB_GF_Overcap_Choice", 0),
            GNB_ST_Balance_Content = new("GNB_ST_Balance_Content", 1),
            GNB_Mit_Superbolide_Health = new("GNB_Mit_Superbolide_Health", 30),
            GNB_Mit_Corundum_Health = new("GNB_Mit_Corundum_Health", 60),
            GNB_Mit_Aurora_Charges = new("GNB_Mit_Aurora_Charges", 0),
            GNB_Mit_Aurora_Health = new("GNB_Mit_Aurora_Health", 60),
            GNB_Mit_HeartOfLight_PartyRequirement = new("GNB_Mit_HeartOfLight_PartyRequirement", (int)PartyRequirement.Yes),
            GNB_Mit_Rampart_Health = new("GNB_Mit_Rampart_Health", 65),
            GNB_Mit_ArmsLength_Boss = new("GNB_Mit_ArmsLength_Boss", (int)BossAvoidance.On),
            GNB_Mit_ArmsLength_EnemyCount = new("GNB_Mit_ArmsLength_EnemyCount", 0),
            GNB_Mit_Nebula_Health = new("GNB_Mit_Nebula_Health", 50),
            GNB_VariantCure = new("GNB_VariantCure"),
            GNB_Bozja_LostCure_Health = new("GNB_Bozja_LostCure_Health", 50),
            GNB_Bozja_LostCure2_Health = new("GNB_Bozja_LostCure2_Health", 50),
            GNB_Bozja_LostCure3_Health = new("GNB_Bozja_LostCure3_Health", 50),
            GNB_Bozja_LostCure4_Health = new("GNB_Bozja_LostCure4_Health", 50),
            GNB_Bozja_LostAethershield_Health = new("GNB_Bozja_LostAethershield_Health", 70),
            GNB_Bozja_LostReraise_Health = new("GNB_Bozja_LostReraise_Health", 10),
            GNB_Burst_HoldFrom = new("GNB_Burst_HoldFrom", 40),
            GNB_Burst_BurstAt = new("GNB_Burst_BurstAt", 15);

        public static UserBool
            GNB_Burst_Participate = new("GNB_Burst_Participate", true),
            GNB_ST_NoMercy_RangeCheck = new("GNB_ST_NoMercy_RangeCheck", true),
            GNB_AoE_NoMercy_Immediate = new("GNB_AoE_NoMercy_Immediate", true),
            GNB_AoE_Adv_GnashingFang = new("GNB_AoE_Adv_GnashingFang", true),
            GNB_AoE_Adv_PreFCOvercapBS = new("GNB_AoE_Adv_PreFCOvercapBS", true);

        public static UserIntArray
            GNB_Mit_Priorities = new("GNB_Mit_Priorities");

        public static UserBoolArray
            GNB_Mit_Superbolide_Difficulty = new("GNB_Mit_Superbolide_Difficulty", [true, false]),
            GNB_Burst_Hold = new("GNB_Burst_Hold", BurstJobKit.DefaultMask(GnbBurstPolicy.Profile));

        public static readonly ContentCheck.ListSet GNB_Mit_Superbolide_DifficultyListSet = ContentCheck.ListSet.Halved;

        private const int NumMitigationOptions = 8;

        private static void DrawBurstOptions() =>
            BurstJobSettingsUi.Draw(GNB_Burst_Participate, GNB_Burst_HoldFrom, GNB_Burst_BurstAt, GNB_Burst_Hold,
                GnbBurstPolicy.Profile.Slots.Length,
                [
                    new((int)GnbBurstPolicy.Slot.NoMercy, NoMercy.ActionName(),
                        "整段扣住，爆發時立刻插：不等晶壤，也不套「目標血量低於多少不開」與「首領戰才開」。距離 5 米內照舊。"),
                    new((int)GnbBurstPolicy.Slot.Bloodfest, Bloodfest.ActionName(),
                        "整段扣住，爆發時照常在晶壤用完時放。"),
                    new((int)GnbBurstPolicy.Slot.GnashingFang, GnashingFang.ActionName(),
                        "整段扣住，爆發時接在無情之後打；之後的猛獸爪、凶禽爪與續劍照常。\n" +
                        "沒勾而無情扣著時照冷卻放（不再等無情）。"),
                    new((int)GnbBurstPolicy.Slot.DoubleDown, DoubleDown.ActionName(),
                        "整段扣住，爆發時在無情中打。沒勾而無情扣著時照冷卻放。"),
                    new((int)GnbBurstPolicy.Slot.BowShock, BowShock.ActionName(),
                        "整段扣住，爆發時立刻放。沒勾而無情扣著時照冷卻放。"),
                    new((int)GnbBurstPolicy.Slot.DangerZone, $"{DangerZone.ActionName()}／{BlastingZone.ActionName()}",
                        "預設不勾：冷卻 30 秒，保留 100 秒約少放 3 次，划不來。\n" +
                        "沒勾時，無情扣著的期間照冷卻放（不再等無情）。"),
                    new((int)GnbBurstPolicy.Slot.Cartridges, $"{BurstStrike.ActionName()}／{FatedCircle.ActionName()}",
                        "晶壤存到爆發；滿了（下一個連擊會溢出）照現行規則打爆發擊。爆發時在無情中把晶壤打完。"),
                ],
                "絕槍戰士：死者宮殿 51 層以上同步 60 級，會扣的是無情、烈牙與晶壤（血壤、弓形衝波、倍攻學不到）。\n" +
                "減傷、下踢的首領防護、極光保留次數在爆發時照常。簡易模式照各項預設勾選。");

        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                #region Single-Target
                case CustomComboPreset.GNB_ST_Advanced:
                    DrawBurstOptions();
                    break;

                case CustomComboPreset.GNB_ST_Opener:
                    UserConfig.DrawHorizontalRadioButton(GNB_Opener_NM,
                        $"Normal {NoMercy.ActionName()}", "Uses ?? normally in all openers".Loc(NoMercy.ActionName()), 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_Opener_NM,
                        $"Early {NoMercy.ActionName()}", "Uses ?? as soon as possible in all openers".Loc(NoMercy.ActionName()), 1);
                    
                    if (UserConfig.DrawHorizontalRadioButton(GNB_Opener_StartChoice,
                        $"Normal Opener", $"Starts opener with {LightningShot.ActionName()}", 0))
                    {
                        if (!CustomComboFunctions.InCombat())
                            Opener().OpenerStep = 1;
                    }    
                    UserConfig.DrawHorizontalRadioButton(GNB_Opener_StartChoice,
                        $"Early Opener", $"Starts opener with {KeenEdge.ActionName()} instead, skipping {LightningShot.ActionName()}", 1);
                    
                    UserConfig.DrawBossOnlyChoice(GNB_ST_Balance_Content);
                    break;

                case CustomComboPreset.GNB_ST_NoMercy:
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_NoMercy_SubOption,
                        "一律看血量", $"不論是不是首領戰，目標血量低於下方設定值就不開{CustomComboFunctions.GetActionName(NoMercy)}。", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_NoMercy_SubOption,
                        "首領戰不看血量", $"首領戰照冷卻開{CustomComboFunctions.GetActionName(NoMercy)}；首領戰以外才看下方的血量設定。", 1);
                    
                    UserConfig.DrawSliderInt(0, 75, GNB_ST_NoMercyStop,
                        " 若目標HP%低於設定值則停止使用。\n  設為0以禁用此功能");
                    UserConfig.DrawAdditionalBoolChoice(GNB_ST_NoMercy_RangeCheck, "目標 5 米內才開",
                        $"與簡易模式相同：離目標超過 5 米（還在接近、被擊退）時不開{NoMercy.ActionName()}，免得爆發窗空轉。");
                    break;

                case CustomComboPreset.GNB_ST_BurstStrike:
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_Overcap_Choice,
                        "包含溢位保護", "Includes ?? to prevent overcapping on cartridges".Loc(BurstStrike.ActionName()), 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_Overcap_Choice,
                        "不包含溢位保護", "Excludes ??, regardless of cartridge count".Loc(BurstStrike.ActionName()), 1);
                    break;
                #endregion

                #region AoE
                case CustomComboPreset.GNB_AoE_Advanced:
                    UserConfig.DrawAdditionalBoolChoice(GNB_AoE_Adv_GnashingFang,
                        $"{GnashingFang.ActionName()}與{Continuation.ActionName()}",
                        $"與簡易模式相同：{NoMercy.ActionName()}中身邊 3 隻以內時打{GnashingFang.ActionName()}並接完後續兩段，" +
                        $"能插時放{Continuation.ActionName()}（含{Hypervelocity.ActionName()}）。\n" +
                        $"單體開的連段切到範圍時也會接下去。");
                    break;

                case CustomComboPreset.GNB_AoE_NoMercy:
                    UserConfig.DrawSliderInt(0, 75, GNB_AoE_NoMercyStop,
                        " 若目標HP%低於設定值則停止使用。\n 設為0以禁用此功能");
                    UserConfig.DrawAdditionalBoolChoice(GNB_AoE_NoMercy_Immediate, "一轉好就開",
                        $"與簡易模式相同：{NoMercy.ActionName()}冷卻好、能插就開。\n" +
                        $"關＝沿用單體的時機（看晶壤數、晚插窗），會晚一點。");
                    break;

                case CustomComboPreset.GNB_AoE_FatedCircle:
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_Overcap_Choice,
                        "包含溢位保護", "Includes ?? to prevent overcapping on cartridges".Loc(FatedCircle.ActionName()), 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_Overcap_Choice,
                        "不包含溢位保護", "Excludes ??, regardless of cartridge count".Loc(FatedCircle.ActionName()), 1);
                    ImGui.Spacing();
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_FatedCircle_BurstStrike,
                        "包含爆發擊", "When ?? is unavailable, uses ?? instead".Loc(FatedCircle.ActionName(), BurstStrike.ActionName()), 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_FatedCircle_BurstStrike,
                        "不包含爆發擊", "When ?? is unavailable, does not use ??".Loc(FatedCircle.ActionName(), BurstStrike.ActionName()), 1);
                    ImGui.Spacing();
                    UserConfig.DrawAdditionalBoolChoice(GNB_AoE_Adv_PreFCOvercapBS,
                        $"學會{FatedCircle.ActionName()}前，快溢出時打{BurstStrike.ActionName()}",
                        $"與簡易模式相同：72 級前下一下連擊會讓晶壤溢出時，改打{BurstStrike.ActionName()}（上方選「包含溢位保護」時才生效）。\n" +
                        $"不受「不包含爆發擊」影響；其餘時候照上方選項。");
                    break;
                #endregion

                #region Mitigations
                case CustomComboPreset.GNB_ST_Corundum:
                    UserConfig.DrawSliderInt(1, 100, GNB_ST_Corundum_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_Corundum_SubOption,
                        "All Enemies", $"Uses {HeartOfCorundum.ActionName()} regardless of targeted enemy type.", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_Corundum_SubOption,
                        "Bosses Only", $"Only ses {HeartOfCorundum.ActionName()} when the targeted enemy is a boss.", 1);
                    break;

                case CustomComboPreset.GNB_AoE_Corundum:
                    UserConfig.DrawSliderInt(1, 100, GNB_AoE_Corundum_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_Corundum_SubOption,
                        "All Enemies", $"Uses {HeartOfCorundum.ActionName()} regardless of targeted enemy type.", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_Corundum_SubOption,
                        "Bosses Only", $"Only uses {HeartOfCorundum.ActionName()} when the targeted enemy is a boss.", 1);
                    break;

                case CustomComboPreset.GNB_ST_Aurora:
                    UserConfig.DrawSliderInt(1, 100, GNB_ST_Aurora_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    UserConfig.DrawSliderInt(0, 1, GNB_ST_Aurora_Charges,
                        "How many charges to keep ready?\n (0 = Use All)");
                    UserConfig.DrawChargePoolNote(Aurora, GNB_ST_Aurora_Charges);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_Aurora_SubOption,
                        "All Enemies", $"Uses {Aurora.ActionName()} regardless of targeted enemy type.", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_Aurora_SubOption,
                        "Bosses Only", $"Only uses {Aurora.ActionName()} when the targeted enemy is a boss.", 1);
                    break;

                case CustomComboPreset.GNB_AoE_Aurora:
                    UserConfig.DrawSliderInt(1, 100, GNB_AoE_Aurora_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    UserConfig.DrawSliderInt(0, 1, GNB_AoE_Aurora_Charges,
                        "How many charges to keep ready?\n (0 = Use All)");
                    UserConfig.DrawChargePoolNote(Aurora, GNB_AoE_Aurora_Charges);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_Aurora_SubOption,
                        "All Enemies", $"Uses {Aurora.ActionName()} regardless of targeted enemy type.", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_Aurora_SubOption,
                        "Bosses Only", $"Only uses {Aurora.ActionName()} when the targeted enemy is a boss.", 1);
                    break;

                case CustomComboPreset.GNB_ST_Rampart:
                    UserConfig.DrawSliderInt(1, 100, GNB_ST_Rampart_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_Rampart_SubOption,
                        "All Enemies", $"Uses {Role.Rampart.ActionName()} regardless of targeted enemy type.", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_Rampart_SubOption,
                        "Bosses Only", $"Only uses {Role.Rampart.ActionName()} when the targeted enemy is a boss.", 1);
                    break;

                case CustomComboPreset.GNB_AoE_Rampart:
                    UserConfig.DrawSliderInt(1, 100, GNB_AoE_Rampart_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_Rampart_SubOption,
                        "All Enemies", $"Uses {Role.Rampart.ActionName()} regardless of targeted enemy type.", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_Rampart_SubOption,
                        "Bosses Only", $"Only uses {Role.Rampart.ActionName()} when the targeted enemy is a boss.", 1);
                    ImGui.TextDisabled("兩項都沒選（出廠值）＝全部敵人");
                    break;

                case CustomComboPreset.GNB_ST_Camouflage:
                    UserConfig.DrawSliderInt(1, 100, GNB_ST_Camouflage_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_Camouflage_SubOption,
                        "All Enemies", $"Uses {Camouflage.ActionName()} regardless of targeted enemy type.", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_Camouflage_SubOption,
                        "Bosses Only", $"Only uses {Camouflage.ActionName()} when the targeted enemy is a boss.", 1);
                    break;

                case CustomComboPreset.GNB_AoE_Camouflage:
                    UserConfig.DrawSliderInt(1, 100, GNB_AoE_Camouflage_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_Camouflage_SubOption,
                        "All Enemies", $"Uses {Camouflage.ActionName()} regardless of targeted enemy type.", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_Camouflage_SubOption,
                        "Bosses Only", $"Only uses {Camouflage.ActionName()} when the targeted enemy is a boss.", 1);
                    break;

                case CustomComboPreset.GNB_ST_Nebula:
                    UserConfig.DrawSliderInt(1, 100, GNB_ST_Nebula_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_Nebula_SubOption,
                        "All Enemies", $"Uses {Nebula.ActionName()} regardless of targeted enemy type.", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_Nebula_SubOption,
                        "Bosses Only", $"Only uses {Nebula.ActionName()} when the targeted enemy is a boss.", 1);
                    break;

                case CustomComboPreset.GNB_AoE_Nebula:
                    UserConfig.DrawSliderInt(1, 100, GNB_AoE_Nebula_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_Nebula_SubOption,
                        "All Enemies", $"Uses {Nebula.ActionName()} regardless of targeted enemy type.", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_Nebula_SubOption,
                        "Bosses Only", $"Only uses {Nebula.ActionName()} when the targeted enemy is a boss.", 1);
                    break;

                case CustomComboPreset.GNB_ST_Superbolide:
                    UserConfig.DrawSliderInt(1, 100, GNB_ST_Superbolide_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_Superbolide_SubOption,
                        "All Enemies", $"Uses {Superbolide.ActionName()} regardless of targeted enemy type.", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_Superbolide_SubOption,
                        "Bosses Only", $"Only uses {Superbolide.ActionName()} when the targeted enemy is a boss.", 1);
                    break;

                case CustomComboPreset.GNB_AoE_Superbolide:
                    UserConfig.DrawSliderInt(1, 100, GNB_AoE_Superbolide_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_Superbolide_SubOption,
                        "All Enemies", $"Uses {Superbolide.ActionName()} regardless of targeted enemy type.", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_Superbolide_SubOption,
                        "Bosses Only", $"Only uses {Superbolide.ActionName()} when the targeted enemy is a boss.", 1);
                    break;

                case CustomComboPreset.GNB_ST_Reprisal:
                    UserConfig.DrawSliderInt(1, 100, GNB_ST_Reprisal_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_Reprisal_SubOption,
                        "All Enemies", $"Uses {Role.Reprisal.ActionName()} regardless of targeted enemy type.", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_Reprisal_SubOption,
                        "Bosses Only", $"Only uses {Role.Reprisal.ActionName()} when the targeted enemy is a boss.", 1);
                    ImGui.TextDisabled("設為 1（出廠值）＝沿用簡易模式的 90；有隊伍的首領戰不看血量，改配合 BMR 全體傷害預告放；單人照舊看血量");
                    break;

                case CustomComboPreset.GNB_AoE_Reprisal:
                    UserConfig.DrawSliderInt(1, 100, GNB_AoE_Reprisal_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_Reprisal_SubOption,
                        "All Enemies", $"Uses {Role.Reprisal.ActionName()} regardless of targeted enemy type.", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_Reprisal_SubOption,
                        "Bosses Only", $"Only uses {Role.Reprisal.ActionName()} when the targeted enemy is a boss.", 1);
                    ImGui.TextDisabled("設為 1（出廠值）＝沿用簡易模式的 90；有隊伍的首領戰不看血量，改配合 BMR 全體傷害預告放；單人照舊看血量");
                    break;

                case CustomComboPreset.GNB_ST_ArmsLength:
                    UserConfig.DrawSliderInt(1, 100, GNB_ST_ArmsLength_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    ImGui.TextDisabled("設為 1（出廠值）＝80");
                    break;

                case CustomComboPreset.GNB_AoE_ArmsLength:
                    UserConfig.DrawSliderInt(1, 100, GNB_AoE_ArmsLength_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    ImGui.TextDisabled("設為 1（出廠值）＝80");
                    break;

                #region One-Button Mitigation

                case CustomComboPreset.GNB_Mit_Superbolide_Max:
                    UserConfig.DrawDifficultyMultiChoice(GNB_Mit_Superbolide_Difficulty, GNB_Mit_Superbolide_DifficultyListSet,
                        "Select what difficulties Superbolide should be used in:");
                    UserConfig.DrawSliderInt(1, 100, GNB_Mit_Superbolide_Health, "Player HP% to be \nless than or equal to:", 200, SliderIncrements.Fives);
                    break;

                case CustomComboPreset.GNB_Mit_Corundum:
                    UserConfig.DrawSliderInt(1, 100, GNB_Mit_Corundum_Health,
                        "HP% to use at or below (100 = Disable check)",
                        sliderIncrement: SliderIncrements.Ones);
                    UserConfig.DrawPriorityInput(GNB_Mit_Priorities, NumMitigationOptions, 0,
                        "Heart of Corundum Priority:");
                    break;

                case CustomComboPreset.GNB_Mit_Aurora:
                    UserConfig.DrawSliderInt(0, 1, GNB_Mit_Aurora_Charges,
                        "How many charges to keep ready?\n (0 = Use All)");
                    UserConfig.DrawChargePoolNote(Aurora, GNB_Mit_Aurora_Charges);
                    UserConfig.DrawSliderInt(1, 100, GNB_Mit_Aurora_Health,
                        "HP% to use at or below (100 = Disable check)",
                        sliderIncrement: SliderIncrements.Ones);
                    UserConfig.DrawPriorityInput(GNB_Mit_Priorities, NumMitigationOptions, 1,
                        "Aurora Priority:");
                    break;

                case CustomComboPreset.GNB_Mit_Camouflage:
                    UserConfig.DrawPriorityInput(GNB_Mit_Priorities, NumMitigationOptions, 2,
                        "Camouflage Priority:");
                    break;

                case CustomComboPreset.GNB_Mit_Reprisal:
                    UserConfig.DrawPriorityInput(GNB_Mit_Priorities, NumMitigationOptions, 3,
                        "Reprisal Priority:");
                    break;

                case CustomComboPreset.GNB_Mit_HeartOfLight:
                    ImGui.Indent();
                    UserConfig.DrawHorizontalRadioButton(GNB_Mit_HeartOfLight_PartyRequirement,
                        "Require party", "Will not use Heart of Light unless there are 2 or more party members.",
                        (int)PartyRequirement.Yes);
                    UserConfig.DrawHorizontalRadioButton(GNB_Mit_HeartOfLight_PartyRequirement,
                        "Use Always", "Will not require a party for Heart of Light.",
                        (int)PartyRequirement.No);
                    ImGui.Unindent();
                    ImGui.NewLine();
                    UserConfig.DrawPriorityInput(GNB_Mit_Priorities, NumMitigationOptions, 4,
                        "Heart of Light Priority:");
                    break;

                case CustomComboPreset.GNB_Mit_Rampart:
                    UserConfig.DrawSliderInt(1, 100, GNB_Mit_Rampart_Health,
                        "HP% to use at or below (100 = Disable check)",
                        sliderIncrement: SliderIncrements.Ones);
                    UserConfig.DrawPriorityInput(GNB_Mit_Priorities, NumMitigationOptions, 5,
                        "Rampart Priority:");
                    break;

                case CustomComboPreset.GNB_Mit_ArmsLength:
                    ImGui.Indent();
                    UserConfig.DrawHorizontalRadioButton(GNB_Mit_ArmsLength_Boss, 
                        "All Enemies", "Will use Arm's Length regardless of the type of enemy.",
                        (int)BossAvoidance.Off, 125f);
                    UserConfig.DrawHorizontalRadioButton(
                        GNB_Mit_ArmsLength_Boss, 
                        "Avoid Bosses", "Will try not to use Arm's Length when in a boss fight.",
                        (int)BossAvoidance.On, 125f);
                    ImGui.Unindent();
                    ImGui.NewLine();
                    UserConfig.DrawSliderInt(0, 3, GNB_Mit_ArmsLength_EnemyCount,
                        "How many enemies should be nearby? (0 = No Requirement)");
                    UserConfig.DrawPriorityInput(GNB_Mit_Priorities, NumMitigationOptions, 6,
                        "Arm's Length Priority:");
                    break;

                case CustomComboPreset.GNB_Mit_Nebula:
                    UserConfig.DrawSliderInt(1, 100, GNB_Mit_Nebula_Health,
                        "HP% to use at or below (100 = Disable check)",
                        sliderIncrement: SliderIncrements.Ones);
                    UserConfig.DrawPriorityInput(GNB_Mit_Priorities, NumMitigationOptions, 7,
                        "Nebula Priority:");
                    break;
                #endregion

                #endregion

                #region Other
                case CustomComboPreset.GNB_NM_Features:
                    UserConfig.DrawHorizontalRadioButton(GNB_NM_Features_Weave,
                        "Weave-Only", "Uses cooldowns only when inside a weave window (excludes No Mercy)", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_NM_Features_Weave,
                        "On Cooldown", "Uses cooldowns as soon as possible", 1);
                    break;

                case CustomComboPreset.GNB_GF_Features:
                    UserConfig.DrawHorizontalRadioButton(GNB_GF_Features_Choice,
                        "Replace Gnashing Fang", $"Use this feature as intended on {GnashingFang.ActionName()}", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_GF_Features_Choice,
                        "Replace No Mercy", $"Use this feature instead on {NoMercy.ActionName()}\nWARNING: This WILL conflict with 'No Mercy Features'!", 1);
                    break;

                case CustomComboPreset.GNB_GF_BurstStrike:
                    UserConfig.DrawHorizontalRadioButton(GNB_GF_Overcap_Choice,
                        "包含溢位保護", "Includes ?? to prevent overcapping on cartridges".Loc(BurstStrike.ActionName()), 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_GF_Overcap_Choice,
                        "不包含溢位保護", "Excludes ??, regardless of cartridge count".Loc(BurstStrike.ActionName()), 1);
                    break;

                case CustomComboPreset.GNB_ST_Simple:
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_MitsOptions,
                        "包含減傷", "在簡單模式下啟用減傷技能。", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_ST_MitsOptions,
                        "不包含減傷", "在簡單模式下禁用減傷技能。", 1);
                    UserConfig.DrawSliderInt(0, 75, GNB_ST_Simple_NMTrashFloor,
                        "非首領戰時，目標血量低於此值（%）就不開無情。\n首領戰不套用；設為 0＝不檢查");
                    break;

                case CustomComboPreset.GNB_AoE_Simple:
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_MitsOptions,
                        "包含減傷", "在簡單模式下啟用減傷技能。", 0);
                    UserConfig.DrawHorizontalRadioButton(GNB_AoE_MitsOptions,
                        "不包含減傷", "在簡單模式下禁用減傷技能。", 1);
                    break;

                case CustomComboPreset.GNB_Bozja_LostCure:
                    UserConfig.DrawSliderInt(1, 100, GNB_Bozja_LostCure_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    break;

                case CustomComboPreset.GNB_Bozja_LostCure2:
                    UserConfig.DrawSliderInt(1, 100, GNB_Bozja_LostCure2_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    break;

                case CustomComboPreset.GNB_Bozja_LostCure3:
                    UserConfig.DrawSliderInt(1, 100, GNB_Bozja_LostCure3_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    break;

                case CustomComboPreset.GNB_Bozja_LostCure4:
                    UserConfig.DrawSliderInt(1, 100, GNB_Bozja_LostCure4_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    break;

                case CustomComboPreset.GNB_Bozja_LostAethershield:
                    UserConfig.DrawSliderInt(1, 100, GNB_Bozja_LostAethershield_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    break;

                case CustomComboPreset.GNB_Bozja_LostReraise:
                    UserConfig.DrawSliderInt(1, 100, GNB_Bozja_LostReraise_Health,
                        "Player HP% to be \nless than or equal to:", 200);
                    break;

                case CustomComboPreset.GNB_Variant_Cure:
                    UserConfig.DrawSliderInt(1, 100, GNB_VariantCure,
                        "Player HP% to be \nless than or equal to:", 200);
                    ImGui.TextDisabled("設為 1（出廠值）＝30");
                    break;
                    #endregion
            }
        }
    }
}
