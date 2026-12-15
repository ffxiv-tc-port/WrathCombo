// 本檔只放純函式與純資料、不參考遊戲與 Dalamud（離線探針直接 Compile Include 這一份與 BossHpWindow.cs）。
// 契約：不保存遊戲物件，只存 EntityId 與數值；時間一律由呼叫端給毫秒（Environment.TickCount64），不用哨兵相減。
using System;

namespace WrathCombo.Data;

/// <summary> Auto＝現行循環一字不改；Hold＝一般循環照打、扣住爆發資源；Burst＝把扣住的打出去並放行指定的舊閘門。 </summary>
internal enum BurstMode : byte
{
    Auto,
    Hold,
    Burst,
}

/// <summary> 模式從哪裡來。Ipc／BmrHint 保留給之後的來源，目前不會出現。 </summary>
internal enum BurstSource : byte
{
    None,
    Manual,
    Ipc,
    HpWindowTable,
    BmrHint,
    DeepDungeonBonus,
}

/// <summary>
///     一次求值的結論。<see cref="TargetEntityId" />／<see cref="TargetHp" />：表來源＝表列首領（求值目標是雜兵時也是首領），
///     手動與深宮獎勵怪來源＝求值目標。<see cref="OnRowBoss" />＝求值目標就是表列首領本身；爆發只對它，換到別的目標只會是保留。
///     Mode＝Auto 但 <see cref="OnRowBoss" /> 為真時 <see cref="TargetHp" /> 仍是首領血量（職業的爆發前閘門要用）。
/// </summary>
internal readonly record struct BurstContext(
    BurstMode Mode,
    BurstSource Source,
    uint TargetEntityId,
    float TargetHp,
    long SinceMs,
    uint RowKey,
    bool OnRowBoss);

/// <summary> 手動指令的暫態請求，不存檔。Mode＝Auto＝沒有請求。 </summary>
internal readonly record struct ManualBurst(BurstMode Mode, long SetAtMs, long ExpiresAtMs, bool SawCombat)
{
    internal bool Active => Mode != BurstMode.Auto;
}

internal enum ManualEnd : byte
{
    None,
    Expired,
    CombatEnded,
}

/// <summary> 每幀快照裡表列首領的狀態（BossId＝0：玩家沒在戰鬥或場上沒有在戰的表列首領）。 </summary>
internal readonly record struct TableView(uint BossId, float BossHp, uint RowKey, bool HoldCapped, long SinceMs);

/// <summary>
///     一次求值的輸入。TargetListed＝求值目標的 BaseId 在表上；TableOn＝目前職業接這一列且總開關開著；
///     DeepDungeonBonus＝<see cref="BurstArbiter.IsDeepDungeonBonus" /> 的結果（選項、在深宮、求值目標是獎勵怪）。
/// </summary>
internal readonly record struct BurstInputs(
    bool Enabled,
    ManualBurst Manual,
    uint TargetId,
    float TargetHp,
    bool TargetListed,
    uint TargetRowKey,
    bool TableOn,
    int HoldFrom,
    int BurstAt,
    TableView Table,
    bool DeepDungeonBonus = false);

internal static class BurstArbiter
{
    internal const int DefaultManualHoldSeconds = 120;
    internal const int DefaultManualBurstSeconds = 20;
    internal const int HoldCapSeconds = 300;
    internal const long HoldCapMs = HoldCapSeconds * 1000L;

    /// <summary> 深宮獎勵怪（BNpcName 列號）：不主動攻擊、一被攻擊就死。皮古邁歐＝死者宮殿，木精＝天之御柱。 </summary>
    internal const uint PygmaioiNameId = 5041;
    internal const uint KorriganNameId = 7610;

    internal static bool IsDeepDungeonBonus(bool optionOn, bool inDeepDungeon, uint nameId) =>
        optionOn && inDeepDungeon && nameId is PygmaioiNameId or KorriganNameId;

