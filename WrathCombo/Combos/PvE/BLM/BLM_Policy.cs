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

    /// <summary> 冰階段 MP 已滿、沒有大火焰也沒有星靈移位（1～3 級）時打火焰解除靈極冰，否則會一直打暴雪。 </summary>
    internal static bool IceFullToFire(bool fire3Learned, bool transposeLearned) =>
        !fire3Learned && !transposeLearned;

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
}
