using Dalamud.Interface.Colors;
using Dalamud.Bindings.ImGui;
using ECommons.LanguageHelpers;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Window.Functions;
using static WrathCombo.Extensions.UIntExtensions;
using static WrathCombo.Window.Functions.SliderIncrements;
using static WrathCombo.Window.Functions.UserConfig;

namespace WrathCombo.Combos.PvE;
internal partial class RDM
{
    internal static class Config
    {
        public static UserInt
            RDM_VariantCure = new("RDM_VariantCure"),
            RDM_ST_Lucid_Threshold = new("RDM_LucidDreaming_Threshold", 6500),
            RDM_AoE_Lucid_Threshold = new("RDM_AoE_Lucid_Threshold", 6500),
            RDM_BalanceOpener_Content = new("RDM_BalanceOpener_Content", 1),
            RDM_ST_Acceleration_Charges = new("RDM_ST_Acceleration_Charges", 0),
            RDM_AoE_Acceleration_Charges = new("RDM_AoE_Acceleration_Charges", 0),
            RDM_ST_Corpsacorps_Distance = new("RDM_ST_Corpsacorps_Distance", 25),
            RDM_ST_Corpsacorps_Time = new("RDM_ST_Corpsacorps_Time", 0),
            RDM_ST_GapCloseCorpsacorps_Time = new("RDM_ST_GapCloseCorpsacorps_Time", 0),
            RDM_AoE_Corpsacorps_Distance = new("RDM_AoE_Corpsacorps_Distance", 25),
            RDM_AoE_Corpsacorps_Time = new("RDM_AoE_Corpsacorps_Time", 0),
            RDM_AoE_GapCloseCorpsacorps_Time = new("RDM_AoE_GapCloseCorpsacorps_Time", 0),
            RDM_Opener_Selection = new("RDM_Opener_Selection", 0),
            RDM_ST_VerCureThreshold = new("RDM_ST_VerCureThreshold", 40),
            RDM_ST_VerCureHardcastThreshold = new("RDM_ST_VerCureHardcastThreshold", 25),
            RDM_AoE_VerCureThreshold = new("RDM_AoE_VerCureThreshold", 40),
            RDM_AoE_VerCureHardcastThreshold = new("RDM_AoE_VerCureHardcastThreshold", 25),
            RDM_RaidwideMit_LeadTime = new("RDM_RaidwideMit_LeadTime", 5),
            RDM_Engage_Scope = new("RDM_Engage_Scope", 0),
            RDM_Engage_Window = new("RDM_Engage_Window", 3);

        public static UserBool
            RDM_ST_EngageCorpsacorps = new("RDM_ST_EngageCorpsacorps", true),
            RDM_AoE_EngageCorpsacorps = new("RDM_AoE_EngageCorpsacorps", true),
            RDM_MagickBarrier_UnknownKind = new("RDM_MagickBarrier_UnknownKind", false),
            RDM_MeleeStart_CastWindow = new("RDM_MeleeStart_CastWindow", true),
            RDM_MidCombo_Approach = new("RDM_MidCombo_Approach", true);

        // 爆發控制（新鍵）。UserBoolArray 不可往後加槽（舊使用者的陣列讀不到新槽＝不扣）：要加槽就開新鍵名。
        public static UserBool
            RDM_Burst_Row = new("RDM_Burst_Row", true);

        public static UserInt
            RDM_Burst_HoldFrom = new("RDM_Burst_HoldFrom", 40),
            RDM_Burst_BurstAt = new("RDM_Burst_BurstAt", 15);

        // 非首領戰的鼓勵／魔元化血量門檻：照戰士 WAR_*_IRTrashFloor，0＝不檢查。
        public static UserInt
            RDM_ST_EmboldenTrashFloor = new("RDM_ST_EmboldenTrashFloor", 25),
            RDM_ST_ManaficationTrashFloor = new("RDM_ST_ManaficationTrashFloor", 25),
            RDM_AoE_EmboldenTrashFloor = new("RDM_AoE_EmboldenTrashFloor", 25),
            RDM_AoE_ManaficationTrashFloor = new("RDM_AoE_ManaficationTrashFloor", 25);

