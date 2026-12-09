using System;

namespace WrathCombo.Data;

/// <summary>
///     「目標還能活幾秒」的純計算：每隻敵人一條血量環形紀錄，只存 EntityId、血量、時間（毫秒）。
///     不碰遊戲物件，離線探針直接編譯本檔；遊戲端的取樣在 <see cref="TimeToKill" />。
/// </summary>
/// <remarks>
///     容量與每條紀錄的樣本數固定，建好後不再配置記憶體。估計＝視窗內最舊一筆到最新一筆的平均掉血速度，
///     下列情況回「未知」：樣本不到 <see cref="MinSpanMs" />、血量沒降、最近 <see cref="MinSpanMs" /> 內血量沒動（無敵、沒人在打）、
///     最新樣本太舊、沒有這隻的紀錄。血量回升（被補、重置）＝整條紀錄重來。不是執行緒安全，只在同一條執行緒用。
/// </remarks>
internal sealed class TimeToKillTable
{
    internal const int DefaultCapacity = 32;
    internal const int SamplesPerEntry = 24;
    internal const long WindowMs = 10_000;
    internal const long MinSpanMs = 3_000;
    internal const long StaleMs = 2_000;

    private readonly int _capacity;
    private readonly uint[] _ids;
    private readonly long[] _seenSweep;
    private readonly int[] _head;
    private readonly int[] _count;
    private readonly uint[] _hp;
    private readonly long[] _at;
    private long _sweep;

    internal TimeToKillTable(int capacity = DefaultCapacity)
    {
        _capacity = Math.Max(1, capacity);
        _ids = new uint[_capacity];
        _seenSweep = new long[_capacity];
        _head = new int[_capacity];
        _count = new int[_capacity];
        _hp = new uint[_capacity * SamplesPerEntry];
        _at = new long[_capacity * SamplesPerEntry];
    }

    internal int Capacity => _capacity;

    /// <summary> 目前有紀錄的敵人數。 </summary>
    internal int Tracked
    {
        get
        {
            var n = 0;
            for (var i = 0; i < _capacity; i++)
                if (_ids[i] != 0)
                    n++;
            return n;
        }
    }

    internal void Clear()
    {
        Array.Clear(_ids);
        Array.Clear(_count);
        Array.Clear(_head);
    }

    /// <summary> 一輪取樣開始；之後 <see cref="Observe" /> 到的才算「這一輪還在」。 </summary>
    internal void BeginSweep() => _sweep++;

    /// <summary> 這一輪沒看到的敵人（死了、離場、脫離戰鬥）整條移除。 </summary>
    internal void EndSweep()
    {
        for (var i = 0; i < _capacity; i++)
            if (_ids[i] != 0 && _seenSweep[i] != _sweep)
                Free(i);
    }

    /// <summary> 記一筆；<paramref name="entityId" /> 為 0 不記。表滿時新敵人不記（對它的估計＝未知）。 </summary>
    internal void Observe(uint entityId, uint hp, long nowMs)
    {
        if (entityId == 0)
            return;

        var slot = Find(entityId);
        if (slot < 0)
        {
            slot = Find(0);
            if (slot < 0)
                return;
            _ids[slot] = entityId;
            _head[slot] = 0;
            _count[slot] = 0;
        }

        _seenSweep[slot] = _sweep;
        var n = _count[slot];
        if (n > 0)
        {
            var last = Index(slot, n - 1);
            if (nowMs <= _at[last])
                return;
            if (hp > _hp[last])
                n = _count[slot] = 0;
        }

        if (n == SamplesPerEntry)
        {
            _head[slot] = (_head[slot] + 1) % SamplesPerEntry;
            n--;
        }

        var at = Index(slot, n);
        _hp[at] = hp;
        _at[at] = nowMs;
        _count[slot] = n + 1;
    }

    /// <summary> 估計 <paramref name="entityId" /> 還能活幾秒（從 <paramref name="nowMs" /> 算起，≥0）；估不出來回 false。 </summary>
    internal bool TryEstimate(uint entityId, long nowMs, out float seconds)
    {
        seconds = 0;
        var slot = entityId == 0 ? -1 : Find(entityId);
        if (slot < 0)
            return false;

        var n = _count[slot];
        if (n < 2)
            return false;

        var newest = Index(slot, n - 1);
        var hpNow = _hp[newest];
        var tNow = _at[newest];
        if (nowMs - tNow > StaleMs)
            return false;

        int oldest = -1, recent = -1;
        for (var i = 0; i < n - 1; i++)
        {
            var k = Index(slot, i);
            var age = tNow - _at[k];
            if (oldest < 0 && age <= WindowMs)
                oldest = k;
            if (age >= MinSpanMs)
                recent = k;
        }

        if (oldest < 0 || recent < 0 || tNow - _at[oldest] < MinSpanMs)
            return false;
        if (_hp[recent] <= hpNow)
            return false;

        var drop = (double)_hp[oldest] - hpNow;
        if (drop <= 0)
            return false;

        var perMs = drop / (tNow - _at[oldest]);
        var left = hpNow / perMs - (nowMs - tNow);
        seconds = (float)Math.Max(0, left / 1000.0);
        return true;
    }

    private int Index(int slot, int i) => slot * SamplesPerEntry + (_head[slot] + i) % SamplesPerEntry;

    private int Find(uint entityId)
    {
        for (var i = 0; i < _capacity; i++)
            if (_ids[i] == entityId)
                return i;
        return -1;
    }

    private void Free(int slot)
    {
        _ids[slot] = 0;
        _count[slot] = 0;
        _head[slot] = 0;
    }
}
