using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     機工士自動循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
/// </summary>
internal static class MchPolicy
{
    /// <summary>
    ///     連擊第二段（獨頭彈）之後要不要先放整備給第三段：學會鑽頭後整備留給工具技；
    ///     還沒學會狙擊彈時連擊在獨頭彈就結束，下一發是分裂彈，整備會白放。
    /// </summary>
    internal static bool ReassembleForCleanShot(bool comboIsSlugShot, bool drillLearned, bool cleanShotLearned) =>
        comboIsSlugShot && !drillLearned && cleanShotLearned;

    /// <summary>
    ///     狙擊彈還沒學會（26 級前）時整備給熱彈：熱彈在下一個 GCD 開始後半個 GCD 內轉好就先整備。
    ///     Tools 的熱彈在冷卻剩不到半個 GCD 時才放，窗口取一樣寬，免得整備落到連擊上。
    /// </summary>
    internal static bool ReassembleForHotShot(bool cleanShotLearned, bool hotShotLearned, float hotShotRemaining,
        float remainingGcd, float gcd) =>
        !cleanShotLearned && hotShotLearned && hotShotRemaining <= remainingGcd + gcd / 2f;

    /// <summary> 「工具技都在冷卻」裡的空氣錨：76 級前看熱彈（同一個冷卻），不然熱彈快轉好時照樣開超荷。 </summary>
    internal static bool AnchorOnCooldown(bool airAnchorLearned, float airAnchorRemaining, bool hotShotLearned,
        float hotShotRemaining) =>
        airAnchorLearned ? airAnchorRemaining >= 9f : !hotShotLearned || hotShotRemaining >= 9f;

    /// <summary>
    ///     整場還沒放過槍管加熱時的砲塔：電能到門檻（或滿 100）就叫。
    ///     依槍管加熱次數排的分支全都要求放過至少一次，槍管加熱關掉或被擋下時會整場不叫、電能溢出。
    /// </summary>
    internal static bool QueenBeforeFirstStabilizer(int stabilizerUsed, int battery, int threshold) =>
        stabilizerUsed == 0 && (battery >= threshold || battery >= 100);

    /// <summary>
    ///     範圍過熱中的 GCD 用自動連弩（否則用熱衝擊）：自動連弩已學會、有目標，而且 92 級前一律用、之後敵人達門檻才用。
    ///     35～51 級過熱只有高熱衝擊波，回傳還沒學的自動連弩＝這 10 秒範圍不出招。
    /// </summary>
    internal static bool AoeOverheatUsesAutoCrossbow(bool autoCrossbowLearned, bool hasTarget, bool checkmateLearned,
        int enemies, int threshold) =>
        autoCrossbowLearned && hasTarget && (!checkmateLearned || enemies >= threshold);

    /// <summary>
    ///     鑽頭保留給野火窗：野火冷卻剩 (10, 20) 秒時不放鑽頭。
    ///     <paramref name="lookahead" />＝要判斷的時刻離現在幾秒（整備看下一個 GCD）；
    ///     <paramref name="slack" />＝兩端再各放寬幾秒，吸收 GCD 提早或晚送的時間差。
    ///     野火沒學會時冷卻讀到 0，恆不保留。
    /// </summary>
    internal static bool DrillHeldForWildfire(float wildfireRemaining, float lookahead = 0f, float slack = 0f)
    {
        float wf = wildfireRemaining - lookahead;
        return wf > 10f - slack && wf < 20f + slack;
    }

    /// <summary>
    ///     下一個 GCD 該是熱衝擊（高熱衝擊波／烈焰彈）：量表在過熱且熱衝擊可用；或身上的過熱狀態還在（還有層數）且已學會。
    ///     後者是為了遊戲在過熱中途偶爾回報熱衝擊「目前狀態無法使用」的那一瞬間：寧可等它恢復，
    ///     也不要掉到工具技或連擊上把一層過熱吃掉。過熱狀態消失（層數用完或時間到）就不再等。
    /// </summary>
    internal static bool OverheatGcdDue(bool gaugeOverheated, bool heatBlastReady, bool heatBlastLearned, bool overheatedStatus) =>
        gaugeOverheated && heatBlastReady || heatBlastLearned && overheatedStatus;