        private const string BuffTrashFloorLabel =
            "非首領戰時，目標血量低於此值（%）就不開（增益時間用不完）。\n首領戰、沒有目標時不套用；爆發控制的爆發時段不套用；設為 0＝不檢查";

        public static UserBoolArray
            RDM_Burst_Hold = new("RDM_Burst_Hold", [.. RdmBurstPolicy.DefaultHold]);

        internal static void Draw(CustomComboPreset preset)
        {
            switch (preset)
            {
                case CustomComboPreset.RDM_Balance_Opener:
                    DrawHorizontalRadioButton(RDM_Opener_Selection, "Standard Opener", "Balance Standard Opener", 0);
                    DrawHorizontalRadioButton(RDM_Opener_Selection, "GapClosing Adjusted Standard Opener", "Shifts the melee a little bit to put a gapcloser in", 1);

                    ImGui.Indent();
                    DrawBossOnlyChoice(RDM_BalanceOpener_Content);
                    ImGui.Unindent();
                    break;
                
                case CustomComboPreset.RDM_ST_DPS:
                    DrawBurstOptions();
                    break;

                case CustomComboPreset.RDM_Variant_Cure:
                    DrawSliderInt(1, 100, RDM_VariantCure, "HP% to be at or under", 200);
                    ImGui.TextDisabled("設為 1（出廠值）＝50");
                    break;

                case CustomComboPreset.RDM_ST_MeleeCombo:
                    if (P.IPCSearch.AutoActions[CustomComboPreset.RDM_ST_DPS] == true && 
                        CustomComboFunctions.IsNotEnabled(CustomComboPreset.RDM_ST_MeleeCombo_IncludeRiposte))
                    {
                        ImGui.Indent();
                        ImGui.TextColored(ImGuiColors.DalamudRed, "WARNING: RIPOSTE IS NOT ENABLED.");
                        ImGui.TextColored(ImGuiColors.DalamudRed, "自動循環將不會自動啟動近戰連擊");
                        ImGui.Unindent();
                    }
                    DrawMeleeStartCastWindow();
                    DrawMidComboApproach();
                    break;

                case CustomComboPreset.RDM_AoE_MeleeCombo:
                    DrawMeleeStartCastWindow();
                    break;
                
                case CustomComboPreset.RDM_ST_Corpsacorps:
                    DrawSliderInt(0, 25, RDM_ST_Corpsacorps_Distance,
                        " Use when Distance from target is less than or equal to:");
                    
                    DrawSliderInt(0, 5, RDM_ST_Corpsacorps_Time,
                        " How long you need to be stationary to use. Zero to disable");
                    DrawEngageOptions(RDM_ST_EngageCorpsacorps);
                    break;

                case CustomComboPreset.RDM_ST_MeleeCombo_GapCloser:
                    DrawSliderInt(0, 5, RDM_ST_GapCloseCorpsacorps_Time,
                        " How long you need to be stationary to use. Zero to disable");
                    break;

                case CustomComboPreset.RDM_AoE_Corpsacorps:
                    DrawSliderInt(0, 25, RDM_AoE_Corpsacorps_Distance,
                        " Use when Distance from target is less than or equal to:");
                    DrawSliderInt(0, 5, RDM_AoE_Corpsacorps_Time,
                        " How long you need to be stationary to use. Zero to disable");
                    DrawEngageOptions(RDM_AoE_EngageCorpsacorps);
                    break;

                case CustomComboPreset.RDM_AoE_MeleeCombo_GapCloser:
                    DrawSliderInt(0, 5, RDM_AoE_GapCloseCorpsacorps_Time,
                        " How long you need to be stationary to use. Zero to disable");
                    break;

                case CustomComboPreset.RDM_ST_Embolden:
                    DrawSliderInt(0, 75, RDM_ST_EmboldenTrashFloor, BuffTrashFloorLabel);
                    break;

                case CustomComboPreset.RDM_ST_Manafication:
                    DrawSliderInt(0, 75, RDM_ST_ManaficationTrashFloor, BuffTrashFloorLabel);
                    break;

                case CustomComboPreset.RDM_AoE_Embolden:
                    DrawSliderInt(0, 75, RDM_AoE_EmboldenTrashFloor, BuffTrashFloorLabel);
                    break;

                case CustomComboPreset.RDM_AoE_Manafication:
                    DrawSliderInt(0, 75, RDM_AoE_ManaficationTrashFloor, BuffTrashFloorLabel);
                    break;

                case CustomComboPreset.RDM_ST_Lucid:
                    DrawSliderInt(0, 10000, RDM_ST_Lucid_Threshold, $"Add {Role.LucidDreaming.ActionName()} when below this MP", sliderIncrement: Hundreds);
                    break;

                case CustomComboPreset.RDM_AoE_Lucid:
                    DrawSliderInt(0, 10000, RDM_AoE_Lucid_Threshold, $"Add {Role.LucidDreaming.ActionName()} when below this MP", sliderIncrement: Hundreds);
                    break;
                
                case CustomComboPreset.RDM_ST_Acceleration:
                    DrawSliderInt(0, 1, RDM_ST_Acceleration_Charges, "How many charges to keep ready\n (0 = Use All)");
                    DrawChargePoolNote(Acceleration, RDM_ST_Acceleration_Charges);
                    break;

                case CustomComboPreset.RDM_AoE_Acceleration:
                    DrawSliderInt(0, 1, RDM_AoE_Acceleration_Charges, "How many charges to keep ready?\n (0 = Use All)");
                    DrawChargePoolNote(Acceleration, RDM_AoE_Acceleration_Charges);
                    break;

                case CustomComboPreset.RDM_ST_VerCure:
                    DrawVerCureSliders(RDM_ST_VerCureThreshold, RDM_ST_VerCureHardcastThreshold);
                    break;

                case CustomComboPreset.RDM_AoE_VerCure:
                    DrawVerCureSliders(RDM_AoE_VerCureThreshold, RDM_AoE_VerCureHardcastThreshold);
                    break;

                case CustomComboPreset.RDM_ST_Addle:
                case CustomComboPreset.RDM_ST_MagickBarrier:
                case CustomComboPreset.RDM_AoE_Addle:
                case CustomComboPreset.RDM_AoE_MagickBarrier:
                    DrawSliderInt(1, 15, RDM_RaidwideMit_LeadTime,
                        "Use it this many seconds or less before a raidwide: the BossMod (Reborn) prediction, or the remaining enemy cast time when there is no prediction (shared by all four options)".Loc(), 200);
                    if (preset is CustomComboPreset.RDM_ST_MagickBarrier or CustomComboPreset.RDM_AoE_MagickBarrier)
                        DrawAdditionalBoolChoice(RDM_MagickBarrier_UnknownKind,
                            "Also use ?? when the damage type cannot be told".Loc(MagickBarrier.ActionName()),
                            ("?? only reduces magic damage: it waits for a raidwide known to be magic (BossMod (Reborn) prediction, or the enemy cast when there is no prediction) and is never used against physical ones. " +
                             "Turn this on to also use it when the type cannot be told. Shared by single-target and AoE.").Loc(MagickBarrier.ActionName()));
                    break;
            }
        }

