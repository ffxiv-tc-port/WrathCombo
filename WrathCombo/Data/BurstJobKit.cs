// 本檔只放純函式、不參考遊戲與 Dalamud（離線探針直接 Compile Include）。
// 契約：各職業連段接爆發控制的共用寫法（表列參與與門檻在 BurstJobRows.cs）；職業自己的判斷在 <職業>_BurstPolicy.cs。
using System;
using System.Collections.Generic;
using System.Linq;

namespace WrathCombo.Data;

internal static class BurstJobKit
{
    /// <summary> 依 SlotId 排的預設勾選（簡易模式與新設定鍵的預設都用它）。SlotId 必須等於陣列索引。 </summary>
    internal static bool[] DefaultMask(BurstProfile profile)
    {
        var mask = new bool[profile.Slots.Length];
        foreach (var s in profile.Slots)
            mask[s.SlotId] = s.DefaultOn;
        return mask;
    }

    /// <summary>
    ///     保留窗內這一槽此刻要扣：保留階段、有勾、而且規則說要扣。
    ///     呼叫端先判 <c>ctx.Mode == BurstMode.Hold</c> 再組 <paramref name="facts" />，不在保留窗時不讀遊戲狀態。
    /// </summary>
    internal static bool Held(in BurstContext ctx, ReadOnlySpan<bool> on, BurstProfile profile, int slot, in HoldFacts facts) =>
        ctx.Mode == BurstMode.Hold && BurstRules.SlotOn(on, slot) && BurstRules.Holds(profile.Slots[slot], facts);

    /// <summary> 爆發時把「留給手動」的層數或門檻歸零；其他模式照使用者的值。 </summary>
    internal static int PoolOrZero(in BurstContext ctx, int configured) =>
        BurstRules.GateOpen(ctx, GateKind.ChargePoolForManual, false) ? 0 : configured;

    /// <summary> 爆發時不套「目標血量低於 N% 不放」（回 0＝不檢查）；其他模式照使用者的值。 </summary>
    internal static int HpCutoffOrZero(in BurstContext ctx, int configured) =>
        BurstRules.GateOpen(ctx, GateKind.TargetHpCutoff, false) ? 0 : configured;

    /// <summary> 登記表的值去重（以參考相等）：職業與基礎職業登記同一份轉接物件時名單只列一次，順序照第一次出現。 </summary>
    internal static IEnumerable<T> Unique<T>(IEnumerable<T> jobs) where T : class =>
        jobs.Distinct(ReferenceEqualityComparer.Instance).Cast<T>();
}
