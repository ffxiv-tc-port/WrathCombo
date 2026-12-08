using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     黑魔道士（含咒術士）接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     冰火循環、雷電（持續傷害）、悖論／火苗／耀星（屬性結束就消失）、絕望與超火焰（MP 驅動）、
///     三連詠唱與即刻詠唱（移動與換屬性用）屬一般循環，永不保留；通曉的溢出保護與移動中的通曉照放。
/// </summary>
internal static class BlmBurstPolicy
{
    /// <summary> 設定 <c>BLM_Burst_Hold</c> 的索引，只能追加。 </summary>
    internal enum Slot
    {
        LeyLines = 0,
        Manafont = 1,
        Polyglot = 2,
        Amplifier = 3,
    }

    private static BurstProfile? _p;

    internal static BurstProfile Profile => _p ??= Build();

    private static BurstProfile Build() => new(25,
    [
        new(0, BurstCategory.ChargeSkill, [3573], HoldRule.Always, true),
        new(1, BurstCategory.GaugeSpender, [158], HoldRule.Always, true),
        new(2, BurstCategory.GaugeSpender, [16507, 7422], HoldRule.SpendAtCap, true),
        new(3, BurstCategory.GaugeSpender, [25796], HoldRule.Always, true),
    ]);

    /// <summary> 通曉滿層（70～79 級 1 層、80～97 級 2 層、98 級起 3 層）就放一發，免得下一層溢出。 </summary>
    internal static HoldFacts PolyglotFacts(int stacks, int maxStacks) => new(0, 0, 0f, maxStacks > 0 && stacks >= maxStacks);

    /// <summary>
    ///     「魔泉接下來會放」：取代即刻詠唱／三連詠唱的 <c>!ActionReady(魔泉)</c>（魔泉會放就先不用它們）。
    ///     魔泉被扣住時當成不會放，否則火階段尾聲的即刻詠唱、三連詠唱跟著不放，改成硬讀大暴雪。
    /// </summary>
    internal static bool ManafontPending(bool manafontReady, bool manafontHeld) => manafontReady && !manafontHeld;
}
