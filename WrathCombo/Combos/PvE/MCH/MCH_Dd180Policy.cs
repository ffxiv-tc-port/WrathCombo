// 本檔只放純函式、不參考遊戲與 Dalamud（離線探針直接 Compile Include 這一份）。
namespace WrathCombo.Combos.PvE;

/// <summary> 180 層首領戰中內丹該怎麼處理。Free＝不介入，照各循環原本的血量門檻。 </summary>
internal enum Dd180SecondWind : byte
{
    Free,
    Hold,
    Emergency,
    BeforeMeteor,
    AfterMeteor,
}

/// <summary> 推過爆發門檻的步驟。Idle＝不介入；Pushed＝鑽頭已送出、傷害還沒結算，循環先照爆發階段走。 </summary>
internal enum Dd180PushStep : byte
{
    Idle,
    Filler,
    Wait,
    Reassemble,
    Drill,
    Pushed,
}

internal enum Dd180PushEvent : byte
{
    None,
    WaitStarted,
    PushOnCast,
    PushTimeout,
    PushHurry,
    CrossedWhileWaiting,
}

/// <summary> 數過幾發黃道隕石讀完。換首領或血量回到門檻以上（換一場）就歸零；只存 EntityId。 </summary>
internal struct Dd180MeteorWatch
{
    internal uint BossId;
    internal bool Casting;
    internal int Landed;

    internal void Step(uint bossId, float bossHpPercent, int burstAt, bool castingMeteor)
    {
        if (bossId != BossId || bossHpPercent > burstAt)
            this = new Dd180MeteorWatch { BossId = bossId };
        if (Casting && !castingMeteor)
            Landed++;
        Casting = castingMeteor;
    }
}

/// <summary>
///     閘門放行後怎麼推過爆發門檻：先用不會誤推的連擊壓低，再等首領剛開始讀別的招，用整備＋鑽頭跨過去。
///     等到 <see cref="Dd180Policy.PushMaxWaitMs" /> 還沒有讀條、或受傷加重快不夠用就照推；缺整備或鑽頭時整段不介入。
/// </summary>
internal struct Dd180Push
{
    internal long WaitMs;
    internal long CommitMs;
    internal bool Waiting;
    internal bool Committed;
    internal bool Done;

    internal Dd180PushStep Step(bool enabled, float bossHp, int burstAt, in Dd180PushFacts f, long nowMs, out Dd180PushEvent ev)
    {
        ev = Dd180PushEvent.None;
        if (!enabled || bossHp <= 0f)
        {
            this = default;
            return Dd180PushStep.Idle;
        }

        if (bossHp <= burstAt)
        {
            if (Waiting && !Committed)
                ev = Dd180PushEvent.CrossedWhileWaiting;
            this = new Dd180Push { Done = true };
            return Dd180PushStep.Idle;
        }

        if (Done)
            return Dd180PushStep.Idle;

        if (Committed)
        {
            if (nowMs - CommitMs > Dd180Policy.PushSettleMs)
            {
                Done = true;
                return Dd180PushStep.Idle;
            }

            return f.DrillSent ? Dd180PushStep.Pushed : f.Reassembled ? Dd180PushStep.Drill : Dd180PushStep.Reassemble;
        }

        if (!f.DrillReady || !f.Reassembled && !f.ReassembleReady)
        {
            Done = true;
            return Dd180PushStep.Idle;
        }

        // 鑽頭一發推不過去，或下一發連擊最壞也推不過去：繼續壓血。
        if (f.FillerSafe || bossHp > burstAt + Dd180Policy.PushReachPercent)
            return Dd180PushStep.Filler;

        if (!Waiting)
        {
            Waiting = true;
            WaitMs = nowMs;
            ev = Dd180PushEvent.WaitStarted;
        }

        bool timeout = nowMs - WaitMs >= Dd180Policy.PushMaxWaitMs;
        if (!f.GcdReady || !f.FreshCast && !timeout && !f.Hurry)
            return Dd180PushStep.Wait;

        Committed = true;
        CommitMs = nowMs;
        ev = f.FreshCast ? Dd180PushEvent.PushOnCast : f.Hurry ? Dd180PushEvent.PushHurry : Dd180PushEvent.PushTimeout;
        return f.Reassembled ? Dd180PushStep.Drill : Dd180PushStep.Reassemble;
    }
}

