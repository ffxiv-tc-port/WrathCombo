using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Utility;
using ECommons.ImGuiMethods;
using ECommons.DalamudServices;
using ECommons.Logging;
using Dalamud.Interface.Textures;
using Dalamud.Bindings.ImGui;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text.RegularExpressions;
using Dalamud.Interface.Components;
using WrathCombo.Combos.PvP;
using WrathCombo.Core;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Services;
using static FFXIVClientStructs.FFXIV.Client.UI.RaptureAtkHistory.Delegates;
using WrathCombo.Resources.Dictionary.Chinese;
using ECommons.LanguageHelpers;


namespace WrathCombo.Window.Functions
{
    public static class UserConfig
    {
        /// <summary>
        ///     保留層數滑桿下方的一行：目前等級最多幾層；設定 ≥ 上限時說明改成滿層才放（見 <c>PoolAllows</c>）。
        ///     沒登入時讀不到等級，顯示「?」而不是猜一個數字。
        /// </summary>
        public static void DrawChargePoolNote(uint actionId, int pool)
        {
            ImGui.Indent();
            if (!ECommons.GameHelpers.Player.Available)
            {
                ImGui.TextDisabled($"{CustomComboFunctions.GetActionName(actionId)}：目前等級最多 ? 層（登入後顯示）");
            }
            else
            {
                int max = CustomComboFunctions.GetMaxCharges(actionId);
                string tail = ChargePoolPolicy.Clamped(pool, max)
                    ? $"；設定留 {pool} 層 ≥ 上限，改成滿層才放"
                    : "";
                ImGui.TextDisabled($"{CustomComboFunctions.GetActionName(actionId)}：目前等級最多 {max} 層{tail}");
            }

            ImGui.Unindent();
        }

        /// <summary> Draws a slider that lets the user set a given value for their feature. </summary>
        /// <param name="minValue"> The absolute minimum value you'll let the user pick. </param>
        /// <param name="maxValue"> The absolute maximum value you'll let the user pick. </param>
        /// <param name="config"> The config ID. </param>
        /// <param name="sliderDescriptionText"> Description of the slider. Appends to the right of the slider. </param>
        /// <param name="itemWidth"> How long the slider should be. </param>
        /// <param name="sliderIncrement"> How much you want the user to increment the slider by. Uses SliderIncrements as a preset. </param>
        /// <param name="hasAdditionalChoice">True if this config can trigger additional configs depending on value.</param>
        /// <param name="additonalChoiceCondition">What the condition is to convey to the user what triggers it.</param>
        public static bool DrawSliderInt(int minValue, int maxValue, string config, UiText sliderDescriptionText, float itemWidth = 150, uint sliderIncrement = SliderIncrements.Ones, bool hasAdditionalChoice = false, string additonalChoiceCondition = "")
        {
            var sliderDescription = sliderDescriptionText.ToStringAndClear().ReplaceWithChinese();

            ImGui.Indent();
            int output = PluginConfiguration.GetCustomIntValue(config, minValue);
            if (output < minValue)
            {
                output = minValue;
                PluginConfiguration.SetCustomIntValue(config, output);
                Service.Configuration.Save();
            }

            sliderDescription = EscapePercent(sliderDescription);
            float wrapPos = ImGui.GetContentRegionMax().X - 35f;

            _slider = new SliderState
            {
                Kind = SliderKind.Int,
                Config = config,
                Description = sliderDescription,
                ItemWidth = itemWidth,
                WrapPos = wrapPos,
                HasAdditionalChoice = hasAdditionalChoice,
                AdditionalCondition = additonalChoiceCondition,
                IntOutput = output,
                IntMin = minValue,
                IntMax = maxValue,
                Increment = sliderIncrement,
            };
            SliderBox.Size = Vector2.Zero;
            SliderBox.Draw();
            DrawResetContextMenu(config);
            ImGui.Spacing();
            ImGui.Unindent();
            return SliderBox.FuncRes;
        }

        // 三種滑桿共用一個外框、一個內容委派（內容讀 _slider），不再每幀每個滑桿 new 一個 InfoBox＋閉包。
        // 只在框架執行緒畫、內容裡不會再畫別的滑桿＝同一時間只有一組 _slider；外框交出前 Size 歸零＝與新建的外框畫法相同。
        private enum SliderKind { Int, Float }

        private struct SliderState
        {
            public SliderKind Kind;
            public string Config, Description, AdditionalCondition, FloatFormat;
            public float ItemWidth, WrapPos, FloatOutput, FloatMin, FloatMax;
            public int IntOutput, IntMin, IntMax;
            public uint Increment;
            public bool HasAdditionalChoice;
        }

        private static SliderState _slider;

        private static readonly InfoBox SliderBox = new()
        {
            Color = Colors.White,
            BorderThickness = 1f,
            CurveRadius = 3f,
            AutoResize = true,
            HasMaxWidth = true,
            IsSubBox = true,
            ContentsFunc = DrawSliderContents,
        };

        private static bool DrawSliderContents()
        {
            ref var s = ref _slider;
            bool inputChanged = false;
            Vector2 currentPos = ImGui.GetCursorPos();
            ImGui.SetCursorPosX(currentPos.X + s.ItemWidth);
            ImGui.PushTextWrapPos(s.WrapPos);
            ImGui.PushStyleColor(ImGuiCol.Text, ImGuiColors.DalamudWhite);
            ImGui.Text($"{s.Description}");
            Vector2 height = ImGui.GetItemRectSize();
            float lines = height.Y / ImGui.GetFontSize();
            string newLines = SliderLabelPadding(lines);

            if (s.HasAdditionalChoice)
            {
                ImGui.SameLine();
                ImGui.PushStyleColor(ImGuiCol.Text, ImGuiColors.HealerGreen);
                ImGui.PushFont(UiBuilder.IconFont);
                ImGuiEx.Spacing(new Vector2(5, 0));
                ImGui.TextWrapped($"{FontAwesomeIcon.Search.ToIconString()}");
                ImGui.PopFont();
                ImGui.PopStyleColor();

                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.TextUnformatted($"This setting has additional options depending on its value.{(string.IsNullOrEmpty(s.AdditionalCondition) ? "" : $"\nCondition: {s.AdditionalCondition}")}");
                    ImGui.EndTooltip();
                }
            }

            ImGui.PopStyleColor();
            ImGui.PopTextWrapPos();
            ImGui.SameLine();
            ImGui.SetCursorPosX(currentPos.X);
            ImGui.PushItemWidth(s.ItemWidth);

            if (s.Kind == SliderKind.Int)
            {
                inputChanged |= ImGui.SliderInt($"{newLines}###{s.Config}", ref s.IntOutput, s.IntMin, s.IntMax);

                if (inputChanged)
                {
                    if (s.IntOutput % s.Increment != 0)
                    {
                        s.IntOutput = s.IntOutput.RoundOff(s.Increment);
                        if (s.IntOutput < s.IntMin) s.IntOutput = s.IntMin;
                        if (s.IntOutput > s.IntMax) s.IntOutput = s.IntMax;
                    }

                    DebugFile.AddLog($"Set Config {s.Config} to {s.IntOutput}");
                    PluginConfiguration.SetCustomIntValue(s.Config, s.IntOutput);
                }
            }
            else
            {
                inputChanged |= ImGui.SliderFloat($"{newLines}###{s.Config}", ref s.FloatOutput, s.FloatMin, s.FloatMax, s.FloatFormat);

                if (inputChanged)
                {
                    DebugFile.AddLog($"Set Config {s.Config} to {s.FloatOutput}");
                    PluginConfiguration.SetCustomFloatValue(s.Config, s.FloatOutput);
                }
            }

