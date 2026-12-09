using Dalamud.Bindings.ImGui;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using WrathCombo.Window.Functions;

namespace WrathCombo.Combos.PvE;

internal partial class NIN
{
    internal static class Config
    {
        public static UserInt
            NIN_SimpleMudra_Choice = new("NIN_SimpleMudra_Choice", 1),
            Ninki_BhavaPooling = new("Ninki_BhavaPooling", 50),
            Trick_CooldownRemaining = new("Trick_CooldownRemaining", 10),
            Ninki_HellfrogPooling = new("Ninki_HellfrogPooling", 50),
            Ninki_BunshinPoolingST = new("Ninki_BunshinPoolingST", 50),
            Ninki_BunshinPoolingAoE = new("Ninki_BunshinPoolingAoE", 50),
            Advanced_Trick_Cooldown = new("Advanced_Trick_Cooldown", 15),
            Advanced_DotonTimer = new("Advanced_DotonTimer", 4),
            Advanced_DotonHP = new("Advanced_DotonHP", 20),
            BurnKazematoi = new("BurnKazematoi"),
            Advanced_TCJEnderAoE = new("Advanced_TCJEnderAoe", 0),
            SecondWindThresholdST = new("SecondWindThresholdST", 20),
            ShadeShiftThresholdST = new("ShadeShiftThresholdST"),
            BloodbathThresholdST = new("BloodbathThresholdST"),
            SecondWindThresholdAoE = new("SecondWindThresholdAoE"),
            ShadeShiftThresholdAoE = new("ShadeShiftThresholdAoE"),
            BloodbathThresholdAoE = new("BloodbathThresholdAoE"),
            NIN_VariantCure = new("NIN_VariantCure"),
            NIN_Adv_Opener_Selection = new("NIN_Adv_Opener_Selection", 0),
            NIN_Balance_Content = new("NIN_Balance_Content", 1),
            Advanced_TrueNorth = new("Advanced_TrueNorth"),
            NIN_Burst_HoldFrom = new("NIN_Burst_HoldFrom", 40),
            NIN_Burst_BurstAt = new("NIN_Burst_BurstAt", 15);
        public static UserBool
            Advanced_ChargePool = new("Advanced_ChargePool"),
            NIN_ST_Adv_HiddenTrick = new("NIN_ST_Adv_HiddenTrick", true),
            NIN_AoE_Adv_KunaiSave = new("NIN_AoE_Adv_KunaiSave", true),
            NIN_AoE_Adv_Raiju = new("NIN_AoE_Adv_Raiju", true),
            NIN_Burst_Participate = new("NIN_Burst_Participate", true);

        public static UserBoolArray
            NIN_Burst_Hold = new("NIN_Burst_Hold", BurstJobKit.DefaultMask(NinBurstPolicy.Profile));

        private static void DrawBurstOptions() =>
            BurstJobSettingsUi.Draw(NIN_Burst_Participate, NIN_Burst_HoldFrom, NIN_Burst_BurstAt, NIN_Burst_Hold,
                NinBurstPolicy.Profile.Slots.Length,
                [
                    new((int)NinBurstPolicy.Slot.TrickAttack, $"{TrickAttack.ActionName()}／{KunaisBane.ActionName()}",
                        "連同準備用的水遁／風遁一起扣（不開始那次結印）；身上已有忍隱、剩 6 秒內照放。\n" +
                        "扣住期間雷遁不再為它存層數（滿層照放）、夢幻三段等不再等它，忍氣快滿照放。"),
                    new((int)NinBurstPolicy.Slot.Mug, $"{Mug.ActionName()}／{Dokumori.ActionName()}",
                        "整段扣住，爆發時立刻放，不等攻其不備。"),
                    new((int)NinBurstPolicy.Slot.Kassatsu, Kassatsu.ActionName(),
                        "整段扣住。保留開始前就有的活殺自在照樣用掉，不讓它過期。"),
                    new((int)NinBurstPolicy.Slot.Assassinate, $"{Assassinate.ActionName()}／{DreamWithinADream.ActionName()}",
                        "整段扣住。"),
                    new((int)NinBurstPolicy.Slot.TenChiJin, TenChiJin.ActionName(),
                        "整段扣住（只擋開始，已開始的天地人照打完）。"),
                    new((int)NinBurstPolicy.Slot.Bunshin, Bunshin.ActionName(),
                        "整段扣住；殘影鐮鼬預備永不保留。"),
                    new((int)NinBurstPolicy.Slot.Meisui, Meisui.ActionName(),
                        "整段扣住（命水會吃掉忍隱）。"),
                    new((int)NinBurstPolicy.Slot.Ninki, $"{Bhavacakra.ActionName()}／{Hellfrog.ActionName()}（忍氣）",
                        "忍氣存著，到 85 照放一發免得溢出。"),
                ],
                "忍者：結印一旦開始（含忍術、天地人的後續）一律照打完，保留只擋開始。\n" +
                "死者宮殿 51 層以上同步 60 級：天地人 70、分身之術 80、命水 72、忍氣 62 級起才有，180 層會扣攻其不備（含水遁）、奪取、活殺自在、夢幻三段。\n" +
                "簡易模式照各項預設勾選。");

        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                case CustomComboPreset.NIN_ST_AdvancedMode_TrueNorth:
                    UserConfig.DrawHorizontalRadioButton(Advanced_TrueNorth, "Dynamic Positionals", $"Dynamic choice of {ArmorCrush.ActionName()}/{AeolianEdge.ActionName()} based on position and available charges.\nGo to Flank to build charges, Rear to spend them. \nPrevents overcap or waste and will use true north as needed.", 0);
                    UserConfig.DrawHorizontalRadioButton(Advanced_TrueNorth, $"Use Before {ArmorCrush.ActionName()} Only", $"Only triggers the use of True North before {ArmorCrush.ActionName()}.", 1);

