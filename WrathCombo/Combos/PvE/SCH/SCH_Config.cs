using System;
using ECommons.LanguageHelpers;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Style;
using Dalamud.Bindings.ImGui;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Window.Functions;
using static WrathCombo.Extensions.UIntExtensions;
using static WrathCombo.Window.Functions.SliderIncrements;
using static WrathCombo.Window.Functions.UserConfig;
namespace WrathCombo.Combos.PvE;

internal partial class SCH
{
    internal static class Config
    {
        private static void DrawDissipationOwnedNote()
        {
            if (!DpsDissipationOwns)
                return;
            ImGui.Indent();
            ImGui.TextColored(ImGuiColors.DalamudYellow, "輸出模式的「轉化當輸出技」開著：治療模式不會放轉化。");
            ImGui.Unindent();
        }

        private static void DrawBurstOptions()
        {
            bool dpsDissipation = CustomComboFunctions.IsEnabled(CustomComboPreset.SCH_ST_ADV_DPS_Dissipation) ||
                                  CustomComboFunctions.IsEnabled(CustomComboPreset.SCH_AoE_ADV_DPS_Dissipation);
            // 埋伏之毒刻意不畫：預備在身上一律照放，勾不勾結果相同。
            BurstJobSettingsUi.Draw(SCH_Burst_Row, SCH_Burst_HoldFrom, SCH_Burst_BurstAt, SCH_Burst_Hold, SchBurstPolicy.SlotCount,
            [
                new((int)SchBurstPolicy.Slot.ChainStratagem, ChainStratagem.ActionName(),
                    "保留期間不放（66 級起）。爆發時不看「目標血量低於多少不放」。"),
                new((int)SchBurstPolicy.Slot.EnergyDrain, EnergyDrain.ActionName(),
                    "保留期間只在乙太超流快轉好時清層（照常，免得乙太超流延後），不為轉化提早清層；\n" +
                    "爆發時有層數就放，也不等連環計。"),
                new((int)SchBurstPolicy.Slot.Dissipation, Dissipation.ActionName(),
                    "「轉化當輸出技」開著時才有作用：保留期間不放，爆發時拿 3 層打吸取能量。\n" +
                    "那個選項開著時治療模式本來就不放轉化。",
                    dpsDissipation, "「轉化當輸出技」沒開，這一項沒有作用"),
            ],
            "補血優先：治療模式（含生命活性法、治療的轉化）不受保留／爆發影響；乙太超流、毒化照一般循環。");
        }

        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                #region DPS
                case CustomComboPreset.SCH_ST_ADV_DPS_Balance_Opener:
                    DrawHorizontalRadioButton(SCH_ST_DPS_OpenerOption, "Dissipation First", "Uses Dissipation first, then Aetherflow", 0);
                    DrawHorizontalRadioButton(SCH_ST_DPS_OpenerOption, "Aetherflow First", "Uses Aetherflow first, then Dissipation", 1);
                    DrawBossOnlyChoice(SCH_ST_DPS_OpenerContent);
                    break;

                case CustomComboPreset.SCH_ST_ADV_DPS:
                    DrawHorizontalRadioButton(SCH_ST_DPS_Adv_Actions, "On Ruin/Broils", "Apply options to Ruin and all Broils.", 0,
                        descriptionColor:ImGuiColors.DalamudWhite);
                    DrawHorizontalRadioButton(SCH_ST_DPS_Adv_Actions, "On Bio/Bio II/Biolysis", "Apply options to Bio and Biolysis.", 1,
                        descriptionColor:ImGuiColors.DalamudWhite);
                    DrawHorizontalRadioButton(SCH_ST_DPS_Adv_Actions, "On Ruin II", "Apply options to Ruin II.", 2,
                        descriptionColor:ImGuiColors.DalamudWhite);
                    DrawBurstOptions();
                    break;
                
                case CustomComboPreset.SCH_ST_ADV_DPS_Lucid:
                    DrawSliderInt(4000, 9500, SCH_ST_DPS_LucidOption, "MP Threshold", 150, Hundreds);
                    break;