            // 拖曳期間滑桿每一幀都回傳 true：放開滑桿（編輯結束）時才存檔，
            // 否則每幀完整序列化設定並寫檔一次。
            if (ImGui.IsItemDeactivatedAfterEdit())
                Service.Configuration.Save();

            return inputChanged;
        }

        // 滑桿標籤前墊的換行：第 i 行（從 1 起、i < lines）奇數墊兩個、偶數墊一個；同樣行數只組一次。
        private static readonly List<string> SliderPaddings = [""];

        private static string SliderLabelPadding(float lines)
        {
            int count = 0;
            for (int i = 1; i < lines; i++)
                count++;
            while (SliderPaddings.Count <= count && SliderPaddings.Count <= 64)
            {
                int i = SliderPaddings.Count;
                SliderPaddings.Add(SliderPaddings[i - 1] + (i % 2 == 0 ? "\n" : "\n\n"));
            }

            if (count < SliderPaddings.Count)
                return SliderPaddings[count];
            string padding = SliderPaddings[^1];
            for (int i = SliderPaddings.Count; i <= count; i++)
                padding += i % 2 == 0 ? "\n" : "\n\n";
            return padding;
        }

        // 說明裡的 % 寫成 %%；只有含 % 的才查表，結果按原文記住。
        private static readonly Dictionary<string, string> EscapedPercent = new(StringComparer.Ordinal);

        private static string EscapePercent(string text)
        {
            if (text.IndexOf('%') < 0)
                return text;
            if (EscapedPercent.TryGetValue(text, out var hit))
                return hit;
            if (EscapedPercent.Count >= 4096)
                EscapedPercent.Clear();
            var escaped = text.Replace("%", "%%");
            EscapedPercent[text] = escaped;
            return escaped;
        }

        private static readonly string[] FloatFormats = ["%.0f", "%.1f", "%.2f", "%.3f", "%.4f", "%.5f", "%.6f"];

        private static string FloatFormat(int decimals) =>
            (uint)decimals < (uint)FloatFormats.Length ? FloatFormats[decimals] : $"%.{decimals}f";

        // ImRaii.PushColor 每次 new 一個 Color；這幾處各留一個重用（Dispose 彈掉自己推的、計數歸零）。
        // 每個只給一處用，那一處的範圍裡不會再走回同一處＝不會巢狀共用。只在框架執行緒用。
        private static readonly ImRaii.Color HorizontalRadioColor = new();
        private static readonly ImRaii.Color HorizontalBoolRadioColor = new();
        private static readonly ImRaii.Color ConditionalPlusColor = new();
        private static readonly ImRaii.Color MultiChoiceColor = new();
        private static readonly ImRaii.Color BossOnlyArrayHeaderColor = new();
        private static readonly ImRaii.Color BossOnlyHeaderColor = new();

        private static void DrawResetContextMenu(string config, int occurrence = 0)
        {
            if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
                ImGui.OpenPopup($"##ResetConfig{config}{occurrence}");

            using var contextMenu = ImRaii.Popup($"##ResetConfig{config}{occurrence}");
            if (!contextMenu) return;

            if (ImGui.MenuItem("Reset to Default".Loc()))
            {
                ResetToDefault(config);
            }
        }

        /// <summary> Draws a slider that lets the user set a given value for their feature. </summary>
        /// <param name="minValue"> The absolute minimum value you'll let the user pick. </param>
        /// <param name="maxValue"> The absolute maximum value you'll let the user pick. </param>
        /// <param name="config"> The config ID. </param>
        /// <param name="sliderDescriptionText"> Description of the slider. Appends to the right of the slider. </param>
        /// <param name="itemWidth"> How long the slider should be. </param>
        /// <param name="hasAdditionalChoice"></param>
        /// <param name="additonalChoiceCondition"></param>
        /// <param name="decimals">Number of decimal places shown in the slider and input box (e.g. 1 = 0.0f, 3 = 0.000f)</param>
        public static void DrawSliderFloat(float minValue, float maxValue, string config, UiText sliderDescriptionText, float itemWidth = 150, bool hasAdditionalChoice = false, string additonalChoiceCondition = "", int decimals = 3)
        {
            var sliderDescription = sliderDescriptionText.ToStringAndClear().ReplaceWithChinese();

            float output = PluginConfiguration.GetCustomFloatValue(config, minValue);
            if (output < minValue)
            {
                output = minValue;
                PluginConfiguration.SetCustomFloatValue(config, output);
                Service.Configuration.Save();
            }

            sliderDescription = EscapePercent(sliderDescription);
            float wrapPos = ImGui.GetContentRegionMax().X - 35f;

            DrawFloatSlider(config, sliderDescription, itemWidth, wrapPos, hasAdditionalChoice, additonalChoiceCondition,
                output, minValue, maxValue, FloatFormat(decimals));
        }

        /// <summary> Draws a slider that lets the user set a given value for their feature. </summary>
        /// <param name="minValue"> The absolute minimum value you'll let the user pick. </param>
        /// <param name="maxValue"> The absolute maximum value you'll let the user pick. </param>
        /// <param name="config"> The config ID. </param>
        /// <param name="sliderDescriptionText"> Description of the slider. Appends to the right of the slider. </param>
        /// <param name="itemWidth"> How long the slider should be. </param>
        /// <param name="hasAdditionalChoice"></param>
        /// <param name="additonalChoiceCondition"></param>
        /// <param name="digits"></param>
        public static void DrawRoundedSliderFloat(float minValue, float maxValue, string config, UiText sliderDescriptionText, float itemWidth = 150, bool hasAdditionalChoice = false, string additonalChoiceCondition = "", int digits = 1)
        {
            var sliderDescription = sliderDescriptionText.ToStringAndClear().ReplaceWithChinese();

            float output = PluginConfiguration.GetCustomFloatValue(config, minValue);
            if (output < minValue)
            {
                output = minValue;
                PluginConfiguration.SetCustomFloatValue(config, output);
                Service.Configuration.Save();
            }

            sliderDescription = EscapePercent(sliderDescription);
            float wrapPos = ImGui.GetContentRegionMax().X - 35f;

            DrawFloatSlider(config, sliderDescription, itemWidth, wrapPos, hasAdditionalChoice, additonalChoiceCondition,
                output, minValue, maxValue, FloatFormat(digits));
        }

        private static void DrawFloatSlider(string config, string description, float itemWidth, float wrapPos,
            bool hasAdditionalChoice, string additionalCondition, float output, float minValue, float maxValue, string format)
        {
            _slider = new SliderState
            {
                Kind = SliderKind.Float,
                Config = config,
                Description = description,
                ItemWidth = itemWidth,
                WrapPos = wrapPos,
                HasAdditionalChoice = hasAdditionalChoice,
                AdditionalCondition = additionalCondition,
                FloatOutput = output,
                FloatMin = minValue,
                FloatMax = maxValue,
                FloatFormat = format,
            };
            SliderBox.Size = Vector2.Zero;
            SliderBox.Draw();
            DrawResetContextMenu(config);
            ImGui.Spacing();
        }

