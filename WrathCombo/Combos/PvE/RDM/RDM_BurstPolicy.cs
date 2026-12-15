using System;
using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     赤魔道士接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔（連同 Data/BurstArbiter.cs、BossHpWindow.cs）。
///     契約：<see cref="BurstMode.Auto" /> 時每個函式都回傳呼叫端給的舊答案，一般循環一字不改。
/// </summary>
internal static class RdmBurstPolicy
{
    /// <summary> 設定 <c>RDM_Burst_Hold</c> 的索引；只能追加（設定檔是依索引排列的布林陣列）。 </summary>
    internal enum Slot
    {
        Embolden = 0,
        Manafication = 1,
        ManaPool = 2,
    }

    internal const int SlotCount = 3;

    private static BurstProfile? _profile;

    /// <summary>
    ///     鼓勵、魔元化整段扣住；囤魔元＝近戰起手門檻拉到 100（只在快溢出時才開近戰），規則記成 SpendAtCap、溢出由門檻本身處理。
    ///     飛刺、六分反擊、交劍、短兵相接、促進、即刻、顯貴衝擊都是一般循環，不在表上。
    /// </summary>
    internal static BurstProfile Profile => _profile ??= Build();

    private static BurstProfile Build() => new(35,
    [
        new(0, BurstCategory.RaidBuff, [7520], HoldRule.Always, true),
        new(1, BurstCategory.SelfBuff, [7521], HoldRule.Always, true),
        new(2, BurstCategory.GaugeSpender, [7527, 7530], HoldRule.SpendAtCap, true),
    ]);

    private static bool[]? _defaultHold;

    /// <summary> 簡易模式沒有勾選介面：用 profile 的預設勾選。 </summary>
    internal static bool[] DefaultHold => _defaultHold ??= Array.ConvertAll(Profile.Slots, s => s.DefaultOn);

    /// <summary> 一次連段求值要用的爆發結論（每次 Invoke 算一次）。 </summary>
    internal readonly record struct View(BurstMode Mode, bool HoldEmbolden, bool HoldManafication, bool PoolMana)
    {
        internal bool Burst => Mode == BurstMode.Burst;
    }

    internal static View ViewOf(in BurstContext ctx, ReadOnlySpan<bool> stored) =>
        ctx.Mode != BurstMode.Hold
            ? new View(ctx.Mode, false, false, false)
            : new View(ctx.Mode, Held(ctx, stored, Slot.Embolden), Held(ctx, stored, Slot.Manafication), Held(ctx, stored, Slot.ManaPool));

    // 三槽的規則都不看遊戲事實（囤魔元的溢出由門檻 100 處理），所以給空的事實。
    private static bool Held(in BurstContext ctx, ReadOnlySpan<bool> stored, Slot slot) =>
        ctx.Mode == BurstMode.Hold && BurstRules.SlotOn(stored, (int)slot) &&
        BurstRules.Holds(Profile.Slots[(int)slot], default);

    internal const int PoolManaLevel = 100;
    internal const int BurstManaLevel = 50;

    /// <summary>
    ///     近戰起手門檻：爆發＝不高於 50（鼓勵冷卻的分段門檻不看；低等級原本就更低的照舊）；保留且有勾囤魔元＝100；其他＝原值。
    /// </summary>
    internal static int ManaLevelFor(in View v, int normal) =>
        v.Burst ? Math.Min(normal, BurstManaLevel) : v.PoolMana ? Math.Max(normal, PoolManaLevel) : normal;
}