                case CustomComboPreset.SCH_ST_ADV_DPS_Bio:

                    DrawSliderInt(0, 50, SCH_DPS_BioOption, "Stop using at Enemy HP %. Set to Zero to disable this check.");

                    ImGui.Indent();

                    ImGui.TextColored(ImGuiColors.DalamudYellow, "選擇HP檢查可應用於哪種型別的敵人：");

                    DrawHorizontalRadioButton(SCH_DPS_BioSubOption,
                        "Non-Bosses", "Only applies the HP check above to non-bosses.\nAllows you to only stop DoTing early when it's not a boss.", 0);

                    DrawHorizontalRadioButton(SCH_DPS_BioSubOption,
                        "All Enemies", "Applies the HP check above to all enemies.", 1);

                    DrawRoundedSliderFloat(0, 4, SCH_DPS_BioUptime_Threshold, "重新應用DoT前剩餘秒數。設定為零以禁用此檢查。", digits: 1);

                    DrawAdditionalBoolChoice(SCH_DPS_BioTTK, "目標快死時不上毒化",
                        "照目標最近幾秒的掉血速度估計還能活幾秒，活不到毒化回本（比拿這個 GCD 打一發毀滅系多）就不上：\n" +
                        "25 級前約 23 秒、26～53 級約 11 秒、54～71 級 17～18 秒、72 級起 10～12 秒。\n" +
                        "首領戰、目標是首領、剛開打還估不出來時照舊上。");

                    ImGui.Unindent();

                    break;

                case CustomComboPreset.SCH_ST_ADV_DPS_ChainStrat:
                    
                    DrawSliderInt(0, 100, SCH_ST_DPS_ChainStratagemOption, "Stop using at Enemy HP%. Set to Zero to disable this check.");
                    
                    ImGui.Indent();
                    
                    ImGui.TextColored(ImGuiColors.DalamudYellow, "選擇HP檢查可應用於哪種型別的敵人：");
                    
                    DrawHorizontalRadioButton(SCH_ST_DPS_ChainStratagemSubOption,
                        "Non-Bosses", "Only applies the HP check above to non-bosses.\nAllows you to only stop DoTing early when it's not a boss.", 0);

                    DrawHorizontalRadioButton(SCH_ST_DPS_ChainStratagemSubOption,
                        "All Enemies", "Applies the HP check above to all enemies.", 1);
                    
                    ImGui.Unindent();
                    
                    break;

                case CustomComboPreset.SCH_ST_ADV_DPS_EnergyDrain:
                    DrawSliderInt(0, 60, SCH_ST_DPS_EnergyDrain, "Aetherflow remaining cooldown");
                    
                    DrawAdditionalBoolChoice(SCH_ST_DPS_EnergyDrain_Burst, 
                        "Energy Drain Burst", "Holds Energy Drain when Chain Stratagem is ready or has less than 10 seconds cooldown remaining.");
                    break;
                
                case CustomComboPreset.SCH_AoE_ADV_DPS_Lucid:
                    DrawSliderInt(4000, 9500, SCH_AoE_DPS_LucidOption, "MP Threshold", 150, Hundreds);
                    break;
                
                case CustomComboPreset.SCH_AoE_ADV_DPS_ChainStrat:
                    DrawAdditionalBoolChoice(SCH_AoE_DPS_ChainStratagemBanefulOption, 
                        "Baneful Only", "Will only use Chain Strategem when high enough level to use Baneful Impaction");
                    
                    DrawSliderInt(0, 100, SCH_AoE_DPS_ChainStratagemOption, "Stop using at Enemy HP%. Set to Zero to disable this check.");
                    
                    ImGui.Indent();
                    
                    ImGui.TextColored(ImGuiColors.DalamudYellow, "選擇HP檢查可應用於哪種型別的敵人：");
                    