        private static void DrawBurstOptions() =>
            BurstJobSettingsUi.Draw(RDM_Burst_Row, RDM_Burst_HoldFrom, RDM_Burst_BurstAt, RDM_Burst_Hold, RdmBurstPolicy.SlotCount,
            [
                new((int)RdmBurstPolicy.Slot.Embolden, Embolden.ActionName(),
                    "保留期間不放，留到爆發時配魔法劍術近戰一起打（58 級起）。"),
                new((int)RdmBurstPolicy.Slot.Manafication, Manafication.ActionName(),
                    "保留期間不放（60 級起）。爆發時不等鼓勵冷卻對齊。"),
                new((int)RdmBurstPolicy.Slot.ManaPool, "囤黑白魔元",
                    "保留期間黑白魔元都到 100 才開近戰連擊（只在快溢出時才開），\n" +
                    "爆發時門檻降到 50，讓鼓勵期間打得出兩套以上的魔法劍術近戰。\n" +
                    "交劍、短兵相接、飛刺、六分反擊照一般循環；爆發時交劍不再留一格等鼓勵。"),
            ],
            "簡易模式沒有這些勾選：保留期間一律扣住以上三項。");

        private static void DrawVerCureSliders(UserInt instant, UserInt hardcast)
        {
            DrawSliderInt(1, 100, instant,
                "Cast it instantly (Dualcast or ??) at or under this HP%".Loc(Role.Swiftcast.ActionName()), 200);
            DrawSliderInt(0, 100, hardcast,
                "Hardcast only while standing still, at or under this HP% (0 disables)".Loc(), 200);
        }