        /// <summary> Draws a checkbox intended to be linked to other checkboxes sharing the same config value. </summary>
        /// <param name="config"> The config ID. </param>
        /// <param name="checkBoxNameText"> The name of the feature. </param>
        /// <param name="checkboxDescriptionText"> The description of the feature. </param>
        /// <param name="outputValue"> If the user ticks this box, this is the value the config will be set to. </param>
        /// <param name="itemWidth"></param>
        /// <param name="descriptionColor"></param>
        /// <param name="descriptionAsTooltip">Whether to only show the Description as a tooltip</param>
        public static void DrawRadioButton(string config, UiText checkBoxNameText, UiText checkboxDescriptionText, int outputValue, float itemWidth = 150, Vector4 descriptionColor = new Vector4(), bool descriptionAsTooltip = false)
        {
            var checkBoxName = checkBoxNameText.ToStringAndClear().ReplaceWithChinese();
            var checkboxDescription = checkboxDescriptionText.ToStringAndClear().ReplaceWithChinese();

            ImGui.Indent();
            if (descriptionColor == new Vector4()) descriptionColor = ImGuiColors.DalamudYellow;
            int output = PluginConfiguration.GetCustomIntValue(config, outputValue);
            ImGui.PushItemWidth(itemWidth);
            ImGui.SameLine();
            ImGuiEx.Spacing(new Vector2(21, 0));
            bool enabled = output == outputValue;

            if (ImGui.RadioButton($"{checkBoxName}###{config}{outputValue}", enabled))
            {
                DebugFile.AddLog($"Set Config {config} to {output}");
                PluginConfiguration.SetCustomIntValue(config, outputValue);
                Service.Configuration.Save();
            }

            if (!checkboxDescription.IsNullOrEmpty())
            {
                if (descriptionAsTooltip)
                {
                    if (ImGui.IsItemHovered())
                    {
                        ImGui.BeginTooltip();
                        ImGui.TextUnformatted(checkboxDescription);
                        ImGui.EndTooltip();
                    }
                }
                else if (!descriptionAsTooltip)
                {
                    ImGui.PushStyleColor(ImGuiCol.Text, descriptionColor);
                    ImGui.TextWrapped(checkboxDescription);
                    ImGui.PopStyleColor();
                }
            }

            ImGui.Unindent();
            ImGui.Spacing();
        }

        /// <summary> Draws a checkbox in a horizontal configuration intended to be linked to other checkboxes sharing the same config value. </summary>
        /// <param name="config"> The config ID. </param>
        /// <param name="checkBoxNameText"> The name of the feature. </param>
        /// <param name="checkboxDescriptionText"> The description of the feature. </param>
        /// <param name="outputValue"> If the user ticks this box, this is the value the config will be set to. </param>
        /// <param name="itemWidth"></param>
        /// <param name="descriptionColor"></param>
        public static bool DrawHorizontalRadioButton(string config, UiText checkBoxNameText, UiText checkboxDescriptionText, int outputValue, float itemWidth = 150, Vector4 descriptionColor = new Vector4())
        {
            var checkBoxName = checkBoxNameText.ToStringAndClear().ReplaceWithChinese();
            var checkboxDescription = checkboxDescriptionText.ToStringAndClear().ReplaceWithChinese();

            if (descriptionColor == new Vector4()) descriptionColor = ImGuiColors.DalamudYellow;
            int output = PluginConfiguration.GetCustomIntValue(config);
            ImGui.SameLine();
            ImGui.PushItemWidth(itemWidth);
            var labelW = ImGui.CalcTextSize(checkBoxName);
            var finishPos = ImGui.GetCursorPosX() + labelW.X + ImGui.GetStyle().ItemSpacing.X;
            if (finishPos >= ImGui.GetContentRegionMax().X)
                ImGui.NewLine();

            bool enabled = output == outputValue;

            bool o = false;
            using (HorizontalRadioColor.Push(ImGuiCol.Text, descriptionColor))
            {
                if (ImGui.RadioButton($"{checkBoxName}###{config}{outputValue}", enabled))
                {
                    DebugFile.AddLog($"Set Config {config} to {output}");
                    PluginConfiguration.SetCustomIntValue(config, outputValue);
                    Service.Configuration.Save();
                    o = true;
                }

                if (!checkboxDescription.IsNullOrEmpty() && ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.TextUnformatted(checkboxDescription);
                    ImGui.EndTooltip();
                }
            }

            DrawResetContextMenu(config, outputValue);

            return o;
        }

        /// <summary>
        ///     Draws a checkbox in a horizontal configuration intended to be linked
        ///     to other checkboxes sharing the same config value. Same as the method
        ///     above, but for <see cref="UserBoolArray">UserBoolArrays</see>.
        /// </summary>
        /// <param name="config"> The config ID. </param>
        /// <param name="checkBoxNameText"> The name of the feature. </param>
        /// <param name="checkboxDescriptionText"> The description of the feature. </param>
        /// /// <param name="choice"> If the user ticks this box, this is the value the config will be set to. </param>
        /// <param name="itemWidth"></param>
        /// <param name="descriptionColor"></param>
        public static void DrawHorizontalBoolRadioButton(string config, UiText
                checkBoxNameText, UiText checkboxDescriptionText, int choice, float itemWidth = 150, Vector4 descriptionColor = new Vector4())
        {
            var checkBoxName = checkBoxNameText.ToStringAndClear().ReplaceWithChinese();
            var checkboxDescription = checkboxDescriptionText.ToStringAndClear().ReplaceWithChinese();

            if (descriptionColor == new Vector4()) descriptionColor = ImGuiColors.DalamudYellow;
            bool[]? values = PluginConfiguration.GetCustomBoolArrayValue(config);

            // 設定陣列可能比 choice 要求的短(舊設定檔、或選項數變動過),直接讀 values[choice] 會擲 IndexOutOfRangeException,
            // 把整個設定視窗的 Draw() 打掉。做法與同檔的 DrawHorizontalMultiChoice / DrawPvPStatusMultiChoice 一致:不足就補長度並存檔。
            // 這裡沒有 totalChoices 可用,所以只在「不夠長」時補到 choice + 1,長度足夠時完全不動使用者資料。
            if (values.Length <= choice)
            {
                Array.Resize(ref values, choice + 1);
                PluginConfiguration.SetCustomBoolArrayValue(config, values);
                Service.Configuration.Save();
            }

            ImGui.PushItemWidth(itemWidth);

            using (HorizontalBoolRadioColor.Push(ImGuiCol.Text, descriptionColor))
            {
                if (ImGui.RadioButton($"{checkBoxName}###{config}{choice}", values[choice]))
                {
                    for (var i = 0; i < values.Length; i++)
                        values[i] = false;
                    values[choice] = true;
                    DebugFile.AddLog($"Set Config {config} to {string.Join(", ", values)}");
                    PluginConfiguration.SetCustomBoolArrayValue(config, values);
                    Service.Configuration.Save();
                }

                if (!checkboxDescription.IsNullOrEmpty() && ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.TextUnformatted(checkboxDescription);
                    ImGui.EndTooltip();
                }
            }

            DrawResetContextMenu(config, choice);

            ImGui.SameLine();
        }

