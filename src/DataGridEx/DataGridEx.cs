// DataGridEx — WPF DataGrid с исправлениями и расширениями.
// Основано на исходниках dotnet/wpf (MIT, .NET Foundation).

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace DataGridEx;

/// <summary>
/// Расширенный <see cref="DataGrid"/>. Первая фича — футер (<see cref="FooterCells"/>):
/// зафиксированная нижняя лента, синхронная с колонками по горизонтали,
/// с объединением столбцов и стилизацией.
/// </summary>
public class DataGridEx : DataGrid
{
    static DataGridEx()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(DataGridEx),
            new FrameworkPropertyMetadata(typeof(DataGridEx)));
    }

    public DataGridEx()
    {
        SetValue(FooterCellsPropertyKey, new ObservableCollection<DataGridFooterCell>());
        AutoSummaryCells = new ObservableCollection<DataGridFooterCell>();
        var composite = new System.Windows.Data.CompositeCollection();
        composite.Add(new System.Windows.Data.CollectionContainer { Collection = FooterCells });
        composite.Add(new System.Windows.Data.CollectionContainer { Collection = AutoSummaryCells });
        SetValue(FooterItemsPropertyKey, composite);
        Columns.CollectionChanged += (_, _) => Dispatcher.BeginInvoke(SyncFilterHeaders);
        Loaded += (_, _) => { SyncFilterHeaders(); RefreshFilterValues(); RefreshSummaries(); };
        LoadingRow += OnLoadingRow;
        ((System.Collections.Specialized.INotifyCollectionChanged)Items).CollectionChanged += (_, _) => Dispatcher.BeginInvoke(RefreshSummaries);
        SetValue(GroupByColumnsPropertyKey, new ObservableCollection<DataGridColumn>());
        GroupByColumns.CollectionChanged += (_, _) => Dispatcher.BeginInvoke(ApplyFilterView);
        SetValue(ColumnDefinitionsPropertyKey, new ObservableCollection<ColumnDefinition>());
    }

    #region Row numbers / summaries / footer template

    /// <summary>Показывать номер строки в заголовке строки.</summary>
    public static readonly DependencyProperty ShowRowNumbersProperty =
        DependencyProperty.Register(nameof(ShowRowNumbers), typeof(bool), typeof(DataGridEx),
            new FrameworkPropertyMetadata(false, OnShowRowNumbersChanged));
    public bool ShowRowNumbers
    {
        get => (bool)GetValue(ShowRowNumbersProperty);
        set => SetValue(ShowRowNumbersProperty, value);
    }

    private static void OnShowRowNumbersChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var grid = (DataGridEx)d;
        if (!(bool)e.NewValue)
            foreach (var item in grid.Items) { if (grid.ItemContainerGenerator.ContainerFromItem(item) is DataGridRow r) r.Header = null; }
        grid.Items.Refresh();
    }

    private void OnLoadingRow(object? sender, DataGridRowEventArgs e)
    {
        if (ShowRowNumbers)
            e.Row.Header = new TextBlock
            {
                Text = (e.Row.GetIndex() + 1).ToString(),
                Margin = new Thickness(6, 0, 4, 0),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
            };
    }

    /// <summary>Свободный шаблон футера (на всю ширину), DataContext = грид.</summary>
    public static readonly DependencyProperty FooterTemplateProperty =
        DependencyProperty.Register(nameof(FooterTemplate), typeof(DataTemplate), typeof(DataGridEx),
            new FrameworkPropertyMetadata(null));
    public DataTemplate? FooterTemplate
    {
        get => (DataTemplate?)GetValue(FooterTemplateProperty);
        set => SetValue(FooterTemplateProperty, value);
    }

    private ObservableCollection<DataGridFooterCell> AutoSummaryCells { get; }

    private static readonly DependencyPropertyKey FooterItemsPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(FooterItems), typeof(System.Windows.Data.CompositeCollection), typeof(DataGridEx),
            new FrameworkPropertyMetadata(null));
    public static readonly DependencyProperty FooterItemsProperty = FooterItemsPropertyKey.DependencyProperty;
    public System.Windows.Data.CompositeCollection FooterItems => (System.Windows.Data.CompositeCollection)GetValue(FooterItemsProperty);

    /// <summary>Пересчёт автоитогов по текущим (отфильтрованным) строкам.</summary>
    private void RefreshSummaries()
    {
        if (ItemsSource is not System.Collections.IEnumerable items) return;
        var values = new List<object?>();
        foreach (var it in items) values.Add(it);

        for (int i = 0; i < Columns.Count; i++)
        {
            var operand = DataGridSummary.GetOperand(Columns[i]);
            var existing = AutoSummaryCells.FirstOrDefault(c => c.ColumnIndex == i);
            if (operand == SummaryOperand.None)
            {
                if (existing != null) AutoSummaryCells.Remove(existing);
                continue;
            }
            if (existing == null)
            {
                existing = new DataGridFooterCell { ColumnIndex = i, FontWeight = FontWeights.Bold, HorizontalContentAlignment = HorizontalAlignment.Right };
                AutoSummaryCells.Add(existing);
            }
            var path = Columns[i] is DataGridBoundColumn bc && bc.Binding is System.Windows.Data.Binding b ? b.Path?.Path : null;
            var colValues = path == null ? values : values.Select(v => ReadPath(v, path));
            existing.Content = SummaryLogic.Compute(operand, colValues);
        }
    }

    #endregion

    #region Attribute-driven columns

    private readonly Dictionary<DataGridColumn, int> _attrOrder = new();

    /// <summary>Опциональный предикат видимости колонки (для условной видимости без code-behind).</summary>
    public static readonly DependencyProperty ColumnVisibilityPredicateProperty =
        DependencyProperty.Register(nameof(ColumnVisibilityPredicate), typeof(Func<PropertyDescriptor, bool>), typeof(DataGridEx),
            new FrameworkPropertyMetadata(null));
    public Func<PropertyDescriptor, bool>? ColumnVisibilityPredicate
    {
        get => (Func<PropertyDescriptor, bool>?)GetValue(ColumnVisibilityPredicateProperty);
        set => SetValue(ColumnVisibilityPredicateProperty, value);
    }

    private static readonly DependencyPropertyKey ColumnDefinitionsPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(ColumnDefinitions), typeof(ObservableCollection<ColumnDefinition>), typeof(DataGridEx),
            new FrameworkPropertyMetadata(null));
    public static readonly DependencyProperty ColumnDefinitionsProperty = ColumnDefinitionsPropertyKey.DependencyProperty;
    /// <summary>Неинвазивные описания колонок (модель чистая). Применяются при автогенерации.</summary>
    public ObservableCollection<ColumnDefinition> ColumnDefinitions => (ObservableCollection<ColumnDefinition>)GetValue(ColumnDefinitionsProperty);

    /// <summary>Загрузить описания колонок из JSON (массив ColumnDefinition).</summary>
    public void LoadColumnDefinitionsFromJson(string json)
    {
        var list = System.Text.Json.JsonSerializer.Deserialize<List<ColumnDefinition>>(json);
        ColumnDefinitions.Clear();
        if (list != null) foreach (var d in list) ColumnDefinitions.Add(d);
    }

    protected override void OnAutoGeneratingColumn(DataGridAutoGeneratingColumnEventArgs e)
    {
        base.OnAutoGeneratingColumn(e);
        if (e.PropertyDescriptor is not PropertyDescriptor pd) return;

        var def = ColumnDefinitions.FirstOrDefault(d => d.Property == e.PropertyName);
        var attr = pd.Attributes[typeof(DataGridColumnAttribute)] as DataGridColumnAttribute;
        var display = pd.Attributes[typeof(DisplayAttribute)] as DisplayAttribute;
        var browsable = pd.Attributes[typeof(BrowsableAttribute)] as BrowsableAttribute;

        bool browse = def?.Browse ?? attr?.Browse ?? browsable?.Browsable ?? true;
        if (!browse) { e.Cancel = true; return; }
        if (ColumnVisibilityPredicate is Func<PropertyDescriptor, bool> pred && !pred(pd)) { e.Cancel = true; return; }

        var name = def?.Name ?? attr?.Name ?? display?.GetName();
        if (!string.IsNullOrEmpty(name)) e.Column.Header = name;

        int order = def?.Order ?? attr?.Order ?? display?.GetOrder() ?? -1;
        if (order >= 0) _attrOrder[e.Column] = order;

        if ((def?.ReadOnly ?? attr?.ReadOnly) == true) e.Column.IsReadOnly = true;
        var format = def?.StringFormat ?? attr?.StringFormat;
        if (format != null && e.Column is DataGridBoundColumn bc && bc.Binding is System.Windows.Data.Binding b)
            b.StringFormat = format;
        double width = def?.Width ?? attr?.Width ?? double.NaN;
        if (!double.IsNaN(width)) e.Column.Width = new DataGridLength(width);
    }

    protected override void OnAutoGeneratedColumns(EventArgs e)
    {
        base.OnAutoGeneratedColumns(e);
        if (_attrOrder.Count > 0)
        {
            int i = 0;
            foreach (var c in Columns.Where(c => _attrOrder.ContainsKey(c)).OrderBy(c => _attrOrder[c])) c.DisplayIndex = i++;
            foreach (var c in Columns.Where(c => !_attrOrder.ContainsKey(c))) c.DisplayIndex = i++;
        }
        _attrOrder.Clear();
    }

    #endregion

    #region Filter values auto-fill

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == ItemsSourceProperty && !ReferenceEquals(e.NewValue, _view))
        {
            _originalSource = e.NewValue as System.Collections.IEnumerable;
            Dispatcher.BeginInvoke(new Action(() => { RefreshFilterValues(); ApplyFilterView(); RefreshSummaries(); }));
        }
    }

    /// <summary>
    /// Автозаполнение списка значений фильтра из ItemsSource по binding-пути колонки
    /// (distinct + сортировка). Только UI: строки не фильтруются.
    /// </summary>
    private void RefreshFilterValues()
    {
        if ((_originalSource ?? ItemsSource) is not System.Collections.IEnumerable items) return;
        foreach (var column in Columns)
        {
            var kind = DataGridFilter.GetKind(column);
            if (kind == FilterKind.None || kind == FilterKind.Simple) continue;
            if (column is not DataGridBoundColumn bc ||
                bc.Binding is not System.Windows.Data.Binding b ||
                string.IsNullOrEmpty(b.Path?.Path)) continue;

            var seen = new List<object>();
            foreach (var item in items)
            {
                var v = ReadPath(item, b.Path.Path);
                if (v != null && !seen.Contains(v)) seen.Add(v);
            }
            seen.Sort((a, b2) => Comparer<object>.Default.Compare(a, b2));

            var state = DataGridFilter.GetState(column);
            SubscribeState(state);
            state.Values.Clear();
            foreach (var v in seen)
                state.Values.Add(new FilterValueItem(v, v is DateTime dt ? dt.ToShortDateString() : v.ToString()));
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

    #region Filter element styles

    /// <summary>Стиль полей ввода фильтра (popup и simple). null = implicit-стиль приложения (напр. MahApps).</summary>
    public static readonly DependencyProperty FilterTextBoxStyleProperty =
        DependencyProperty.Register(nameof(FilterTextBoxStyle), typeof(Style), typeof(DataGridEx), new FrameworkPropertyMetadata(null));
    public Style? FilterTextBoxStyle { get => (Style?)GetValue(FilterTextBoxStyleProperty); set => SetValue(FilterTextBoxStyleProperty, value); }

    /// <summary>Стиль галочек фильтра. null = implicit-стиль приложения.</summary>
    public static readonly DependencyProperty FilterCheckBoxStyleProperty =
        DependencyProperty.Register(nameof(FilterCheckBoxStyle), typeof(Style), typeof(DataGridEx), new FrameworkPropertyMetadata(null));
    public Style? FilterCheckBoxStyle { get => (Style?)GetValue(FilterCheckBoxStyleProperty); set => SetValue(FilterCheckBoxStyleProperty, value); }

    /// <summary>Стиль списка значений фильтра. null = implicit-стиль приложения.</summary>
    public static readonly DependencyProperty FilterListBoxStyleProperty =
        DependencyProperty.Register(nameof(FilterListBoxStyle), typeof(Style), typeof(DataGridEx), new FrameworkPropertyMetadata(null));
    public Style? FilterListBoxStyle { get => (Style?)GetValue(FilterListBoxStyleProperty); set => SetValue(FilterListBoxStyleProperty, value); }

    /// <summary>Стиль кнопок фильтра. null = implicit-стиль приложения.</summary>
    public static readonly DependencyProperty FilterButtonStyleProperty =
        DependencyProperty.Register(nameof(FilterButtonStyle), typeof(Style), typeof(DataGridEx), new FrameworkPropertyMetadata(null));
    public Style? FilterButtonStyle { get => (Style?)GetValue(FilterButtonStyleProperty); set => SetValue(FilterButtonStyleProperty, value); }

    #endregion

    #region Filter logic (ICollectionView)

    private System.Collections.IEnumerable? _originalSource;
    private System.Windows.Data.ListCollectionView? _view;
    private readonly HashSet<ColumnFilterState> _subscribedStates = new();

    private void SubscribeState(ColumnFilterState state)
    {
        if (_subscribedStates.Add(state))
            state.PropertyChanged += (_, _) => Dispatcher.BeginInvoke(ApplyFilterView);
    }

    private static string? GetPath(DataGridColumn column) =>
        column is DataGridBoundColumn bc && bc.Binding is System.Windows.Data.Binding b ? b.Path?.Path : null;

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

        var groupPaths = GroupByColumns.Select(GetPath).Where(p => !string.IsNullOrEmpty(p)).ToList();

        if (active.Count == 0 && groupPaths.Count == 0)
        {
            if (_view != null) { _view = null; GroupStyle.Clear(); ItemsSource = _originalSource; }
            RefreshSummaries();
            return;
        }

        if (_originalSource == null) return;
        var list = _originalSource as System.Collections.IList ?? _originalSource.Cast<object>().ToList();
        _view = new System.Windows.Data.ListCollectionView(list);
        _view.Filter = active.Count > 0 ? row => PassesAll(row, active) : null;
        _view.GroupDescriptions.Clear();
        foreach (var p in groupPaths)
            _view.GroupDescriptions.Add(new System.Windows.Data.PropertyGroupDescription(p));
        if (groupPaths.Count > 0) { if (GroupStyle.Count == 0) GroupStyle.Add(BuildGroupStyle()); }
        else GroupStyle.Clear();
        ItemsSource = _view;
        RefreshSummaries();
    }

    private static System.Windows.Controls.GroupStyle BuildGroupStyle()
    {
        var header = BuildGroupHeaderTemplate();

        // Контейнер группы: Expander даёт +/- и схлопывание (штатный GroupItem его не имеет).
        var ct = new ControlTemplate(typeof(System.Windows.Controls.GroupItem));
        var exp = new FrameworkElementFactory(typeof(GroupExpander));
        exp.SetValue(Expander.HeaderTemplateProperty, header);
        exp.SetBinding(Expander.HeaderProperty, new System.Windows.Data.Binding());
        var items = new FrameworkElementFactory(typeof(ItemsPresenter));
        items.SetValue(MarginProperty, new Thickness(16, 0, 0, 0));
        exp.AppendChild(items);
        ct.VisualTree = exp;

        var containerStyle = new Style(typeof(System.Windows.Controls.GroupItem));
        containerStyle.Setters.Add(new Setter(Control.TemplateProperty, ct));

        return new System.Windows.Controls.GroupStyle { HeaderTemplate = header, ContainerStyle = containerStyle };
    }

    private static DataTemplate BuildGroupHeaderTemplate()
    {
        var sp = new FrameworkElementFactory(typeof(StackPanel));
        sp.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        var name = new FrameworkElementFactory(typeof(TextBlock));
        name.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("Name"));
        name.SetValue(TextBlock.FontWeightProperty, FontWeights.Bold);
        name.SetValue(TextBlock.MarginProperty, new Thickness(4, 2, 4, 2));
        var count = new FrameworkElementFactory(typeof(TextBlock));
        count.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("ItemCount") { StringFormat = "({0})" });
        count.SetValue(TextBlock.MarginProperty, new Thickness(0, 2, 4, 2));
        count.SetValue(TextBlock.ForegroundProperty, System.Windows.Media.Brushes.Gray);
        sp.AppendChild(name);
        sp.AppendChild(count);

        var sub = new FrameworkElementFactory(typeof(GroupSubtotalsText));
        sp.AppendChild(sub);
        return new DataTemplate { VisualTree = sp };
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

    #region Grouping

    /// <summary>Показывать панель группировки над заголовком.</summary>
    public static readonly DependencyProperty ShowGroupPanelProperty =
        DependencyProperty.Register(nameof(ShowGroupPanel), typeof(bool), typeof(DataGridEx),
            new FrameworkPropertyMetadata(false));
    public bool ShowGroupPanel
    {
        get => (bool)GetValue(ShowGroupPanelProperty);
        set => SetValue(ShowGroupPanelProperty, value);
    }

    /// <summary>Показывать промежуточные итоги по столбцам в строке группы.</summary>
    public static readonly DependencyProperty ShowGroupSubtotalsProperty =
        DependencyProperty.Register(nameof(ShowGroupSubtotals), typeof(bool), typeof(DataGridEx),
            new FrameworkPropertyMetadata(false));
    public bool ShowGroupSubtotals
    {
        get => (bool)GetValue(ShowGroupSubtotalsProperty);
        set => SetValue(ShowGroupSubtotalsProperty, value);
    }

    /// <summary>Раскрыты ли группы по умолчанию (false = автоматически схлопывать при группировке).</summary>
    public static readonly DependencyProperty IsGroupExpandedProperty =
        DependencyProperty.Register(nameof(IsGroupExpanded), typeof(bool), typeof(DataGridEx),
            new FrameworkPropertyMetadata(true));
    public bool IsGroupExpanded
    {
        get => (bool)GetValue(IsGroupExpandedProperty);
        set => SetValue(IsGroupExpandedProperty, value);
    }

    private static readonly DependencyPropertyKey GroupByColumnsPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(GroupByColumns), typeof(ObservableCollection<DataGridColumn>), typeof(DataGridEx),
            new FrameworkPropertyMetadata(null));
    public static readonly DependencyProperty GroupByColumnsProperty = GroupByColumnsPropertyKey.DependencyProperty;
    /// <summary>Колонки-уровни группировки (по порядку). Перетаскивание/чипы управляют коллекцией.</summary>
    public ObservableCollection<DataGridColumn> GroupByColumns => (ObservableCollection<DataGridColumn>)GetValue(GroupByColumnsProperty);

    /// <summary>Добавить уровень группировки по колонке.</summary>
    public void GroupBy(DataGridColumn column)
    {
        if (!GroupByColumns.Contains(column)) GroupByColumns.Add(column);
    }

    /// <summary>Убрать уровень группировки.</summary>
    public void Ungroup(DataGridColumn column) => GroupByColumns.Remove(column);

    /// <summary>Команда удаления чипа группировки (параметр — колонка).</summary>
    public System.Windows.Input.ICommand UngroupCommand => _ungroupCommand ??= new RelayCommand(p => { if (p is DataGridColumn c) Ungroup(c); });
    private System.Windows.Input.ICommand? _ungroupCommand;

    private sealed class RelayCommand : System.Windows.Input.ICommand
    {
        private readonly Action<object?> _execute;
        public RelayCommand(Action<object?> execute) => _execute = execute;
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => _execute(parameter);
    }

    #endregion

    #region Grouping drag-drop

    private readonly HashSet<System.Windows.Controls.Primitives.Popup> _hookedPopups = new();

    /// <summary>Не выпускаем popup фильтра за правый/левый край окна грида.</summary>
    private void OnFilterPopupOpened(object? sender, EventArgs e)
    {
        if (sender is not System.Windows.Controls.Primitives.Popup popup) return;
        if (popup.TemplatedParent is not DataGridColumnHeader header) return;
        var window = Window.GetWindow(header);
        if (window == null) return;
        if (header.Template.FindName("PART_FilterButton", header) is not UIElement btn) return;

        double width = (popup.Child as FrameworkElement)?.DesiredSize.Width ?? 0;
        if (width <= 0) width = 240;
        double left = btn.TransformToAncestor(window).Transform(new Point(0, 0)).X;
        const double m = 8;
        double offset = 0;
        double overflow = left + width - (window.ActualWidth - m);
        if (overflow > 0) offset = -overflow;
        if (left + offset < m) offset = m - left;
        popup.HorizontalOffset = offset;
    }

    private const string ColumnDataFormat = "TiSoft.DataGridColumn";
    private DataGridColumn? _dragColumn;
    private Point _dragStart;

    private static DataGridColumn? HeaderColumnFrom(DependencyObject? src)
    {
        while (src != null)
        {
            if (src is DataGridColumnHeader h) return h.Column;
            src = System.Windows.Media.VisualTreeHelper.GetParent(src);
        }
        return null;
    }

    protected override void OnPreviewMouseLeftButtonDown(System.Windows.Input.MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        _dragColumn = HeaderColumnFrom(e.OriginalSource as DependencyObject);
        _dragStart = e.GetPosition(this);
    }

    protected override void OnPreviewMouseLeftButtonUp(System.Windows.Input.MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonUp(e);
        _dragColumn = null;
    }

    protected override void OnPreviewMouseMove(System.Windows.Input.MouseEventArgs e)
    {
        base.OnPreviewMouseMove(e);
        if (ShowGroupPanel && _dragColumn != null && e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
        {
            var pos = e.GetPosition(this);
            if ((pos - _dragStart).Length > SystemParameters.MinimumHorizontalDragDistance)
            {
                var col = _dragColumn;
                _dragColumn = null;
                DragDrop.DoDragDrop(this, new DataObject(ColumnDataFormat, col), DragDropEffects.Move);
                e.Handled = true;
            }
        }
    }

    private static void ColumnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(ColumnDataFormat) ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private void GroupPanelDragOver(object sender, DragEventArgs e) => ColumnDragOver(sender, e);

    private void GroupPanelDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(ColumnDataFormat) is DataGridColumn col) GroupBy(col);
        e.Handled = true;
    }

    private void HeadersDragOver(object sender, DragEventArgs e) => ColumnDragOver(sender, e);

    private void HeadersDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(ColumnDataFormat) is DataGridColumn col &&
            HeaderColumnFrom(e.OriginalSource as DependencyObject) is DataGridColumn target &&
            !ReferenceEquals(col, target))
        {
            col.DisplayIndex = target.DisplayIndex;
        }
        e.Handled = true;
    }

    #endregion

    #region Filter header sync

    private DataGridColumnHeadersPresenter? _headersPresenter;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        SyncFilterHeaders();
        if (GetTemplateChild("PART_GroupPanel") is UIElement panel)
        {
            panel.DragOver += GroupPanelDragOver;
            panel.Drop += GroupPanelDrop;
        }
    }

    private void OnHeaderGeneratorStatusChanged(object? sender, EventArgs e)
    {
        if (_headersPresenter?.ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
            Dispatcher.BeginInvoke(SyncFilterHeaders);
    }

    // Column у заголовка — CLR-property без уведомлений, поэтому зеркалируем attached
    // Kind/State с колонки на сам заголовок (DP заголовка уведомляет шаблон).
    // Презентер заголовков живёт во вложенном шаблоне ScrollViewer — ищем обходом дерева.
    private void SyncFilterHeaders()
    {
        if (_headersPresenter == null)
        {
            _headersPresenter = FindDescendant<DataGridColumnHeadersPresenter>(this);
            if (_headersPresenter != null)
            {
                _headersPresenter.ItemContainerGenerator.StatusChanged += OnHeaderGeneratorStatusChanged;
                _headersPresenter.AllowDrop = true;
                _headersPresenter.DragOver += HeadersDragOver;
                _headersPresenter.Drop += HeadersDrop;
            }
        }
        if (_headersPresenter == null) return;
        SyncHeadersUnder(_headersPresenter);
    }

    private static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match) return match;
            if (FindDescendant<T>(child) is T deeper) return deeper;
        }
        return null;
    }

    private void SyncHeadersUnder(DependencyObject root)
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is DataGridColumnHeader header && header.Column is DataGridColumn column)
            {
                var kind = DataGridFilter.GetKind(column);
                DataGridFilter.SetKind(header, kind);
                if (kind != FilterKind.None)
                    DataGridFilter.SetState(header, DataGridFilter.GetState(column));
                if (header.Template != null)
                {
                    if (header.Template.FindName("PART_FilterPanel", header) is FrameworkElement panel)
                        panel.DataContext = kind != FilterKind.None ? DataGridFilter.GetState(column) : null;
                    if (header.Template.FindName("PART_FilterHint", header) is System.Windows.Controls.TextBlock hint)                        hint.Text = kind switch
                        {
                            FilterKind.Number => "Число или диапазон: 10..20, ..20, 10.. (также 10-20). Галочки — выбор значений; поле — доп. условие (И).",
                            FilterKind.Date => "Дата или диапазон: 15.01.2026, 01.01.2026..31.01.2026, ..31.01.2026. Галочки — выбор; поле — доп. условие (И).",
                            _ => "Поиск по подстроке (без учёта регистра). Галочки — выбор значений; поле — доп. условие (И).",
                        };
                    if (header.Template.FindName("PART_DateRange", header) is UIElement dr)
                        dr.Visibility = kind == FilterKind.Date ? Visibility.Visible : Visibility.Collapsed;
                    if (header.Template.FindName("PART_FilterButton", header) is UIElement btn)
                        btn.Visibility = kind != FilterKind.None && kind != FilterKind.Simple ? Visibility.Visible : Visibility.Collapsed;
                    if (header.Template.FindName("PART_SimpleFilter", header) is System.Windows.Controls.TextBox simple)
                    {
                        simple.Visibility = kind == FilterKind.Simple ? Visibility.Visible : Visibility.Collapsed;
                        if (kind == FilterKind.Simple)
                            simple.SetBinding(System.Windows.Controls.TextBox.TextProperty, new System.Windows.Data.Binding(nameof(ColumnFilterState.SearchText))
                            {
                                Source = DataGridFilter.GetState(column),
                                Mode = System.Windows.Data.BindingMode.TwoWay,
                                UpdateSourceTrigger = System.Windows.Data.UpdateSourceTrigger.PropertyChanged,
                            });
                    }
                    if (header.Template.FindName("PART_FilterPopup", header) is System.Windows.Controls.Primitives.Popup popup && _hookedPopups.Add(popup))
                        popup.Opened += OnFilterPopupOpened;
                }
            }
            SyncHeadersUnder(child);
        }
    }

    #endregion

    #region FooterCells

    private static readonly DependencyPropertyKey FooterCellsPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(FooterCells),
            typeof(ObservableCollection<DataGridFooterCell>),
            typeof(DataGridEx),
            new FrameworkPropertyMetadata(null));

    /// <summary>Коллекция ячеек футера (read-only DP, изменяемая коллекция).</summary>
    public static readonly DependencyProperty FooterCellsProperty = FooterCellsPropertyKey.DependencyProperty;

    /// <summary>
    /// Ячейки футера. Каждая ячейка привязана к колонке (<see cref="DataGridFooterCell.ColumnIndex"/>)
    /// и может перекрывать несколько колонок (<see cref="DataGridFooterCell.ColumnSpan"/>).
    /// </summary>
    public ObservableCollection<DataGridFooterCell> FooterCells =>
        (ObservableCollection<DataGridFooterCell>)GetValue(FooterCellsProperty);

    #endregion

    #region FooterVisibility

    /// <summary>Видимость футера. Пустой футер не занимает места (высота 0).</summary>
    public static readonly DependencyProperty FooterVisibilityProperty =
        DependencyProperty.Register(
            nameof(FooterVisibility),
            typeof(Visibility),
            typeof(DataGridEx),
            new FrameworkPropertyMetadata(Visibility.Visible));

    /// <inheritdoc cref="FooterVisibilityProperty"/>
    public Visibility FooterVisibility
    {
        get => (Visibility)GetValue(FooterVisibilityProperty);
        set => SetValue(FooterVisibilityProperty, value);
    }

    #endregion

    #region FooterCellStyle

    /// <summary>
    /// Общий стиль ячеек футера (аналог <see cref="DataGrid.CellStyle"/>).
    /// Применяется к ячейкам без собственного стиля; как и CellStyle, должен быть
    /// основан на стандартном стиле DataGridFooterCell (BasedOn), чтобы сохранить шаблон.
    /// </summary>
    public static readonly DependencyProperty FooterCellStyleProperty =
        DependencyProperty.Register(
            nameof(FooterCellStyle),
            typeof(Style),
            typeof(DataGridEx),
            new FrameworkPropertyMetadata(null, OnFooterCellStyleChanged));

    /// <inheritdoc cref="FooterCellStyleProperty"/>
    public Style? FooterCellStyle
    {
        get => (Style?)GetValue(FooterCellStyleProperty);
        set => SetValue(FooterCellStyleProperty, value);
    }

    private static void OnFooterCellStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var grid = (DataGridEx)d;
        foreach (DataGridFooterCell cell in grid.FooterCells)
        {
            // Снимаем стиль, который мы сами применили ранее, чтобы применить новый.
            if (e.OldValue != null && cell.ReadLocalValue(StyleProperty) == e.OldValue)
            {
                cell.ClearValue(StyleProperty);
            }
            ApplyFooterCellStyle(grid, cell);
        }
    }

    internal static void ApplyFooterCellStyle(DataGridEx grid, DataGridFooterCell cell)
    {
        if (grid.FooterCellStyle is Style style &&
            cell.ReadLocalValue(StyleProperty) == DependencyProperty.UnsetValue)
        {
            cell.Style = style;
        }
    }

    #endregion
}