using System.Windows;
using System.Windows.Controls;

namespace DataGridEx;

/// <summary>Attached-свойства фильтра колонки.
/// <para>Логика гибридная, два канала объединяются по И:
/// (1) список значений с галочками; (2) поле ввода.
/// По умолчанию поле ввода: строка — Contains без учёта регистра; число/дата — равенство
/// или диапазон. Диапазоны: «a..b», открытые «..b» / «a..»; для чисел также «a-b».
/// Нераспознанный ввод не ограничивает выдачу.</para>
/// <para>Если задан <see cref="InputFilterProperty"/>, канал ввода считает код
/// (делегат возвращает допустимые значения колонки); встроенный предикат не используется.</para>
/// <para>Фильтрация применяется через ICollectionView.Filter; список значений
/// автозаполняется из исходной коллекции по binding-пути колонки.</para>
/// </summary>
public static class DataGridFilter
{
    /// <summary>Тип фильтра колонки. None = без фильтра.</summary>
    public static readonly DependencyProperty KindProperty =
        DependencyProperty.RegisterAttached(
            "Kind",
            typeof(FilterKind),
            typeof(DataGridFilter),
            new FrameworkPropertyMetadata(FilterKind.None, OnKindChanged));

    private static void OnKindChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Гарантируем наличие UI-состояния, чтобы биндинги заголовка резолвились.
        if ((FilterKind)e.NewValue != FilterKind.None) GetState(d);
    }

    public static FilterKind GetKind(DependencyObject obj) => (FilterKind)obj.GetValue(KindProperty);
    public static void SetKind(DependencyObject obj, FilterKind value) => obj.SetValue(KindProperty, value);

    /// <summary>UI-состояние фильтра колонки (создаётся лениво).</summary>
    public static readonly DependencyProperty StateProperty =
        DependencyProperty.RegisterAttached(
            "State",
            typeof(ColumnFilterState),
            typeof(DataGridFilter),
            new FrameworkPropertyMetadata(null));

    public static ColumnFilterState GetState(DependencyObject obj)
    {
        if (obj.GetValue(StateProperty) is not ColumnFilterState state)
        {
            state = new ColumnFilterState();
            obj.SetValue(StateProperty, state);
        }
        return state;
    }

    public static void SetState(DependencyObject obj, ColumnFilterState value) => obj.SetValue(StateProperty, value);

    /// <summary>Делегат канала ввода: возвращает допустимые значения колонки для введённого текста.
    /// Если задан — встроенный предикат не используется (присутствие делегата = делегирование в код).</summary>
    public static readonly DependencyProperty InputFilterProperty =
        DependencyProperty.RegisterAttached(
            "InputFilter",
            typeof(FilterInputResolver),
            typeof(DataGridFilter),
            new FrameworkPropertyMetadata(null));

    public static FilterInputResolver? GetInputFilter(DependencyObject obj) => (FilterInputResolver?)obj.GetValue(InputFilterProperty);
    public static void SetInputFilter(DependencyObject obj, FilterInputResolver? value) => obj.SetValue(InputFilterProperty, value);
}

/// <summary>Резолвер канала ввода: по колонке и введённому тексту возвращает допустимые значения.</summary>
public delegate IEnumerable<object?> FilterInputResolver(DataGridColumn column, string input);