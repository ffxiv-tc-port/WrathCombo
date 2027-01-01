using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using ECommons.LanguageHelpers;
using System;
using WrathCombo.Core;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Extensions;
using WrathCombo.Services;
using WrathCombo.Window.Functions;
using static WrathCombo.Window.Functions.UserConfig;
namespace WrathCombo.Combos.PvE;

internal partial class MCH
{
    internal static class Config
    {
        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                case CustomComboPreset.MCH_ST_AdvancedMode:
                    DrawDd180Options();
                    break;

                case CustomComboPreset.MCH_ST_Adv_Opener:
                    ImGui.Indent();
                    DrawBossOnlyChoice(MCH_Balance_Content);
                    break;

                case CustomComboPreset.MCH_ST_Adv_WildFire:
                    DrawHorizontalRadioButton(MCH_ST_Adv_Wildfire_SubOption,
                        "All content", $"Uses {Wildfire.ActionName()} regardless of content.", 0);

                    DrawHorizontalRadioButton(MCH_ST_Adv_Wildfire_SubOption,
                        "Bosses Only", $"Only uses {Wildfire.ActionName()} when the targeted enemy is a boss.", 1);

                    DrawStHpCutoff(MCH_ST_WildfireHPOption, MCH_ST_WildfireHPBossOption);
                    break;

                case CustomComboPreset.MCH_ST_Adv_Stabilizer:
                    ImGui.Indent();
                    DrawHorizontalRadioButton(MCH_ST_Adv_BarrelStabiliser_SubOption,
                        "All content", $"Uses {BarrelStabilizer.ActionName()} regardless of content.", 0);

                    DrawHorizontalRadioButton(MCH_ST_Adv_BarrelStabiliser_SubOption,
                        "Boss encounters Only", $"Only uses {BarrelStabilizer.ActionName()} when in Boss encounters.", 1);
                    ImGui.Unindent();

                    DrawStHpCutoff(MCH_ST_BarrelStabilizerHPOption, MCH_ST_BarrelStabilizerHPBossOption);
                    break;

                case CustomComboPreset.MCH_ST_Adv_Hypercharge:
                    DrawStHpCutoff(MCH_ST_HyperchargeHPOption, MCH_ST_HyperchargeHPBossOption);
                    break;

                case CustomComboPreset.MCH_ST_Adv_Stabilizer_FullMetalField:
                    ImGui.Indent();
                    DrawHorizontalRadioButton(MCH_ST_Adv_FullMetalMachinist_SubOption,
                        "All content", $"Uses {FullMetalField.ActionName()} regardless of content.", 0);

                    DrawHorizontalRadioButton(MCH_ST_Adv_FullMetalMachinist_SubOption,
                        "Boss encounters Only", $"Only uses {FullMetalField.ActionName()} when in Boss encounters.", 1);
                    ImGui.Unindent();
                    break;

                case CustomComboPreset.MCH_ST_Adv_TurretQueen:
                    DrawHorizontalRadioButton(MCH_ST_Adv_Turret_SubOption,
                        "Use The Balance Logic in all content", "Uses ?? logic regardless of content.".Loc(AutomatonQueen.ActionName()), 0);

                    DrawHorizontalRadioButton(MCH_ST_Adv_Turret_SubOption,
                        "Use The Balance logic only in Boss encounters", "Only uses ?? logic when in Boss encounters.".Loc(AutomatonQueen.ActionName()), 1);

                    if (MCH_ST_Adv_Turret_SubOption == 1)
                    {
                        DrawSliderInt(50, 100, MCH_ST_TurretUsage,
                            $"Uses {AutomatonQueen.ActionName()} at this battery threshold outside of Boss encounter.");
                    }

                    DrawStHpCutoff(MCH_ST_QueenHPOption, MCH_ST_QueenHPBossOption);
                    break;

                case CustomComboPreset.MCH_ST_Adv_Excavator:
                    DrawHorizontalRadioButton(MCH_ST_Adv_Excavator_SubOption,
                        "All content", $"Uses {Excavator.ActionName()} logic regardless of content.", 0);

                    DrawHorizontalRadioButton(MCH_ST_Adv_Excavator_SubOption,
                        "Boss encounters Only", $"Only uses {Excavator.ActionName()} logic when in Boss encounters.", 1);