    internal static BurstMode ModeOf(BossHpPhase phase) => phase switch
    {
        BossHpPhase.Hold => BurstMode.Hold,
        BossHpPhase.Burst => BurstMode.Burst,
        _ => BurstMode.Auto,
    };

    /// <summary>
    ///     仲裁：深宮獎勵怪＝保留（最優先，不看總開關、手動與表）；總開關關＝Auto；手動＞內建首領血量表＞Auto。
    ///     表：求值目標是表列首領＝照它的血量分類（與機工舊 StBossPhase 逐格相同）；
    ///     不是＝場上有在戰的表列首領且它在保留或爆發窗時一律保留（換目標也不把資源灑在雜兵上）。
    ///     保留上限到了只取消保留，爆發照常。
    /// </summary>
    internal static BurstContext Resolve(in BurstInputs x)
    {
        if (x.DeepDungeonBonus)
            return new BurstContext(BurstMode.Hold, BurstSource.DeepDungeonBonus, x.TargetId, x.TargetHp, 0, 0, false);

        if (!x.Enabled)
            return default;

        if (x.Manual.Active)
            return new BurstContext(x.Manual.Mode, BurstSource.Manual, x.TargetId, x.TargetHp, x.Manual.SetAtMs, 0, false);

        if (!x.TableOn)
            return default;

        if (x.TargetListed)
        {
            bool sameBoss = x.TargetId != 0 && x.TargetId == x.Table.BossId;
            var phase = BossHpWindow.Classify(true, x.TargetHp, x.HoldFrom, x.BurstAt);
            if (phase == BossHpPhase.Hold && sameBoss && x.Table.HoldCapped)
                phase = BossHpPhase.None;
            return new BurstContext(ModeOf(phase), phase == BossHpPhase.None ? BurstSource.None : BurstSource.HpWindowTable,
                x.TargetId, x.TargetHp, sameBoss ? x.Table.SinceMs : 0, x.TargetRowKey, true);
        }

        if (x.Table.BossId == 0)
            return default;

        var bossPhase = BossHpWindow.Classify(true, x.Table.BossHp, x.HoldFrom, x.BurstAt);
        if (bossPhase == BossHpPhase.None || bossPhase == BossHpPhase.Hold && x.Table.HoldCapped)
            return default;

        return new BurstContext(BurstMode.Hold, BurstSource.HpWindowTable, x.Table.BossId, x.Table.BossHp, x.Table.SinceMs,
            x.Table.RowKey, false);
    }

    /// <summary> 新的手動請求；秒數夾在 1～<see cref="HoldCapSeconds" />，沒給用預設（保留 120、爆發 20）。Auto＝取消。 </summary>
    internal static ManualBurst NewManual(BurstMode mode, int? seconds, bool inCombat, long now)
    {
        if (mode == BurstMode.Auto)
            return default;
        int sec = seconds ?? (mode == BurstMode.Hold ? DefaultManualHoldSeconds : DefaultManualBurstSeconds);
        sec = Math.Clamp(sec, 1, HoldCapSeconds);
        return new ManualBurst(mode, now, now + sec * 1000L, inCombat);
    }

    /// <summary> 每幀推進手動請求：到期、或在戰鬥中下過之後戰鬥結束＝清除。戰鬥外下的指令等開打之後才看戰鬥結束。 </summary>
    internal static ManualEnd StepManual(ref ManualBurst m, bool inCombat, long now)
    {
        if (!m.Active)
            return ManualEnd.None;

        if (inCombat)
        {
            if (!m.SawCombat)
                m = m with { SawCombat = true };
        }
        else if (m.SawCombat)
        {
            m = default;
            return ManualEnd.CombatEnded;
        }

        if (now < m.ExpiresAtMs)
            return ManualEnd.None;
        m = default;
        return ManualEnd.Expired;
    }
}

internal enum TableEvent : byte
{
    None,
    Changed,
    Capped,
}