/// <param name="DrillReady"> 下一個能推的 GCD 之前會轉好（不必現在就好）；ReassembleReady 同。 </param>
/// <param name="GcdReady"> 此刻 GCD、整備、鑽頭都真的能按。 </param>
/// <param name="Hurry"> 受傷加重只夠罩住爆發了，不等讀條。 </param>
internal readonly record struct Dd180PushFacts(bool DrillReady, bool ReassembleReady, bool Reassembled, bool DrillSent,
    bool FillerSafe, bool FreshCast, bool GcdReady, bool Hurry = false);

/// <summary> 閘門等的五樣東西的剩餘冷卻（秒）；沒學會、沒帶、讀不到＝0。 </summary>
internal readonly record struct Dd180GateCooldowns(float Wildfire, float Reassemble, float Drill, float SecondWind, float Potion);

[System.Flags]
internal enum Dd180Missing : byte
{
    None = 0,
    Wildfire = 1,
    Reassemble = 2,
    Drill = 4,
    SecondWind = 8,
    Potion = 16,
}

/// <summary> 死者宮殿 180 層首領：內丹、策動、推過爆發門檻的時機。數值取自同步 60 級的錄影。 </summary>
internal static class Dd180Policy
{
    /// <summary> 隕石固定扣八成最大 HP；加 2% 餘裕。 </summary>
    internal const float MeteorPercent = 80f, SurvivePercent = MeteorPercent + 2f;

    /// <summary> 沒有強化防禦時首領一下普攻約 27% 最大 HP：低於這裡下一下就可能會死。BMR 的低血自保預設同值。 </summary>
    internal const float EmergencyPercent = 30f;

    /// <summary> 生者秘藥的持續回復：每 3 秒一跳，錄影最小一跳 9.8% 最大 HP。 </summary>
    internal const ushort SustainingRegen = 648;
    internal const float RegenTickPercent = 9.8f, RegenTickSeconds = 3f;

    /// <summary> 食物效果（進食）。 </summary>
    internal const ushort WellFed = 48;

    /// <summary> 第一發前最晚在讀條剩這麼久時才決定要不要先放內丹（之後至少還有一個織入空檔）。 </summary>
    internal const float BeforeMeteorLeadSeconds = 3.2f;

    /// <summary> 策動持續 15 秒：第一發讀條剩 3.5 秒內放，就罩得住兩發之間與第二發之後的普攻。 </summary>
    internal const float TacticianLeadSeconds = 3.5f;

    internal const long PushMaxWaitMs = 15_000, PushSettleMs = 4_000;

    /// <summary> 整備＋鑽頭一發至少打掉首領 1.6% 血量（沒有受傷加重時）。 </summary>
    internal const float PushReachPercent = 1.5f;

    /// <summary> 整備加鑽頭從按下到結算約 2 秒；讀條至少要剩這麼多才算「剛開始」。 </summary>
    internal const float FreshCastSeconds = 1.6f;

    /// <summary> 放行後必定還有一發壓血時，鑽頭最快也要再過這麼久才用得到（GCD 約 2.4 秒，留餘裕）。 </summary>
    internal const float FillerLeadSeconds = 2.2f;

    /// <summary> 從按整備起算：野火最快 1.2 秒後放得出來；內丹與治療劑最快在過線後約 7 秒（第一發打到後）才用，合計取 8.5 秒。 </summary>
    internal const float WildfireLeadSeconds = 1.2f, HealLeadSeconds = 8.5f;

    /// <summary> 過線後到第三發隕石扣血前約 27 秒；按整備到過線約 2 秒。受傷加重要罩住這一整段。 </summary>
    internal const float BurstSeconds = 27f, PushLandSeconds = 2f, PushNeedSeconds = BurstSeconds + PushLandSeconds;

    /// <summary> 閘門階段另加兩發壓血 5 秒、等首領讀條 6 秒（讀條間隔多為 5～13 秒；不夠時推線階段會自己提早推）。 </summary>
    internal const float GateNeedSeconds = PushNeedSeconds + 5f + 6f;

    /// <summary> 放行當下還缺什麼：比的是「最快用到的時候」好了沒，不是現在。 </summary>
    internal static Dd180Missing MissingAtUse(in Dd180GateCooldowns cd, bool fillerAhead)
    {
        float lead = fillerAhead ? FillerLeadSeconds : 0f;
        return (cd.Wildfire > lead + WildfireLeadSeconds ? Dd180Missing.Wildfire : 0) |
               (cd.Reassemble > lead ? Dd180Missing.Reassemble : 0) |
               (cd.Drill > lead ? Dd180Missing.Drill : 0) |
               (cd.SecondWind > lead + HealLeadSeconds ? Dd180Missing.SecondWind : 0) |
               (cd.Potion > lead + HealLeadSeconds ? Dd180Missing.Potion : 0);
    }