                    break;
                case CustomComboPreset.NIN_ST_AdvancedMode_BalanceOpener:
                    UserConfig.DrawRadioButton(NIN_Adv_Opener_Selection, $"Standard Opener - 4th GCD {KunaisBane.ActionName()}", "", 0);
                    UserConfig.DrawRadioButton(NIN_Adv_Opener_Selection, $"Standard Opener - 3rd GCD {Dokumori.ActionName()}", "", 1);
                    UserConfig.DrawRadioButton(NIN_Adv_Opener_Selection, $"Standard Opener - 3rd GCD {KunaisBane.ActionName()}", "", 2);

                    UserConfig.DrawBossOnlyChoice(NIN_Balance_Content);
                    break;
                case CustomComboPreset.NIN_Simple_Mudras:
                    UserConfig.DrawRadioButton(NIN_SimpleMudra_Choice, "Mudra Path Set 1",
                        $"1. {Ten.ActionName()} Mudras -> {FumaShuriken.ActionName()}, {Raiton.ActionName()}/{HyoshoRanryu.ActionName()}, {Suiton.ActionName()} ({Doton.ActionName()} under {Kassatsu.ActionName()}).\n{Chi.ActionName()} Mudras -> {FumaShuriken.ActionName()}, {Hyoton.ActionName()}, {Huton.ActionName()}.\n{Jin.ActionName()} Mudras -> {FumaShuriken.ActionName()}, {Katon.ActionName()}/{GokaMekkyaku.ActionName()}, {Doton.ActionName()}",
                        1);

                    UserConfig.DrawRadioButton(NIN_SimpleMudra_Choice, "Mudra Path Set 2",
                        $"2. {Ten.ActionName()} Mudras -> {FumaShuriken.ActionName()}, {Hyoton.ActionName()}/{HyoshoRanryu.ActionName()}, {Doton.ActionName()}.\n{Chi.ActionName()} Mudras -> {FumaShuriken.ActionName()}, {Katon.ActionName()}, {Suiton.ActionName()}.\n{Jin.ActionName()} Mudras -> {FumaShuriken.ActionName()}, {Raiton.ActionName()}/{GokaMekkyaku.ActionName()}, {Huton.ActionName()} ({Doton.ActionName()} under {Kassatsu.ActionName()}).",
                        2);

                    break;

                case CustomComboPreset.NIN_ST_AdvancedMode:
                    UserConfig.DrawSliderInt(0, 10, BurnKazematoi, "Target HP% to dump all pooled Kazematoi below");
                    DrawBurstOptions();

                    break;

                case CustomComboPreset.NIN_ST_AdvancedMode_Bhavacakra:
                    UserConfig.DrawSliderInt(50, 100, Ninki_BhavaPooling,
                        "Set the minimal amount of Ninki required to have before spending on Bhavacakra.");

                    break;

                case CustomComboPreset.NIN_ST_AdvancedMode_TrickAttack:
                    UserConfig.DrawSliderInt(0, 21, Trick_CooldownRemaining,
                        "Set the amount of time remaining on Trick Attack cooldown before trying to set up with Suiton.");

                    UserConfig.DrawAdditionalBoolChoice(NIN_ST_Adv_HiddenTrick, "隱遁開場",
                        $"帶著{Hide.ActionName()}進戰鬥、在近戰距離內時，第一發就放{TrickAttack.ActionName()}（隱遁一放別的技能就沒了）。不受「延後攻其不備」選項限制。");

                    break;

                case CustomComboPreset.NIN_ST_AdvancedMode_Bunshin:
                    UserConfig.DrawSliderInt(50, 100, Ninki_BunshinPoolingST,
                        "Set the amount of Ninki required to have before spending on Bunshin.");

                    break;

                case CustomComboPreset.NIN_AoE_AdvancedMode_Bunshin:
                    UserConfig.DrawSliderInt(50, 100, Ninki_BunshinPoolingAoE,
                        "Set the amount of Ninki required to have before spending on Bunshin.");