/// <summary> 一段爆發窗的摘要（不含首領倒了沒：那要查遊戲物件，由框架層補）。 </summary>
internal readonly record struct BurstSummary(uint BossId, long DurationMs, float StartHp, float EndHp, bool PlayerDied);

/// <summary>
///     表列首領一段戰鬥的狀態機，每幀推進一次。生效階段＝血量分類，但保留連續超過上限就取消保留，
///     直到血量回到保留起點以上（含滅團重置）或換首領／首領離場才重新武裝。
/// </summary>
internal struct TableEpisode
{
    internal uint BossId;
    internal uint RowKey;
    internal BossHpPhase Phase;
    internal BossHpPhase PrevPhase;
    internal bool HoldCapped;
    internal long HoldStartMs;
    internal long PhaseSinceMs;
    internal float LastHp;
    internal long BurstStartMs;
    internal float BurstStartHp;
    internal bool PlayerDiedInBurst;
    internal BurstSummary LastBurst;
    internal bool BurstEnded;

    internal readonly TableView View => new(BossId, LastHp, RowKey, HoldCapped, PhaseSinceMs);

    /// <param name="bossId"> 0＝這一幀沒有在戰的表列首領。 </param>
    internal TableEvent Step(uint bossId, uint rowKey, float hp, int holdFrom, int burstAt, bool playerDead, long now, long capMs)
    {
        PrevPhase = Phase;
        BurstEnded = false;
        uint prevBoss = BossId;
        if (bossId != BossId)
        {
            HoldCapped = false;
            BossId = bossId;
        }

        RowKey = bossId == 0 ? 0 : rowKey;
        var raw = bossId == 0 ? BossHpPhase.None : BossHpWindow.Classify(true, hp, holdFrom, burstAt);
        if (raw == BossHpPhase.None)
            HoldCapped = false;

        var ev = TableEvent.None;
        if (raw == BossHpPhase.Hold && !HoldCapped)
        {
            if (Phase != BossHpPhase.Hold)
                HoldStartMs = now;
            else if (now - HoldStartMs > capMs)
            {
                HoldCapped = true;
                ev = TableEvent.Capped;
            }
        }

        var eff = raw == BossHpPhase.Hold && HoldCapped ? BossHpPhase.None : raw;
        if (Phase == BossHpPhase.Burst && playerDead)
            PlayerDiedInBurst = true;

        if (eff != Phase)
        {
            if (Phase == BossHpPhase.Burst)
            {
                LastBurst = new BurstSummary(prevBoss, now - BurstStartMs, BurstStartHp, LastHp, PlayerDiedInBurst || playerDead);
                BurstEnded = true;
            }

            if (eff == BossHpPhase.Burst)
            {
                BurstStartMs = now;
                BurstStartHp = hp;
                PlayerDiedInBurst = playerDead;
            }

            Phase = eff;
            PhaseSinceMs = now;
            if (ev == TableEvent.None)
                ev = TableEvent.Changed;
        }

        if (bossId != 0 && hp > 0f)
            LastHp = hp;
        else if (bossId == 0)
            LastHp = 0f;
        return ev;
    }
}

// ───── 各職業接入契約（BurstProfile） ─────

internal enum BurstCategory : byte
{
    RaidBuff,
    SelfBuff,
    BurstGcd,
    BurstOgcd,
    GaugeSpender,
    ChargeSkill,
    Summon,
}

/// <summary>
///     保留規則，可疊（一列兩條規則＝OR 起來的放行條件）。Always＝整段扣住；
///     KeepLastCharge＝只扣最後一格（最大 1 格時＝整格扣住，除非另加 FreeWhenSingleCharge）；
///     UnlessExpiring＝指定狀態快到期就放；SpendAtCap＝滿格／滿量表時放掉會溢出的那一份；AllowOvercap 只是標記（刻意讓它溢出）。
/// </summary>
[Flags]
internal enum HoldRule : byte
{
    None = 0,
    Always = 1,
    KeepLastCharge = 2,
    UnlessExpiring = 4,
    SpendAtCap = 8,
    AllowOvercap = 16,
    FreeWhenSingleCharge = 32,
}

