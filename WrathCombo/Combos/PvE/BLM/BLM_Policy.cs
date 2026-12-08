namespace WrathCombo.Combos.PvE;

/// <summary>
///     黑魔道士（含咒術士）自動循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
/// </summary>
/// <remarks>
///     7.x：暴雪系在星極火中、火焰系在靈極冰中只解除該屬性，不給另一個屬性；星極火中 MP 不會自然恢復。
///     大暴雪是黑魔限定＋職業任務，等級到了咒術士仍用不了，所以判斷一律用「現在能不能放」而不是「等級到了沒」。
/// </remarks>
internal static class BlmPolicy
{
    internal const uint MaxMp = 10000;

    internal enum FallbackPick
    {
        Keep,
        Fire3,
        Blizzard3,
        Blizzard,
    }

    /// <summary>
    ///     火／冰階段都沒選到技能時（含中性狀態）的 GCD。
    ///     35 級起 MP ≥ 7500 進火，否則進冰；大暴雪放不了時改打暴雪，不回傳用不了的技能。
    ///     35 級前 MP 不滿先打暴雪進冰補 MP，滿了才回傳呼叫端的原技能（火焰）。
    /// </summary>
    internal static FallbackPick FallbackGcd(bool fire3Learned, bool blizzard3Ready, uint mp)
    {
        if (fire3Learned)
            return mp >= 7500 ? FallbackPick.Fire3 : blizzard3Ready ? FallbackPick.Blizzard3 : FallbackPick.Blizzard;

        return mp < MaxMp ? FallbackPick.Blizzard : FallbackPick.Keep;
    }

    /// <summary> 火階段火焰打不出來（MP 不夠）、又還沒學星靈移位（1～3 級）時改打暴雪解除星極火。 </summary>
    internal static bool FireOutOfMpToBlizzard(bool transposeLearned, bool fireSpamReady) =>
        !transposeLearned && !fireSpamReady;

    /// <summary>
    ///     冰階段 MP 已滿、沒有大火焰也沒有會被自動放的星靈移位時打火焰解除靈極冰，否則會一直打暴雪。
    ///     <paramref name="transposeUsable" />＝已學會且（進階）星靈移位選項開著；1～3 級或 4～34 級關掉選項都算沒有。
    /// </summary>
    internal static bool IceFullToFire(bool fire3Learned, bool transposeUsable) =>
        !fire3Learned && !transposeUsable;

    internal enum AoEFireExit
    {
        None,
        Blizzard2,
        Transpose,
    }

    /// <summary>
    ///     範圍簡易在靈極心（58）前的火階段：中火焰與火光都放不出來時離開星極火。
    ///     中暴雪優先（星極火中直接換成最大階數的靈極冰），放不了才星靈移位；58 級起不介入。
    /// </summary>
    internal static AoEFireExit AoESimpleFireExit(bool heartTraitLearned, bool fire2Ready, bool flareReady,
        bool blizzard2Ready, bool transposeReady)
    {
        if (heartTraitLearned || fire2Ready || flareReady)
            return AoEFireExit.None;

        return blizzard2Ready ? AoEFireExit.Blizzard2 : transposeReady ? AoEFireExit.Transpose : AoEFireExit.None;
    }

    /// <summary> 靈極心滿 3 層。58 級前沒有靈極心，恆為假（不再當成「已滿」）。 </summary>
    internal static bool UmbralHeartsFull(int hearts) => hearts == 3;

    /// <summary> 冰階段收尾：MP 已滿且靈極心已滿；58 級前沒有靈極心，只看 MP。 </summary>
    internal static bool IceDone(bool heartTraitLearned, int hearts, bool mpFull) =>
        mpFull && (!heartTraitLearned || hearts == 3);

    /// <summary>
    ///     範圍冰階段要不要回火：靈極心滿 3 層；58 級前能放火光時 MP ≥ 5000；或 MP 全滿。
    ///     58 級前若照「靈極心已滿」判，冰階段第一發就離開，帶著不滿的 MP 回火。
    /// </summary>
    internal static bool AoEIceExit(bool heartTraitLearned, int hearts, uint mp, bool flareReady) =>
        hearts == 3 || !heartTraitLearned && flareReady && mp >= 5000 || mp >= MaxMp;

    /// <summary>
    ///     通曉技（異言／穢濁）現在放不放得出來：80 級前穢濁要詠唱 2 秒，移動中回傳它＝這一輪什麼都不放，
    ///     溢出保護那層照樣作廢。80 級起穢濁瞬發、異言也學會了。
    /// </summary>
    internal static bool PolyglotCastable(bool foulInstant, bool moving) => foulInstant || !moving;

    /// <summary>
    ///     通曉保留數夾到「目前等級上限 − 1」（70～79 級上限 1、80～97 級 2、98 級起 3）。
    ///     不夾的話設定 ≥ 上限＝火階段永遠不放，只剩溢出保護在滿層快到期時放。
    /// </summary>
    internal static int PolyglotPool(int setting, int maxPolyglot) =>
        System.Math.Clamp(setting, 0, System.Math.Max(0, maxPolyglot - 1));

    /// <summary> 火階段要不要消耗通曉：層數多於「手動保留」，移動選項的通曉開著時也要多於「移動保留」。 </summary>
    internal static bool SpendPolyglotInFire(int stacks, int maxPolyglot, int save, int movement, bool movementOptionOn) =>
        stacks > PolyglotPool(save, maxPolyglot) &&
        (!movementOptionOn || stacks > PolyglotPool(movement, maxPolyglot));

    /// <summary>
    ///     黑魔紋的額外門檻。<paramref name="hpStop" /> ≤ 0＝不看血量；<paramref name="hpAllEnemies" /> 為 false 時首領戰不套用。
    ///     <paramref name="stillSecondsRequired" /> ≤ 0＝不看移動；否則要沒在移動且已站定滿這麼多秒。
    /// </summary>
    internal static bool LeyLinesAllowed(float targetHpPercent, int hpStop, bool hpAllEnemies, bool inBossEncounter,
        float stillSecondsRequired, bool moving, double stoodStillSeconds) =>
        (hpStop <= 0 || !hpAllEnemies && inBossEncounter || targetHpPercent > hpStop) &&
        (stillSecondsRequired <= 0 || !moving && stoodStillSeconds >= stillSecondsRequired);

    internal enum MoveFill
    {
        None,
        Fire3,
        Thunder,
        Scathe,
    }

    /// <summary>
    ///     66 級前移動中最後的退路：星極火中先用火苗（大火焰瞬發、免費）或雲砧（雷電瞬發，換屬性時會再給），
    ///     都沒有才崩潰（每發 800 MP，星極火中 MP 不會回）。其他屬性直接崩潰。崩潰沒學會時回傳 None。
    /// </summary>
    internal static MoveFill ScatheFiller(bool astralFire, bool firestarterUsable, bool thunderheadUsable, bool scatheReady)
    {
        if (astralFire)
        {
            if (firestarterUsable)
                return MoveFill.Fire3;
            if (thunderheadUsable)
                return MoveFill.Thunder;
        }

        return scatheReady ? MoveFill.Scathe : MoveFill.None;
    }
}
