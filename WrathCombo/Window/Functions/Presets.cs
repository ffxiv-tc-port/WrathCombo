using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Utility;
using ECommons;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using ECommons.ImGuiMethods;
using ECommons.Logging;
using Dalamud.Bindings.ImGui;
using WrathCombo.Attributes;
using WrathCombo.Combos;
using WrathCombo.Combos.PvE;
using WrathCombo.Combos.PvP;
using WrathCombo.Core;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using WrathCombo.Resources.Dictionary.Chinese;
using WrathCombo.Services;
using ECommons.LanguageHelpers;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
using static WrathCombo.Attributes.PossiblyRetargetedAttribute;
using ECommons.Throttlers;
using TcUiKit;

namespace WrathCombo.Window.Functions
{
    internal class Presets : ConfigWindow
    {
        internal static Dictionary<CustomComboPreset, PresetAttributes> Attributes = new();
        private static bool _animFrame = false;

        /// <summary> 說明收起時被點開的 preset；只存記憶體。 </summary>
        private static readonly HashSet<CustomComboPreset> ExpandedDescriptions = new();
        internal class PresetAttributes
        {
            private CustomComboPreset Preset;
            public bool IsPvP;
            public CustomComboPreset[] Conflicts;
            public CustomComboPreset? Parent;
            public BlueInactiveAttribute? BlueInactive;
            public VariantAttribute? Variant;
            public VariantParentAttribute? VariantParent;
            public PossiblyRetargetedAttribute? PossiblyRetargeted;
            public RetargetedAttribute? RetargetedAttribute;
            public uint[] RetargetedActions => 
                GetRetargetedActions(Preset, RetargetedAttribute, PossiblyRetargeted, Parent);
            public BozjaParentAttribute? BozjaParent;
            public EurekaParentAttribute? EurekaParent;
            public OccultCrescentAttribute? OccultCrescentJob;
            public HoverInfoAttribute? HoverInfo;
            public ReplaceSkillAttribute? ReplaceSkill;
            public CustomComboInfoAttribute? CustomComboInfo;
            public AutoActionAttribute? AutoAction;
            public RoleAttribute? RoleAttribute;
            public HiddenAttribute? Hidden;
            public ComboType ComboType;

            public PresetAttributes(CustomComboPreset preset)
                : this(preset, PresetStorage.ReadAttributes(preset))
            {
            }

            /// <param name="attributes"> <see cref="PresetStorage.ReadAttributes" /> 對同一個 preset 讀出來的屬性。 </param>
            internal PresetAttributes(CustomComboPreset preset, object[] attributes)
            {
                Preset = preset;
                IsPvP = PresetStorage.IsPvP(preset);
                Conflicts = PresetStorage.GetConflicts(preset);
                Parent = PresetStorage.GetParent(preset);
                BlueInactive = PresetStorage.Pick<BlueInactiveAttribute>(attributes);
                Variant = PresetStorage.Pick<VariantAttribute>(attributes);
                VariantParent = PresetStorage.Pick<VariantParentAttribute>(attributes);
                PossiblyRetargeted = PresetStorage.Pick<PossiblyRetargetedAttribute>(attributes);
                RetargetedAttribute = PresetStorage.Pick<RetargetedAttribute>(attributes);
                BozjaParent = PresetStorage.Pick<BozjaParentAttribute>(attributes);
                EurekaParent = PresetStorage.Pick<EurekaParentAttribute>(attributes);
                OccultCrescentJob = PresetStorage.Pick<OccultCrescentAttribute>(attributes);
                HoverInfo = PresetStorage.Pick<HoverInfoAttribute>(attributes);
                ReplaceSkill = PresetStorage.Pick<ReplaceSkillAttribute>(attributes);
                CustomComboInfo = PresetStorage.Pick<CustomComboInfoAttribute>(attributes);
                AutoAction = PresetStorage.Pick<AutoActionAttribute>(attributes);
                RoleAttribute = PresetStorage.Pick<RoleAttribute>(attributes);
                Hidden = PresetStorage.Pick<HiddenAttribute>(attributes);
                ComboType = PresetStorage.GetComboType(attributes);
            }
        }
        