                    DrawStToolsHpCutoff();
                    break;

                case CustomComboPreset.MCH_ST_Adv_Drill:
                case CustomComboPreset.MCH_ST_Adv_AirAnchor:
                case CustomComboPreset.MCH_ST_Adv_Chainsaw:
                    DrawStToolsHpCutoff();
                    break;

                case CustomComboPreset.MCH_ST_Adv_GaussRicochet:
                    DrawSliderInt(0, 2, MCH_ST_GaussRicoPool,
                        "Number of Charges of to Save for Manual Use");
                    DrawChargePoolNote(GaussRound, MCH_ST_GaussRicoPool);

                    DrawAdditionalBoolChoice(MCH_GaussRico_NoIdlePull,
                        "不打到未交戰的敵人",
                        "跳彈射擊／將死（92 級後連虹吸彈／雙將也是）是以目標為圓心 5 米的濺射，圈內只要有一隻還沒進戰鬥的怪就會被拉進來。勾選後，這種情況下不放這一發。");
                    break;

                case CustomComboPreset.MCH_ST_Adv_Reassemble:
                    DrawStHpCutoff(MCH_ST_ReassembleHPOption, MCH_ST_ReassembleHPBossOption);

                    DrawSliderInt(0, 1, MCH_ST_ReassemblePool,
                        "Number of Charges to Save for Manual Use");
                    DrawChargePoolNote(Reassemble, MCH_ST_ReassemblePool);

                    DrawHorizontalMultiChoice(MCH_ST_Reassembled, $"Use on {Excavator.ActionName()}", "", 5, 0);
                    DrawHorizontalMultiChoice(MCH_ST_Reassembled, $"Use on {Chainsaw.ActionName()}", "", 5, 1);
                    DrawHorizontalMultiChoice(MCH_ST_Reassembled, $"Use on {AirAnchor.ActionName()}", "", 5, 2);
                    DrawHorizontalMultiChoice(MCH_ST_Reassembled, $"Use on {Drill.ActionName()}", "", 5, 3);
                    DrawHorizontalMultiChoice(MCH_ST_Reassembled, $"Use on {CleanShot.ActionName()}", "", 5, 4);
                    break;

                case CustomComboPreset.MCH_ST_Adv_QueenOverdrive:
                    DrawSliderInt(0, 100, MCH_ST_QueenOverDrive,
                        "HP% for the target to be at or under");
                    break;

                case CustomComboPreset.MCH_ST_Adv_SecondWind:
                    DrawSliderInt(0, 100, MCH_ST_SecondWindThreshold,
                        $"{Role.SecondWind.ActionName()} HP percentage threshold");
                    break;

                //AoE
                case CustomComboPreset.MCH_AoE_AdvancedMode:
                    DrawSliderInt(2, 8, MCH_AoE_AutoCrossbowTargets,
                        $"92 級起過熱時，目標周圍敵人達到此數才用{AutoCrossbow.ActionName()}，否則用{BlazingShot.ActionName()}（預設 4）");

                    DrawAdditionalBoolChoice(MCH_AoE_DrillHotShot,
                        $"範圍也放{Drill.ActionName()}／{HotShot.ActionName()}",
                        $"範圍循環在沒有其他工具技可放時，也放{Drill.ActionName()}與還沒學會{AirAnchor.ActionName()}前的{HotShot.ActionName()}（{BioBlaster.ActionName()}優先）。\n" +
                        $"兩招都是單體技，不會打到還沒開戰的怪；3 隻時也比{SpreadShot.ActionName()}划算（{Drill.ActionName()} 620 對 3×110），不放的話冷卻白白空轉、熱量與電能溢出。預設開。");
                    break;

                case CustomComboPreset.MCH_AoE_Adv_GaussRicochet:
                    DrawHorizontalMultiChoice(MCH_AoE_GaussOptions,
                        "Use outside of ??".Loc(Hypercharge.ActionName()),
                        "Weaves Gauss Round / Double Check and Ricochet / Checkmate into the gaps of the normal combo while ?? is not active. If neither timing is checked, this advanced option never fires.".Loc(Hypercharge.ActionName()), 2, 0);

