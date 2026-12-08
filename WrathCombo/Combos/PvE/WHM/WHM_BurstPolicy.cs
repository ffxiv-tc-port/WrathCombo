using System;
using WrathCombo.Data;

namespace WrathCombo.Combos.PvE;

/// <summary>
///     白魔道士（含幻術士）接爆發控制的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     契約：只用在輸出分支；治療（含治療分支的法令、百合）、復活、減傷不呼叫本檔＝補血優先、爆發不放行也不扣。
///     勁風／天輝、閃颯（神速詠唱附帶的預備）永不保留。<see cref="BurstMode.Auto" /> 時每個函式都回傳呼叫端給的舊答案。
/// </summary>
internal static class WhmBurstPolicy
{
    /// <summary> 設定 <c>WHM_Burst_Hold</c> 的索引；只能追加。 </summary>
    internal enum Slot
    {
        PresenceOfMind = 0,
        Assize = 1,
        AfflatusMisery = 2,
    }

    internal const int SlotCount = 3;

    private static BurstProfile? _p;

    internal static BurstProfile Profile => _p ??= Build();

    private static BurstProfile Build() => new(24,
    [
        new(0, BurstCategory.SelfBuff, [136], HoldRule.Always, true),
        new(1, BurstCategory.BurstOgcd, [3571], HoldRule.Always, true),
        new(2, BurstCategory.GaugeSpender, [16535], HoldRule.Always, true),
    ]);

    internal static bool Held(in BurstContext ctx, ReadOnlySpan<bool> on, Slot slot) =>
        BurstJobKit.Held(ctx, on, Profile, (int)slot, default);

    /// <summary>
    ///     輸出分支的百合溢出（狂喜之心／安慰之心）只為了累積血百合：保留中扣住苦難之心而血百合已滿時不放
    ///     （不加血百合＝白花一個 GCD）。治療分支用百合不經過這裡。
    /// </summary>
    internal static bool LilyDumpAllowed(in BurstContext ctx, ReadOnlySpan<bool> on, int bloodLily) =>
        bloodLily < 3 || !Held(ctx, on, Slot.AfflatusMisery);
}