        private static uint[] GetRetargetedActions
            (CustomComboPreset preset,
                RetargetedAttribute? retargetedAttribute,
                PossiblyRetargetedAttribute? possiblyRetargeted,
                CustomComboPreset? parent)
        {
            // Pick whichever Retargeted attribute is available
            RetargetedAttributeBase? retargetAttribute = null;
            if (retargetedAttribute != null)
                retargetAttribute = retargetedAttribute;
            else if (possiblyRetargeted != null)
                retargetAttribute = possiblyRetargeted;
            
            // Bail if the Preset is not Retargeted
            if (retargetAttribute == null)
                return [];
            
            try {
                // Bail if not actually enabled
                if (!Service.Configuration.EnabledActions.Contains(preset))
                    return [];
                // ReSharper disable once DuplicatedSequentialIfBodies
                if (parent != null &&
                    !Service.Configuration.EnabledActions
                        .Contains((CustomComboPreset)parent))
                    return [];
                if (parent?.Attributes()?.Parent is { } grandParent &&
                    !Service.Configuration.EnabledActions
                        .Contains(grandParent))
                    return [];
            
                // Bail if the Condition for PossiblyRetargeted is not satisfied
                if (retargetAttribute is PossiblyRetargetedAttribute attribute
                    && IsConditionSatisfied(attribute.PossibleCondition) != true)
                    return [];
            }
            catch (Exception e)
            {
                PluginLog.Error($"Failed to check if Preset {preset} is enabled: {e.ToStringFull()}");
                return [];
            }
            
            // Set the Retargeted Actions if all bails are passed
            return retargetAttribute.RetargetedActions;
        }

        internal static Dictionary<CustomComboPreset, bool> GetJobAutorots =>
            BuildJobAutorots(P.IPCSearch.AutoActions, CustomComboFunctions.InPvP(),
                Player.JobId, CustomComboFunctions.JobIDs.ClassToJob((byte)Player.Job),
                CustomComboFunctions.IsEnabled);

        /// <summary>
        ///     <see cref="GetJobAutorots" /> 的本體。
        /// </summary>
        /// <remarks>
        ///     只看屬性、自動模式與職業的那段篩選按輸入快取；<paramref name="isEnabled" />
        ///     每次即時判，它讀的設定與租約改了不一定會換掉 <c>AutoActions</c> 的快照。
        /// </remarks>
        internal static Dictionary<CustomComboPreset, bool> BuildJobAutorots(
            Dictionary<CustomComboPreset, bool> autoActions, bool inPvP, uint jobId,
            uint classJobId, Func<CustomComboPreset, bool> isEnabled)
        {
            var candidates = JobAutorotCandidates(autoActions, inPvP, jobId, classJobId);
            Span<bool> enabled = candidates.Length <= 256
                ? stackalloc bool[candidates.Length]
                : new bool[candidates.Length];
            for (var i = 0; i < candidates.Length; i++)
                enabled[i] = isEnabled(candidates[i]);

            // 回傳的字典發佈後不再修改，所以內容相同時可以交出同一個實例。
            var last = _jobAutorotResult;
            if (last is not null && ReferenceEquals(last.Candidates, candidates) &&
                enabled.SequenceEqual(last.Enabled))
                return last.Result;

            var result = new Dictionary<CustomComboPreset, bool>();
            for (var i = 0; i < candidates.Length; i++)
                if (enabled[i])
                    result.Add(candidates[i], true);
            _jobAutorotResult = new JobAutorotResult(candidates, enabled.ToArray(), result);
            return result;
        }

        /// <summary>整份替換式快取，讀取端先抄進區域變數再判斷；<c>Result</c> 發佈後唯讀。</summary>
        private static JobAutorotResult? _jobAutorotResult;

        private sealed record JobAutorotResult(
            CustomComboPreset[] Candidates, bool[] Enabled,
            Dictionary<CustomComboPreset, bool> Result);

        private static CustomComboPreset[] JobAutorotCandidates(
            Dictionary<CustomComboPreset, bool> autoActions, bool inPvP, uint jobId,
            uint classJobId)
        {
            var cached = _jobAutorotCandidates;
            if (cached is not null && ReferenceEquals(cached.Source, autoActions) &&
                cached.InPvP == inPvP && cached.JobId == jobId &&
                cached.ClassJobId == classJobId)
                return cached.Candidates;

            return BuildJobAutorotCandidates(autoActions, inPvP, jobId, classJobId);
        }

        // 拆出來：捕獲參數的閉包在方法入口就配置，留在上面那支會讓快取命中也配置。
        private static CustomComboPreset[] BuildJobAutorotCandidates(
            Dictionary<CustomComboPreset, bool> autoActions, bool inPvP, uint jobId,
            uint classJobId)
        {
            var candidates = autoActions
                .Where(x => x.Key.Attributes()!.IsPvP == inPvP &&
                            (jobId == x.Key.Attributes()!.CustomComboInfo!.JobID ||
                             classJobId == x.Key.Attributes()!.CustomComboInfo!.JobID) &&
                            x.Value && x.Key.Attributes()!.Parent == null)
                .Select(x => x.Key)
                .ToArray();
            _jobAutorotCandidates = new JobAutorotCandidateCache(
                autoActions, inPvP, jobId, classJobId, candidates);
            return candidates;
        }