                    DrawHorizontalMultiChoice(MCH_AoE_GaussOptions,
                        "Use during ??".Loc(Hypercharge.ActionName()),
                        "Weaves Gauss Round / Double Check and Ricochet / Checkmate into the gaps between ?? / ?? shots. If neither timing is checked, this advanced option never fires.".Loc(Hypercharge.ActionName(), AutoCrossbow.ActionName()), 2, 1);

                    DrawAdditionalBoolChoice(MCH_GaussRico_NoIdlePull,
                        "不打到未交戰的敵人",
                        "跳彈射擊／將死（92 級後連虹吸彈／雙將也是）是以目標為圓心 5 米的濺射，圈內只要有一隻還沒進戰鬥的怪就會被拉進來。勾選後，這種情況下不放這一發。");
                    break;

                case CustomComboPreset.MCH_AoE_Adv_Reassemble:
                    DrawSliderInt(0, 100, MCH_AoE_ReassembleHPThreshold,
                        AoEHpCutoffLabel.Loc(Reassemble.ActionName()));

                    DrawSliderInt(0, 2, MCH_AoE_ReassemblePool,
                        "Number of Charges to Save for Manual Use");
                    DrawChargePoolNote(Reassemble, MCH_AoE_ReassemblePool);

                    DrawHorizontalMultiChoice(MCH_AoE_Reassembled, $"Use on {SpreadShot.ActionName()}/{Scattergun.ActionName()}", "", 4, 0);
                    DrawHorizontalMultiChoice(MCH_AoE_Reassembled, $"Use on {AirAnchor.ActionName()}", "", 4, 1);
                    DrawHorizontalMultiChoice(MCH_AoE_Reassembled, $"Use on {Chainsaw.ActionName()}", "", 4, 2);
                    DrawHorizontalMultiChoice(MCH_AoE_Reassembled, $"Use on {Excavator.ActionName()}", "", 4, 3);
                    break;

                case CustomComboPreset.MCH_AoE_Adv_QueenOverdrive:
                    DrawSliderInt(0, 100, MCH_AoE_QueenOverDrive,
                        "HP% for the target to be at or under");
                    break;

                case CustomComboPreset.MCH_AoE_Adv_SecondWind:
                    DrawSliderInt(0, 100, MCH_AoE_SecondWindThreshold,
                        $"{Role.SecondWind.ActionName()} HP percentage threshold");
                    break;

                case CustomComboPreset.MCH_AoE_Adv_Queen:
                    DrawSliderInt(50, 100, MCH_AoE_TurretUsage,
                        "Battery threshold", sliderIncrement: 5);
                    break;

                case CustomComboPreset.MCH_AoE_Adv_Hypercharge:
                    DrawSliderInt(0, 100, MCH_AoE_HyperchargeHPThreshold,
                        AoEHpCutoffLabel.Loc(Hypercharge.ActionName()));
                    break;

                case CustomComboPreset.MCH_AoE_Adv_FlameThrower:
                    DrawSliderInt(0, 50, MCH_AoE_FlamethrowerHPOption,
                        AoEHpCutoffLabel.Loc(Flamethrower.ActionName()));
                    break;