        /// <summary>A true or false configuration. Similar to presets except can be used as part of a condition on another config.</summary>
        /// <param name="config">The config ID.</param>
        /// <param name="checkBoxNameText">The name of the feature.</param>
        /// <param name="checkboxDescriptionText">The description of the feature</param>
        /// <param name="itemWidth"></param>
        /// <param name="isConditionalChoice"></param>
        /// <param name="indentDescription"></param>
        public static void DrawAdditionalBoolChoice(string config, UiText checkBoxNameText, UiText checkboxDescriptionText, float itemWidth = 150, bool isConditionalChoice = false, bool indentDescription = false)
        {
            var checkBoxName = checkBoxNameText.ToStringAndClear().ReplaceWithChinese();
            var checkboxDescription = checkboxDescriptionText.ToStringAndClear().ReplaceWithChinese();

            bool output = PluginConfiguration.GetCustomBoolValue(config);
            ImGui.PushItemWidth(itemWidth);
            if (!isConditionalChoice)
                ImGui.Indent();
            else
            {
                using (ConditionalPlusColor.Push(ImGuiCol.Text, ImGuiColors.HealerGreen))
                {
                    ImGui.PushFont(UiBuilder.IconFont);
                    ImGui.AlignTextToFramePadding();
                    ImGui.TextWrapped($"{FontAwesomeIcon.Plus.ToIconString()}");
                    ImGui.PopFont();
                }

                ImGui.SameLine();
                ImGuiEx.Spacing(new Vector2(3, 0));
                if (isConditionalChoice) ImGui.Indent(); //Align checkbox after the + symbol
            }
            if (ImGui.Checkbox($"{checkBoxName}##{config}", ref output))
            {
                DebugFile.AddLog($"Set Config {config} to {output}");
                PluginConfiguration.SetCustomBoolValue(config, output);
                Service.Configuration.Save();
            }

            DrawResetContextMenu(config);

            if (!checkboxDescription.IsNullOrEmpty())
            {
                if (indentDescription)
                    ImGui.Indent();

                ImGuiEx.TextWrapped(ImGuiColors.DalamudGrey, checkboxDescription);

                if (indentDescription)
                    ImGui.Unindent();
            }

            //!isConditionalChoice
            ImGui.Unindent();
            ImGui.Spacing();
        }

        /// <summary> Draws multi choice checkboxes in a horizontal configuration. </summary>
        /// <param name="config"> The config ID. </param>
        /// <param name="checkBoxNameText"> The name of the feature. </param>
        /// <param name="checkboxDescriptionText"> The description of the feature. </param>
        /// <param name="totalChoices"> The total number of options for the feature </param>
        /// /// <param name="choice"> If the user ticks this box, this is the value the config will be set to. </param>
        /// <param name="descriptionColor"></param>
        public static void DrawHorizontalMultiChoice(string config, UiText checkBoxNameText, UiText checkboxDescriptionText, int totalChoices, int choice, Vector4 descriptionColor = new Vector4())
        {
            var checkBoxName = checkBoxNameText.ToStringAndClear().ReplaceWithChinese();
            var checkboxDescription = checkboxDescriptionText.ToStringAndClear().ReplaceWithChinese();

            ImGui.Indent();
            if (descriptionColor == new Vector4()) descriptionColor = ImGuiColors.DalamudWhite;
            bool[]? values = PluginConfiguration.GetCustomBoolArrayValue(config);

            //If new saved options or amount of choices changed, resize and save
            if (values.Length == 0 || values.Length != totalChoices)
            {
                Array.Resize(ref values, totalChoices);
                PluginConfiguration.SetCustomBoolArrayValue(config, values);
                Service.Configuration.Save();
            }

            using (MultiChoiceColor.Push(ImGuiCol.Text, descriptionColor))
            {
                if (choice > 0)
                {
                    ImGui.SameLine();
                    ImGuiEx.Spacing(new Vector2(12, 0));
                }

                var labelW = ImGui.CalcTextSize(checkBoxName);
                var finishPos = ImGui.GetCursorPosX() + labelW.X + ImGui.GetStyle().ItemSpacing.X;
                if (finishPos >= ImGui.GetContentRegionMax().X)
                    ImGui.NewLine();

                if (ImGui.Checkbox($"{checkBoxName}###{config}{choice}", ref values[choice]))
                {
                    DebugFile.AddLog($"Set Config {config} to {string.Join(", ", values)}");
                    PluginConfiguration.SetCustomBoolArrayValue(config, values);
                    Service.Configuration.Save();
                }

                if (!checkboxDescription.IsNullOrEmpty() && ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.TextUnformatted(checkboxDescription);
                    ImGui.EndTooltip();
                }
            }

            DrawResetContextMenu(config, choice);
            ImGui.Unindent();
        }

        /// <seealso cref="PvPCommon.QuickPurify.Statuses">
        ///     PvP Purifiable Statuses List
        /// </seealso>
        /// <seealso cref="PvPCommon.Config.QuickPurifyStatuses">
        ///     User-Selected List of Status to Purify
        /// </seealso>
        public static void DrawPvPStatusMultiChoice(string config)
        {
            bool[]? values = PluginConfiguration.GetCustomBoolArrayValue(config);
            Array.Resize(ref values, PvPCommon.QuickPurify.Statuses.Length);

            var rows = GetPvPStatusRows(config);
            var iconHeight = ImGui.GetFrameHeight();

            ImGui.PushStyleColor(ImGuiCol.Text, ImGuiColors.ParsedPink);
            ImGui.Columns(4, config, false);

            for (var i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                if (row.Icon is not null)
                {
                    // 狀態圖示是直的，寬度照材質實際比例；還沒載入好先占同樣的位置，免得勾選框左右跳。
                    if (row.Icon.TryGetWrap(out var tex, out _) && tex.Height > 0)
                        ImGui.Image(tex.Handle, new Vector2(iconHeight * tex.Width / tex.Height, iconHeight));
                    else
                        ImGui.Dummy(new Vector2(iconHeight * 0.75f, iconHeight));
                    DrawPvPStatusTooltip(row.Description);
                    ImGui.SameLine();
                }

                if (ImGui.Checkbox(row.CheckboxLabel, ref values[i]))
                {
                    DebugFile.AddLog($"Set Config {config} to {string.Join(", ", values)}");
                    PluginConfiguration.SetCustomBoolArrayValue(config, values);
                    Service.Configuration.Save();
                }
                DrawPvPStatusTooltip(row.Description);

                ImGui.NextColumn();
            }

            ImGui.Columns(1);
            ImGui.PopStyleColor();
            ImGui.Spacing();
        }

        /// <summary>
        ///     <see cref="DrawPvPStatusMultiChoice"/> 每一格的顯示資料，索引與
        ///     <see cref="PvPCommon.QuickPurify.Statuses"/> 一一對應（設定按索引存）。
        ///     勾選框的 ImGui id 固定是 <c>{config}{索引}</c>，只有 ### 前的顯示文字換成台服狀態名稱。
        /// </summary>
        private sealed class PvPStatusRow
        {
            public required string CheckboxLabel;
            public string? Description;
            public ISharedImmediateTexture? Icon;
        }

        private static PvPStatusRow[]? _pvpStatusRows;
        private static string? _pvpStatusRowsConfig;