        /// <summary>整份替換式快取，讀取端先抄進區域變數再判斷。</summary>
        private static JobAutorotCandidateCache? _jobAutorotCandidates;

        private sealed record JobAutorotCandidateCache(
            Dictionary<CustomComboPreset, bool> Source, bool InPvP, uint JobId,
            uint ClassJobId, CustomComboPreset[] Candidates);

        internal static void DrawPreset(CustomComboPreset preset, CustomComboInfoAttribute info)
        {
            if (!Attributes.ContainsKey(preset))
            {
                PresetAttributes attributes = new(preset);
                Attributes[preset] = attributes;
            }
            bool enabled = PresetStorage.IsEnabled(preset);
            bool pvp = Attributes[preset].IsPvP;
            var conflicts = Attributes[preset].Conflicts;
            var parent = Attributes[preset].Parent;
            var blueAttr = Attributes[preset].BlueInactive;
            var variantParents = Attributes[preset].VariantParent;
            var bozjaParents = Attributes[preset].BozjaParent;
            var eurekaParents = Attributes[preset].EurekaParent;
            var auto = Attributes[preset].AutoAction;
            var hidden = Attributes[preset].Hidden;

            ImGui.Spacing();

            if (auto != null)
            {
                if (!Service.Configuration.AutoActions.ContainsKey(preset))
                    Service.Configuration.SetAutoAction(preset, false);

                var label = "Auto-Mode".Loc();
                var labelSize = ImGui.CalcTextSize(label);
                ImGui.SetCursorPosX(ImGui.GetContentRegionAvail().X - labelSize.X - 64f.Scale());
                bool autoOn = Service.Configuration.AutoActions[preset];
                if (P.UIHelper.ShowIPCControlledCheckboxIfNeeded
                        (AutoActionLabel(preset), ref autoOn, preset, false))
                {
                    DebugFile.AddLog($"Set Auto-Mode for {preset} to {autoOn}");
                    P.IPCSearch.UpdateActiveJobPresets();
                    Service.Configuration.SetAutoAction(preset, autoOn);
                    Service.Configuration.Save();
                }
                ImGui.SameLine();
                ImGui.Text(label);
                ImGuiComponents.HelpMarker(("Add this feature to Auto-Rotation.\n" +
                    "Auto-Rotation will automatically use the actions selected within the feature, allowing you to focus on movement. Configure the settings in the 'Auto-Rotation' section.").Loc());
                ImGui.Separator();
            }

            if (info.InternalName.Contains(" - AoE") || info.InternalName.Contains(" - Sin"))
                if (P.UIHelper.PresetControlled(preset) is not null)
                    P.UIHelper.ShowIPCControlledIndicatorIfNeeded(preset);

            if (P.UIHelper.ShowIPCControlledCheckboxIfNeeded
                    (EnableLabel(preset, info), ref enabled, preset, true))
            {
                if (enabled)
                {
                    PresetStorage.EnablePreset(preset);
                }
                else
                {
                    PresetStorage.DisablePreset(preset);
                }
                P.IPCSearch.UpdateActiveJobPresets();
                DebugFile.AddLog($"Set {preset} to {enabled}");

                Service.Configuration.Save();
            }

            DrawReplaceAttribute(preset);

            DrawRetargetedAttribute(preset);

            if (DrawOccultJobIcon(preset))
                ImGui.SetCursorPosY(ImGui.GetCursorPosY() - 8f.Scale());

            Vector2 length = new();
            var shownNumber = PresetSearch.ShownNumber(preset, currentPreset);
            // 收起時編號與說明圖示接在名稱那一行；勾「顯示全部說明」＝原本的畫法。
            var hasDescription = !string.IsNullOrEmpty(info.Description) || Attributes[preset].HoverInfo != null;
            var foldDescription = !Service.Configuration.ShowAllPresetDescriptions;
            var descriptionOpen = !foldDescription || ExpandedDescriptions.Contains(preset);
            var markerHovered = false;
            using (var styleCol = DescriptionColor.Push(ImGuiCol.Text, ImGuiColors.DalamudGrey))
            {
                if (foldDescription && (shownNumber != -1 || hasDescription))
                    ImGui.SameLine();
                if (shownNumber != -1)
                {
                    ImGui.Text($"#{shownNumber}: ");
                    length = ImGui.CalcTextSize($"#{shownNumber}: ");
                    ImGui.SameLine();
                    ImGui.PushItemWidth(length.Length());
                }

                if (foldDescription && hasDescription)
                {
                    markerHovered = TcUi.InfoMarker(sameLine: false, clickable: true);
                    if (ImGui.IsItemClicked())
                    {
                        if (!ExpandedDescriptions.Remove(preset))
                            ExpandedDescriptions.Add(preset);
                        descriptionOpen = !descriptionOpen;
                    }
                }

                if (descriptionOpen)
                {
                ImGui.TextWrapped($"{info.Description}");

                if (Attributes[preset].HoverInfo != null)
                {
                    if (ImGui.IsItemHovered())
                    {
                        ImGui.BeginTooltip();
                        ImGui.TextUnformatted(Attributes[preset].HoverInfo.HoverText);
                        ImGui.EndTooltip();
                    }
                }
                }
            }

            if (markerHovered && !descriptionOpen)
                DrawDescriptionTooltip(preset, info);


            ImGui.Spacing();

            if (conflicts.Length > 0)
            {
                ImGui.TextColored(ImGuiColors.DalamudRed, "Conflicts with:".Loc());
                ImGui.Indent();
                foreach (var conflict in conflicts)
                    ImGuiEx.Text(GradientColor.Get(ImGuiColors.DalamudRed, CustomComboFunctions.IsEnabled(conflict) ? ImGuiColors.HealerGreen : ImGuiColors.DalamudRed, 1500), ConflictLine(conflict));
                ImGui.Unindent();
                ImGui.Spacing();
            }

            if (blueAttr != null)
            {
                blueAttr.GetActions();
                if (blueAttr.Actions.Count > 0)
                {
                    ImGui.PushStyleColor(ImGuiCol.Text, blueAttr.NoneSet ? ImGuiColors.DPSRed : ImGuiColors.DalamudOrange);
                    ImGui.Text(MissingBlueSpellsText(preset, blueAttr));
                    ImGui.PopStyleColor();
                }

                else
                {
                    ImGui.PushStyleColor(ImGuiCol.Text, ImGuiColors.HealerGreen);
                    ImGui.Text("All required spells active!".Loc());
                    ImGui.PopStyleColor();
                }
            }

            if (variantParents is not null)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, ImGuiColors.HealerGreen);
                ImGui.TextWrapped(("Part of normal combo" + (variantParents.ParentPresets.Length > 1 ? "s" : "") + ":").Loc());
                StringBuilder builder = new();
                foreach (var par in variantParents.ParentPresets)
                {
                    builder.Insert(0, $"{(Attributes.ContainsKey(par) ? Attributes[par].CustomComboInfo.Name : par.GetAttribute<CustomComboInfoAttribute>().Name)}");
                    var par2 = par;
                    while (PresetStorage.GetParent(par2) != null)
                    {
                        var subpar = PresetStorage.GetParent(par2);
                        if (subpar != null)
                        {
                            builder.Insert(0, $"{(Attributes.ContainsKey(subpar.Value) ? Attributes[subpar.Value].CustomComboInfo.Name : subpar?.GetAttribute<CustomComboInfoAttribute>().Name)} -> ");
                            par2 = subpar!.Value;
                        }

                    }

                    ImGui.TextWrapped($"- {builder}");
                    builder.Clear();
                }
                ImGui.PopStyleColor();
            }