    /// <summary>
    ///     浮游砲塔為野火讓路：野火已學會、冷卻剩不到一個 GCD，而且野火自己的設定閘門（啟用、首領限定、目標血量）會放行。
    ///     閘門不放行時野火根本不會放，讓路＝砲塔無限期卡住、電能溢出。
    ///     <paramref name="wildfireAllowed" /> 只在前兩項成立時才呼叫。
    /// </summary>
    internal static bool QueenHeldForWildfire(bool wildfireLearned, float wildfireRemaining, float gcd,
        System.Func<bool> wildfireAllowed) =>
        wildfireLearned && wildfireRemaining <= gcd && wildfireAllowed();

    /// <summary>
    ///     層數技快溢出：已滿層，或差一層且下一層 <paramref name="gcd" /> 秒內回來。
    ///     虹吸彈／跳彈射擊平時只在工具技後 2 秒內放，低等級工具技少時層數會長時間停在上限。
    ///     <paramref name="maxCharges" /> ≤ 0（讀不到上限）＝不算快溢出。
    /// </summary>
    internal static bool ChargeNearCap(uint charges, int maxCharges, float nextChargeIn, float gcd) =>
        maxCharges > 0 && (charges >= maxCharges || charges + 1 >= maxCharges && nextChargeIn <= gcd);

    /// <summary>
    ///     熱度已滿：野火還要超過 <see cref="HyperchargeRecast" /> 秒才轉好時不再等野火對齊，先開超荷（再打一個 GCD 熱度就溢出）。
    ///     野火轉好時超荷也已轉好；剩不到 10 秒照舊等，免得野火窗開不了超荷。同上游 <c>ShouldUseHyperchargeST</c> 的 <c>Heat is 100</c> 條。
    /// </summary>
    internal static bool HyperchargeAtHeatCap(int heat, bool wildfireLearned, float wildfireRemaining) =>
        heat >= 100 && wildfireLearned && wildfireRemaining > HyperchargeRecast;

    internal const float HyperchargeRecast = 10f;

    /// <summary>
    ///     爆發前閘門要不要等治療劑：身上有、冷卻群組讀得到、正在冷卻且剩餘 &gt; 0 才等。
    ///     沒帶或讀不到（群組 &lt; 0、細節為 null、剩餘不是正數）＝不等：讀錯時寧可少等，不要每次白等滿。
    /// </summary>
    internal static bool PotionWaits(bool hasPotion, bool detailRead, bool active, float total, float elapsed) =>
        hasPotion && detailRead && active && total - elapsed > 0f;

    /// <summary>
    ///     首領血量窗「保留」時要扣住的技能（設定 <c>MCH_DD180_Hold</c> 的索引）。
    ///     新項目只能加在尾端：設定檔存的是依索引排列的布林陣列。
    /// </summary>
    internal enum HoldSlot
    {
        Wildfire = 0,
        Hypercharge = 1,
        Reassemble = 2,
        Drill = 3,
        HotShotAirAnchor = 4,
        ChainsawExcavator = 5,
        GaussRicochet = 6,
        Queen = 7,
        BarrelStabilizer = 8,
    }

    internal const int HoldSlotCount = 9;

    /// <summary>
    ///     各項從首領血量多少 % 起保留（依 HoldSlot 順序）：野火最早；超荷、整備、砲塔、槍管加熱要在 15% 時存滿量表與層數；
    ///     熱彈、鑽頭、虹吸彈／跳彈射擊冷卻短，太早扣只是白白少打。
    /// </summary>
    internal static readonly int[] HoldStartDefaults = [40, 30, 30, 18, 22, 18, 18, 30, 30];

    /// <summary> 某一項此刻要不要扣：有勾、而且目標血量已到這一項的起始門檻。 </summary>
    internal static bool SlotActive(bool option, float hpPercent, int startPercent) =>
        option && hpPercent <= startPercent;