        // 第一次畫時讀台服 Status 表建好，之後每幀沿用；查不到列或名稱空白就用 Statuses 裡的英文標籤。
        private static PvPStatusRow[] GetPvPStatusRows(string config)
        {
            if (_pvpStatusRows is not null && _pvpStatusRowsConfig == config)
                return _pvpStatusRows;

            var statuses = PvPCommon.QuickPurify.Statuses;
            var rows = new PvPStatusRow[statuses.Length];
            for (var i = 0; i < statuses.Length; i++)
            {
                var (id, fallback) = statuses[i];
                string? name = null, description = null;
                uint icon = 0;
                try
                {
                    if (Svc.Data.GetExcelSheet<Lumina.Excel.Sheets.Status>().TryGetRow(id, out var status))
                    {
                        name = status.Name.ExtractText();
                        description = status.Description.ExtractText();
                        icon = status.Icon;
                    }
                }
                catch (Exception ex)
                {
                    PluginLog.Warning($"PvP 淨化狀態 {id} 讀 Status 表失敗，改用英文標籤：{ex.Message}");
                }

                rows[i] = new PvPStatusRow
                {
                    CheckboxLabel = $"{(string.IsNullOrWhiteSpace(name) ? fallback : name)}###{config}{i}",
                    Description = string.IsNullOrWhiteSpace(description) ? null : description,
                    Icon = icon == 0 ? null : Svc.Texture.GetFromGameIcon(new GameIconLookup(icon)),
                };
            }

            _pvpStatusRowsConfig = config;
            return _pvpStatusRows = rows;
        }

        private static void DrawPvPStatusTooltip(string? description)
        {
            if (description is null || !ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                return;

            ImGui.BeginTooltip();
            ImGui.PushStyleColor(ImGuiCol.Text, ImGuiColors.DalamudWhite);
            ImGui.PushTextWrapPos(ImGui.GetFontSize() * 24f);
            ImGui.TextUnformatted(description);
            ImGui.PopTextWrapPos();
            ImGui.PopStyleColor();
            ImGui.EndTooltip();
        }

        /// <summary>
        ///     Draws the correct multi choice checkbox method based on the given
        ///     <see cref="ContentCheck.ListSet"/>.
        /// </summary>
        /// <param name="config">
        ///     The <see cref="UserBoolArray"/> config variable for this setting.
        /// </param>
        /// <param name="configListSet">
        ///     Which difficulty list set to draw.
        /// </param>
        /// <param name="overrideText">
        ///     Optional text to override the default description.
        /// </param>
        /// <seealso cref="DrawHalvedDifficultyMultiChoice"/>
        /// <seealso cref="DrawCasualVSHardDifficultyMultiChoice"/>
        /// <seealso cref="DrawCoredDifficultyMultiChoice"/>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        public static void DrawDifficultyMultiChoice
            (string config, ContentCheck.ListSet configListSet, string overrideText = "")
        {
            // 对 overrideText 进行中文替换
            if (!overrideText.IsNullOrEmpty())
            {
                overrideText = overrideText.ReplaceWithChinese();
            }

            switch (configListSet)
            {
                case ContentCheck.ListSet.Halved:
                    DrawHalvedDifficultyMultiChoice(config, overrideText);
                    break;
                case ContentCheck.ListSet.CasualVSHard:
                    DrawCasualVSHardDifficultyMultiChoice(config, overrideText);
                    break;
                case ContentCheck.ListSet.Cored:
                    DrawCoredDifficultyMultiChoice(config, overrideText);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(configListSet), configListSet, null);
            }
        }

        /// <summary>
        ///     Draws a multi choice checkbox in a horizontal configuration,
        ///     with values for Content Difficulty filtering's Halved Difficulty
        ///     list set.
        /// </summary>
        /// <value>
        ///     <c>[0]true</c> if <see cref="ContentCheck.BottomHalfContent"/>
        ///     is enabled.<br/>
        ///     <c>[1]true</c> if <see cref="ContentCheck.TopHalfContent"/>
        ///     is enabled.
        /// </value>
        /// <param name="config">
        ///     The <see cref="UserBoolArray"/> config variable for this setting.
        /// </param>
        /// <param name="overrideText">
        ///     Optional text to override the default description.
        /// </param>
        /// <seealso cref="ContentCheck.IsInBottomHalfContent"/>
        /// <seealso cref="ContentCheck.IsInTopHalfContent"/>
        private static void DrawHalvedDifficultyMultiChoice
            (string config, string overrideText = "")
        {
            ImGui.PushStyleColor(ImGuiCol.Text, ImGuiColors.DalamudYellow);
            ImGui.Indent();
            ImGui.TextUnformatted(overrideText.IsNullOrEmpty()
                ? "Select what difficulty the above should apply to:".Loc()
                : overrideText);
            ImGui.PopStyleColor();
            ImGui.Unindent();

            DrawHorizontalMultiChoice(
                config, "Easiest Content",
                ContentCheck.BottomHalfContentList,
                totalChoices: 2, choice: 0,
                descriptionColor: ImGuiColors.DalamudYellow
            );
            DrawHorizontalMultiChoice(
                config, "Hardest Content",
                ContentCheck.TopHalfContentList,
                totalChoices: 2, choice: 1,
                descriptionColor: ImGuiColors.DalamudYellow
            );
        }

        /// <summary>
        ///     Draws a multi choice checkbox in a horizontal configuration,
        ///     with values for Content Difficulty filtering's Casual vs Hard
        ///     difficulty list set.
        /// </summary>
        /// <value>
        ///     <c>[0]true</c> if <see cref="ContentCheck.CasualContent"/>
        ///     is enabled.<br/>
        ///     <c>[1]true</c> if <see cref="ContentCheck.HardContent"/>
        ///     is enabled.
        /// </value>
        /// <param name="config">
        ///     The <see cref="UserBoolArray"/> config variable for this setting.
        /// </param>
        /// <param name="overrideText">
        ///     Optional text to override the default description.
        /// </param>
        /// <seealso cref="ContentCheck.IsInCasualContent"/>
        /// <seealso cref="ContentCheck.IsInHardContent"/>
        private static void DrawCasualVSHardDifficultyMultiChoice
            (string config, string overrideText = "")
        {
            ImGui.PushStyleColor(ImGuiCol.Text, ImGuiColors.DalamudYellow);
            ImGui.Indent();
            ImGui.TextUnformatted(overrideText.IsNullOrEmpty()
                ? "Select what difficulty the above should apply to:".Loc()
                : overrideText);
            ImGui.PopStyleColor();
            ImGui.Unindent();

            DrawHorizontalMultiChoice(
                config, "Casual Content",
                ContentCheck.CasualContentList,
                totalChoices: 2, choice: 0,
                descriptionColor: ImGuiColors.DalamudYellow
            );
            DrawHorizontalMultiChoice(
                config, "'Hard' Content",
                ContentCheck.HardContentList,
                totalChoices: 2, choice: 1,
                descriptionColor: ImGuiColors.DalamudYellow
            );
        }

