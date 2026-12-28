// Ti-Soft.Avalonia.DataGridEx — Avalonia DataGrid с футером и колоночными фильтрами.
// Кроссплатформенный порт Ti-Soft.DataGridEx (WPF).

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Markup.Xaml.Templates;
using Avalonia.Threading;
using DataGridEx;

namespace TiSoft.Avalonia.Controls;

/// <summary>
/// Расширенный <see cref="DataGrid"/>: футер (зафиксированная нижняя лента, синхронная
/// с колонками по горизонтали, с объединением столбцов) и колоночные фильтры
/// (<see cref="DataGridFilter.KindProperty"/>). Тема — в Themes/Fluent.xaml
/// (подключать после базовой темы Avalonia.Controls.DataGrid).
/// </summary>
public class DataGridEx : DataGrid
{
    /// <summary>
    /// Ячейки футера. Каждая ячейка привязана к колонке (<see cref="DataGridFooterCell.ColumnIndex"/>)
    /// и может перекрывать несколько колонок (<see cref="DataGridFooterCell.ColumnSpan"/>).
    /// Пустой футер не занимает места (высота 0).
    /// </summary>
    public ObservableCollection<DataGridFooterCell> FooterCells { get; } = new();

    /// <summary>Видимость футера.</summary>
    public static readonly StyledProperty<bool> IsFooterVisibleProperty =
        AvaloniaProperty.Register<DataGridEx, bool>(nameof(IsFooterVisible), true);

    public bool IsFooterVisible
    {
        get => GetValue(IsFooterVisibleProperty);
        set => SetValue(IsFooterVisibleProperty, value);
    }

    /// <summary>Свободный шаблон футера (на всю ширину под лентой ячеек), DataContext = грид.</summary>
    public static readonly StyledProperty<DataTemplate?> FooterTemplateProperty =
        AvaloniaProperty.Register<DataGridEx, DataTemplate?>(nameof(FooterTemplate));

    public DataTemplate? FooterTemplate
    {
        get => GetValue(FooterTemplateProperty);
        set => SetValue(FooterTemplateProperty, value);
    }

    public DataGridEx()
    {
        Columns.CollectionChanged += OnColumnsCollectionChanged;
        AttachedToVisualTree += (_, _) =>
        {
            SyncFilterHeaders();
            RefreshFilterValues();
            ApplyFilterView();
        };
    }

    #region Filter header sync

