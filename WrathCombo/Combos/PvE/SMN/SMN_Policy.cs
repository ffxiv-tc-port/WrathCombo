using System;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     召喚（含秘術師）自動循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
/// </summary>
internal static class SmnPolicy
{
    #region Searing Light alignment

    /// <summary>
    ///     這套循環之後會放灼熱之光：選項開著、已學會、而且是召喚本職。
    ///     不成立時灼熱之光永遠不會出現，所有「等灼熱之光」的保留都要直接放行，否則那些技能永遠放不出來。
    /// </summary>
    /// <param name="optionOn"> 灼熱之光子選項（簡易模式恆為 <see langword="true" />）。 </param>
    /// <param name="learned"> 已學會；秘術師 66 級以上也為真（沒有解鎖任務），所以要另看職業。 </param>
    /// <param name="isSummonerJob"> 目前是召喚士本職，不是秘術師。 </param>
    internal static bool SearingPlanned(bool optionOn, bool learned, bool isSummonerJob) =>
        optionOn && learned && isSummonerJob;

    /// <summary> 亞靈神能力技（死星火光、龍神迸發系）：有灼熱之光、或冷卻撐不到亞靈神結束、或根本等不到灼熱之光就放。 </summary>
    internal static bool DemiAttackAllowed(bool searingPlanned, bool hasSearing, bool searingTooFar) =>
        hasSearing || searingTooFar || !searingPlanned;

    /// <summary> 吸取能量／能量抽取。保留開著：有灼熱之光或它還要 30 秒以上才轉好；保留關著：灼熱之光沒轉好就放。 </summary>
    /// <param name="pooling"> 保留能力技子選項（簡易模式恆為 <see langword="true" />）。 </param>
    internal static bool EnergyDrainAllowed(bool searingPlanned, bool pooling, bool hasSearing, float searingCd,
        bool searingReady) =>
        !searingPlanned || (pooling ? hasSearing || searingCd > 30f : !searingReady);

    /// <summary> 潰爛爆發／痛苦火光。保留開著時只在灼熱之光期間放。 </summary>
    internal static bool FesterAllowed(bool searingPlanned, bool pooling, bool hasSearing) =>
        !searingPlanned || !pooling || hasSearing;

    /// <summary>
    ///     吸取能量 3 秒內轉好、而這一窗潰爛爆發真的會放時，亞靈神能力技讓一窗，先清層數免得吸取能量被層數卡住。
    ///     <paramref name="festerFiresNow" /> 要用潰爛爆發分支本身的整串條件（保留、爆發保留、泰坦之心）：只看「有層數」時，
    ///     層數被保留就會把亞靈神能力技卡到最後 2.5 秒的緊急傾瀉，亞靈神提早結束就整發沒放。
    /// </summary>
    internal static bool DemiAttackYieldsToFester(float drainCooldown, bool festerFiresNow) =>
        festerFiresNow && drainCooldown < 3f;

    #endregion

    #region Swiftcast

    /// <summary> 彈性即刻詠唱（階段 3）且選項開著時，有可復活的隊友就先不放，留給復活。 </summary>
    internal static bool HoldSwiftcastForRaise(int swiftcastPhase, bool optionOn, bool raiseTargetExists) =>
        swiftcastPhase == 3 && optionOn && raiseTargetExists;

    #endregion

    #region Carbuncle missing

    internal enum CarbuncleStep { Summon, Swiftcast, Ruin4, EnergyDrain, Fester, Nothing }

    /// <summary>
    ///     寶石獸不在時這一回合放什麼。站著或已有即刻詠唱＝召喚；移動中卡邦庫爾召喚要詠唱、自動循環整回合不送，
    ///     改放即刻詠唱或其他瞬發技。<see cref="CarbuncleStep.Nothing" />＝沒有可放的，呼叫端照舊回召喚。
    /// </summary>
    /// <param name="canWeave"> GCD 轉動中、還插得進能力技。 </param>
    /// <param name="gcdIdle"> GCD 沒在轉：能力技不會擠到 GCD。 </param>
    /// <param name="swiftcastReady"> 即刻詠唱可用，且沒有等著被復活的隊友（即刻詠唱留給復活）。 </param>
    internal static CarbuncleStep WhenCarbuncleMissing(bool moving, bool hasSwiftcast, bool canWeave, bool gcdIdle,
        bool swiftcastReady, bool ruin4Ready, bool energyDrainReady, bool festerReady)
    {
        if (!moving || hasSwiftcast)
            return CarbuncleStep.Summon;

        var weaveSlot = canWeave || gcdIdle;
        if (swiftcastReady && weaveSlot)
            return CarbuncleStep.Swiftcast;

        // GCD 轉動中先插能力技；GCD 空著先放超毀滅，免得能力技的硬直把 GCD 往後推。
        if (canWeave && energyDrainReady) return CarbuncleStep.EnergyDrain;
        if (canWeave && festerReady) return CarbuncleStep.Fester;
        if (ruin4Ready) return CarbuncleStep.Ruin4;
        if (weaveSlot && energyDrainReady) return CarbuncleStep.EnergyDrain;
        if (weaveSlot && festerReady) return CarbuncleStep.Fester;
        return CarbuncleStep.Nothing;
    }

    #endregion

    #region Low HP self defense

    /// <summary> 低血量放守護之光：戰鬥中、血量低於門檻、身上沒有守護之光；門檻 0＝不放。不看「快溢出」。 </summary>
    internal static bool AegisForLowHp(bool optionOn, bool inCombat, float hpPercent, int threshold, bool hasAegis,
        bool aegisReady) =>
        optionOn && inCombat && threshold > 0 && hpPercent < threshold && !hasAegis && aegisReady;

    /// <summary>
    ///     守護之光只有 1 層（88 級前）而且低血量自保開著（門檻 &gt;0）時，不走「滿層就放」，整層留給 <see cref="AegisForLowHp" />；
    ///     2 層起照舊。上限讀不到（0）也當 1 層：寧可滿血時少放一次護盾。
    /// </summary>
    internal static bool AegisReservedForLowHp(int maxCharges, bool selfDefenseOn, int aegisHpThreshold) =>
        maxCharges < 2 && selfDefenseOn && aegisHpThreshold > 0;

    /// <summary>
    ///     醫術補自己：戰鬥中、血量低於門檻、站著不動（醫術要詠唱）、沒有即刻詠唱（留給召喚與復活），
    ///     而且隊伍裡沒有活著的治療職業（單人也算）；門檻 0＝不補。
    /// </summary>
    internal static bool SelfPhysick(bool optionOn, bool inCombat, float hpPercent, int threshold, bool moving,
        bool hasSwiftcast, bool physickReady, Func<bool> noLivingHealer) =>
        optionOn && inCombat && threshold > 0 && hpPercent < threshold && !moving && !hasSwiftcast && physickReady &&
        noLivingHealer();

    #endregion
}