    /// <summary> 保留窗的上緣＝有勾的項目裡最高的起始門檻；全沒勾＝0（沒有保留窗）。 </summary>
    internal static int HoldWindowStart(System.ReadOnlySpan<bool> options, System.ReadOnlySpan<int> starts)
    {
        int max = 0;
        for (int i = 0; i < HoldSlotCount; i++)
        {
            bool on = i < options.Length && options[i];
            int start = i < starts.Length ? starts[i] : 0;
            if (on && start > max)
                max = start;
        }

        return max;
    }

    private static BurstProfile? _profile;

    /// <summary>
    ///     機工的保留槽（SlotId＝<see cref="HoldSlot" />，只能追加）。各槽的起始門檻是機工自帶的延伸資料（<see cref="HoldStartDefaults" />）；
    ///     虹吸彈／跳彈射擊「過熱中照放」是機工自己的放行條件，不在規則裡。
    ///     鑽頭最大 1 格（94 級前）時 KeepLastCharge＝整格扣住；掘地飛輪預備 30 秒，剩 10 秒起放給一般循環，不扣到過期。
    /// </summary>
    internal static BurstProfile Profile => _profile ??= BuildProfile();

    private static BurstProfile BuildProfile() => new(31,
    [
        new(0, BurstCategory.BurstOgcd, [2878], HoldRule.Always, true),
        new(1, BurstCategory.SelfBuff, [17209], HoldRule.UnlessExpiring, true, ExpireStatus: 3864),
        new(2, BurstCategory.ChargeSkill, [2876], HoldRule.KeepLastCharge, true),
        new(3, BurstCategory.BurstGcd, [16498], HoldRule.KeepLastCharge, true),
        new(4, BurstCategory.BurstGcd, [2872, 16500], HoldRule.Always, true),
        new(5, BurstCategory.BurstGcd, [25788, 36981], HoldRule.UnlessExpiring, true, ExpireStatus: 3865, ExpireLeadSeconds: 10f),
        new(6, BurstCategory.ChargeSkill, [2874, 2890, 36979, 36980], HoldRule.SpendAtCap, true),
        new(7, BurstCategory.Summon, [2864, 16501], HoldRule.Always, true),
        new(8, BurstCategory.SelfBuff, [7414], HoldRule.Always, true),
    ]);

    internal static BossHpPhase PhaseOf(BurstMode mode) => mode switch
    {
        BurstMode.Hold => BossHpPhase.Hold,
        BurstMode.Burst => BossHpPhase.Burst,
        _ => BossHpPhase.None,
    };

    /// <summary>
    ///     核心的結論換成機工沿用的血量窗狀態。求值目標是表列首領＝與舊判斷逐格相同（含一般階段也帶首領血量）；
    ///     換到別的目標＝保留、帶首領血量；手動與深宮獎勵怪＝不看各項起始門檻、不帶血量（爆發前閘門不動作）。
    /// </summary>
    internal static BossHpState StateOf(in BurstContext c)
    {
        if (c.Source is BurstSource.Manual or BurstSource.DeepDungeonBonus)
            return new BossHpState(PhaseOf(c.Mode), 0f, IgnoreSlotStart: true);
        if (c.OnRowBoss)
            return new BossHpState(PhaseOf(c.Mode), c.TargetHp, OnBoss: true);
        return c.Mode == BurstMode.Auto ? default : new BossHpState(PhaseOf(c.Mode), c.TargetHp);
    }

    /// <summary> 某槽此刻要不要扣：保留階段、有勾、到了該槽起始門檻（手動不看門檻），而且保留規則說要扣。 </summary>
    internal static bool SlotHeld(BossHpState win, HoldSlot slot, bool option, int start, in HoldFacts facts) =>
        win.Phase == BossHpPhase.Hold &&
        (win.IgnoreSlotStart ? option : SlotActive(option, win.HpPercent, start)) &&
        BurstRules.Holds(Profile.Slots[(int)slot], facts);