    private void OnColumnsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            // Колонки-объекты переиспользуются при Reset — сначала отписываем старые
            // подписки (образец — DataGridFooterPresenter.OnColumnsCollectionChanged),
            // иначе OnColumnPropertyChanged повиснет на колонке дважды.
            foreach (var column in Columns)
                column.PropertyChanged -= OnColumnPropertyChanged;
            foreach (var state in _subscriptions.Keys.ToArray())
                UnsubscribeState(state);
            foreach (var column in Columns)
                column.PropertyChanged += OnColumnPropertyChanged;
        }
        else
        {
            if (e.OldItems != null)
                foreach (DataGridColumn column in e.OldItems)
                {
                    column.PropertyChanged -= OnColumnPropertyChanged;
                    if (column.GetValue(DataGridFilter.StateProperty) is ColumnFilterState colState)
                        UnsubscribeState(colState);
                }
            if (e.NewItems != null)
                foreach (DataGridColumn column in e.NewItems) column.PropertyChanged += OnColumnPropertyChanged;
        }
        Dispatcher.UIThread.Post(() =>
        {
            SyncFilterHeaders();
            RefreshFilterValues();
            ApplyFilterView();
        });
    }

    private void OnColumnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (sender is not DataGridColumn column) return;
        if (e.Property == DataGridFilter.KindProperty)
        {
            SyncFilterHeader(column);
            Dispatcher.UIThread.Post(() =>
            {
                RefreshFilterValues();
                ApplyFilterView();
            });
        }
        else if (e.Property == DataGridFilter.StateProperty)
        {
            // Состояние колонки сменилось — старое больше не используется, отписываем его.
            if (e.OldValue is ColumnFilterState oldState)
                UnsubscribeState(oldState);
        }
    }

    private void SyncFilterHeaders()
    {
        foreach (var column in Columns) SyncFilterHeader(column);
    }

    /// <summary>
    /// Оборачивает Header колонки в <see cref="FilterHeader"/> (кнопка/Flyout или Simple-строка).
    /// Исходный Header и HeaderTemplate сохраняются в обёртке; Kind=None — разворачивает обратно.
    /// </summary>
    private static void SyncFilterHeader(DataGridColumn column)
    {
        var kind = DataGridFilter.GetKind(column);
        if (kind == FilterKind.None)
        {
            if (column.Header is FilterHeader old)
            {
                column.Header = old.OriginalContent;
                column.HeaderTemplate = old.OriginalTemplate;
            }
            return;
        }

        var state = DataGridFilter.GetState(column);
        if (column.Header is FilterHeader existing && ReferenceEquals(existing.State, state))
        {
            existing.Kind = kind;
            return;
        }

        var originalContent = column.Header is FilterHeader prev ? prev.OriginalContent : column.Header;
        var originalTemplate = column.Header is FilterHeader prev2 ? prev2.OriginalTemplate : column.HeaderTemplate;
        column.Header = new FilterHeader
        {
            OriginalContent = originalContent,
            OriginalTemplate = originalTemplate,
            State = state,
            Kind = kind,
        };
        column.HeaderTemplate = null;
    }

    #endregion

    #region Filter values auto-fill

    private IEnumerable? _originalSource;
    private DataGridCollectionView? _view;
    // Источник, который сейчас обёрнут в _view. Нужен, чтобы пересоздавать view при смене
    // ItemsSource (иначе обёртка остаётся от старой коллекции, а фильтр к новой не применяется).
    private IEnumerable? _wrappedSource;
    // Подписки на изменение состояния фильтра: состояние → именованный обработчик.
    // Храним пару, чтобы уметь отписать обработчик, когда состояние больше не нужно.
    private readonly Dictionary<ColumnFilterState, PropertyChangedEventHandler> _subscriptions = new();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemsSourceProperty && !ReferenceEquals(change.NewValue, _view))
        {
            _originalSource = change.NewValue as IEnumerable;
            Dispatcher.UIThread.Post(() =>
            {
                RefreshFilterValues();
                ApplyFilterView();
            });
        }
    }

    /// <summary>Подписывает состояние на перерисовку представления при изменении. Повторный
    /// вызов для уже подписанного состояния — без удвоения обработчика.</summary>
    private void SubscribeState(ColumnFilterState state)
    {
        if (_subscriptions.ContainsKey(state)) return;
        // Именованный обработчик: его можно точно отписать в UnsubscribeState.
        var handler = new PropertyChangedEventHandler((s, e) => Dispatcher.UIThread.Post(ApplyFilterView));
        _subscriptions[state] = handler;
        state.PropertyChanged += handler;
    }

    /// <summary>Отписывает состояние, если ни одна из текущих колонок его не использует.</summary>
    private void UnsubscribeState(ColumnFilterState state)
    {
        if (Columns.Any(c => c.GetValue(DataGridFilter.StateProperty) is ColumnFilterState s && ReferenceEquals(s, state)))
            return;
        if (_subscriptions.TryGetValue(state, out PropertyChangedEventHandler? handler))
        {
            _subscriptions.Remove(state);
            state.PropertyChanged -= handler;
        }
    }

    /// <summary>
    /// Автозаполнение списка значений фильтра из ItemsSource по binding-пути колонки
    /// (distinct + сортировка). Только UI: строки не фильтруются.
    /// </summary>
    private void RefreshFilterValues()
    {
        if ((_originalSource ?? ItemsSource) is not IEnumerable items) return;
        foreach (var column in Columns)
        {
            var kind = DataGridFilter.GetKind(column);
            if (kind == FilterKind.None || kind == FilterKind.Simple) continue;
            var path = GetPath(column);
            if (string.IsNullOrEmpty(path)) continue;

            // Дедупликация через HashSet (O(1) вместо O(n²) у List.Contains).
            var seen = new HashSet<object>();
            foreach (var item in items)
            {
                var v = ReadPath(item, path);
                if (v != null) seen.Add(v);
            }

            // Безопасная сортировка: для несравнимых пар (смешанные типы) SafeCompareObjects
            // делает фолбэк на строковое представление вместо исключения.
            var values = seen.ToArray();
            Array.Sort(values, SafeCompareObjects);

            var state = DataGridFilter.GetState(column);
            SubscribeState(state);
            state.Values.Clear();
            foreach (var v in values)
                state.Values.Add(new FilterValueItem(v, v is DateTime dt ? dt.ToShortDateString() : v.ToString()));
        }
    }

    private static string? GetPath(DataGridColumn column) =>
        column is DataGridBoundColumn bc && bc.Binding is Binding b ? b.Path : null;

    /// <summary>Сравнение значений автозаполнения фильтра. Естественный порядок
    /// <c>Comparer&lt;object&gt;.Default</c> (для обычных колонок — как раньше);
    /// на несравнимых парах (смешанные типы) компаратор бросает ArgumentException —
    /// перехватываем и сравниваем строковые представления, чтобы не ронять приложение.</summary>
    private static int SafeCompareObjects(object? a, object? b)
    {
        try
        {
            // Для обычных колонок — естественный порядок (как было до этого).
            return Comparer<object>.Default.Compare(a, b);
        }
        catch (ArgumentException)
        {
            // Типы несравнимы (напр. string vs int в одном пути) — фолбэк на строку, не бросаем.
            return string.CompareOrdinal(a?.ToString() ?? string.Empty, b?.ToString() ?? string.Empty);
        }
    }

    private static object? ReadPath(object? item, string path)
    {
        var cur = item;
        foreach (var seg in path.Split('.'))
        {
            if (cur == null) return null;
            cur = cur.GetType().GetProperty(seg)?.GetValue(cur);
        }
        return cur;
    }

    #endregion

    #region Filter logic (DataGridCollectionView)

    private void ApplyFilterView()
    {
        var active = new List<(DataGridColumn Column, string? Path, ColumnFilterState State)>();
        foreach (var column in Columns)
        {
            var kind = DataGridFilter.GetKind(column);
            if (kind == FilterKind.None) continue;
            var state = DataGridFilter.GetState(column);
            SubscribeState(state);
            if (state.IsActive || DataGridFilter.GetInputFilter(column) != null)
                active.Add((column, GetPath(column), state));
        }

        if (active.Count == 0)
        {
            if (_view != null)
            {
                _view = null;
                ItemsSource = _originalSource;
            }
            return;
        }

        if (_originalSource == null) return;
        if (_view == null || !ReferenceEquals(_wrappedSource, _originalSource))
        {
            // Источник сменился (или view ещё нет) — пересоздаём обёртку под новые данные.
            _view = new DataGridCollectionView(_originalSource);
            _wrappedSource = _originalSource;
            ItemsSource = _view;
        }
        // Сеттер Filter сам обновляет view (RefreshOrDefer).
        _view.Filter = row => PassesAll(row, active);
    }

    private bool PassesAll(object row, List<(DataGridColumn Column, string? Path, ColumnFilterState State)> active)
    {
        foreach (var (column, path, state) in active)
        {
            var kind = DataGridFilter.GetKind(column);
            object? value = path == null ? null : ReadPath(row, path);

            if (!FilterLogic.MatchesCheckedSet(value, state.Values)) return false;

            var resolver = DataGridFilter.GetInputFilter(column);
            if (resolver != null)
            {
                var allowed = resolver(column, state.SearchText);
                if (allowed != null && !allowed.Contains(value)) return false;
            }
            else if (!FilterLogic.Matches(kind, value, state.SearchText))
            {
                return false;
            }

            if (kind == FilterKind.Date &&
                !FilterLogic.MatchesDateBounds(value, state.DateFrom, state.DateTo))
                return false;
        }
        return true;
    }

    #endregion
}