/// <summary> 爆發時職業可放行的舊閘門種類；永不放行的（BossModHold、位移安全、範圍避開、深宮開怪、打斷過濾、補血優先）不在此列。 </summary>
internal enum GateKind : byte
{
    TargetHpCutoff,
    BossOnly,
    ChargePoolForManual,
    AlignmentWait,
}

/// <summary>
///     一列＝一個保留槽。SlotId 只能追加（設定檔是依索引排列的布林陣列，舊使用者的陣列讀不到新槽＝不扣）；
///     要加新槽的職業開新設定鍵，不延長已上架的陣列。等級一律由 LevelChecked 判，不在這裡寫死。
///     <see cref="ExpireLeadSeconds" /> &lt; 0＝狀態在身上就放。<see cref="Tier0Presets" />＝第 0 層遮罩用的子預設名（還沒用到）。
/// </summary>
internal sealed record BurstSlot(
    int SlotId,
    BurstCategory Category,
    uint[] Actions,
    HoldRule Rule,
    bool DefaultOn,
    ushort ExpireStatus = 0,
    float ExpireLeadSeconds = -1f,
    string[]? Tier0Presets = null);

/// <summary> 判斷一個槽要用的遊戲事實；由職業在保留窗內才組（ExpireRemaining ≤ 0＝狀態不在身上）。 </summary>
internal readonly record struct HoldFacts(int Charges, int MaxCharges, float ExpireRemaining, bool AtCap)
{
    internal static HoldFacts ForCharges(uint charges, int maxCharges) =>
        new((int)charges, maxCharges, 0f, maxCharges > 0 && charges >= maxCharges);

    internal static HoldFacts ForStatus(float remaining) => new(0, 0, remaining, false);
}

internal sealed class BurstProfile(uint jobId, BurstSlot[] slots)
{
    internal uint JobId { get; } = jobId;
    internal BurstSlot[] Slots { get; } = slots;
}

internal static class BurstRules
{
    /// <summary> 保留窗內這一槽此刻要不要扣（不看有沒有勾、不看階段；那是呼叫端的事）。 </summary>
    internal static bool Holds(BurstSlot slot, in HoldFacts f)
    {
        var rule = slot.Rule;
        if ((rule & (HoldRule.Always | HoldRule.KeepLastCharge | HoldRule.UnlessExpiring | HoldRule.SpendAtCap)) == 0)
            return false;

        if ((rule & HoldRule.UnlessExpiring) != 0 && f.ExpireRemaining > 0f &&
            (slot.ExpireLeadSeconds < 0f || f.ExpireRemaining <= slot.ExpireLeadSeconds))
            return false;

        if ((rule & HoldRule.SpendAtCap) != 0 && f.AtCap)
            return false;

        if ((rule & HoldRule.KeepLastCharge) != 0)
        {
            if (f.MaxCharges <= 1 && (rule & HoldRule.FreeWhenSingleCharge) != 0)
                return false;
            if (f.Charges > 1)
                return false;
        }

        return true;
    }

    /// <summary> 爆發時放行舊閘門；其他模式照舊閘門原本的答案。 </summary>
    internal static bool GateOpen(in BurstContext ctx, GateKind kind, bool legacyGateAllows) =>
        ctx.Mode == BurstMode.Burst || legacyGateAllows;

    /// <summary> 依索引讀勾選；陣列比槽短＝沒勾（同 UserBoolArray 索引子：尾端追加的槽對舊使用者讀成 false）。 </summary>
    internal static bool SlotOn(ReadOnlySpan<bool> stored, int slotId) =>
        (uint)slotId < (uint)stored.Length && stored[slotId];
}