                    break;

                case CustomComboPreset.NIN_ST_AdvancedMode_TrickAttack_Cooldowns:
                    UserConfig.DrawSliderInt(0, 21, Advanced_Trick_Cooldown,
                        "Set the amount of time remaining on Trick Attack cooldown to start saving cooldowns.");

                    break;

                case CustomComboPreset.NIN_ST_AdvancedMode_SecondWind:
                    UserConfig.DrawSliderInt(0, 100, SecondWindThresholdST,
                        "Set a HP% threshold for when Second Wind will be used.");

                    break;

                case CustomComboPreset.NIN_ST_AdvancedMode_ShadeShift:
                    UserConfig.DrawSliderInt(0, 100, ShadeShiftThresholdST,
                        "Set a HP% threshold for when Shade Shift will be used.");

                    break;

                case CustomComboPreset.NIN_ST_AdvancedMode_Bloodbath:
                    UserConfig.DrawSliderInt(0, 100, BloodbathThresholdST,
                        "Set a HP% threshold for when Bloodbath will be used.");

                    break;

                case CustomComboPreset.NIN_AoE_AdvancedMode_SecondWind:
                    UserConfig.DrawSliderInt(0, 100, SecondWindThresholdAoE,
                        "Set a HP% threshold for when Second Wind will be used.");

                    break;

                case CustomComboPreset.NIN_AoE_AdvancedMode_ShadeShift:
                    UserConfig.DrawSliderInt(0, 100, ShadeShiftThresholdAoE,
                        "Set a HP% threshold for when Shade Shift will be used.");

                    break;

                case CustomComboPreset.NIN_AoE_AdvancedMode_Bloodbath:
                    UserConfig.DrawSliderInt(0, 100, BloodbathThresholdAoE,
                        "Set a HP% threshold for when Bloodbath will be used.");

                    break;

                case CustomComboPreset.NIN_AoE_AdvancedMode_HellfrogMedium:
                    UserConfig.DrawSliderInt(50, 100, Ninki_HellfrogPooling,
                        "Set the amount of Ninki required to have before spending on Hellfrog Medium.");

                    break;

                case CustomComboPreset.NIN_AoE_AdvancedMode_Ninjitsus_Doton:
                    UserConfig.DrawSliderInt(0, 18, Advanced_DotonTimer,
                        "Sets the amount of time remaining on Doton before casting again.");

                    UserConfig.DrawSliderInt(0, 100, Advanced_DotonHP,
                        "Sets the max remaining HP percentage of the current target to cast Doton.");

                    break;

                case CustomComboPreset.NIN_AoE_AdvancedMode_TCJ:
                    UserConfig.DrawRadioButton(Advanced_TCJEnderAoE, "Ten Chi Jin Ender 1",
                        "Ends Ten Chi Jin with Suiton.", 0);

                    UserConfig.DrawRadioButton(Advanced_TCJEnderAoE, "Ten Chi Jin Ender 2",
                        "Ends Ten Chi Jin with Doton.\nIf you have Doton enabled, Ten Chi Jin will be delayed according to the settings in that feature.",
                        1);

                    break;

                case CustomComboPreset.NIN_ST_AdvancedMode_Ninjitsus_Raiton:
                    UserConfig.DrawAdditionalBoolChoice(Advanced_ChargePool, "Pool Charges",
                        "Waits until at least 2 seconds before your 2nd charge or if Trick Attack debuff is on your target before spending.\n" +
                        "已滿層時（攻其不備保存窗外）照放，不讓充能停住。");

                    break;

                case CustomComboPreset.NIN_AoE_AdvancedMode:
                    UserConfig.DrawAdditionalBoolChoice(NIN_AoE_Adv_Raiju, "月影雷獸",
                        $"身上有月影雷獸預備時先用掉（範圍連擊是近戰戰技，會清掉預備）：近戰內打{FleetingRaiju.ActionName()}，近戰外能衝時打{ForkedRaiju.ActionName()}。");

                    break;

                case CustomComboPreset.NIN_AoE_AdvancedMode_KunaisBane:
                    UserConfig.DrawAdditionalBoolChoice(NIN_AoE_Adv_KunaiSave, "為百雷銃留",
                        $"{KunaisBane.ActionName()} 20 秒內會好、身上還沒忍隱時，{Katon.ActionName()}不用掉最後一層（留給{Huton.ActionName()}）；\n" +
                        $"{KunaisBane.ActionName()}在忍隱到期前會好時，{Meisui.ActionName()}先不放（命水會吃掉忍隱）。");

                    break;

                case CustomComboPreset.NIN_Variant_Cure:
                    UserConfig.DrawSliderInt(1, 100, NIN_VariantCure, "HP% to be at or under", 200);
                    ImGui.TextDisabled("設為 1（出廠值）＝50");

                    break;
                                   
            }
        }
    }
}