                //Variant
                case CustomComboPreset.MCH_Variant_Cure:
                    DrawSliderInt(1, 100, MCH_VariantCure,
                        "HP% to be at or under", 200);
                    break;
            }
        }

        private const string Dd180Tooltip =
            "只對死者宮殿 180 層首領生效，其他首領、其他副本照舊。\n" +
            "首領血量到各項的起始門檻後，照一般循環打但先扣住那一項，讓量表與層數在爆發時是滿的。\n" +
            "首領血量 15% 起會反覆讀條「黃道隕石」（一發約扣八成最大 HP、減傷無效），血量到爆發門檻時把扣住的一口氣打出去，\n" +
            "並無視各技能的「目標血量低於多少不放」「只對首領」「保留給手動的層數」與「野火剩 0～40 秒不開超荷」等設定。\n" +
            "內丹從保留窗起留到第一發黃道隕石打到後才放（自己 HP 30% 以下、或第一發會撐不住時照放）；策動在第一發讀條尾段放，減兩發之間的普攻。\n" +
            "第一發打到、內丹放掉後會自動解除食物效果：最大 HP 變少，之後每發少扣約 860，補血量不變。\n" +
            "死者宮殿 51 層以上同步 60 級，學不到的技能怎麼設都一樣。";

        private const string Dd180GateTooltip =
            "首領血量剛到這個門檻時，如果野火、整備、鑽頭、內丹、聖級治療劑有任一項到用得上時還不會好，就停手（只在 HP 30% 以下放內丹）等它們好了再推過爆發門檻，最多等指定秒數。\n" +
            "開始等與結束等都會在聊天欄提示一次。普攻停不了，等待中首領仍會被普攻慢慢削（約每 2.7 秒 0.13%）。\n" +
            "備齊（或等滿）後先用連擊壓到門檻前，再等首領開始讀別的招時用整備＋鑽頭推過去，最多再等 15 秒；缺整備或鑽頭時直接推。\n" +
            "首領身上的受傷加重快不夠罩住爆發時（約剩 40 秒，等讀條時約剩 29 秒），不再等、直接推。\n" +
            "聖級治療劑：身上沒帶，或讀不到它的冷卻時，不等它。";

        private static void DrawDd180Options()
        {
            ImGui.Indent();
            bool on = MCH_DD180_Enabled;
            if (ImGui.Checkbox("死者宮殿 180 層首領：先保留、低血量一口氣爆發##MCH_DD180_Enabled", ref on))
            {
                PluginConfiguration.SetCustomBoolValue(MCH_DD180_Enabled, on);
                Service.Configuration.Save();
            }

            DrawTooltipOnHover(Dd180Tooltip);
            ImGui.Unindent();

            if (!on)
                return;

            DrawSliderInt(0, 100, MCH_DD180_BurstAt, "首領血量 ≤ 此 % 起一口氣爆發（預設 15）");

            ImGui.Indent();
            ImGui.TextColored(ImGuiColors.DalamudYellow, "保留：勾選的技能從右邊的首領血量 % 起扣住，到爆發才放");
            DrawHoldRow(MchPolicy.HoldSlot.Wildfire, Wildfire.ActionName(), "冷卻 120 秒，最早扣住，留到爆發配超荷。");
            DrawHoldRow(MchPolicy.HoldSlot.Hypercharge, Hypercharge.ActionName(), "從這裡起不開超荷，讓熱量在爆發時是 100＝可以連開兩次；太早扣熱量會溢出浪費。");
            DrawHoldRow(MchPolicy.HoldSlot.Reassemble, Reassemble.ActionName(), "只扣住最後一層，留給爆發時的鑽頭。");
            DrawHoldRow(MchPolicy.HoldSlot.Queen, RookAutoturret.ActionName(), "從這裡起不叫砲塔，電能在爆發時是 100。");
            DrawHoldRow(MchPolicy.HoldSlot.HotShotAirAnchor, $"{HotShot.ActionName()}／{AirAnchor.ActionName()}", "冷卻短，接近爆發才扣。");
            DrawHoldRow(MchPolicy.HoldSlot.Drill, Drill.ActionName(), "冷卻短，接近爆發才扣。94 級起有 2 格時只扣最後一格。");
            DrawHoldRow(MchPolicy.HoldSlot.GaussRicochet, $"{GaussRound.ActionName()}／{Ricochet.ActionName()}", "接近爆發才扣、層數留滿；滿格時放掉會溢出的那一格，超荷過熱中照放（熱衝擊會縮短它們的冷卻）。");
            DrawHoldRow(MchPolicy.HoldSlot.ChainsawExcavator, $"{Chainsaw.ActionName()}／{Excavator.ActionName()}", "60 級學不到。96 級起掘地飛輪預備剩 10 秒內照放，不扣到過期。");
            DrawHoldRow(MchPolicy.HoldSlot.BarrelStabilizer, BarrelStabilizer.ActionName(), "60 級學不到。");
            ImGui.TextColored(ImGuiColors.DalamudYellow, "爆發順序：");
            ImGui.Unindent();
            DrawHorizontalRadioButton(MCH_DD180_BurstOrderV2, $"先{Reassemble.ActionName()}＋{Drill.ActionName()}（建議）",
                "整備→鑽頭→野火→超荷→高熱衝擊波×5（之間織虹吸彈／跳彈射擊與砲塔）→熱彈→超荷→高熱衝擊波×5→鑽頭。", 1);
            DrawHorizontalRadioButton(MCH_DD180_BurstOrderV2, $"先{Wildfire.ActionName()}＋{Hypercharge.ActionName()}",
                "熱量夠就先開野火＋超荷，熱衝擊最早打出去；整備＋鑽頭在過熱結束後補。", 0);

            DrawHoverCheckbox(MCH_DD180_NoEarlyOverdrive, $"爆發時不主動{RookOverdrive.ActionName()}，讓砲塔打滿",
                "砲塔運轉 9 秒結束時會自動執行超負荷，提早超檔＝丟掉剩下的齊射；只有「會打死自己的那發黃道隕石」快判定時才照放。只影響這隻首領的爆發窗。");

            DrawHoverCheckbox(MCH_DD180_PreBurstGate, "爆發前閘門：資源沒備齊先別推過爆發門檻", Dd180GateTooltip);
            if (MCH_DD180_PreBurstGate)
            {
                DrawSliderFloat(15f, 25f, MCH_DD180_GateTop, "首領血量 ≤ 此 % 時檢查（預設 16.5）", decimals: 1);
                DrawSliderInt(5, 60, MCH_DD180_GateMaxSeconds, "最多等幾秒（預設 25）");
            }
        }

        private static void DrawTooltipOnHover(string tooltip)
        {
            if (!ImGui.IsItemHovered())
                return;
            ImGui.BeginTooltip();
            ImGui.TextUnformatted(tooltip);
            ImGui.EndTooltip();
        }

        private static void DrawHoverCheckbox(UserBool config, UiText labelText, string tooltip)
        {
            var label = labelText.ToStringAndClear();
            ImGui.Indent();
            bool value = config;
            if (ImGui.Checkbox($"{label}##{config.pName}", ref value))
            {
                PluginConfiguration.SetCustomBoolValue(config, value);
                Service.Configuration.Save();
            }

            DrawTooltipOnHover(tooltip);
            ImGui.Unindent();
        }

        // 一列＝勾選框（MCH_DD180_Hold）＋起始門檻滑桿（MCH_DD180_HoldStart）；陣列太短時先補到 HoldSlotCount 再寫。
        // 存著的陣列只讀；改動時才複製一份、補長度、寫回（不在每幀複製）。
        private static void DrawHoldRow(MchPolicy.HoldSlot slot, UiText nameText, string tooltip)
        {
            var name = nameText.ToStringAndClear();
            int i = (int)slot;
            float scale = ImGui.GetFontSize() / 16f;

            bool[] stored = PluginConfiguration.GetCustomBoolArrayValue(MCH_DD180_Hold);
            bool held = i < stored.Length && stored[i];
            if (ImGui.Checkbox($"{name}##MCH_DD180_Hold{i}", ref held))
            {
                bool[] options = (bool[])stored.Clone();
                if (options.Length < MchPolicy.HoldSlotCount)
                    Array.Resize(ref options, MchPolicy.HoldSlotCount);
                options[i] = held;
                PluginConfiguration.SetCustomBoolArrayValue(MCH_DD180_Hold, options);
                Service.Configuration.Save();
            }

            DrawTooltipOnHover(tooltip);

            int[] storedStarts = PluginConfiguration.GetCustomIntArrayValue(MCH_DD180_HoldStart);
            int value = i < storedStarts.Length ? storedStarts[i] : MchPolicy.HoldStartDefaults[i];
            ImGui.SameLine(260f * scale);
            ImGui.SetNextItemWidth(140f * scale);
            if (ImGui.SliderInt($"##MCH_DD180_HoldStart{i}", ref value, 0, 100, "首領 ≤ %d%% 起"))
            {
                int[] starts = (int[])storedStarts.Clone();
                if (starts.Length < MchPolicy.HoldSlotCount)
                {
                    int old = starts.Length;
                    Array.Resize(ref starts, MchPolicy.HoldSlotCount);
                    for (int k = old; k < starts.Length; k++)
                        starts[k] = MchPolicy.HoldStartDefaults[k];
                }

                starts[i] = value;
                PluginConfiguration.SetCustomIntArrayValue(MCH_DD180_HoldStart, starts);
                Service.Configuration.Save();
            }

            DrawTooltipOnHover(tooltip);
        }

        private const string AoEHpCutoffLabel =
            "Stop Using ?? When Target HP% is at or Below (Set to 0 to Disable This Check)";

        private static void DrawStHpCutoff(UserInt hpCutoff, UserInt bossScope,
            string label = "Stop using at Enemy HP %. Set to Zero to disable this check.")
        {
            DrawSliderInt(0, 50, hpCutoff, label);

            ImGui.Indent();
            ImGui.TextColored(ImGuiColors.DalamudYellow,
                "Select what kind of enemies the HP check should be applied to:".Loc());

            DrawHorizontalRadioButton(bossScope,
                "Non-Bosses".Loc(), "Only applies the HP check above to non-bosses.".Loc(), 0);

            DrawHorizontalRadioButton(bossScope,
                "All Enemies".Loc(), "Applies the HP check above to all enemies.".Loc(), 1);

            // 只提示、不改使用者的值。
            int cutoff = hpCutoff;
            if (cutoff > 0 && bossScope == 1)
                ImGui.TextColored(ImGuiColors.DalamudYellow, $"首領最後 {cutoff}％ 也會停放（建議改成只套非首領）");
            ImGui.Unindent();
        }

        // 四個工具選項共用同一組門檻（上游是一個「工具」選項，我方拆成四個）。
        private static void DrawStToolsHpCutoff() =>
            DrawStHpCutoff(MCH_ST_ToolsHPOption, MCH_ST_ToolsHPBossOption,
                "Stop using ??, ??, ?? and ?? at Enemy HP %. Set to Zero to disable this check. (shared by these four options)"
                    .Loc(Drill.ActionName(), AirAnchor.ActionName(), Chainsaw.ActionName(), Excavator.ActionName()));

        #region Variables

        public static UserInt
            MCH_Balance_Content = new("MCH_Balance_Content", 1),
            MCH_ST_QueenOverDrive = new("MCH_ST_QueenOverDrive", 1),
            MCH_ST_Adv_Excavator_SubOption = new("MCH_ST_Adv_Excavator_SubOption", 1),
            MCH_ST_Adv_Turret_SubOption = new("MCH_ST_Adv_Turret_SubOption", 1),
            MCH_ST_Adv_BarrelStabiliser_SubOption = new("MCH_ST_Adv_BarrelStabiliser_SubOption", 1),
            MCH_ST_Adv_Wildfire_SubOption = new("MCH_ST_Adv_Wildfire_SubOption", 1),
            MCH_ST_Adv_FullMetalMachinist_SubOption = new("MCH_ST_Adv_FullMetalMachinist_SubOption", 1),
            MCH_ST_TurretUsage = new("MCH_ST_TurretUsage", 100),
            MCH_ST_ReassemblePool = new("MCH_ST_ReassemblePool", 0),
            MCH_ST_GaussRicoPool = new("MCH_ST_GaussRicoPool", 0),
            MCH_AoE_QueenOverDrive = new("MCH_AoE_QueenOverDrive", 20),
            MCH_ST_SecondWindThreshold = new("MCH_ST_SecondWindThreshold", 40),
            MCH_AoE_ReassemblePool = new("MCH_AoE_ReassemblePool", 0),
            MCH_AoE_TurretUsage = new("MCH_AoE_TurretUsage", 100),
            MCH_AoE_SecondWindThreshold = new("MCH_AoE_SecondWindThreshold", 40),
            MCH_VariantCure = new("MCH_VariantCure", 50);

        // 目標血量門檻（鍵名同上游）：預設 0＝不檢查，維持加入前的行為；上游預設 25。
        // *HPBossOption：0＝只對非頭目、1＝對全部目標。
        public static UserInt
            MCH_ST_WildfireHPOption = new("MCH_ST_WildfireHPOption", 0),
            MCH_ST_WildfireHPBossOption = new("MCH_ST_WildfireHPBossOption", 0),
            MCH_ST_BarrelStabilizerHPOption = new("MCH_ST_BarrelStabilizerHPOption", 0),
            MCH_ST_BarrelStabilizerHPBossOption = new("MCH_ST_BarrelStabilizerHPBossOption", 0),
            MCH_ST_HyperchargeHPOption = new("MCH_ST_HyperchargeHPOption", 0),
            MCH_ST_HyperchargeHPBossOption = new("MCH_ST_HyperchargeHPBossOption", 0),
            MCH_ST_QueenHPOption = new("MCH_ST_QueenHPOption", 0),
            MCH_ST_QueenHPBossOption = new("MCH_ST_QueenHPBossOption", 0),
            MCH_ST_ReassembleHPOption = new("MCH_ST_ReassembleHPOption", 0),
            MCH_ST_ReassembleHPBossOption = new("MCH_ST_ReassembleHPBossOption", 0),
            MCH_ST_ToolsHPOption = new("MCH_ST_ToolsHPOption", 0),
            MCH_ST_ToolsHPBossOption = new("MCH_ST_ToolsHPBossOption", 0),
            MCH_AoE_HyperchargeHPThreshold = new("MCH_AoE_HyperchargeHPThreshold", 0),
            MCH_AoE_ReassembleHPThreshold = new("MCH_AoE_ReassembleHPThreshold", 0),
            MCH_AoE_FlamethrowerHPOption = new("MCH_AoE_FlamethrowerHPOption", 0);

        // 預設 true：UserBool 的建構式在鍵不存在時會把預設值寫進設定字典，
        // 所以「既有使用者」與「全新安裝」都會拿到 true（與 EzConfig 的行為不同）。
        public static UserBool
            MCH_GaussRico_NoIdlePull = new("MCH_GaussRico_NoIdlePull", true);

        // 新鍵：預設 4 只對沒存過這個鍵的人生效；舊行為（≥5 隻）寫死在改前的碼裡，沒有舊鍵可沿用。
        public static UserInt
            MCH_AoE_AutoCrossbowTargets = new("MCH_AoE_AutoCrossbowTargets", 4);

        public static UserBool
            MCH_AoE_DrillHotShot = new("MCH_AoE_DrillHotShot", true);

        // 死者宮殿 180 層首領血量窗。UserData 只在鍵不存在時寫入預設值，之後改預設對已存鍵的使用者無效；
        // UserBoolArray 超出已存長度的索引讀到 false。⇒ 已上架的鍵不可改預設值、語意或陣列長度，要改就換新鍵名。
        public static UserBool
            MCH_DD180_Enabled = new("MCH_DD180_Enabled", true),
            MCH_DD180_NoEarlyOverdrive = new("MCH_DD180_NoEarlyOverdrive", true),
            MCH_DD180_PreBurstGate = new("MCH_DD180_PreBurstGate", true);

        public static UserInt
            MCH_DD180_BurstAt = new("MCH_DD180_BurstAt", 15),
            MCH_DD180_GateMaxSeconds = new("MCH_DD180_GateMaxSeconds", 25),
            // 新鍵名：舊鍵（預設 0）已寫進既有設定，沿用舊鍵＝新預設 1 對他們無效。
            MCH_DD180_BurstOrderV2 = new("MCH_DD180_BurstOrderV2", 1);

        public static UserFloat
            MCH_DD180_GateTop = new("MCH_DD180_GateTop", 16.5f);

        // 各保留項目的起始血量 %（依 MchPolicy.HoldSlot 順序）；取代單一的保留門檻。
        public static UserIntArray
            MCH_DD180_HoldStart = new("MCH_DD180_HoldStart", [.. MchPolicy.HoldStartDefaults]);

        public static UserBoolArray
            MCH_DD180_Hold = new("MCH_DD180_Hold", [true, true, true, true, true, true, true, true, true]);

        public static UserBoolArray
            MCH_ST_Reassembled = new("MCH_ST_Reassembled"),
            MCH_AoE_Reassembled = new("MCH_AoE_Reassembled"),
            MCH_AoE_GaussOptions = new("MCH_AoE_GaussOptions", [false, true]);

        #endregion
    }
}