        /// <summary>
        ///     Draws a multi choice checkbox in a horizontal configuration,
        ///     with values for Content Difficulty filtering's Cored Difficulty
        ///     list set.
        /// </summary>
        /// <value>
        ///     <c>[0]true</c> if <see cref="ContentCheck.SoftCoreContent"/>
        ///     is enabled.<br/>
        ///     <c>[1]true</c> if <see cref="ContentCheck.MidCoreContent"/>
        ///     is enabled.<br/>
        ///     <c>[2]true</c> if <see cref="ContentCheck.HardCoreContent"/>
        ///     is enabled.
        /// </value>
        /// <param name="config">
        ///     The <see cref="UserBoolArray"/> config variable for this setting.
        /// </param>
        /// <param name="overrideText">
        ///     Optional text to override the default description.
        /// </param>
        /// <seealso cref="ContentCheck.IsInSoftCoreContent"/>
        /// <seealso cref="ContentCheck.IsInMidCoreContent"/>
        /// <seealso cref="ContentCheck.IsInHardCoreContent"/>
        private static void DrawCoredDifficultyMultiChoice
            (string config, string overrideText = "")
        {
            ImGui.PushStyleColor(ImGuiCol.Text, ImGuiColors.DalamudYellow);
            ImGui.Indent();
            ImGui.TextUnformatted(overrideText.IsNullOrEmpty()
                ? "Select what difficulty the above should apply to:".Loc()
                : overrideText);
            ImGui.PopStyleColor();
            ImGui.Unindent();

            DrawHorizontalMultiChoice(
                config, "SoftCore Content",
                ContentCheck.SoftCoreContentList,
                totalChoices: 3, choice: 0,
                descriptionColor: ImGuiColors.DalamudYellow
            );
            DrawHorizontalMultiChoice(
                config, "MidCore Content",
                ContentCheck.MidCoreContentList,
                totalChoices: 3, choice: 1,
                descriptionColor: ImGuiColors.DalamudYellow
            );
            DrawHorizontalMultiChoice(
                config, "HardCore Content",
                ContentCheck.HardCoreContentList,
                totalChoices: 3, choice: 2,
                descriptionColor: ImGuiColors.DalamudYellow
            );
        }

        /// <summary>
        ///     Draws a multi choice checkbox in a horizontal configuration,
        ///     with values for Content Difficulty filtering's Boss-Only Difficulty
        ///     list set.
        /// </summary>
        /// <remarks>
        ///     TODO: This should become private additional single choice options added.
        /// </remarks>
        /// <value>
        ///     <c>[0]true</c> if in any content<br/>
        ///     <c>[1]true</c> if Boss-Only content is enabled.<br/>
        /// </value>
        /// <param name="config">
        ///     The <see cref="UserBoolArray"/> config variable for this setting.
        /// </param>
        /// <param name="overrideText">
        ///     Optional text to override the default description.
        /// </param>
        /// <seealso cref="ContentCheck.IsInBossOnlyContent"/>
        internal static void DrawBossOnlyChoice(UserBoolArray config, string overrideText = "")
        {
            using (BossOnlyArrayHeaderColor.Push(ImGuiCol.Text, ImGuiColors.DalamudYellow))
            {
                ImGui.Text(overrideText.IsNullOrEmpty()
                    ? "Select what kind of content this option applies to:".Loc()
                    : overrideText);
            }

            DrawHorizontalBoolRadioButton(
                config, "All Content",
                "Applies to all content in the game.",
                choice: 0,
                descriptionColor: ImGuiColors.DalamudYellow
            );

            DrawHorizontalBoolRadioButton(
                config, "Boss Only Content",
                "Only applies in instances where you directly fight a boss. Excludes many A Realm Reborn & Heavensward raids that include trash.",
                choice: 1,
                descriptionColor: ImGuiColors.DalamudYellow
            );

        }

        /// <summary>
        ///     Draws a multi choice checkbox in a horizontal configuration,
        ///     with values for Content Difficulty filtering's Boss-Only Difficulty
        ///     list set.
        /// </summary>
        /// <remarks>
        ///     TODO: This should become private additional single choice options added.
        /// </remarks>
        /// <value>
        ///     <c>[0]true</c> if in any content<br/>
        ///     <c>[1]true</c> if Boss-Only content is enabled.<br/>
        /// </value>
        /// <param name="config">
        ///     The <see cref="UserInt"/> config variable for this setting.
        /// </param>
        /// <param name="overrideText">
        ///     Optional text to override the default description.
        /// </param>
        /// <seealso cref="ContentCheck.IsInBossOnlyContent"/>
        internal static void DrawBossOnlyChoice(UserInt config, string overrideText = "")
        {
            using (BossOnlyHeaderColor.Push(ImGuiCol.Text, ImGuiColors.DalamudYellow))
            {

                ImGui.TextUnformatted(overrideText.IsNullOrEmpty()
                    ? "Select what kind of content this option applies to:".Loc()
                    : overrideText);
            }

            DrawHorizontalRadioButton(
                config, "All Content",
                "Applies to all content in the game.",
                outputValue: 0,
                descriptionColor: ImGuiColors.DalamudYellow
            );
            DrawHorizontalRadioButton(
                config, "Boss Only Content",
                "Only applies in instances where you directly fight a boss. Excludes many A Realm Reborn & Heavensward raids that include trash.",
                outputValue: 1,
                descriptionColor: ImGuiColors.DalamudYellow
            );

        }

        internal static void DrawPriorityInput(UserIntArray config, int maxValues, int currentItem, UiText customLabelText = default)
        {
            var customLabel = customLabelText.ToStringAndClear() ?? "";
            if (config.Count != maxValues || config.Any(x => x == 0))
            {
                config.Clear(maxValues);
                for (int i = 1; i <= maxValues; i++)
                {
                    config[i - 1] = i;
                }
            }

            int curVal = config[currentItem];
            int oldVal = config[currentItem];

            // 对 customLabel 进行中文替换
            if (!customLabel.IsNullOrEmpty())
            {
                customLabel = customLabel.ReplaceWithChinese();
            }

            _priority = new PriorityState
            {
                Config = config,
                MaxValues = maxValues,
                CurrentItem = currentItem,
                CurVal = curVal,
                OldVal = oldVal,
                CustomLabel = customLabel,
            };
            PriorityBox.Size = Vector2.Zero;

            ImGui.Indent();
            PriorityBox.Draw();
            if (ImGui.IsItemHovered())
            {
                ImGui.BeginTooltip();
                ImGui.Text("Smaller Number = Higher Priority".Loc());
                ImGui.EndTooltip();
            }
            ImGui.Unindent();
            ImGui.Spacing();
        }

        // 同滑桿：一個外框、一個內容委派，內容讀 _priority。
        private struct PriorityState
        {
            public UserIntArray Config;
            public int MaxValues, CurrentItem, CurVal, OldVal;
            public string CustomLabel;
        }

        private static PriorityState _priority;

        private static readonly InfoBox PriorityBox = new()
        {
            Color = Colors.Blue,
            BorderThickness = 1f,
            CurveRadius = 3f,
            AutoResize = true,
            HasMaxWidth = true,
            IsSubBox = true,
            ContentsAction = DrawPriorityContents,
        };

        private static void DrawPriorityContents()
        {
            ref var s = ref _priority;
            if (s.CustomLabel.IsNullOrEmpty())
            {
                ImGui.TextUnformatted("Priority: ".Loc());
            }
            else
            {
                ImGui.TextUnformatted(s.CustomLabel);
            }
            ImGui.SameLine();
            ImGui.PushItemWidth(100f);

            if (ImGui.InputInt($"###Priority{s.Config.Name}{s.CurrentItem}", ref s.CurVal))
            {
                for (int i = 0; i < s.MaxValues; i++)
                {
                    if (i == s.CurrentItem)
                        continue;

                    if (s.Config[i] == s.CurVal)
                    {
                        s.Config[i] = s.OldVal;
                        s.Config[s.CurrentItem] = s.CurVal;
                        break;
                    }
                }
            }
        }