    internal static bool Holds(BossHpPhase phase, bool holdOption) =>
        phase == BossHpPhase.Hold && holdOption;

    /// <summary> 槍管加熱給的「超荷預備」有時效，扣著＝白白過期，所以身上有就照放。 </summary>
    internal static bool HyperchargeHeld(BossHpPhase phase, bool holdOption, bool hyperchargedBuff) =>
        Holds(phase, holdOption) && !hyperchargedBuff;

    /// <summary> 整備只扣住最後一層：多出來的層數扣著也只是停止充能。 </summary>
    internal static bool ReassembleHeld(BossHpPhase phase, bool holdOption, uint charges) =>
        Holds(phase, holdOption) && charges <= 1;

    /// <summary> 過熱中照放：熱衝擊每發縮短冷卻，扣著會讓縮短的時間溢出。 </summary>
    internal static bool GaussHeld(BossHpPhase phase, bool holdOption, bool overheated) =>
        Holds(phase, holdOption) && !overheated;

    /// <summary>
    ///     既有閘門（目標血量門檻、只對首領、電能快滿、鑽頭讓野火等）在爆發窗一律放行；其他階段照閘門原本的答案。
    /// </summary>
    internal static bool GateOpen(BossHpPhase phase, bool legacyGateAllows) =>
        phase == BossHpPhase.Burst || legacyGateAllows;

    /// <summary> 爆發時不留「手動用」的層數。 </summary>
    internal static int ChargePool(BossHpPhase phase, int configuredPool) =>
        phase == BossHpPhase.Burst ? 0 : configuredPool;

    /// <summary>
    ///     爆發中什麼時候開超荷。<paramref name="order" />：0＝熱量夠就先開（配野火、熱衝擊最早打出去）；
    ///     1＝鑽頭可用時先打鑽頭（配整備），鑽頭進冷卻後才開。
    /// </summary>
    internal static bool BurstHyperchargeNow(int order, bool drillLearned, bool drillReady) =>
        order != 1 || !(drillLearned && drillReady);

    /// <summary>
    ///     爆發中這個織入空檔該開超荷。不看野火冷卻：一般循環「野火剩 0～40 秒不開超荷」在爆發窗會讓超荷整段不放。
    /// </summary>
    internal static bool BurstHyperchargeDue(BossHpPhase phase, int order, bool heatOk, bool hyperchargeReady,
        bool drillLearned, bool drillReady) =>
        phase == BossHpPhase.Burst && heatOk && hyperchargeReady && BurstHyperchargeNow(order, drillLearned, drillReady);

    /// <summary> 野火的時機：一般＝剛開超荷；爆發中另外允許過熱中補上，或超荷就要開時先放（野火排在超荷前）。 </summary>
    internal static bool WildfireTiming(BossHpPhase phase, bool justUsedHypercharge, bool overheated, bool hyperchargeDue) =>
        justUsedHypercharge || phase == BossHpPhase.Burst && (overheated || hyperchargeDue);

    /// <summary>
    ///     爆發中不主動超檔：砲塔運轉時間結束時會自動執行超負荷，提早超檔＝丟掉剩下的齊射。
    ///     例外：會打死自己的那發黃道隕石即將判定時照放，免得超負荷來不及打出。其他階段照使用者的超檔設定。
    /// </summary>
    internal static bool QueenOverdriveDeferred(BossHpPhase phase, bool optionOn, bool lethalMeteorImminent) =>
        phase == BossHpPhase.Burst && optionOn && !lethalMeteorImminent;

    /// <summary>
    ///     爆發中浮游砲塔電能夠就叫；但超荷或整備（配鑽頭）此刻要用織入空檔時讓它們先，砲塔改織在高熱衝擊波之間。
    /// </summary>
    internal static bool BurstQueenNow(bool queenReady, bool robotActive, int battery, bool higherPriorityDue) =>
        queenReady && !robotActive && battery >= 50 && !higherPriorityDue;
}
