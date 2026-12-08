namespace WrathCombo.Combos.PvE;

/// <summary>
///     鐮刀自動循環的純判斷：不碰遊戲物件，離線探針直接編譯本檔。
///     剩餘時間一律以秒計。
/// </summary>
internal static class RprPolicy
{
    /// <summary>
    ///     靈魂切片（與靈魂鐮刀共用充能）快溢出：已滿格，或至少 1 格且下一格 2 個 GCD 內回來。
    ///     <paramref name="maxCharges" /> 為 0＝未學會，一律 false。
    /// </summary>
    internal static bool SoulSliceCapping(uint charges, uint maxCharges, float chargeRemain, float gcd) =>
        maxCharges > 0 &&
        (charges >= maxCharges || charges >= 1 && chargeRemain <= gcd * 2);

    /// <summary>
    ///     大豐收學會前（80～87 級）的夜遊魂衣：暴食冷卻剩不到 10 秒時不開（暴食關掉時不看），靈魂切片快溢出時不開。
    /// </summary>
    internal static bool EnshroudPrePlentifulOk(bool gluttonyOn, float gluttonyRemain, bool soulSliceCapping) =>
        !(gluttonyOn && gluttonyRemain < 10f) && !soulSliceCapping;

    /// <summary> 神秘環要不要等死亡之影剛放過：大豐收（88）學會後才綁，之前冷卻好就放。 </summary>
    internal static bool ArcaneCircleAlignedOk(bool plentifulHarvestLearned, bool justUsedShadowOfDeath) =>
        !plentifulHarvestLearned || justUsedShadowOfDeath;

    /// <summary> 絞決／縊殺的動態真北：「留一格給暴食」開著時要有 2 格以上才用。 </summary>
    internal static bool TrueNorthChargeOk(bool holdCharge, uint trueNorthCharges) =>
        !holdCharge || trueNorthCharges > 1;

    /// <summary>
    ///     為暴食留靈魂時，靈魂切片快溢出就先放隱匿揮割（靈魂 &gt; 50 時靈魂切片不放）；
    ///     <paramref name="legacy" />＝原本的消耗條件（未學暴食、靈魂 100、暴食還早）。
    /// </summary>
    internal static bool SpendSoulForSlice(bool legacy, int soul, bool soulSliceCapping) =>
        legacy || soul > 50 && soulSliceCapping;
}