        public static int RoundOff(this int i, uint sliderIncrement)
        {
            double sliderAsDouble = Convert.ToDouble(sliderIncrement);
            return ((int)Math.Round(i / sliderAsDouble)) * (int)sliderIncrement;
        }

        private static void ResetToDefault(string config)
        {
            DebugFile.AddLog($"Set Config {config} to default");
            UserData.MasterList[config].ResetToDefault();
        }

        #region Custom Stack Manager

        private static bool _customStackIconGroupWidthSet = false;
        private static float _customStackIconGroupWidth = ImGui.CalcTextSize("x").X;
        private static float _customStackTallestProperty = ImGui.CalcTextSize("I").Y;
        private static float _customStackLongestProperty =
            ImGui.CalcTextSize("Lowest HP% Ally (If Missing HP)").X;

        public static void DrawCustomStackManager
        (string stackName,
            ref string[] customStackSetting,
            string[]? targetsToRemoveIfStringContains = null,
            string helpMarkerTextForStack = "",
            bool thisIsForRaiseStack = false)
        {
            #region Stack Display Sizing Variables

            var currentStyle = ImGui.GetStyle();
            var widthModifiers = (currentStyle.ItemSpacing.X * 2) +
                                 (currentStyle.ItemInnerSpacing.X * 2);
            var width = _customStackLongestProperty +
                        _customStackIconGroupWidth + widthModifiers;
            var height = (_customStackTallestProperty * 5) +
                         (currentStyle.ItemSpacing.Y * 4 / 2) +
                         (currentStyle.ItemInnerSpacing.Y * 5 / 2) +
                         (currentStyle.WindowPadding.Y * 2);
            var size = new Vector2(width, height);

            #endregion

            #region Stack Manager

            const ImGuiWindowFlags flags =
                ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize;

            // Display the Custom Heal Stack
            using (ImRaii.Child($"###CustomStackList{stackName}", size, true, flags))
            {
                foreach (var item in customStackSetting)
                {
                    var text = TargetDisplayNameFromPropertyName(item, thisIsForRaiseStack);
                    #region Sizing Variables

                    var areaWidth = ImGui.GetContentRegionAvail().X;
                    var textWidth = ImGui.CalcTextSize(text).X;
                    var dummyWidth = areaWidth - textWidth -
                                     _customStackIconGroupWidth - widthModifiers / 2;
                    #endregion

                    ImGui.TextUnformatted(text);

                    ImGui.SameLine();
                    ImGui.Dummy(new Vector2(dummyWidth, 0));
                    ImGui.SameLine();

                    DrawPropertyControlGroup(item, ref customStackSetting);
                }
            }

            if (helpMarkerTextForStack != "")
                ImGuiComponents.HelpMarker(helpMarkerTextForStack);

            #endregion

            #region Adding to the Stack

            ImGuiEx.Spacing(new Vector2(5f.Scale(), 0));
            ImGui.Text("Add to the Stack:".Loc());
            ImGui.SameLine();
            DrawItemAdding(stackName, targetsToRemoveIfStringContains,
                ref customStackSetting,
                ref _customStackLongestProperty, ref _customStackTallestProperty,
                thisIsForRaiseStack);
            ImGuiComponents.HelpMarker("Click this dropdown to open the list of available Target options.\nClick any entry to add it to your Custom Stack, at the bottom.\nThere is a Textbox that says 'Filter...' at the top, type into this to search the list.".Loc());

            #endregion

            // Utility
            GetButtonGroupSize();

            return;

            void DrawPropertyControlGroup(string property, ref string[] customStack)
            {
                using (ImRaii.Group())
                {
                    ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(0, 0));
                    using (ImRaii.PushFont(UiBuilder.IconFont))
                    {
                        bool disable;
                        // Move Up Button
                        disable = customStack.FirstOrDefault("") == property;
                        if (disable)
                            ImGui.BeginDisabled();
                        if (ImGuiEx.IconButtonScaled(FontAwesomeIcon.CaretUp,
                                UiText.Of($"customStack{property}{stackName}up")))
                            MoveStackItemUp(property, ref customStack);
                        if (disable)
                            ImGui.EndDisabled();

                        ImGui.SameLine();

                        // Move Down Button
                        disable = customStack.LastOrDefault("") == property;
                        if (disable)
                            ImGui.BeginDisabled();
                        if (ImGuiEx.IconButtonScaled(FontAwesomeIcon.CaretDown,
                                UiText.Of($"customStack{property}{stackName}down")))
                            MoveStackItemDown(property, ref customStack);
                        if (disable)
                            ImGui.EndDisabled();

                        ImGui.SameLine();

                        // Delete Button
                        disable = customStack.Length <= 1;
                        if (disable)
                            ImGui.BeginDisabled();
                        if (ImGuiEx.IconButtonScaled(FontAwesomeIcon.Times,
                                UiText.Of($"customStack{property}{stackName}del")))
                            RemoveStackItem(property, ref customStack);
                        if (disable)
                            ImGui.EndDisabled();
                    }
                    ImGui.PopStyleVar();
                }

                return;

                void MoveStackItemUp
                    (string itemName, ref string[] customStackSetting)
                {
                    var stack = customStackSetting;
                    if (stack.Length < 1) return;

                    var index = Array.IndexOf(stack, itemName);
                    if (index <= 0) return;

                    // Swap with the previous item
                    (stack[index - 1], stack[index]) =
                        (stack[index], stack[index - 1]);

                    // Save
                    customStackSetting = stack;
                    Service.Configuration.Save();
                }

                void MoveStackItemDown
                    (string itemName, ref string[] customStackSetting)
                {
                    var stack = customStackSetting;
                    if (stack.Length < 1) return;

                    var index = Array.IndexOf(stack, itemName);
                    if (index >= stack.Length - 1) return;

                    // Swap with the next item
                    (stack[index], stack[index + 1]) =
                        (stack[index + 1], stack[index]);

                    // Save
                    customStackSetting = stack;
                    Service.Configuration.Save();
                }

                void RemoveStackItem
                    (string itemName, ref string[] customStackSetting)
                {
                    var stack = customStackSetting;
                    if (stack.Length < 1) return;

                    var index = Array.IndexOf(stack, itemName);
                    if (index <= -1) return;

                    // Remove the item from the array
                    var newList = stack.ToList();
                    newList.RemoveAt(index);
                    var newArray = newList.ToArray();

                    // Save
                    customStackSetting = newArray;
                    Service.Configuration.Save();
                }
            }