                    DrawHorizontalRadioButton(SCH_AoE_DPS_ChainStratagemSubOption,
                        "Non-Bosses", "Only applies the HP check above to non-bosses.\nAllows you to only stop DoTing early when it's not a boss.", 0);

                    DrawHorizontalRadioButton(SCH_AoE_DPS_ChainStratagemSubOption,
                        "All Enemies", "Applies the HP check above to all enemies.", 1);
                    
                    ImGui.Unindent();
                    
                    break;

                case CustomComboPreset.SCH_AoE_ADV_DPS_EnergyDrain:
                    DrawSliderInt(0, 60, SCH_AoE_DPS_EnergyDrain, "Aetherflow remaining cooldown");
                    
                    DrawAdditionalBoolChoice(SCH_AoE_DPS_EnergyDrain_Burst, 
                        "Energy Drain Burst", "Holds Energy Drain when Chain Stratagem is ready or has less than 10 seconds cooldown remaining.");
                    break;
                
                case CustomComboPreset.SCH_AoE_ADV_DPS_DoT:
                    DrawSliderInt(0, 100, SCH_AoE_ADV_DPS_DoT_HPThreshold, "Target HP% to stop using (0 = Use Always, 100 = Never)");
                    ImGui.Indent();
                    DrawRoundedSliderFloat(0, 5, SCH_AoE_ADV_DPS_DoT_Reapply,  "Seconds remaining before reapplying (0 = Do not reapply early)", digits: 1);
                    ImGui.Unindent();
                    DrawSliderInt(0, 10, SCH_AoE_ADV_DPS_DoT_MaxTargets, "Maximum number of targets to employ multi-dotting ".Loc());
                    break;
                #endregion
                
                #region Healing
                case CustomComboPreset.SCH_ST_Heal:
                    
                        ImGui.Indent();
                        DrawAdditionalBoolChoice(SCH_ST_Heal_IncludeShields, "Advanced Option: Include Shields in HP Percent Sliders", "");
                        ImGui.Unindent();
                    
                    break;

                case CustomComboPreset.SCH_ST_Heal_Lucid:
                    DrawSliderInt(4000, 9500, SCH_ST_Heal_LucidOption, "MP Threshold", 150, Hundreds);
                    break;