            if (bozjaParents is not null)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, ImGuiColors.HealerGreen);
                ImGui.TextWrapped(("Part of normal combo" + (bozjaParents.ParentPresets.Length > 1 ? "s" : "") + ":").Loc());
                StringBuilder builder = new();
                foreach (var par in bozjaParents.ParentPresets)
                {
                    builder.Insert(0, $"{(Attributes.ContainsKey(par) ? Attributes[par].CustomComboInfo.Name : par.GetAttribute<CustomComboInfoAttribute>().Name)}");
                    var par2 = par;
                    while (PresetStorage.GetParent(par2) != null)
                    {
                        var subpar = PresetStorage.GetParent(par2);
                        if (subpar != null)
                        {
                            builder.Insert(0, $"{(Attributes.ContainsKey(subpar.Value) ? Attributes[subpar.Value].CustomComboInfo.Name : subpar?.GetAttribute<CustomComboInfoAttribute>().Name)} -> ");
                            par2 = subpar!.Value;
                        }
                    }

                    ImGui.TextWrapped($"- {builder}");
                    builder.Clear();
                }
                ImGui.PopStyleColor();
            }

            if (eurekaParents is not null)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, ImGuiColors.HealerGreen);
                ImGui.TextWrapped(("Part of normal combo" + (variantParents.ParentPresets.Length > 1 ? "s" : "") + ":").Loc());
                StringBuilder builder = new();
                foreach (var par in eurekaParents.ParentPresets)
                {
                    builder.Insert(0, $"{(Attributes.ContainsKey(par) ? Attributes[par].CustomComboInfo.Name : par.GetAttribute<CustomComboInfoAttribute>().Name)}");
                    var par2 = par;
                    while (PresetStorage.GetParent(par2) != null)
                    {
                        var subpar = PresetStorage.GetParent(par2);
                        if (subpar != null)
                        {
                            builder.Insert(0, $"{(Attributes.ContainsKey(subpar.Value) ? Attributes[subpar.Value].CustomComboInfo.Name : subpar?.GetAttribute<CustomComboInfoAttribute>().Name)} -> ");
                            par2 = subpar!.Value;
                        }

                    }

                    ImGui.TextWrapped($"- {builder}");
                    builder.Clear();
                }
                ImGui.PopStyleColor();
            }
            if (enabled)
            {
                if (!pvp)
                {
                    switch (info.JobID)
                    {
                        case All.JobID: All.Config.Draw(preset); break;
                        case AST.JobID: AST.Config.Draw(preset); break;
                        case BLM.JobID: BLM.Config.Draw(preset); break;
                        case BLU.JobID: BLU.Config.Draw(preset); break;
                        case BRD.JobID: BRD.Config.Draw(preset); break;
                        case DNC.JobID: DNC.Config.Draw(preset); break;
                        case DOL.JobID: DOL.Config.Draw(preset); break;
                        case DRG.JobID: DRG.Config.Draw(preset); break;
                        case DRK.JobID: DRK.Config.Draw(preset); break;
                        case GNB.JobID: GNB.Config.Draw(preset); break;
                        case MCH.JobID: MCH.Config.Draw(preset); break;
                        case MNK.JobID: MNK.Config.Draw(preset); break;
                        case NIN.JobID: NIN.Config.Draw(preset); break;
                        case PCT.JobID: PCT.Config.Draw(preset); break;
                        case PLD.JobID: PLD.Config.Draw(preset); break;
                        case RPR.JobID: RPR.Config.Draw(preset); break;
                        case RDM.JobID: RDM.Config.Draw(preset); break;
                        case SAM.JobID: SAM.Config.Draw(preset); break;
                        case SCH.JobID: SCH.Config.Draw(preset); break;
                        case SGE.JobID: SGE.Config.Draw(preset); break;
                        case SMN.JobID: SMN.Config.Draw(preset); break;
                        case VPR.JobID: VPR.Config.Draw(preset); break;
                        case WAR.JobID: WAR.Config.Draw(preset); break;
                        case WHM.JobID: WHM.Config.Draw(preset); break;
                        case OccultCrescent.JobID: OccultCrescent.Config.Draw(preset); break;
                        default:
                            break;
                    }
                }
                else
                {
                    switch (info.JobID)
                    {
                        case All.JobID: PvPCommon.Config.Draw(preset); break;
                        case AST.JobID: ASTPvP.Config.Draw(preset); break;
                        case BLM.JobID: BLMPvP.Config.Draw(preset); break;
                        //case BLU.JobID: BLU.Config.Draw(preset); break;
                        case BRD.JobID: BRDPvP.Config.Draw(preset); break;
                        case DNC.JobID: DNCPvP.Config.Draw(preset); break;
                        case DRG.JobID: DRGPvP.Config.Draw(preset); break;
                        case DRK.JobID: DRKPvP.Config.Draw(preset); break;
                        case GNB.JobID: GNBPvP.Config.Draw(preset); break;
                        case MCH.JobID: MCHPvP.Config.Draw(preset); break;
                        case MNK.JobID: MNKPvP.Config.Draw(preset); break;
                        case NIN.JobID: NINPvP.Config.Draw(preset); break;
                        case PCT.JobID: PCTPvP.Config.Draw(preset); break;
                        case PLD.JobID: PLDPvP.Config.Draw(preset); break;
                        case RPR.JobID: RPRPvP.Config.Draw(preset); break;
                        case RDM.JobID: RDMPvP.Config.Draw(preset); break;
                        case SAM.JobID: SAMPvP.Config.Draw(preset); break;
                        case SCH.JobID: SCHPvP.Config.Draw(preset); break;
                        case SGE.JobID: SGEPvP.Config.Draw(preset); break;
                        case SMN.JobID: SMNPvP.Config.Draw(preset); break;
                        case VPR.JobID: VPRPvP.Config.Draw(preset); break;
                        case WAR.JobID: WARPvP.Config.Draw(preset); break;
                        case WHM.JobID: WHMPvP.Config.Draw(preset); break;
                        default:
                            break;
                    }
                }

            }

            ImGui.Spacing();
            currentPreset++;

            presetChildren.TryGetValue(preset, out var children);

            if (children != null)
            {
                if (enabled || !Service.Configuration.HideChildren)
                {
                    ImGui.Indent();

                    foreach (var (childPreset, childInfo) in children)
                    {
                        if (PresetStorage.ShouldBeHidden(childPreset)) continue;

                        presetChildren.TryGetValue(childPreset, out var grandchildren);
                        var boxed = grandchildren?.Count() > 0;

                        if (Service.Configuration.HideConflictedCombos)
                        {
                            var conflictOriginals = PresetStorage.GetConflicts(childPreset);    // Presets that are contained within a ConflictedAttribute

                            if (!(PresetStorage.HasConflictEntry(childPreset) || PresetStorage.HasConflictEntry(preset)) || conflictOriginals.Length == 0)
                            {
                                DrawChild(childPreset, childInfo, boxed);
                                if (boxed)
                                    ImGui.Spacing();
                                continue;
                            }

                            if (conflictOriginals.Any(PresetStorage.IsEnabled))
                            {
                                if (DateTime.UtcNow - LastPresetDeconflictTime > TimeSpan.FromSeconds(3))
                                {
                                    if (Service.Configuration.DisableAction(childPreset))
                                    {
                                        PluginLog.Debug($"Removed {childPreset} due to conflict with {preset}");
                                        Service.Configuration.Save();
                                    }
                                    LastPresetDeconflictTime = DateTime.UtcNow;
                                }

                                // Keep removed items in the counter
                                currentPreset += 1 + AllChildren(presetChildren[childPreset]);
                            }

                            else
                            {
                                DrawChild(childPreset, childInfo, boxed);
                                if (boxed)
                                    ImGui.Spacing();
                            }
                        }
                        else
                        {
                            DrawChild(childPreset, childInfo, boxed);
                            if (boxed)
                                ImGui.Spacing();
                        }
                    }

                    ImGui.Unindent();
                }
                else
                {
                    currentPreset += AllChildren(presetChildren[preset]);

                }
            }
        }

        // 收起時 HoverInfo 沒有說明文字可指，改附在說明圖示的 tooltip 裡。
        private static void DrawDescriptionTooltip(CustomComboPreset preset, CustomComboInfoAttribute info)
        {
            using var tip = TcUi.BeginTooltip();
            var hasText = !string.IsNullOrEmpty(info.Description);
            if (hasText)
                ImGui.TextUnformatted(info.Description);
            if (Attributes[preset].HoverInfo is { } hoverInfo)
            {
                if (hasText)
                    ImGui.Separator();
                ImGui.TextUnformatted(hoverInfo.HoverText);
            }
        }

        private static void DrawChild(CustomComboPreset childPreset, CustomComboInfoAttribute childInfo, bool boxed)
        {
            if (boxed)
                GetPresetBox(childPreset, childInfo, Colors.Grey, 1f, 4f, 0f, true).Draw();
            else
                DrawPreset(childPreset, childInfo);
        }

        // 設定視窗每幀每個功能都要一個外框；改成每個 preset 留一個，內容委派只建一次。
        // 會被 Draw 改寫的只有 Size（為零時才取可用寬度），每次交出前歸零＝與每幀新建的外框畫法相同。只在框架執行緒用。
        private static readonly Dictionary<CustomComboPreset, InfoBox> PresetBoxes = new();

        internal static InfoBox GetPresetBox(CustomComboPreset preset, CustomComboInfoAttribute info,
            Vector4 color, float borderThickness, float curveRadius, float contentsOffset, bool hasMaxWidth)
        {
            if (!PresetBoxes.TryGetValue(preset, out var box))
            {
                box = CreatePresetBox(preset, info);
                PresetBoxes[preset] = box;
            }
            box.Color = color;
            box.BorderThickness = borderThickness;
            box.CurveRadius = curveRadius;
            box.ContentsOffset = contentsOffset;
            box.HasMaxWidth = hasMaxWidth;
            box.Size = Vector2.Zero;
            return box;
        }

        // 拆出來：捕獲參數的閉包在方法入口就配置，留在上面那支會讓快取命中也配置。
        private static InfoBox CreatePresetBox(CustomComboPreset preset, CustomComboInfoAttribute info) =>
            new() { ContentsAction = () => DrawPreset(preset, info) };

        // 說明那一段的灰字；ImRaii.PushColor 每次 new 一個 Color，這裡留一個重用（範圍裡不會再走回 DrawPreset）。
        private static readonly ImRaii.Color DescriptionColor = new();

        // 每個功能的勾選框標籤與「替換」說明只組一次；名稱或譯文換了（字串實例不同）就重組。只在框架執行緒用。
        private sealed class PresetLabelCache
        {
            public string? Name, Label, AutoLabel, ReplaceTemplate, ReplaceText;
        }

        private static readonly Dictionary<CustomComboPreset, PresetLabelCache> Labels = new();

        private static PresetLabelCache LabelsFor(CustomComboPreset preset)
        {
            if (!Labels.TryGetValue(preset, out var labels))
                Labels[preset] = labels = new PresetLabelCache();
            return labels;
        }

        private static string EnableLabel(CustomComboPreset preset, CustomComboInfoAttribute info)
        {
            var labels = LabelsFor(preset);
            if (labels.Label is null || !ReferenceEquals(labels.Name, info.Name))
            {
                labels.Name = info.Name;
                labels.Label = $"{info.Name}###{preset}";
            }
            return labels.Label;
        }

        // 衝突那一行只由對方與其上層功能的名稱、職業名決定（都是載入後不變的表）⇒ 每個對方只組一次。
        private static Dictionary<CustomComboPreset, string>? _conflictLines;

        private static string ConflictLine(CustomComboPreset conflict)
        {
            var lines = _conflictLines ??= new Dictionary<CustomComboPreset, string>();
            if (lines.TryGetValue(conflict, out var line))
                return line;

            StringBuilder conflictBuilder = new();
            var comboInfo = Attributes[conflict].CustomComboInfo;
            conflictBuilder.Insert(0, $"{comboInfo.Name}");
            var par2 = conflict;

            while (PresetStorage.GetParent(par2) != null)
            {
                var subpar = PresetStorage.GetParent(par2);
                if (subpar != null)
                {
                    conflictBuilder.Insert(0, $"{Attributes[subpar.Value].CustomComboInfo.Name} -> ");
                    par2 = subpar!.Value;
                }

            }

            // 職業名取遊戲表：替換字典只收了部分英文簡稱，賢者、奪魂者等會漏成英文。
            var conflictJobName = JobIDs.JobIDToDisplayName(comboInfo.JobID);
            if (!string.IsNullOrEmpty(conflictJobName))
                conflictBuilder.Insert(0, $"[{conflictJobName}] ");

            return lines[conflict] = $"- {conflictBuilder}";
        }

        // 青魔「缺少的技能」那一行：鍵＝缺的技能清單＋是否一個都沒設＋語言表，任一項變了才重組。
        private sealed class MissingBlueSpells
        {
            public uint[] Actions = [];
            public bool NoneSet;
            public string? Language, Text;
        }

        private static Dictionary<CustomComboPreset, MissingBlueSpells>? _missingBlueSpells;

        private static string MissingBlueSpellsText(CustomComboPreset preset, BlueInactiveAttribute blueAttr)
        {
            var all = _missingBlueSpells ??= new Dictionary<CustomComboPreset, MissingBlueSpells>();
            if (!all.TryGetValue(preset, out var cached))
                all[preset] = cached = new MissingBlueSpells();
            var languageChanged = LocMemo.LanguageChanged(ref cached.Language);
            if (cached.Text is not null && !languageChanged && cached.NoneSet == blueAttr.NoneSet &&
                System.Runtime.InteropServices.CollectionsMarshal.AsSpan(blueAttr.Actions).SequenceEqual(cached.Actions))
                return cached.Text;

            cached.Actions = blueAttr.Actions.ToArray();
            cached.NoneSet = blueAttr.NoneSet;
            cached.Text = $"{(blueAttr.NoneSet ? "No Required Spells Active:".Loc() : "Missing active spells:".Loc())} {string.Join(", ", blueAttr.Actions.Select(x => ActionWatching.GetBLUIndex(x) + GetActionName(x)))}";
            return cached.Text;
        }

        private static string AutoActionLabel(CustomComboPreset preset) =>
            LabelsFor(preset).AutoLabel ??= $"###AutoAction{preset}";

        private static string ReplacesText(CustomComboPreset preset, ReplaceSkillAttribute att)
        {
            var labels = LabelsFor(preset);
            var template = "Replaces: ??".Loc();
            if (labels.ReplaceText is null || !ReferenceEquals(labels.ReplaceTemplate, template))
            {
                labels.ReplaceTemplate = template;
                labels.ReplaceText = "Replaces: ??".Loc(string.Join(", ", att.ActionNames));
            }
            return labels.ReplaceText;
        }

        private static void DrawReplaceAttribute(CustomComboPreset preset)
        {
            var att = Attributes[preset].ReplaceSkill;
            if (att != null)
            {
                ImGuiComponents.HelpMarker(ReplacesText(preset, att));
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    foreach (var icon in att.ActionIcons)
                    {
                        var img = Svc.Texture.GetFromGameIcon(new(icon)).GetWrapOrEmpty();
                        ImGui.Image(img.Handle, (img.Size / 2f) * ImGui.GetIO().FontGlobalScale);
                        ImGui.SameLine();
                    }
                    ImGui.EndTooltip();
                }
            }
        }

        public static void DrawRetargetedSymbolForSettingsPage() =>
            DrawRetargetedAttribute(
                firstLine: "This Feature will involve retargeting actions if enabled.".Loc(),
                secondLine: ("The actions this Feature affects will automatically be\n" +
                            "targeted onto the targets in the priority you have configured.").Loc(),
                thirdLine: ("Using plugins like Redirect or Reaction with configurations\n" +
                           "affecting the same actions will Conflict and may cause issues.").Loc());

        private static void DrawRetargetedAttribute
            (CustomComboPreset? preset = null,
                string? firstLine = null,
                string? secondLine = null,
                string? thirdLine = null)
        {
            // Determine what symbol to show
            var possiblyRetargeted = false;
            bool retargeted;
            if (preset is null)
                retargeted = true;
            else
            {
                possiblyRetargeted =
                    Attributes[preset.Value].PossiblyRetargeted != null;
                retargeted =
                    Attributes[preset.Value].RetargetedAttribute != null;
            }

            if (!possiblyRetargeted && !retargeted) return;

            // Resolved the conditions if possibly retargeted
            if (possiblyRetargeted)
                if (IsConditionSatisfied(Attributes[preset!.Value]
                        .PossiblyRetargeted!.PossibleCondition) == true)
                {
                    retargeted = true;
                    possiblyRetargeted = false;
                }

            ImGui.SameLine();

            // Color the icon for whether it is possibly or certainly retargeted
            var color = retargeted
                ? ImGuiColors.ParsedGreen
                : ImGuiColors.DalamudYellow;

            using var col = new ImRaii.Color();
            col.Push(ImGuiCol.TextDisabled, color);

            using (ImRaii.PushFont(UiBuilder.IconFont))
            {
                ImGui.TextDisabled(FontAwesomeIcon.Random.ToIconString());
            }

            if (ImGui.IsItemHovered())
            {
                using (ImRaii.Tooltip())
                {
                    using (ImRaii.TextWrapPos(ImGui.GetFontSize() * 35.0f))
                    {
                        if (possiblyRetargeted)
                            ImGui.TextUnformatted(
                                "This Feature's actions may be retargeted.".Loc());
                        if (retargeted)
                            ImGui.TextUnformatted(
                                firstLine ??
                                "This Feature's actions are retargeted.".Loc());

                        ImGui.TextUnformatted(
                            secondLine ??
                            ("The actions from this Feature will automatically be\n" +
                            "targeted onto what the developers feel is the best target\n" +
                            "(following The Balance where applicable).").Loc());

                        ImGui.TextUnformatted(
                            thirdLine ??
                            ("Using plugins like Redirect or Reaction with configurations\n" +
                            "affecting this action will Conflict and may cause issues.").Loc());

                        var settingInfo = "";
                        if (preset.HasValue)
                            settingInfo =
                                Attributes[preset.Value].PossiblyRetargeted is not
                                    null
                                    ? Attributes[preset.Value].PossiblyRetargeted.SettingInfo
                                    : "";
                        if (settingInfo != "")
                        {
                            ImGui.NewLine();
                            ImGui.TextUnformatted(
                                "The setting that controls if this action is retargeted is:\n".Loc() +
                                settingInfo);
                        }
                    }
                }
            }
        }

        private static bool DrawOccultJobIcon(CustomComboPreset preset)
        {
            if (preset.Attributes().OccultCrescentJob == null) return false;
            var jobID = preset.Attributes().OccultCrescentJob.JobId;
            if (jobID == -1) return false;
            
            #region Error Handling
            string? error = null;

            if (_animFrame)
                jobID += 30;

            if (EzThrottler.Throttle("AnimFrameUpdater", 400))
                _animFrame = !_animFrame;

            if (!Icons.OccultIcons.TryGetValue(jobID, out var icon))
                error = "FIND";
            if (icon is null)
                error = "LOAD";
            if (error is not null)
            {
                PluginLog.Error($"Failed to {error} Occult Crescent job icon for Preset:{preset} using JobID:{jobID}");
                return false;
            }
            #endregion

            var iconMaxSize = 32f.Scale();
            ImGui.SameLine();
            var scale = Math.Min(iconMaxSize / icon.Size.X, iconMaxSize / icon.Size.Y);
            var imgSize = new Vector2(icon.Size.X * scale, icon.Size.Y * scale);

            ImGui.SetCursorPosY(ImGui.GetCursorPosY() - 6f.Scale());
            ImGui.Image(icon.Handle, imgSize);
            return true;
        }

        internal static int AllChildren((CustomComboPreset Preset, CustomComboInfoAttribute Info)[] children)
        {
            var output = 0;

            foreach (var (Preset, Info) in children)
            {
                output++;
                output += AllChildren(presetChildren[Preset]);
            }

            return output;
        }
    }
}
