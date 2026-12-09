namespace WrathCombo.Combos.PvE;

/// <summary>
///     毒蛇劍士自動循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
/// </summary>
internal static class VprPolicy
{
    internal enum SecondStep
    {
        None,
        Hunters,
        Swiftskin,
    }

    /// <summary>
    ///     單體連擊第二段：貳之牙【猛襲】（猛襲）或【疾速】（疾速）。第二段學會後一律接，不重起連擊。
    ///     30 級（銳牙）起照銳牙與兩個狀態有無決定；30 級前、或都判不出時，補剩餘時間較短的那個（同秒數補疾速）。
    ///     <paramref name="huntersRemain" />／<paramref name="swiftRemain" />：狀態不在時傳 0。
    /// </summary>
    internal static SecondStep SecondStepST(bool huntersLearned, bool swiftLearned, bool venomLearned,
        bool hindVenom, bool flankVenom, bool hasHunters, float huntersRemain, bool hasSwift, float swiftRemain)
    {
        if (!huntersLearned)
            return SecondStep.None;
        if (!swiftLearned)
            return SecondStep.Hunters;

        if (venomLearned)
        {
            bool noVenom = !hindVenom && !flankVenom;
            if (hindVenom || !hasSwift || noVenom)
                return SecondStep.Swiftskin;
            if (flankVenom || !hasHunters)
                return SecondStep.Hunters;
        }

        return LowerRemaining(huntersRemain, swiftRemain);
    }

    /// <summary>
    ///     範圍連擊第二段：貳之大牙【猛襲】或【疾速】。規則同 <see cref="SecondStepST" />；50 級（大銳牙）前比剩餘時間。
    /// </summary>
    internal static SecondStep SecondStepAoE(bool huntersLearned, bool swiftLearned, bool grimLearned,
        bool grimhunters, bool grimskins, bool hasHunters, float huntersRemain, bool hasSwift, float swiftRemain)
    {
        if (!huntersLearned)
            return SecondStep.None;
        if (!swiftLearned)
            return SecondStep.Hunters;

        if (grimLearned)
        {
            if (grimhunters)
                return SecondStep.Hunters;
            if (grimskins || !hasSwift && !hasHunters)
                return SecondStep.Swiftskin;
        }

        return LowerRemaining(huntersRemain, swiftRemain);
    }

    private static SecondStep LowerRemaining(float huntersRemain, float swiftRemain) =>
        huntersRemain < swiftRemain ? SecondStep.Hunters : SecondStep.Swiftskin;

    /// <summary>
    ///     壹之蛇前先開真北：目標要看方向、而且兩發貳之蛇（側面＋背面）都站不到（＝站在正面）。
    ///     只站錯一邊時留給第二發貳之蛇自己開（<see cref="SecondCoilWrongSide" />）。
    /// </summary>
    internal static bool TrueNorthBeforeVicewinder(bool needsPositionals, bool onFlank, bool onRear) =>
        needsPositionals && !onFlank && !onRear;

    /// <summary>
    ///     第二發貳之蛇站錯方向：【疾速】要背面、【猛襲】要側面。
    /// </summary>
    internal static bool SecondCoilWrongSide(bool needsPositionals, bool nextIsSwiftskin, bool onFlank, bool onRear) =>
        needsPositionals && (nextIsSwiftskin ? !onRear : !onFlank);

    /// <summary>
    ///     祖靈降臨不在連擊計時快到期（剩不到 6 個 GCD）時開，免得第二／三段過期；
    ///     例外：祖靈降臨預備剩不到 3 個 GCD（先接連擊最多 2 個 GCD，再等就會過期）。
    ///     <paramref name="comboTimer" />＝0 表示不在連擊中。
    /// </summary>
    internal static bool ReawakenComboGate(float comboTimer, float gcd, bool hasReady, float readyRemain)
    {
        bool comboExpiring = comboTimer > 0 && comboTimer < gcd * 6;
        bool readyExpiring = hasReady && readyRemain < gcd * 3;
        return !comboExpiring || readyExpiring;
    }

    internal const float IreOfferingSaveWindow = 15f;

    /// <summary> 蛇靈氣 (0, 15] 秒內轉好＝留靈力值給蛇靈氣窗的第二次祖靈降臨；首領戰與否由呼叫端判。 </summary>
    internal static bool SaveOfferingForIre(bool ireLearned, float ireCd) =>
        ireLearned && ireCd > 0f && ireCd <= IreOfferingSaveWindow;

    /// <summary> 飛蛇之魂保留數夾在 0..上限−1（82～87 級上限 2、88 級起 3）：保留數 ≥ 上限＝這一段永遠不放。 </summary>
    internal static int CoilHold(int configured, bool enhancedRattle) =>
        System.Math.Max(0, System.Math.Min(configured, (enhancedRattle ? 3 : 2) - 1));
}
