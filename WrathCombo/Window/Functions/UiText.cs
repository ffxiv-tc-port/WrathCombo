using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace WrathCombo.Window.Functions;

/// <summary>
///     設定控制項的文字參數：一般字串原樣傳過去；<c>$"…"</c> 先組進租來的緩衝區，再換成「內容相同的那一份已存字串」，
///     同樣的文字每幀不再新建字串。鍵就是組好的全文，所以任何一個插值變了就是另一個鍵，不會停在舊字串。
///     格式化與 <see cref="DefaultInterpolatedStringHandler" />（不指定 IFormatProvider）相同。
///     契約：每個值只取一次（<see cref="ToStringAndClear" /> 歸還緩衝區），接收端一進方法就取。
/// </summary>
[InterpolatedStringHandler]
public struct UiText
{
    // 上限是防呆：插值含每幀變動的數字時鍵會一直長，滿了整份清掉重來（同 ReplaceWithChinese 的快取）。
    private const int CacheLimit = 8192;
    private static ConcurrentDictionary<string, string>? _interned;

    private readonly string? _plain;
    private char[]? _buf;
    private int _pos;

    public UiText(int literalLength, int formattedCount)
    {
        _plain = null;
        _buf = ArrayPool<char>.Shared.Rent(Math.Max(256, literalLength + formattedCount * 16));
        _pos = 0;
    }

    private UiText(string? plain)
    {
        _plain = plain;
        _buf = null;
        _pos = 0;
    }

    public static implicit operator UiText(string? text) => new(text);

    /// <summary>給只收 <see cref="string" /> 的 API：<c>UiText.Of($"…")</c> 回內容相同的那一份已存字串。</summary>
    public static string Of(UiText text) => text.ToStringAndClear();

    public string ToStringAndClear()
    {
        if (_buf is null)
            return _plain!;

        var text = _buf.AsSpan(0, _pos);
        var map = _interned ??= new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        if (!map.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(text, out var result))
        {
            if (map.Count >= CacheLimit)
                map.Clear();
            result = new string(text);
            map.TryAdd(result, result);
        }

        ArrayPool<char>.Shared.Return(_buf);
        _buf = null;
        return result;
    }

    public void AppendLiteral(string value) => AppendSpan(value);

    public void AppendFormatted(string? value) => AppendSpan(value);

    public void AppendFormatted(string? value, int alignment = 0, string? format = null) =>
        AppendFormatted<string?>(value, alignment, format);

    public void AppendFormatted(ReadOnlySpan<char> value) => AppendSpan(value);

    public void AppendFormatted(ReadOnlySpan<char> value, int alignment = 0, string? format = null)
    {
        var start = _pos;
        AppendSpan(value);
        Align(start, alignment);
    }

    public void AppendFormatted(object? value, int alignment = 0, string? format = null) =>
        AppendFormatted<object?>(value, alignment, format);

    public void AppendFormatted<T>(T value) => AppendValue(value, null);

    public void AppendFormatted<T>(T value, string? format) => AppendValue(value, format);

    public void AppendFormatted<T>(T value, int alignment) => AppendFormatted(value, alignment, null);

    public void AppendFormatted<T>(T value, int alignment, string? format)
    {
        var start = _pos;
        AppendValue(value, format);
        Align(start, alignment);
    }

    private void AppendValue<T>(T value, string? format)
    {
        if (value is IFormattable)
        {
            if (value is ISpanFormattable)
            {
                int written;
                while (!((ISpanFormattable)value).TryFormat(_buf.AsSpan(_pos), out written, format, null))
                    Grow(_buf!.Length);
                _pos += written;
            }
            else
                AppendSpan(((IFormattable)value).ToString(format, null));
        }
        else if (value is not null)
            AppendSpan(value.ToString());
    }

    // 與 DefaultInterpolatedStringHandler 相同：正數靠右（左補空白）、負數靠左（右補空白）。
    private void Align(int start, int alignment)
    {
        if (alignment == 0)
            return;
        var len = _pos - start;
        var pad = Math.Abs(alignment) - len;
        if (pad <= 0)
            return;
        EnsureSpace(pad);
        if (alignment > 0)
        {
            _buf.AsSpan(start, len).CopyTo(_buf.AsSpan(start + pad));
            _buf.AsSpan(start, pad).Fill(' ');
        }
        else
            _buf.AsSpan(_pos, pad).Fill(' ');
        _pos += pad;
    }

    private void AppendSpan(ReadOnlySpan<char> value)
    {
        EnsureSpace(value.Length);
        value.CopyTo(_buf.AsSpan(_pos));
        _pos += value.Length;
    }

    private void EnsureSpace(int extra)
    {
        if (_pos + extra > _buf!.Length)
            Grow(extra);
    }

    private void Grow(int extra)
    {
        var bigger = ArrayPool<char>.Shared.Rent(Math.Max(_pos + extra, _buf!.Length * 2));
        _buf.AsSpan(0, _pos).CopyTo(bigger);
        ArrayPool<char>.Shared.Return(_buf);
        _buf = bigger;
    }
}