            // ReSharper disable once VariableHidesOuterVariable
            void GetButtonGroupSize()
            {
                if (_customStackIconGroupWidthSet) return;

                ImGui.SameLine();
                var transparent = new Vector4(0f, 0f, 0f, 0f);
                string[] blank = [];
                using (ImRaii.PushColor(ImGuiCol.Text, transparent))
                    DrawPropertyControlGroup("", ref blank);

                _customStackIconGroupWidth = ImGui.GetItemRectSize().X;
                _customStackTallestProperty =
                    ImGui.GetItemRectSize().Y > _customStackTallestProperty
                        ? ImGui.GetItemRectSize().Y
                        : _customStackTallestProperty;
                _customStackIconGroupWidthSet = true;
            }
        }

        // ReSharper disable once RedundantAssignment
        private static void DrawItemAdding
        (string stackName,
            string[]? unwantedTargetPieces,
            ref string[] customStackSetting,
            ref float longestProperty,
            ref float tallestProperty,
            bool thisIsForRaiseStack = false)
        {
            #region Combo Variables

            var defaultLabel = "Select a Target to Add";
            var minSize = ImGui.CalcTextSize(defaultLabel).X;

            var cached = ItemAddingFor(stackName, unwantedTargetPieces, thisIsForRaiseStack);
            var simpleTargets = cached.Targets;
            var simpleTargetNames = cached.Names;

            // Save some data about the sizing of the text
            var longest = ImGui.CalcTextSize(cached.NameList[0]).X;
            for (var i = 1; i < cached.NameList.Length; i++)
            {
                var w = ImGui.CalcTextSize(cached.NameList[i]).X;
                if (w > longest)
                    longest = w;
            }
            longestProperty = longest;
            tallestProperty =
                ImGui.CalcTextSize("I").Y > tallestProperty
                    ? ImGui.CalcTextSize("I").Y
                    : tallestProperty;

            #endregion

            ImGui.PushItemWidth(minSize + 40f.Scale());
            var targetToAddToStack = "default";
            if (ImGuiEx.Combo(
                    UiText.Of($"##CustomStack{stackName}"),
                    ref targetToAddToStack,
                    simpleTargets,
                    names: simpleTargetNames
                ))
            {
                if (targetToAddToStack == "default" ||
                    customStackSetting.Contains(targetToAddToStack)) return;

                // Add Item to end of list
                var tempList = customStackSetting.ToList();
                tempList.Add(targetToAddToStack);
                customStackSetting = tempList.ToArray();

                // Save, and reset for another add
                Service.Configuration.Save();
            }
        }

        // 下拉選單的選項與顯示名只由（排除字串、是否復活清單、語言表）決定：每個清單記一份，任一項變了才重組。
        // 文字寬度仍每幀量（字型可能換）。只在框架執行緒用。
        private sealed class ItemAddingCache
        {
            public string[]? Unwanted;
            public bool Raise;
            public string? Language;
            public string[] Targets = [];
            public Dictionary<string, string> Names = new();
            public string[] NameList = [];
        }

        private static Dictionary<string, ItemAddingCache>? _itemAdding;

        private static ItemAddingCache ItemAddingFor(string stackName, string[]? unwantedTargetPieces, bool thisIsForRaiseStack)
        {
            var all = _itemAdding ??= new Dictionary<string, ItemAddingCache>();
            if (!all.TryGetValue(stackName, out var cached))
                all[stackName] = cached = new ItemAddingCache();
            var languageChanged = LocMemo.LanguageChanged(ref cached.Language);
            if (cached.NameList.Length > 0 && !languageChanged && cached.Raise == thisIsForRaiseStack &&
                SameStrings(cached.Unwanted, unwantedTargetPieces))
                return cached;

            BuildItemAdding(cached, unwantedTargetPieces, thisIsForRaiseStack);
            return cached;
        }

        private static bool SameStrings(string[]? a, string[]? b)
        {
            if (a is null || b is null)
                return a is null && b is null;
            if (a.Length != b.Length)
                return false;
            for (var i = 0; i < a.Length; i++)
                if (!string.Equals(a[i], b[i], StringComparison.Ordinal))
                    return false;
            return true;
        }

        private static void BuildItemAdding(ItemAddingCache cached, string[]? unwantedTargetPieces, bool thisIsForRaiseStack)
        {
            // List of ally-related SimpleTarget properties
            var simpleTargetProperties = typeof(SimpleTarget)
                .GetProperties(BindingFlags.Public |
                               BindingFlags.Static)
                .Select(x => x.Name)
                .Where(x => StringContainsNoUnwantedPieces(x, unwantedTargetPieces))
                .Prepend("default")
                .ToArray();

            // Put the ordered Party Member properties at the bottom
            var nonPartyMembers = simpleTargetProperties
                .Where(name => !name.StartsWith("PartyMember"));
            var partyMembers = simpleTargetProperties
                .Where(name => name.StartsWith("PartyMember"));
            var simpleTargets =
                nonPartyMembers.Concat(partyMembers).ToArray();

            // Make Property names properly spaced and readable
            var simpleTargetNames =
                simpleTargets.ToDictionary(
                    name => name,
                    name => TargetDisplayNameFromPropertyName(name, thisIsForRaiseStack)
                );

            cached.Unwanted = unwantedTargetPieces is null ? null : (string[])unwantedTargetPieces.Clone();
            cached.Raise = thisIsForRaiseStack;
            cached.Targets = simpleTargets;
            cached.Names = simpleTargetNames;
            cached.NameList = simpleTargetNames.Select(x => x.Value).ToArray();

            return;

            bool StringContainsNoUnwantedPieces
                (string str, string[]? unwantedPieces) =>
                unwantedPieces is null ||
                unwantedPieces.All(piece => !str.Contains(piece));
        }

        // 結果只由（屬性名, 是否復活清單, 語言表）決定；清單每幀每列都要一次。只在框架執行緒用。
        private static Dictionary<(string, bool), string>? _targetDisplayNames;
        private static string? _targetDisplayNamesLanguage;

        internal static string TargetDisplayNameFromPropertyName
            (string propertyName,
                bool thisIsForRaiseStack = false)
        {
            var names = _targetDisplayNames ??= new Dictionary<(string, bool), string>();
            if (LocMemo.LanguageChanged(ref _targetDisplayNamesLanguage))
                names.Clear();
            if (!names.TryGetValue((propertyName, thisIsForRaiseStack), out var name))
                names[(propertyName, thisIsForRaiseStack)] = name =
                    BuildTargetDisplayName(propertyName, thisIsForRaiseStack);
            return name;
        }

#pragma warning disable SYSLIB1045
        private static string BuildTargetDisplayName(string propertyName, bool thisIsForRaiseStack)
        {
            var name = propertyName switch
            {
                "default" => "Select a Target to Add",
                // Handle special cases
                "UIMouseOverTarget" => "UI-MouseOver Target",
                "ModelMouseOverTarget" => "Field-MouseOver Target",
                "LowestHPAlly" => "Lowest HP Ally",
                "LowestHPAllyIfMissingHP" => "Lowest HP Ally If Missing HP",
                "LowestHPPAlly" => "Lowest HP% Ally",
                "LowestHPPAllyIfMissingHP" => "Lowest HP% Ally If Missing HP",
                "AnyDeadRaiserDPSIfNoneAlive" => "Any Dead Raiser DPS If None Alive",
                // Format the rest with Regex
                _ => Regex.Replace(propertyName,
                    @"(?<=[a-z])(?=[A-Z0-9])", " "),
            };

            name = name.Replace(" If Missing HP", " (If Missing HP)");
            name = name.Replace(" If None Alive", " (If None Alive)");
            if (thisIsForRaiseStack)
                name = name.Replace("Dead ", "");

            return name.Loc();
        }
#pragma warning restore SYSLIB1045

        #endregion
    }

    public static class SliderIncrements
    {
        public const uint
            Ones = 1,
            Fives = 5,
            Tens = 10,
            Hundreds = 100,
            Thousands = 1000;
    }
}
