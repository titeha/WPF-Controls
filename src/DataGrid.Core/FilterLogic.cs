using System.Globalization;

namespace DataGridEx;

/// <summary>
/// Встроенные предикаты канала ввода (UI-логика фильтрации).
/// Синтаксис диапазонов: «a..b», открытые границы «..b» / «a..»; для чисел также «a-b».
/// Одиночное значение: строка — Contains без учёта регистра; число — равенство; дата — совпадение дня.
/// Нераспознанный ввод не ограничивает выдачу.
/// </summary>
public static class FilterLogic
{
    public static bool MatchesString(object? value, string input)
    {
        if (string.IsNullOrEmpty(input)) return true;
        return value?.ToString()?.Contains(input, StringComparison.OrdinalIgnoreCase) ?? false;
    }

    public static bool MatchesNumber(object? value, string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return true;
        if (value == null) return false;
        decimal v;
        try { v = Convert.ToDecimal(value, CultureInfo.CurrentCulture); }
        catch { return true; }

        var (a, b, range) = SplitRange(input);
        if (!range)
        {
            return !TryDecimal(a, out var single) || v == single;
        }
        if (a is { Length: > 0 } && TryDecimal(a, out var lo) && v < lo) return false;
        if (b is { Length: > 0 } && TryDecimal(b, out var hi) && v > hi) return false;
        return true;
    }

    public static bool MatchesDate(object? value, string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return true;
        if (value is not DateTime v) return false;

        var (a, b, range) = SplitRange(input, allowDash: false);
        if (!range)
        {
            return !TryDate(a, out var single) || v.Date == single.Date;
        }
        if (a is { Length: > 0 } && TryDate(a, out var lo) && v.Date < lo.Date) return false;
        if (b is { Length: > 0 } && TryDate(b, out var hi) && v.Date > hi.Date) return false;
        return true;
    }

    public static bool Matches(FilterKind kind, object? value, string input) => kind switch
    {
        FilterKind.Number => MatchesNumber(value, input),
        FilterKind.Date => MatchesDate(value, input),
        _ => MatchesString(value, input),
    };

    /// <summary>Границы диапазона дат (пикеры); null = открытая граница.</summary>
    public static bool MatchesDateBounds(object? value, DateTime? from, DateTime? to)
    {
        if (value is not DateTime v) return true;
        if (from.HasValue && v.Date < from.Value.Date) return false;
        if (to.HasValue && v.Date > to.Value.Date) return false;
        return true;
    }

    /// <summary>Канал списка: все отмечены → не ограничивает; иначе значение ∈ отмеченным.</summary>
    public static bool MatchesCheckedSet(object? value, IReadOnlyList<FilterValueItem> values)
    {
        if (values.Count == 0) return true;
        bool all = true;
        foreach (var item in values)
        {
            if (!item.IsChecked) { all = false; break; }
        }
        if (all) return true;
        foreach (var item in values)
        {
            if (item.IsChecked && Equals(item.Value, value)) return true;
        }
        return false;
    }

    internal static (string? A, string? B, bool Range) SplitRange(string input, bool allowDash = true)
    {
        var s = input.Trim();
        int idx = s.IndexOf("..", StringComparison.Ordinal);
        if (idx >= 0) return (s[..idx].Trim(), s[(idx + 2)..].Trim(), true);
        if (allowDash && s.Length > 1 && s[0] != '-')
        {
            idx = s.IndexOf('-');
            if (idx > 0) return (s[..idx].Trim(), s[(idx + 1)..].Trim(), true);
        }
        if (allowDash && s.EndsWith('-') && s.Length > 1) return (s[..^1].Trim(), null, true);
        return (s, null, false);
    }

    private static bool TryDecimal(string? s, out decimal v) =>
        decimal.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out v) ||
        decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out v);

    private static bool TryDate(string? s, out DateTime v) =>
        DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.None, out v) ||
        DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out v);
}