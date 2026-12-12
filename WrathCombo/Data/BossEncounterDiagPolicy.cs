namespace WrathCombo.Data;

/// <summary> <see cref="BossEncounterDiag" /> 的純判斷：不碰遊戲物件，離線探針直接編譯本檔。 </summary>
internal static class BossEncounterDiagPolicy
{
    /// <summary>
    ///     這一刻要不要去問名牌判斷：區域讀得到且還沒記過、Information 開著、距上次檢查滿間隔、
    ///     目標首領已在戰鬥中而且掉過血（開怪前名牌本來就不是「已造成傷害」，不算判錯）。
    /// </summary>
    internal static bool Due(uint territory, uint loggedTerritory, bool infoOn, long nowMs, long nextCheckMs,
        bool targetInCombat, bool targetDamaged) =>
        territory != 0 && territory != loggedTerritory && infoOn && nowMs >= nextCheckMs && targetInCombat && targetDamaged;
}