        private static void DrawMeleeStartCastWindow() =>
            DrawAdditionalBoolChoice(RDM_MeleeStart_CastWindow,
                "快要移動閃避時不開近戰連段",
                "BossMod(Reborn) 回報剩下能站的時間不夠打完整段近戰（單體約 5.7 秒、魔劃圓斬約 5 秒）時，先不放魔回刺／魔劃圓斬起手、繼續遠程；\n" +
                "魔法劍術（魔元化給的三段）照放，已經開始的連段照常接完。\n" +
                "需要自動循環設定裡的「BossMod(Reborn) 回報唸不完時不起詠唱」開著；BossMod(Reborn) 沒載入時照常開連段。\n\n預設：開啟");

        private static void DrawMidComboApproach() =>
            DrawAdditionalBoolChoice(RDM_MidCombo_Approach,
                "連段中被擠出近戰又不能衝回去時，請 BossMod(Reborn) 帶回近戰",
                "魔回刺／魔交擊斬之後人在近戰外、魔元夠接下一段，而這個 GCD 不會用短兵相接衝回去（沒有次數、射程外或落點不確定安全）時，\n" +
                "請 BossMod(Reborn) 的 AI 帶回目標近戰距離內；這個 GCD 照舊放遠程，不空等。\n" +
                "閃避與首領模組優先、讀條中不起步；只對已開打的目標、不會多拉怪或波及不可波及的敵人時才送。\n" +
                "需要自動循環設定裡的「射程不足或看不到目標時請 BossMod(Reborn) 帶到可施放的位置」開著，且 BossMod(Reborn) 的 AI 開著。\n\n預設：開啟");

        private static void DrawEngageOptions(UserBool engage)
        {
            DrawAdditionalBoolChoice(engage,
                "Open pulls with ?? (auto-rotation only)".Loc(Corpsacorps.ActionName()),
                ("Out of combat or right after combat starts, when the target is in range but outside melee range, dash in first. " +
                 "If BossMod (Reborn) says the landing spot is unsafe, open with an instant cast instead (??, ??, ??); when it cannot tell, dash as usual.")
                .Loc(GrandImpact.ActionName(), Acceleration.ActionName(), Role.Swiftcast.ActionName()));
            if (!engage)
                return;

            ImGui.Indent();
            DrawRadioButton(RDM_Engage_Scope, "F.A.T.E. targets only".Loc(), "", 0);
            DrawRadioButton(RDM_Engage_Scope, "All field pulls (incl. critical engagements)".Loc(), "", 1);
            DrawSliderInt(0, 10, RDM_Engage_Window,
                "Also within this many seconds after combat starts (0 = out of combat only; shared by single-target and AoE)".Loc(), 200);
            ImGui.Unindent();
        }
    }
}
