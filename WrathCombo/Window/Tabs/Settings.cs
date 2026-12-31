using System;
using System.Linq;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using System.Numerics;
using Dalamud.Interface.Colors;
using ECommons.GameHelpers;
using ECommons.ImGuiMethods;
using ECommons.LanguageHelpers;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Services;
using WrathCombo.Window.Functions;
using ECommons.DalamudServices;
using WrathCombo.Resources.Dictionary.Chinese;

namespace WrathCombo.Window.Tabs
{
    internal class Settings : ConfigWindow
    {
        internal new static void Draw()
        {
            using (ImRaii.Child("main", new Vector2(0, 0), true))
            {
                ImGui.Text("This tab allows you to customise your options for Wrath Combo.".Loc());

                #region UI Options

                ImGuiEx.Spacing(new Vector2(0, 20));
                ImGuiEx.TextUnderlined("Main UI Options".Loc());

                #region SubCombos

                var hideChildren = Service.Configuration.HideChildren;

                if (ImGui.Checkbox("Hide SubCombo Options".Loc(), ref hideChildren))
                {
                    Service.Configuration.HideChildren = hideChildren;
                    Service.Configuration.Save();
                }

                ImGuiComponents.HelpMarker("Hides the sub-options of disabled features.".Loc());

                #endregion

                #region Conflicting

                bool hideConflicting = Service.Configuration.HideConflictedCombos;
                if (ImGui.Checkbox("Hide Conflicted Combos".Loc(), ref hideConflicting))
                {
                    Service.Configuration.HideConflictedCombos = hideConflicting;
                    Service.Configuration.Save();
                }

                ImGuiComponents.HelpMarker("Hides any combos that conflict with others you have selected.".Loc());

                #endregion

                #region Shorten DTR bar text

                // 資訊欄固定只畫圖示（UpdateDtrBar），此開關沒有讀取端；欄位與使用者的值刻意保留，日後恢復文字時不遺失。
                bool shortDTRText = Service.Configuration.ShortDTRText;
                var dtrIconOnlyNote = "This version's Server Info Bar entry only shows an icon; this option has no effect.".Loc();

                ImGui.BeginDisabled();
                ImGui.Checkbox("Shorten Server Info Bar Text".Loc(), ref shortDTRText);
                ImGui.EndDisabled();
                if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                    ImGui.SetTooltip(dtrIconOnlyNote);

                ImGui.SameLine();
                ImGui.TextColored(ImGuiColors.DalamudGrey, "(No effect)".Loc());
                ImGuiComponents.HelpMarker(dtrIconOnlyNote);

                #endregion

                #region TargetHelper

                Vector4 colour = Service.Configuration.TargetHighlightColor;
                if (ImGui.ColorEdit4("Target Highlight Colour".Loc(), ref colour, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.AlphaPreview | ImGuiColorEditFlags.AlphaBar))
                    Service.Configuration.TargetHighlightColor = colour;   // 即時預覽，保持每幀更新

                // 在色盤上拖曳時 ColorEdit4 每幀都回傳 true，存檔改到編輯結束時做。
                if (ImGui.IsItemDeactivatedAfterEdit())
                    Service.Configuration.Save();

                ImGuiComponents.HelpMarker("Draws a box around party members in the vanilla Party List, as targeted by certain features.\nSet Alpha to 0 to hide the box.".Loc());

                ImGui.SameLine();
                ImGui.TextColored(ImGuiColors.DalamudGrey, "(Only used by ?? currently)".Loc(CustomComboFunctions.JobIDs.JobIDToName(33)));

                #endregion

                ImGuiEx.Spacing(new Vector2(0, 10));

                #region Open to PvE

                if (ImGui.Checkbox("Open Wrath to the PvE Features tab".Loc(), ref
                        Service.Configuration.OpenToPvE))
                    Service.Configuration.Save();

                ImGuiComponents.HelpMarker(("When you open Wrath with `/wrath`, it will open to the PvE Features tab, instead of the last tab you were on." +
                                           "\nSame as always using the `/wrath pve` command to open Wrath.").Loc());

                #endregion

                #region Open to PvP

                if (ImGui.Checkbox("Open Wrath to the PvP Features tab in PvP areas".Loc(), ref
                        Service.Configuration.OpenToPvP))
                    Service.Configuration.Save();

                ImGuiComponents.HelpMarker(("Same as above, when you open Wrath with `/wrath`, it will open to the PvP Features tab, instead of the last tab you were on, when in a PvP area." +
                                           "\nSimilar to using the `/wrath pvp` command to open Wrath.").Loc());

                ImGui.SameLine();
                ImGui.TextColored(ImGuiColors.DalamudGrey, "(Will override the option above)".Loc());

                #endregion

                #region Open to Current Job

                if (ImGui.Checkbox("Open PvE Features UI to Current Job on Opening".Loc(), ref Service.Configuration.OpenToCurrentJob))
                    Service.Configuration.Save();

                ImGuiComponents.HelpMarker("When you open Wrath's UI, if your last tab was PvE, it will automatically open to the job you are currently playing.".Loc());

                #endregion

                #region Open to Current Job on Switching

                if (ImGui.Checkbox("Open PvE Features UI to Current Job on Switching Jobs".Loc(), ref Service.Configuration.OpenToCurrentJobOnSwitch))
                    Service.Configuration.Save();

                ImGuiComponents.HelpMarker("When you switch jobs, it will automatically switch the PvE Features tab to the job you are currently playing.".Loc());

                #endregion

                #endregion

                #region Rotation Behavior Options

                ImGuiEx.Spacing(new Vector2(0, 20));
                ImGuiEx.TextUnderlined("Rotation Behavior Options".Loc());

                #region Spells while Moving

                if (ImGui.Checkbox("Block spells if moving".Loc(), ref Service.Configuration.BlockSpellOnMove))
                    Service.Configuration.Save();

                ImGuiComponents.HelpMarker("Completely blocks spells from being used if you are moving, by replacing your actions with Savage Blade.\nThis would supersede combo-specific movement options, available for most jobs.\n\nIt is recommended to keep this off, as most combos already handle this more gracefully.\nDefault: Off".Loc());

                #endregion

                #region Action Changing

                if (ImGui.Checkbox("Action Replacing".Loc(), ref Service.Configuration.ActionChanging))
                    Service.Configuration.Save();

                ImGuiComponents.HelpMarker("Controls whether Actions will be Intercepted Replaced with combos from the plugin.\nIf disabled, your manual presses of abilities will no longer be affected by your Wrath settings.\n\nAuto-Rotation will work regardless of the setting.\n\nControlled by the `/wrath combo` command.\n\nIt is REQUIRED to keep this on if you use want to use Wrath without Auto Rotation.\nDefault: On".Loc());

                #endregion

                #region Performance Mode

                if (Service.Configuration.ActionChanging) {
                    ImGui.Indent();
                    if (ImGui.Checkbox("Performance Mode".Loc(), ref Service.Configuration.PerformanceMode))
                        Service.Configuration.Save();

                    ImGuiComponents.HelpMarker("This mode will disable actions being changed on your hotbar, but will still continue to work in the background as you press your buttons.\n\nIt is recommended to try turing this on if you have performance issues.\nDefault: Off".Loc());
                    ImGui.Unindent();
                }

                #endregion

                #region Queued Action Suppression

                if (ImGui.Checkbox("Queued Action Suppression".Loc(), ref Service.Configuration.SuppressQueuedActions))
                    Service.Configuration.Save();

                ImGuiComponents.HelpMarker("While Enabled:\nWhenever you queue an action that is not the same as the button you are pressing, Wrath will disable every other Combo, preventing them from thinking the queued action should trigger them.\n- This prevents combos from conflicting with each other, just because of overlap in actions that combos return and actions that combos replace.\n- This does however cause the Replaced Action for each combo to 'flash' through as actions are queued.\nThat 'flashed' action won't go through, it is only visual.\n\nWhile Disabled:\nCombos will not be disabled when actions are queued from a combo.\n- This prevents your hotbars 'flashing', that is the only benefit.\n- This does however allow Combos to conflict with each other, if one combo returns an action that another combo has as its Replaced Action.\nWe do NOT mark these types of conflicts, and we do NOT try to avoid them as we add new features.\n\nIt is STRONGLY recommended to keep this setting On.\nIf the 'flashing' bothers you it is MUCH more advised to use Performance Mode,\ninstead of turning this off.\nDefault: On".Loc());

                ImGui.SameLine();
                ImGuiEx.Spacing(new Vector2(10, 0));
                ImGui.TextColored(ImGuiColors.DalamudGrey, "read more:".Loc());

                ImGuiComponents.HelpMarker(("With this enabled, whenever you queue an action that is not the same as the button you are pressing, it will disable every other button's feature from running. This resolves a number of issues where incorrect actions are performed due to how the game processes queued actions, however the visual experience on your hotbars is degraded. This is not recommended to be disabled, however if you feel uncomfortable with hotbar icons changing quickly this is one way to resolve it (or use Performance Mode) but be aware that this may introduce unintended side effects to combos if you have a lot enabled for a job." +
                    "\n\n" +
                    "For a more complicated explanation, whenever an action is used, the following happens:" +
                    "\n1. If the action invokes the GCD (Weaponskills & Spells), if the GCD currently isn't active it will use it right away." +
                    "\n2. Otherwise, if you're within the \"Queue Window\" (normally the last 0.5s of the GCD), it gets added to the queue before it is used." +
                    "\n3. If the action is an Ability, as long as there's no animation lock currently happening it will execute right away." +
                    "\n4. Otherwise, it is added to the queue immediately and then used when the animation lock is finished." +
                    "\n\nFor step 1, the action being passed to the game is the original, unmodified action, which is then converted at use time. At step 2, things get messy as the queued action still remains the unmodified action, but when the queue is executed it treats it as if the modified action *is* the unmodified action." +
                    "\n\nE.g. Original action Cure, modified action Cure II. At step 1, the game is okay to convert Cure to Cure II because that is what we're telling it to do. However, when Cure is passed to the queue, it treats it as if the unmodified action is Cure II." +
                    "\n\nThis is similar for steps 3 & 4, except it can just happen earlier." +
                    "\n\nHow this impacts us is if using the example before, we have a feature replacing Cure with Cure II, and another replacing Cure II with Regen and you enable both, the following happens:" +
                    "\n\nStep 1, Cure is passed to the game, is converted to Cure II.\nYou press Cure again at the Queue Window, Cure is passed to the queue, however the queue when it goes to execute will treat it as Cure II.\nResult is instead of Cure II being executed, it's Regen, because we've told it to modify Cure II to Regen." +
                    "\nThis was not part of the first feature, therefore an incorrect action." +
                    "\n\nOur workaround for this is to disable all other actions being replaced if they don't match the queued action, which this setting controls.").Loc());

                #endregion

                #region Throttle

                var len = new[]
                    {
                        "milliseconds".Loc(), "seconds".Loc(), "yalms".Loc(),
                        "%% of cast".Loc(), "oGCDs".Loc(),
                    }
                    .Max(unit => ImGui.CalcTextSize(unit).X);

                ImGui.PushItemWidth(75);
                var throttle = Service.Configuration.Throttle;
                if (ImGui.InputInt("###ActionThrottle",
                        ref throttle, 0, 0))
                {
                    Service.Configuration.Throttle = Math.Clamp(throttle, 0, 1500);
                    Service.Configuration.Save();
                }

                ImGui.SameLine();
                var pos = ImGui.GetCursorPosX() + len;
                ImGui.Text("milliseconds".Loc());
                ImGui.SameLine(pos);
                ImGui.Text("   -   Action Updater Throttle".Loc());


                ImGuiComponents.HelpMarker((
                    "This is the restriction for how often combos will update the action on your hotbar." +
                    "\nBy default this isn't restricting the combos, so you always get an up-to-date action." +
                    "\n\nIf you have minor FPS issues, you can increase this value to make combos run less often." +
                    "\nThis makes your combos less responsive, and perhaps even clips GCDs." +
                    "\nAt high values, this can break your rotation entirely." +
                    "\nMore severe FPS issues should instead be handled with Performance Mode option above." +
                    "\n\n200ms can make a reasonable difference in your FPS." +
                    "\nValues over 500ms are NOT recommended." +
                    "\nDefault: 50").Loc());

                #endregion

                #region Movement Check Delay

                ImGui.PushItemWidth(75);
                if (ImGui.InputFloat("###MovementLeeway", ref Service.Configuration.MovementLeeway))
                    Service.Configuration.Save();

                ImGui.SameLine();
                ImGui.Text("seconds".Loc());

                ImGui.SameLine(pos);

                ImGui.Text("   -   Movement Check Delay".Loc());

                ImGuiComponents.HelpMarker("Many features check if you are moving to decide actions, this will allow you to set a delay on how long you need to be moving before it recognizes you as moving.\nThis allows you to not have to worry about small movements affecting your rotation, primarily for casters.\n\nIt is recommended to keep this value between 0 and 1 seconds.\nDefault: 0.0".Loc());

                #endregion

                #region Opener Failure Timeout

                if (ImGui.InputFloat("###OpenerTimeout", ref Service.Configuration.OpenerTimeout))
                    Service.Configuration.Save();

                ImGui.SameLine();
                ImGui.Text("seconds".Loc());

                ImGui.SameLine(pos);

                ImGui.Text("   -   Opener Failure Timeout".Loc());

                ImGuiComponents.HelpMarker("During an opener if this amount of time has passed since your last action, it will fail the opener and resume with non-opener functionality.\n\nIt is recommended to keep this value below 6.\nDefault: 4.0".Loc());

                #endregion

                #region Melee Offset
                var offset = (float)Service.Configuration.MeleeOffset;

                if (ImGui.InputFloat("###MeleeOffset", ref offset))
                {
                    Service.Configuration.MeleeOffset = (double)offset;
                    Service.Configuration.Save();
                }

                ImGui.SameLine();
                ImGui.Text("yalms".Loc());
                ImGui.SameLine(pos);

                ImGui.Text("   -   Melee Distance Offset".Loc());

                ImGuiComponents.HelpMarker("Offset of melee check distance.\nFor those who don't want to immediately use their ranged attack if the boss walks slightly out of range.\n\nFor example, a value of -0.5 would make you have to be 0.5 yalms closer to the target,\nor a value of 2 would disable triggering of ranged features until you are 2 yalms further from the hitbox.\n\nIt is recommended to keep this value at 0.\nDefault: 0.0".Loc());
                #endregion

                #region Interrupt Delay

                var delay = (int)(Service.Configuration.InterruptDelay * 100d);

                if (ImGui.SliderInt("###InterruptDelay",
                    ref delay, 0, 100))
                {
                    delay = delay.RoundOff(SliderIncrements.Fives);

                    Service.Configuration.InterruptDelay = ((double)delay) / 100d;
                }

                // 拖曳中每幀都回傳 true，存檔改到編輯結束時做。
                if (ImGui.IsItemDeactivatedAfterEdit())
                    Service.Configuration.Save();
                ImGui.SameLine();
                ImGui.Text("%% of cast".Loc());
                ImGui.SameLine( pos);
                ImGui.Text("   -   Interrupt Delay".Loc());

                ImGuiComponents.HelpMarker("The percentage of a total cast time to wait before interrupting.\nApplies to all interrupts, in every job's combos.\n\nIt is recommend to keep this value below 50%.\nDefault: 0%".Loc());

                #endregion

                #region Maximum Weaves

                ImGui.PushItemWidth(75);
                ImGui.SliderInt("###MaximumWeaves", ref Service.Configuration.MaximumWeavesPerWindow, 1, 3);
                // 拖曳中每幀都回傳 true，存檔改到編輯結束時做。
                if (ImGui.IsItemDeactivatedAfterEdit())
                    Service.Configuration.Save();

                ImGui.SameLine();
                ImGui.Text("oGCDs".Loc());

                ImGui.SameLine(pos);

                ImGui.Text("   -   Maximum number of Weaves".Loc());

                ImGuiComponents.HelpMarker("This controls how many oGCDs are allowed between GCDs.\nThe sort of 'default' for the game is double weaving, but triple weaving is completely possible to do with low enough latency (of every kind); but if you struggle with latency of some sort, single weaving may even be a good answer for you.\nTriple weaving is already done in a manner where we try to avoid clipping GCDs, and as such doesn't happen particularly often even if you do have good latency, so it is a safe option as far as parses/etc goes.\n\nDefault: 2".Loc());

                #endregion

                #region Burst Control

                ImGuiEx.Spacing(new Vector2(0, 20));
                ImGuiEx.TextUnderlined("爆發控制");
                BurstControlSection.Draw();

                #endregion

                #endregion

                #region Targeting Options

                ImGuiEx.Spacing(new Vector2(0, 20));
                ImGuiEx.TextUnderlined("Targeting Options".Loc());

                #region Mechanic-Aware Interrupt / Stun Targeting

                var mechanicAware = Service.Configuration.MechanicAwareTargeting;
                if (ImGui.Checkbox("Mechanic-Aware Interrupt & Stun Targeting".Loc(),
                        ref mechanicAware))
                {
                    Service.Configuration.MechanicAwareTargeting = mechanicAware;
                    Service.Configuration.Save();
                }

                ImGuiComponents.HelpMarker((
                    "When picking a target to Interrupt or Stun, prefer the enemies that BossMod (Reborn) has flagged as the ones that actually need it for the current mechanic.\n\n" +
                    "Without this, Wrath interrupts anything that reports an interruptible cast, and stuns anything that is not a boss - which wastes cooldowns on casts that do not matter.\n\n" +
                    "The flags are only used to re-order the candidates Wrath already accepted; every existing check (hostile, targetable, in range, interruptible, stun immunity tracking) still applies.\n" +
                    "If BossMod (Reborn) is not installed, or it has nothing flagged right now, this behaves exactly like it is off.\n\n" +
                    "Default: Off").Loc());

                if (mechanicAware)
                {
                    ImGui.Indent();

                    var strictOnly =
                        Service.Configuration.MechanicAwareTargetingStrictOnly;
                    if (ImGui.Checkbox("Only act on flagged targets".Loc(),
                            ref strictOnly))
                    {
                        Service.Configuration.MechanicAwareTargetingStrictOnly =
                            strictOnly;
                        Service.Configuration.Save();
                    }

                    ImGuiComponents.HelpMarker((
                        "Stricter: instead of merely preferring the flagged enemies, only flagged enemies are considered at all.\n\n" +
                        "This REDUCES how often you interrupt and stun. If BossMod (Reborn) is missing, or has nothing flagged, no target is picked and nothing is used.\n" +
                        "A one-off note is written to the log (Information level) while this is on and no flags can be read, so a silent 'the feature stopped working' can be told apart from 'there was nothing to interrupt'.\n\n" +
                        "Default: Off").Loc());

                    ImGui.Unindent();
                }

                var ddSelective = Service.Configuration.DeepDungeonSelectiveInterrupt;
                if (ImGui.Checkbox("Deep Dungeons: Only Interrupt Casts BossMod (Reborn) Flags".Loc(),
                        ref ddSelective))
                {
                    Service.Configuration.DeepDungeonSelectiveInterrupt = ddSelective;
                    Service.Configuration.Save();
                }

                ImGuiComponents.HelpMarker((
                    "On deep dungeon floors that are not boss floors, Interject and Head Graze are only used on casts that BossMod (Reborn) flags as worth interrupting; other interruptible casts are let through so the cooldown is ready for the ones that matter.\n\n" +
                    "This only takes effect while the BossModReborn deep dungeon module is running with its 'Only flag must-interrupt casts on normal floors' option on; while it does, casts BossModReborn has not flagged are not interrupted.\n" +
                    "Boss floors, other content, that module or option being off, an older BossModReborn, the original BossMod, and BossModReborn missing or failing to answer all behave exactly like this is off.\n" +
                    "Each skipped or redirected interrupt is written to the log (Information level).\n\n" +
                    "Default: Off").Loc());

                if (ddSelective)
                {
                    ImGui.Indent();

                    var ddRetarget = Service.Configuration.DeepDungeonInterruptRetarget;
                    if (ImGui.Checkbox("Head Graze the flagged caster instead".Loc(),
                            ref ddRetarget))
                    {
                        Service.Configuration.DeepDungeonInterruptRetarget = ddRetarget;
                        Service.Configuration.Save();
                    }

                    ImGuiComponents.HelpMarker((
                        "When your current target does not need interrupting but another enemy in range and line of sight is casting a flagged spell, Head Graze is sent at that enemy.\n" +
                        "Only the action's target changes; your selected target stays the same.\n\n" +
                        "Default: Off").Loc());

                    ImGui.Unindent();
                }

                var dexStunGate = Service.Configuration.MonsterDexStunGate;
                if (ImGui.Checkbox("Skip Stun-Immune Enemies (DeepDungeonLens / MonsterDex)".Loc(),
                        ref dexStunGate))
                {
                    Service.Configuration.MonsterDexStunGate = dexStunGate;
                    Service.Configuration.Save();
                }

                ImGuiComponents.HelpMarker((
                    "Ask DeepDungeonLens (or MonsterDex, if DeepDungeonLens is not installed) whether the enemy can be stunned at all, and skip it when the answer is a definite no.\n\n" +
                    "Only a definite 'not stunnable' excludes an enemy. Neither plugin installed, no entry for that enemy, or any failed lookup all count as 'unknown', and unknown always passes - so this can never silently disable your stuns.\n\n" +
                    "Default: Off").Loc());

                var controlMarks = Service.Configuration.BossModControlMarks;
                if (ImGui.Checkbox("Follow BossMod (Reborn) Danger Marks for Stuns and Interrupts".Loc(),
                        ref controlMarks))
                {
                    Service.Configuration.BossModControlMarks = controlMarks;
                    Service.Configuration.Save();
                }

                ImGuiComponents.HelpMarker((
                    "When BossMod (Reborn) flags a cast as one that must be stunned, automatic stuns are used on it even if the caster is a boss or a boss fight is in progress (both are normally skipped). This only applies while the flag is up.\n\n" +
                    "When a BossMod (Reborn) module reserves stuns or interrupts for specific casts, they are not used on anything else during that fight, so the cooldown is ready for the cast that matters.\n\n" +
                    "BossMod (Reborn) missing, an older version, or nothing flagged all behave exactly like this is off. Each overridden or held action is written to the log (Information level).\n\n" +
                    "Default: On").Loc());

                if (controlMarks)
                {
                    ImGui.Indent();

                    var meleeSweep = Service.Configuration.BossModMeleeLegSweep;
                    if (ImGui.Checkbox("Melee: Leg Sweep Casts Flagged for Stuns".Loc(), ref meleeSweep))
                    {
                        Service.Configuration.BossModMeleeLegSweep = meleeSweep;
                        Service.Configuration.Save();
                    }

                    ImGuiComponents.HelpMarker((
                        "Monk, Dragoon, Ninja, Samurai, Reaper and Viper rotations (Simple and Advanced) use Leg Sweep on your current target while BossMod (Reborn) flags its cast as one that must be stunned: in an oGCD window, in range, Leg Sweep ready, and the target not yet stun-resistant.\n" +
                        "Casts that are not flagged are never stunned, so Leg Sweep is saved for the dangerous ones.\n\n" +
                        "BossMod (Reborn) missing or nothing flagged: Leg Sweep is never used. Each use is written to the log (Information level).\n\n" +
                        "Default: On").Loc());

                    ImGui.Unindent();
                }

                var tbMit = Service.Configuration.BossModTankbusterMitigation;
                if (ImGui.Checkbox("Tanks: Short Mitigation Before Tankbusters on You (BossMod (Reborn))".Loc(), ref tbMit))
                {
                    Service.Configuration.BossModTankbusterMitigation = tbMit;
                    Service.Configuration.Save();
                }

                ImGuiComponents.HelpMarker((
                    "When BossMod (Reborn) predicts that the next tankbuster will hit you and it lands within the lead time below, the tank rotations (Simple and Advanced, single target and AoE) use one short-cooldown mitigation: Warrior Raw Intuition / Bloodwhetting, Paladin Sheltron / Holy Sheltron, Dark Knight The Blackest Night (Oblation when it cannot), Gunbreaker Heart of Stone / Heart of Corundum.\n" +
                    "Only casts the boss module marks as tankbusters count; big cooldowns such as Rampart stay on your health thresholds. Nothing is used right after another mitigation, when that rotation's mitigation options are off, or (Advanced) when that action's own option is off.\n\n" +
                    "BossMod (Reborn) missing, an older version, or no prediction: mitigation works exactly as before (health only). Each use is written to the log (Information level).\n\n" +
                    "Default: On").Loc());

                if (tbMit)
                {
                    ImGui.Indent();
                    var lead = Service.Configuration.BossModTankbusterLeadSeconds;
                    ImGui.SetNextItemWidth(150);
                    if (ImGui.SliderFloat("###TankbusterLead", ref lead, 1f, 5f, "%.1f"))
                    {
                        Service.Configuration.BossModTankbusterLeadSeconds = MathF.Round(lead * 10f) / 10f;
                        Service.Configuration.Save();
                    }

                    ImGui.SameLine();
                    ImGui.Text("seconds before the hit".Loc());
                    ImGuiComponents.HelpMarker((
                        "How early before the predicted tankbuster the short mitigation may be used. Earlier is safer against latency; later keeps more of the effect for the hit itself.\n\n" +
                        "Default: 2.5").Loc());
                    ImGui.Unindent();
                }

                var rwSeverity = Service.Configuration.BossModRaidwideSeverity;
                if (ImGui.Checkbox("Schedule Party Mitigation by BossMod (Reborn) Raidwide Danger".Loc(), ref rwSeverity))
                {
                    Service.Configuration.BossModRaidwideSeverity = rwSeverity;
                    Service.Configuration.Save();
                }

                ImGuiComponents.HelpMarker((
                    "When BossMod (Reborn) predicts the next raidwide and rates how dangerous it is, automatic party mitigation follows that rating: high uses everything (big cooldowns and GCD shields); medium or unrated uses only cooldowns of 60 seconds or less (Reprisal, Sacred Soil, Kerachole, Collective Unconscious; Addle only against magic damage); low uses nothing, so the cooldowns are saved.\n" +
                    "Mitigation is used shortly before the predicted hit: within the lead time below, and never so early that the effect runs out first.\n\n" +
                    "Applies to: the healer raidwide options (Astrologian, Scholar, Sage, White Mage), Dark Knight Reprisal / Dark Missionary, Paladin / Warrior / Gunbreaker Reprisal in party boss fights (solo keeps the HP threshold), and Red Mage raidwide Addle / Magick Barrier (Red Mage keeps its own lead time).\n\n" +
                    "BossMod (Reborn) missing, an older version without danger ratings, or no prediction: everything works exactly as before (enemy raidwide casts). Each mitigation used or skipped this way is written to the log (Information level).\n\n" +
                    "Default: On").Loc());

                if (rwSeverity)
                {
                    ImGui.Indent();

                    var mediumMajor = Service.Configuration.BossModRaidwideMediumUsesMajor;
                    if (ImGui.Checkbox("Medium danger: also use big cooldowns and GCD shields".Loc(), ref mediumMajor))
                    {
                        Service.Configuration.BossModRaidwideMediumUsesMajor = mediumMajor;
                        Service.Configuration.Save();
                    }

                    ImGuiComponents.HelpMarker((
                        "With this on, medium and unrated raidwides are treated like high ones: Temperance, Expedient, Holos, Neutral Sect, Asylum, Liturgy of the Bell, Dark Missionary, Addle, Magick Barrier and GCD shields may also be used. Low raidwides still use nothing.\n\n" +
                        "Default: Off").Loc());

                    var reserveHigh = Service.Configuration.BossModRaidwideReserveForHigh;
                    if (ImGui.Checkbox("Save cooldowns for the next high-danger raidwide".Loc(), ref reserveHigh))
                    {
                        Service.Configuration.BossModRaidwideReserveForHigh = reserveHigh;
                        Service.Configuration.Save();
                    }

                    ImGuiComponents.HelpMarker((
                        "When BossMod (Reborn) sees a high-danger raidwide coming later (from the boss timeline) and a mitigation used now for a medium or unrated raidwide would still be on cooldown by then, that mitigation is kept for the high one instead. Each mitigation kept this way is written to the log (Information level).\n\n" +
                        "Needs a BossMod (Reborn) version that reports the next high-danger raidwide; otherwise nothing changes.\n\n" +
                        "Default: On").Loc());

                    var rwLead = Service.Configuration.BossModRaidwideLeadSeconds;
                    ImGui.SetNextItemWidth(150);
                    if (ImGui.SliderFloat("###RaidwideSeverityLead", ref rwLead, 2f, 10f, "%.1f"))
                    {
                        Service.Configuration.BossModRaidwideLeadSeconds = MathF.Round(rwLead * 10f) / 10f;
                        Service.Configuration.Save();
                    }

                    ImGui.SameLine();
                    ImGui.Text("seconds before the hit".Loc());
                    ImGuiComponents.HelpMarker((
                        "How early before the predicted raidwide party mitigation may be used. Short effects use less (Collective Unconscious at most 4 seconds); GCD shields start that much earlier plus their cast time.\n\n" +
                        "Default: 5").Loc());

                    ImGui.Unindent();
                }

                var fixedSw = Service.Configuration.FixedPercentSecondWindFirst;
                if (ImGui.Checkbox("Second Wind First Before Fixed-Percentage Big Hits".Loc(), ref fixedSw))
                {
                    Service.Configuration.FixedPercentSecondWindFirst = fixedSw;
                    Service.Configuration.Save();
                }

                ImGuiComponents.HelpMarker((
                    "Some boss attacks always take a fixed share of your maximum HP and cannot be mitigated (for example the floor 180 boss's Ecliptic Meteor in Palace of the Dead: 80%). When BossMod (Reborn) predicts one within 10 seconds and your HP is below the threshold below, the melee and physical ranged rotations (Simple and Advanced, single target and AoE) use Second Wind in the next oGCD window, ahead of every other oGCD.\n\n" +
                    "BossMod (Reborn) missing or no prediction: nothing changes. Each use is written to the log (Information level).\n\n" +
                    "Default: On").Loc());

                if (fixedSw)
                {
                    ImGui.Indent();
                    var fixedSwHp = Service.Configuration.FixedPercentSecondWindHpThreshold;
                    ImGui.SetNextItemWidth(150 * ImGui.GetFontSize() / 16);
                    if (ImGui.SliderInt("###FixedPercentSecondWindHp", ref fixedSwHp, 50, 100, "%d%%"))
                    {
                        Service.Configuration.FixedPercentSecondWindHpThreshold = fixedSwHp;
                        Service.Configuration.Save();
                    }

                    ImGui.SameLine();
                    ImGui.Text("HP below this".Loc());
                    ImGuiComponents.HelpMarker((
                        "Second Wind is moved ahead only while your HP is below this. To survive an 80% hit you need more than 80% HP plus a margin.\n\n" +
                        "Default: 85").Loc());
                    ImGui.Unindent();
                }

                var fixedSkip = Service.Configuration.FixedPercentSkipMitigation;
                if (ImGui.Checkbox("No Party Mitigation for Fixed-Percentage Big Hits".Loc(), ref fixedSkip))
                {
                    Service.Configuration.FixedPercentSkipMitigation = fixedSkip;
                    Service.Configuration.Save();
                }

                ImGuiComponents.HelpMarker((
                    "Mitigation does nothing against attacks that take a fixed share of your maximum HP. When the raidwide BossMod (Reborn) predicts is one of them, automatic party mitigation is not used for it and stays available for later. Each mitigation skipped this way is written to the log (Information level).\n\n" +
                    "Default: On").Loc());

                ImGuiEx.Spacing(new Vector2(0, 10));

                #endregion

                var useCusHealStack = Service.Configuration.UseCustomHealStack;

                #region Retarget ST Healing Actions

                bool retargetHealingActions =
                    Service.Configuration.RetargetHealingActionsToStack;
                if (ImGui.Checkbox("Retarget (Single Target) Healing Actions".Loc(), ref retargetHealingActions))
                {
                    Service.Configuration.RetargetHealingActionsToStack =
                        retargetHealingActions;
                    Service.Configuration.Save();
                }

                ImGuiComponents.HelpMarker(
                    "This will retarget all single target healing actions to the Heal Stack as shown below,\nsimilarly to how Redirect or Reaction would.\nThis ensures that the target used to check HP% threshold logic for healing actions is the same target that will receive that heal.\n\nIt is recommended to enable this if you customize the Heal Stack at all.\nDefault: Off".Loc());
                Presets.DrawRetargetedSymbolForSettingsPage();

                bool addNpcs =
                    Service.Configuration.AddOutOfPartyNPCsToRetargeting;

                if (ImGui.Checkbox("Add Out of Party NPCs to Retargeting".Loc(), ref addNpcs))
                {
                    Service.Configuration.AddOutOfPartyNPCsToRetargeting = addNpcs;
                    Service.Configuration.Save();
                }

                ImGuiComponents.HelpMarker((
                    "This will add any NPCs that are not in your party to the retargeting logic for healing actions.\n\n" +
                    "This is useful for healers who want to be able to target NPCs that are not in their party, such as quest NPCs.\n\n" +
                    "These NPCs will not work with any role based custom stacks (even if an NPC looks like a tank, they're not classed as one)\n\n" +
                    "Default: Off").Loc());

                #endregion

                ImGuiEx.Spacing(new Vector2(0, 10));

                #region Current Heal Stack

                ImGui.TextUnformatted("Current Heal Stack:".Loc());

                ImGuiComponents.HelpMarker((
                    "This is the order in which Wrath will try to select a healing target.\n\n" +
                    "If the 'Retarget Healing Actions' option is disabled, that is just the target that will be used for checking the HP threshold to trigger different healing actions to show up in their rotations.\n" +
                    "If the 'Retarget Healing Actions' option is enabled, that target is also the one that healing actions will be targeted onto (even when the action does not first check the HP of that target, like the combo's Replaced Action, for example).").Loc());

                var healStackText = "";
                var nextStackItemMarker = "   >   ";
                if (useCusHealStack)
                {
                    foreach (var item in Service.Configuration.CustomHealStack
                                 .Select((value, index) => new { value, index }))
                    {
                        healStackText += UserConfig.TargetDisplayNameFromPropertyName(item.value);
                        if (item.index < Service.Configuration.CustomHealStack.Length - 1)
                            healStackText += nextStackItemMarker;
                    }
                }
                else
                {
                    if (Service.Configuration.UseUIMouseoverOverridesInDefaultHealStack)
                        healStackText += "UI-MouseOver Target".Loc() + nextStackItemMarker;
                    if (Service.Configuration.UseFieldMouseoverOverridesInDefaultHealStack)
                        healStackText += "Field-MouseOver Target".Loc() + nextStackItemMarker;
                    healStackText += "Soft Target".Loc() + nextStackItemMarker;
                    healStackText += "Hard Target".Loc() + nextStackItemMarker;
                    if (Service.Configuration.UseFocusTargetOverrideInDefaultHealStack)
                        healStackText += "Focus Target".Loc() + nextStackItemMarker;
                    if (Service.Configuration.UseLowestHPOverrideInDefaultHealStack)
                        healStackText += "Lowest HP% Ally".Loc() + nextStackItemMarker;
                    healStackText += "Self".Loc();
                }
                ImGuiEx.Spacing(new Vector2(10, 0));
                ImGuiEx.TextWrapped(ImGuiColors.DalamudGrey, healStackText);

                ImGuiEx.Spacing(new Vector2(0, 10));

                #endregion

                #region Heal Stack Customization Options

                var labelText = "Heal Stack Customization Options".Loc();
                // Nest the Collapse into a Child of varying size, to be able to limit its width
                var dynamicHeight = _unCollapsed
                    ? _healStackCustomizationHeight
                    : ImGui.CalcTextSize("I").Y + 5f.Scale();
                ImGui.BeginChild("##HealStackCustomization",
                    new Vector2(ImGui.CalcTextSize(labelText).X * 2.2f, dynamicHeight),
                    false,
                    ImGuiWindowFlags.NoScrollbar);

                // Collapsing Header for the Heal Stack Customization Options
                _unCollapsed = ImGui.CollapsingHeader(labelText,
                    ImGuiTreeNodeFlags.SpanAvailWidth);
                var collapsibleHeight = ImGui.GetItemRectSize().Y;
                if (_unCollapsed)
                {
                    ImGui.BeginGroup();

                    #region Default Heal Stack Include: UI MouseOver

                    if (useCusHealStack) ImGui.BeginDisabled();

                    bool useUIMouseoverOverridesInDefaultHealStack =
                        Service.Configuration.UseUIMouseoverOverridesInDefaultHealStack;
                    if (ImGui.Checkbox("Add UI MouseOver to the Default Healing Stack".Loc(), ref useUIMouseoverOverridesInDefaultHealStack))
                    {
                        Service.Configuration.UseUIMouseoverOverridesInDefaultHealStack =
                            useUIMouseoverOverridesInDefaultHealStack;
                        Service.Configuration.Save();
                    }

                    if (useCusHealStack) ImGui.EndDisabled();

                    ImGuiComponents.HelpMarker("This will add any UI MouseOver targets to the top of the Default Heal Stack, overriding the rest of the stack if you are mousing over any party member UI.\n\nIt is recommended to enable this if you are a keyboard+mouse user and enable Retarget Healing Actions (or have UI MouseOver targets in your Redirect/Reaction configuration).\nDefault: Off".Loc());

                    #endregion

                    #region Default Heal Stack Include: Field MouseOver

                    if (useCusHealStack) ImGui.BeginDisabled();

                    bool useFieldMouseoverOverridesInDefaultHealStack =
                        Service.Configuration.UseFieldMouseoverOverridesInDefaultHealStack;
                    if (ImGui.Checkbox("Add Field MouseOver to the Default Healing Stack".Loc(), ref useFieldMouseoverOverridesInDefaultHealStack))
                    {
                        Service.Configuration.UseFieldMouseoverOverridesInDefaultHealStack =
                            useFieldMouseoverOverridesInDefaultHealStack;
                        Service.Configuration.Save();
                    }

                    if (useCusHealStack) ImGui.EndDisabled();

                    ImGuiComponents.HelpMarker("This will add any MouseOver targets to the top of the Default Heal Stack, overriding the rest of the stack if you are mousing over any nameplate UI or character model.\n\nIt is recommended to enable this only if you regularly intentionally use field mouseover targeting already.\nDefault: Off".Loc());

                    #endregion

                    #region Default Heal Stack Include: Focus Target

                    if (useCusHealStack) ImGui.BeginDisabled();

                    bool useFocusTargetOverrideInDefaultHealStack =
                        Service.Configuration.UseFocusTargetOverrideInDefaultHealStack;
                    if (ImGui.Checkbox("Add Focus Target to the Default Healing Stack".Loc(), ref useFocusTargetOverrideInDefaultHealStack))
                    {
                        Service.Configuration.UseFocusTargetOverrideInDefaultHealStack =
                            useFocusTargetOverrideInDefaultHealStack;
                        Service.Configuration.Save();
                    }

                    if (useCusHealStack) ImGui.EndDisabled();

                    ImGuiComponents.HelpMarker("This will add your focus target under your hard and soft targets in the Default Heal Stack, overriding the rest of the stack if you have a living focus target.\n\nDefault: Off".Loc());

                    #endregion

                    #region Default Heal Stack Include: Lowest HP Ally

                    if (useCusHealStack) ImGui.BeginDisabled();

                    bool useLowestHPOverrideInDefaultHealStack =
                        Service.Configuration.UseLowestHPOverrideInDefaultHealStack;
                    if (ImGui.Checkbox("Add Lowest HP% Ally to the Default Healing Stack".Loc(), ref useLowestHPOverrideInDefaultHealStack))
                    {
                        Service.Configuration.UseLowestHPOverrideInDefaultHealStack =
                            useLowestHPOverrideInDefaultHealStack;
                        Service.Configuration.Save();
                    }

                    if (useCusHealStack) ImGui.EndDisabled();

                    ImGuiComponents.HelpMarker("This will add a nearby party member with the lowest HP% to bottom of the Default Heal Stack, overriding only yourself.\n\nTHIS SHOULD BE USED WITH THE 'RETARGET HEALING ACTIONS' SETTING!\n\nDefault: Off".Loc());

                    if (useCusHealStack) ImGui.BeginDisabled();
                    if (useLowestHPOverrideInDefaultHealStack)
                    {
                        ImGuiEx.Spacing(new Vector2(30, 0));
                        ImGuiEx.Text(ImGuiColors.DalamudYellow, "This should be used with the 'Retarget Healing Actions' setting above!".Loc());
                    }
                    if (useCusHealStack) ImGui.EndDisabled();

                    #endregion

                    ImGuiEx.Spacing(new Vector2(5, 5));
                    ImGui.TextUnformatted("Or".Loc());
                    ImGuiEx.Spacing(new Vector2(0, 5));

                    #region Use Custom Heal Stack

                    bool useCustomHealStack = Service.Configuration.UseCustomHealStack;
                    if (ImGui.Checkbox("Use a Custom Heal Stack Instead".Loc(), ref useCustomHealStack))
                    {
                        Service.Configuration.UseCustomHealStack = useCustomHealStack;
                        Service.Configuration.Save();
                    }

                    ImGuiComponents.HelpMarker("Select this if you would rather make your own stack of target priorities for Heal Targets instead of using our default stack.\n\nIt is recommended to use this to align with your Redirect/Reaction configuration if you're not using the Retarget Healing Actions setup; otherwise it is preference.\nDefault: Off".Loc());

                    #endregion

                    #region Custom Heal Stack Manager

                    if (Service.Configuration.UseCustomHealStack)
                    {
                        ImGui.Indent();
                        UserConfig.DrawCustomStackManager(
                            "CustomHealStack",
                            ref Service.Configuration.CustomHealStack,
                            ["Enemy", "Attack", "Dead", "Living"],
                            ("The priority goes from top to bottom.\n" +
                            "Scroll down to see all of your items.\n" +
                            "Click the Up and Down buttons to move items in the list.\n" +
                            "Click the X button to remove an item from the list.\n\n" +
                            "If there are fewer than 4 items, and all return nothing when checked, will fall back to Self.\n\n" +
                            "These targets will only be considered valid if they are friendly and within 25y.\n" +
                            "These targets will be checked for being Dead or having a Cleansable Debuff\n" +
                            "when this Stack is applied to Raises or Esuna, respectively.\n" +
                            "(For Raises: the Stack will fall back to your Hard Target or any Dead Party Member)\n\n" +
                            "Default: Focus Target > Hard Target > Self").Loc()
                        );
                        ImGui.Unindent();
                    }

                    #endregion

                    ImGui.EndGroup();

                    // Get the max height of the section above
                    _healStackCustomizationHeight =
                        ImGui.GetItemRectSize().Y + collapsibleHeight + 5f.Scale();
                }

                ImGui.EndChild();

                if (_unCollapsed)
                    ImGuiEx.Spacing(new Vector2(0, 10));

                #endregion

                ImGuiEx.Spacing(new Vector2(0, 10));

                #region Raise Stack Manager

                ImGui.TextUnformatted("Current Raise Stack:".Loc());

                ImGuiComponents.HelpMarker((
                    "This is the order in which Wrath will try to select a " +
                    "target to Raise,\nif Retargeting of any Raise Feature is enabled.\n\n" +
                    "You can find Raise Features under PvE>General,\n" +
                    "or under each caster that has a Raise.").Loc());

                ImGui.Indent();
                UserConfig.DrawCustomStackManager(
                    "CustomRaiseStack",
                    ref Service.Configuration.RaiseStack,
                    ["Enemy", "Attack", "MissingHP", "Lowest", "Chocobo", "Living"],
                    ("The priority goes from top to bottom.\n" +
                    "Scroll down to see all of your items.\n" +
                    "Click the Up and Down buttons to move items in the list.\n" +
                    "Click the X button to remove an item from the list.\n\n" +
                    "If there are fewer than 5 items, and all return nothing when checked, will fall back to:\n" +
                    "your Hard Target if they're dead, or <Any Dead Party Member>.\n\n"+
                    "These targets will only be considered valid if they are friendly, dead, and within 30y.\n" +
                    "Default: Any Healer > Any Tank > Any Raiser > Any Dead Party Member").Loc(),
                    true
                );
                ImGui.TextDisabled("(all targets are checked for rezz-ability)".Loc());
                ImGui.Unindent();

                #endregion

                #endregion

                #region Troubleshooting Options

                ImGuiEx.Spacing(new Vector2(0, 20));
                ImGuiEx.TextUnderlined("Troubleshooting / Analysis Options".Loc());

                #region Combat Log

                bool showCombatLog = Service.Configuration.EnabledOutputLog;

                if (ImGui.Checkbox("Output Log to Chat".Loc(), ref showCombatLog))
                {
                    Service.Configuration.EnabledOutputLog = showCombatLog;
                    Service.Configuration.Save();
                }

                ImGuiComponents.HelpMarker("Every time you use an action, the plugin will print it to the chat.".Loc());
                #endregion

                #region Opener Log

                if (ImGui.Checkbox("Output opener status to chat".Loc(), ref Service.Configuration.OutputOpenerLogs))
                    Service.Configuration.Save();

                ImGuiComponents.HelpMarker("Every time your class's opener is ready, fails, or finishes as expected, it will print to the chat.".Loc());
                #endregion

                #region Debug File

                if (ImGui.Button("Create Debug File".Loc()))
                {
                    if (Player.Available)
                        DebugFile.MakeDebugFile();
                    else
                        DebugFile.MakeDebugFile(allJobs: true);
                }

                ImGuiComponents.HelpMarker("Will generate a debug file on your desktop.\nUseful to give developers to help troubleshoot issues.\nThe same as using the following command: /wrath debug".Loc());

                #endregion

                #if DEBUG
                // 在生成調試檔案按鈕下方添加
                if (ImGui.Button("生成鍵值對調試檔案"))
                {
                    DictionaryDebugger.ExportDebugFile();
                }
                ImGuiComponents.HelpMarker("將在桌面生成中文翻譯鍵值對調試檔案。\n包含未被替換的英文文字和未被使用的鍵值對詞典。");
                #endif

                #if DEBUG
                if (ImGui.Button("生成技能對照表"))
                {
                    SkillTranslationTableGenerator.GenerateSkillTranslationTable();
                }
                ImGuiComponents.HelpMarker("將在桌面生成MD格式的技能名稱中英文對照表。");
                #endif

                #endregion
            }
        }

        #region Custom Heal Stack Manager Methods

        private static bool _unCollapsed;
        private static float _healStackCustomizationHeight = 0;

        #endregion
    }
}