                case CustomComboPreset.SCH_ST_Heal_Lustrate:
                    DrawSliderInt(0, 100, SCH_ST_Heal_LustrateOption, "Start using when below HP %. Set to 100 to disable this check");
                    DrawPriorityInput(SCH_ST_Heals_Priority, 8, 0, $"{Lustrate.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SCH_ST_Heal_Excogitation:
                    DrawSliderInt(0, 100, SCH_ST_Heal_ExcogitationOption, "Start using when below HP %. Set to 100 to disable this check");
                    DrawPriorityInput(SCH_ST_Heals_Priority, 8, 1, $"{Excogitation.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SCH_ST_Heal_Protraction:
                    DrawSliderInt(0, 100, SCH_ST_Heal_ProtractionOption, "Start using when below HP %. Set to 100 to disable this check");
                    DrawPriorityInput(SCH_ST_Heals_Priority, 8, 2, $"{Protraction.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SCH_ST_Heal_Aetherpact:
                    DrawSliderInt(0, 100, SCH_ST_Heal_AetherpactOption, "Start using when below HP %. Set to 100 to disable this check");
                    DrawSliderInt(0, 100, SCH_ST_Heal_AetherpactDissolveOption, "Stop using when above HP %.");
                    DrawSliderInt(10, 100, SCH_ST_Heal_AetherpactFairyGauge, "Minimal Fairy Gauge to start using Aetherpact", sliderIncrement: Tens);
                    DrawPriorityInput(SCH_ST_Heals_Priority, 8, 3, $"{Aetherpact.ActionName()} Priority: ");
                    break;
                
                case CustomComboPreset.SCH_ST_Heal_WhisperingDawn:
                    DrawSliderInt(0, 100, SCH_ST_Heal_WhisperingDawnOption, "Start using when below HP %. Set to 100 to disable this check");
                    DrawAdditionalBoolChoice(SCH_ST_Heal_WhisperingDawnBossOption, "Not on Bosses", "Will not use on ST in Boss encounters.");
                    DrawPriorityInput(SCH_ST_Heals_Priority, 8, 5, $"{WhisperingDawn.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SCH_ST_Heal_FeyIllumination:
                    DrawSliderInt(0, 100, SCH_ST_Heal_FeyIlluminationOption, "Start using when below HP %. Set to 100 to disable this check");
                    DrawAdditionalBoolChoice(SCH_ST_Heal_FeyIlluminationBossOption, "Not on Bosses", "Will not use on ST in Boss encounters.");
                    DrawPriorityInput(SCH_ST_Heals_Priority, 8, 6, $"{FeyIllumination.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SCH_ST_Heal_FeyBlessing:
                    DrawSliderInt(0, 100, SCH_ST_Heal_FeyBlessingOption, "Start using when below HP %. Set to 100 to disable this check");
                    DrawAdditionalBoolChoice(SCH_ST_Heal_FeyBlessingBossOption, "Not on Bosses", "Will not use on ST in Boss encounters.");
                    DrawPriorityInput(SCH_ST_Heals_Priority, 8, 7, $"{FeyBlessing.ActionName()} Priority: ");
                    break;
                
                case CustomComboPreset.SCH_ST_Heal_Adloquium:
                    DrawSliderInt(0, 100, SCH_ST_Heal_AdloquiumOption,"Start using when below HP %. Set to 100 to disable this check.");
                    DrawHorizontalMultiChoice(SCH_ST_Heal_AldoquimOpts,"Scholar Shield Check", "Enable to not override an existing Scholar's shield.", 3, 0);
                    DrawHorizontalMultiChoice(SCH_ST_Heal_AldoquimOpts,"Sage Shield Check", "Enable to not override an existing Sage's shield.", 3, 1);
                    DrawHorizontalMultiChoice(SCH_ST_Heal_AldoquimOpts,"Emergency Tactics","Will use Emergency tactics before Adloquim when below set threshold", 3, 2);
                    
                    if (SCH_ST_Heal_AldoquimOpts[2])
                    {
                        ImGui.Indent();
                        DrawSliderInt(0, 100, SCH_ST_Heal_AdloquiumOption_Emergency,"Start using Emergency Tactics when below HP %.");
                        ImGui.Unindent();
                    }
                    
                    DrawPriorityInput(SCH_ST_Heals_Priority, 8, 4, $"{Adloquium.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SCH_ST_Heal_Esuna:
                    DrawSliderInt(0, 100, SCH_ST_Heal_EsunaOption, "Stop using when below HP %. Set to Zero to disable this check");
                    DrawSliderInt(0, 100, SCH_ST_Heal_EsunaCriticalHP,
                        "Heal first: hold ?? while any party member within 30 yalms (including the target) is below this HP %. Deadly debuffs that only cleansing can fix (e.g. Doom) are still cleansed first. Set to Zero to disable this check".Loc(RoleActions.Healer.Esuna.ActionName()));
                    break;
                
                case CustomComboPreset.SCH_AoE_Heal_Lucid:
                    DrawSliderInt(4000, 9500, SCH_AoE_Heal_LucidOption, "MP Threshold", 150, Hundreds);
                    break;

                case CustomComboPreset.SCH_AoE_Heal:
                    ImGui.TextUnformatted("注意：士氣高揚之策總是可用。");
                    ImGui.TextUnformatted("這些選項用於為士氣高揚之策提供可選優先順序，或設定應急戰術選項。");
                    DrawSliderInt(0, 100, SCH_AoE_Heal_SuccorShieldOption, "Shield Check: Will use when less than set percentage of party have shields.", sliderIncrement: 25);
                    DrawPriorityInput(SCH_AoE_Heals_Priority, 8, 7, $"{Succor.ActionName()} Priority: ");
                    DrawHorizontalMultiChoice(SCH_AoE_Heal_Succor_Options,"Emergency Tactics","If more than the set percentage of the party has shields, will use Emergency Tactics before Succor", 2, 0);
                    DrawHorizontalMultiChoice(SCH_AoE_Heal_Succor_Options,"Recitation","Will use Recitation to buff Succor", 2, 1);
                    break;

                case CustomComboPreset.SCH_AoE_Heal_WhisperingDawn:
                    DrawSliderInt(0, 100, SCH_AoE_Heal_WhisperingDawnOption, "Start using when below party average HP %. Set to 100 to disable this check");
                    DrawPriorityInput(SCH_AoE_Heals_Priority, 8, 0, $"{WhisperingDawn.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SCH_AoE_Heal_FeyIllumination:
                    DrawSliderInt(0, 100, SCH_AoE_Heal_FeyIlluminationOption, "Start using when below party average HP %. Set to 100 to disable this check");
                    DrawPriorityInput(SCH_AoE_Heals_Priority, 8, 1, $"{FeyIllumination.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SCH_AoE_Heal_FeyBlessing:
                    DrawSliderInt(0, 100, SCH_AoE_Heal_FeyBlessingOption, "Start using when below party average HP %. Set to 100 to disable this check");
                    DrawPriorityInput(SCH_AoE_Heals_Priority, 8, 2, $"{FeyBlessing.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SCH_AoE_Heal_Consolation:
                    DrawSliderInt(0, 100, SCH_AoE_Heal_ConsolationOption, "Start using when below party average HP %. Set to 100 to disable this check");
                    DrawPriorityInput(SCH_AoE_Heals_Priority, 8, 3, $"{Consolation.ActionName()} Priority: ");
                    break;
                
                case CustomComboPreset.SCH_AoE_Heal_SummonSeraph:
                    DrawSliderInt(0, 100, SCH_AoE_Heal_SummonSeraph, "Start using when below party average HP %. Set to 100 to disable this check");
                    DrawPriorityInput(SCH_AoE_Heals_Priority, 8, 6, $"{SummonSeraph.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SCH_AoE_Heal_Seraphism:
                    DrawSliderInt(0, 100, SCH_AoE_Heal_SeraphismOption, "Start using when below party average HP %. Set to 100 to disable this check");
                    DrawPriorityInput(SCH_AoE_Heals_Priority, 8, 4, $"{Seraphism.ActionName()} Priority: ");
                    break;

                case CustomComboPreset.SCH_AoE_Heal_Indomitability:
                    DrawSliderInt(0, 100, SCH_AoE_Heal_IndomitabilityOption, "Start using when below party average HP %. Set to 100 to disable this check");
                    DrawAdditionalBoolChoice(SCH_AoE_Heal_Indomitability_Recitation, "Recitation Option", "Will use ?? to buff ??.".Loc(Recitation.ActionName(), Indomitability.ActionName()));
                    DrawPriorityInput(SCH_AoE_Heals_Priority, 8, 5, $"{Indomitability.ActionName()} Priority: ");
                    break;
                
                case CustomComboPreset.SCH_AoE_Heal_Aetherflow:
                    DrawAdditionalBoolChoice(SCH_AoE_Heal_Aetherflow_Indomitability,
                        "Indomitability Ready Only Option", "Only uses Aetherflow if Indomitability is ready to use.");
                    break;
                
                case CustomComboPreset.SCH_AoE_Heal_Dissipation:
                    DrawAdditionalBoolChoice(SCH_AoE_Heal_Dissipation_Indomitability,
                        "Indomitability Ready Only Option", "Only uses Dissipation if Indomitability is ready to use.");
                    DrawSliderInt(0, 60, SCH_AoE_Heal_Dissipation_MinAetherflowCD, "乙太超流剩餘冷卻至少幾秒才放（0＝不限）");
                    DrawSliderInt(0, 100, SCH_AoE_Heal_Dissipation_MaxHP, "隊伍平均血量 ≤ 此 % 才放（100＝不限）");
                    DrawDissipationOwnedNote();
                    break;

                case CustomComboPreset.SCH_ST_Heal_Dissipation:
                    DrawSliderInt(0, 60, SCH_ST_Heal_Dissipation_MinAetherflowCD, "乙太超流剩餘冷卻至少幾秒才放（0＝不限）");
                    DrawSliderInt(0, 100, SCH_ST_Heal_Dissipation_MaxHP, "治療目標血量 ≤ 此 % 才放（100＝不限）");
                    DrawDissipationOwnedNote();
                    break;
                
                #endregion
                
                #region Standalones
                case CustomComboPreset.SCH_Aetherflow:
                    DrawRadioButton(SCH_Aetherflow_Display, "Show Aetherflow On Energy Drain Only", "", 0);
                    DrawRadioButton(SCH_Aetherflow_Display, "Show Aetherflow On All Aetherflow Skills", "", 1);
                    break;

                case CustomComboPreset.SCH_Aetherflow_Recite:
                    DrawAdditionalBoolChoice(SCH_Aetherflow_Recite_Excog, "On Excogitation", "", isConditionalChoice: true);
                    if (SCH_Aetherflow_Recite_Excog)
                    {
                        ImGui.Indent();
                        ImGui.Spacing();
                        DrawRadioButton(SCH_Aetherflow_Recite_ExcogMode, "Only when out of Aetherflow Stacks", "", 0);
                        DrawRadioButton(SCH_Aetherflow_Recite_ExcogMode, "Always when available", "", 1);
                        ImGui.Unindent();
                    }

                    DrawAdditionalBoolChoice(SCH_Aetherflow_Recite_Indom, "On Indominability", "", isConditionalChoice: true);
                    if (SCH_Aetherflow_Recite_Indom)
                    {
                        ImGui.Indent();
                        ImGui.Spacing();
                        DrawRadioButton(SCH_Aetherflow_Recite_IndomMode, "Only when out of Aetherflow Stacks", "", 0);
                        DrawRadioButton(SCH_Aetherflow_Recite_IndomMode, "Always when available", "", 1);
                        ImGui.Unindent();
                    }
                    break;

                case CustomComboPreset.SCH_Recitation:
                    DrawRadioButton(SCH_Recitation_Mode, "Adloquium", "", 0);
                    DrawRadioButton(SCH_Recitation_Mode, "Succor", "", 1);
                    DrawRadioButton(SCH_Recitation_Mode, "Indomitability", "", 2);
                    DrawRadioButton(SCH_Recitation_Mode, "Excogitation", "", 3);
                    break; 
                
                case CustomComboPreset.SCH_Raidwide_Succor:
                    DrawAdditionalBoolChoice(SCH_Raidwide_Succor_Recitation, "Recitation Option", "Use Recitation to buff before the Raidwide Succor.");
                    break;
                
                #endregion
            }
        }
        
    #region Options
    
        #region DPS

        internal static UserInt
            SCH_ST_DPS_LucidOption = new("SCH_ST_DPS_LucidOption", 6500),
            SCH_AoE_DPS_LucidOption = new("SCH_AoE_LucidOption", 6500),
            SCH_ST_DPS_OpenerOption = new("SCH_ST_DPS_OpenerOption"),
            SCH_ST_DPS_OpenerContent = new("SCH_ST_DPS_OpenerContent", 1),
            SCH_ST_DPS_ChainStratagemOption = new("SCH_ST_DPS_ChainStratagemOption", 10),
            SCH_AoE_DPS_ChainStratagemOption = new("SCH_AoE_DPS_ChainStratagemOption", 10),
            SCH_DPS_BioOption = new("SCH_DPS_BioOption", 10),
            SCH_DPS_BioSubOption = new("SCH_DPS_BioSubOption", 0),
            SCH_ST_DPS_EnergyDrain = new("SCH_ST_DPS_EnergyDrain", 3),
            SCH_ST_DPS_ChainStratagemSubOption = new("SCH_ST_DPS_ChainStratagemSubOption", 1),
            SCH_AoE_DPS_EnergyDrain = new("SCH_AoE_DPS_EnergyDrain", 3),
            SCH_AoE_DPS_ChainStratagemSubOption = new("SCH_AoE_DPS_ChainStratagemSubOption", 1),
            SCH_AoE_ADV_DPS_DoT_HPThreshold = new("SCH_AoE_ADV_DPS_DoT_HPThreshold", 30),
            SCH_AoE_ADV_DPS_DoT_MaxTargets = new ("SCH_AoE_ADV_DPS_DoT_MaxTargets", 4),
            SCH_ST_DPS_Adv_Actions = new("SCH_ST_DPS_Adv_Actions");
        
        

        internal static UserBool
            SCH_ST_DPS_EnergyDrain_Burst = new("SCH_ST_DPS_EnergyDrain_Burst"),
            SCH_AoE_DPS_EnergyDrain_Burst = new("SCH_AoE_DPS_EnergyDrain_Burst"),
            SCH_AoE_DPS_ChainStratagemBanefulOption = new("SCH_AoE_DPS_ChainStratagemBanefulOption"),
            SCH_AoE_Heal_Aetherflow_Indomitability = new("SCH_AoE_Heal_Aetherflow_Indomitability"),
            SCH_AoE_Heal_Dissipation_Indomitability = new("SCH_AoE_Heal_Dissipation_Indomitability"),
            SCH_Raidwide_Succor_Recitation = new ("SCH_Raidwide_Succor_Recitation");

        // 爆發控制（新鍵）。UserBoolArray 不可往後加槽（舊使用者的陣列讀不到新槽＝不扣）：要加槽就開新鍵名。
        internal static UserBool
            SCH_Burst_Row = new("SCH_Burst_Row", true);

        internal static UserBool
            SCH_DPS_BioTTK = new("SCH_DPS_BioTTK", true);

        internal static UserInt
            SCH_Burst_HoldFrom = new("SCH_Burst_HoldFrom", 40),
            SCH_Burst_BurstAt = new("SCH_Burst_BurstAt", 15);

        internal static UserBoolArray
            SCH_Burst_Hold = new("SCH_Burst_Hold", [.. SchBurstPolicy.DefaultHold]);


        internal static UserFloat
            SCH_DPS_BioUptime_Threshold = new("SCH_DPS_BioUptime_Threshold", 3.0f),
            SCH_AoE_ADV_DPS_DoT_Reapply = new("SCH_AoE_ADV_DPS_DoT_Reapply", 0);
            
        

        #endregion

        #region Healing

        public static UserInt
            
            SCH_AoE_Heal_LucidOption = new("SCH_AoE_Heal_LucidOption", 8000),
            SCH_AoE_Heal_SuccorShieldOption = new("SCH_AoE_Heal_SuccorShieldCount", 50),
            SCH_AoE_Heal_WhisperingDawnOption = new("SCH_AoE_Heal_WhisperingDawnOption", 70),
            SCH_AoE_Heal_FeyIlluminationOption = new("SCH_AoE_Heal_FeyIlluminationOption", 50),
            SCH_AoE_Heal_ConsolationOption = new("SCH_AoE_Heal_ConsolationOption", 60),
            SCH_AoE_Heal_FeyBlessingOption = new("SCH_AoE_Heal_FeyBlessingOption", 60),
            SCH_AoE_Heal_SeraphismOption = new("SCH_AoE_Heal_SeraphismOption", 30),
            SCH_AoE_Heal_IndomitabilityOption = new("SCH_AoE_Heal_IndomitabilityOption", 70),
            SCH_AoE_Heal_SummonSeraph = new("SCH_AoE_Heal_SummonSeraph", 40),
            SCH_ST_Heal_LucidOption = new("SCH_ST_Heal_LucidOption", 8000),
            SCH_ST_Heal_AdloquiumOption = new("SCH_ST_Heal_AdloquiumOption", 70),
            SCH_ST_Heal_AdloquiumOption_Emergency= new("SCH_ST_Heal_AdloquiumOption_Emergency", 30),
            SCH_ST_Heal_LustrateOption = new("SCH_ST_Heal_LustrateOption", 70),
            SCH_ST_Heal_ExcogitationOption = new("SCH_ST_Heal_ExcogitationOption", 50),
            SCH_ST_Heal_ProtractionOption = new("SCH_ST_Heal_ProtractionOption", 30),
            SCH_ST_Heal_AetherpactOption = new("SCH_ST_Heal_AetherpactOption", 60),
            SCH_ST_Heal_AetherpactDissolveOption = new("SCH_ST_Heal_AetherpactDissolveOption", 90),
            SCH_ST_Heal_AetherpactFairyGauge = new("SCH_ST_Heal_AetherpactFairyGauge", 50),
            SCH_ST_Heal_WhisperingDawnOption = new("SCH_ST_Heal_WhisperingDawnOption", 70),
            SCH_ST_Heal_FeyIlluminationOption = new("SCH_ST_Heal_FeyIlluminationOption", 70),
            SCH_ST_Heal_FeyBlessingOption = new("SCH_ST_Heal_FeyBlessingOption", 70),
            SCH_ST_Heal_EsunaOption = new("SCH_ST_Heal_EsunaOption", 30),
            SCH_ST_Heal_EsunaCriticalHP = new("SCH_ST_Heal_EsunaCriticalHP", 50),
            SCH_ST_Heal_Dissipation_MinAetherflowCD = new("SCH_ST_Heal_Dissipation_MinAetherflowCD", 0),
            SCH_ST_Heal_Dissipation_MaxHP = new("SCH_ST_Heal_Dissipation_MaxHP", 100),
            SCH_AoE_Heal_Dissipation_MinAetherflowCD = new("SCH_AoE_Heal_Dissipation_MinAetherflowCD", 0),
            SCH_AoE_Heal_Dissipation_MaxHP = new("SCH_AoE_Heal_Dissipation_MaxHP", 100);
        public static UserIntArray
            SCH_ST_Heals_Priority = new("SCH_ST_Heals_Priority"),
            SCH_AoE_Heals_Priority = new("SCH_AoE_Heals_Priority");

        public static UserBool
            SCH_ST_Heal_Adv = new("SCH_ST_Heal_Adv"),
            SCH_ST_Heal_IncludeShields = new("SCH_ST_Heal_IncludeShields"),
            SCH_ST_Heal_WhisperingDawnBossOption = new("SCH_ST_Heal_WhisperingDawnBossOption"),
            SCH_ST_Heal_FeyIlluminationBossOption = new("SCH_ST_Heal_FeyIlluminationBossOption"),
            SCH_ST_Heal_FeyBlessingBossOption = new("SCH_ST_Heal_FeyBlessingBossOption"),
            SCH_AoE_Heal_Indomitability_Recitation = new("SCH_AoE_Heal_Indomitability_Recitation");

        public static UserBoolArray
            SCH_ST_Heal_AldoquimOpts = new("SCH_ST_Heal_AldoquimOpts"),
            SCH_AoE_Heal_Succor_Options = new("SCH_AoE_Heal_Succor_Options");

        #endregion

        #region Standalones

        internal static UserBool
            SCH_Aetherflow_Recite_Indom = new("SCH_Aetherflow_Recite_Indom"),
            SCH_Aetherflow_Recite_Excog = new("SCH_Aetherflow_Recite_Excog");
        internal static UserInt
            SCH_Aetherflow_Display = new("SCH_Aetherflow_Display"),
            SCH_Aetherflow_Recite_ExcogMode = new("SCH_Aetherflow_Recite_ExcogMode"),
            SCH_Aetherflow_Recite_IndomMode = new("SCH_Aetherflow_Recite_IndomMode"),
            SCH_Recitation_Mode = new("SCH_Recitation_Mode");

        #endregion
        
    #endregion
    
    }
}