    /// <summary>
    ///     受傷加重再等就罩不住整段爆發。沒有加重（0）＝不催；剩得太少、爆發本來就用不到幾秒時也不催，照舊等資源。
    /// </summary>
    internal static bool VulnerabilityHurry(float remaining, float needSeconds) =>
        remaining > needSeconds - BurstSeconds && remaining <= needSeconds;

    private const float SplitPercent = 0.208f, SlugPercent = 0.323f, CleanPercent = 0.312f;
    private const float StrengthBuff = 1.3f, CritFactor = 1.42f, AutoAttackPercent = 0.15f;

    internal static bool IsNormalCast(uint castActionId) => castActionId is 7162 or 7163 or 7165;

    internal static bool FreshCast(uint castActionId, float castRemaining) =>
        IsNormalCast(castActionId) && castRemaining >= FreshCastSeconds;

    /// <summary> 判定時自己至少還有多少 % HP；只算生者秘藥一定會跳到的次數，別的持續回復當作沒有（寧可早放）。 </summary>
    internal static float ProjectedHp(float playerHpPercent, float secondsToHit, float regenRemaining) =>
        System.Math.Min(100f, playerHpPercent +
            RegenTickPercent * (int)(System.Math.Max(0f, System.Math.Min(secondsToHit, regenRemaining)) / RegenTickSeconds));

    /// <param name="meteorRemaining"> 隕石讀條剩餘秒數；沒在讀＝負數。 </param>
    internal static Dd180SecondWind SecondWind(float bossHp, int holdFrom, int burstAt, float playerHpPercent, int meteorsLanded,
        float meteorRemaining, float regenRemaining)
    {
        if (bossHp <= 0f || bossHp > System.Math.Max(holdFrom, burstAt))
            return Dd180SecondWind.Free;
        bool burst = bossHp <= burstAt;
        // 讀條結束到扣血有約 1 秒：扣血前 HP 必在八成以上（否則活不下來），所以用「低於八成」認出已經打到。
        if (burst && meteorsLanded > 0 && playerHpPercent < MeteorPercent)
            return Dd180SecondWind.AfterMeteor;
        if (playerHpPercent <= EmergencyPercent)
            return Dd180SecondWind.Emergency;
        if (burst && meteorsLanded == 0 && meteorRemaining is >= 0f and <= BeforeMeteorLeadSeconds &&
            ProjectedHp(playerHpPercent, meteorRemaining, regenRemaining) < SurvivePercent)
            return Dd180SecondWind.BeforeMeteor;
        return Dd180SecondWind.Hold;
    }

    /// <summary>
    ///     第一發扣血後才解除食物（更早解除，第一發打完剩的血反而少）；內丹放掉之後才輪到，下一發已經在讀就不再等內丹。
    /// </summary>
    internal static bool FoodOffDue(int meteorsLanded, float playerHpPercent, bool secondWindReady, float meteorRemaining) =>
        meteorsLanded > 0 && playerHpPercent is > 0f and < MeteorPercent && (!secondWindReady || meteorRemaining >= 0f);

    /// <summary>
    ///     策動減的是兩發之間的普攻（隕石本身減不了）。錄影裡第一發打到後 0.8～2.2 秒就有一下普攻，打到後的第一個空檔又要留給內丹，
    ///     所以提早到第一發讀條尾段；來不及就排在內丹之後。
    /// </summary>
    internal static bool TacticianDue(int meteorsLanded, float meteorRemaining) =>
        meteorsLanded > 0 || meteorRemaining is >= 0f and <= TacticianLeadSeconds;

    /// <summary> 下一發連擊（<paramref name="comboStep" />：0 分裂彈、1 獨頭彈、2 狙擊彈）就算暴擊、再加一下自己的普攻，也不會推過門檻。 </summary>
    internal static bool FillerSafe(float bossHp, int burstAt, int comboStep, int vulnerabilityStacks)
    {
        float basePercent = comboStep switch { 0 => SplitPercent, 1 => SlugPercent, _ => CleanPercent };
        float worst = basePercent * StrengthBuff * (1f + 0.1f * vulnerabilityStacks) * CritFactor + AutoAttackPercent;
        return bossHp - worst > burstAt;
    }
}
