// Ti-Soft.Avalonia.DataGridEx — attached-свойства фильтра колонки (порт WPF DataGridFilter).
// Логика фильтрации — в Ti-Soft.DataGrid.Core (FilterLogic, ColumnFilterState).

using Avalonia;
using Avalonia.Controls;
using DataGridEx;

namespace TiSoft.Avalonia.Controls;

/// <summary>
/// Attached-свойства фильтра колонки. Логика гибридная, два канала объединяются по И:
/// (1) список значений с галочками; (2) поле ввода. По умолчанию поле ввода: строка —
/// Contains без учёта регистра; число/дата — равенство или диапазон («a..b», открытые
/// «..b» / «a..»; для чисел также «a-b»). Нераспознанный ввод не ограничивает выдачу.
/// Если задан <see cref="InputFilterProperty"/>, канал ввода считает код (делегат).
/// Фильтрация применяется через DataGridCollectionView.Filter; список значений
/// автозаполняется из исходной коллекции по binding-пути колонки.
/// </summary>
public sealed class DataGridFilter
{
    private DataGridFilter() { }

    /// <summary>Тип фильтра колонки. None = без фильтра.</summary>
    public static readonly AttachedProperty<FilterKind> KindProperty =
        AvaloniaProperty.RegisterAttached<DataGridFilter, DataGridColumn, FilterKind>("Kind", FilterKind.None);

    public static FilterKind GetKind(DataGridColumn obj) => obj.GetValue(KindProperty);
    public static void SetKind(DataGridColumn obj, FilterKind value) => obj.SetValue(KindProperty, value);

    /// <summary>UI-состояние фильтра колонки (создаётся лениво).</summary>
    public static readonly AttachedProperty<ColumnFilterState?> StateProperty =
        AvaloniaProperty.RegisterAttached<DataGridFilter, DataGridColumn, ColumnFilterState?>("State", null);

    public static ColumnFilterState GetState(DataGridColumn obj)
    {
        if (obj.GetValue(StateProperty) is not ColumnFilterState state)
        {
            state = new ColumnFilterState();
            obj.SetValue(StateProperty, state);
        }
        return state;
    }

    public static void SetState(DataGridColumn obj, ColumnFilterState value) => obj.SetValue(StateProperty, value);

    /// <summary>Делегат канала ввода: возвращает допустимые значения колонки для введённого текста.
    /// Если задан — встроенный предикат не используется.</summary>
    public static readonly AttachedProperty<FilterInputResolver?> InputFilterProperty =
        AvaloniaProperty.RegisterAttached<DataGridFilter, DataGridColumn, FilterInputResolver?>("InputFilter", null);

    public static FilterInputResolver? GetInputFilter(DataGridColumn obj) => obj.GetValue(InputFilterProperty);
    public static void SetInputFilter(DataGridColumn obj, FilterInputResolver? value) => obj.SetValue(InputFilterProperty, value);
}

/// <summary>Резолвер канала ввода: по колонке и введённому тексту возвращает допустимые значения.</summary>
public delegate IEnumerable<object?> FilterInputResolver(DataGridColumn column, string input);