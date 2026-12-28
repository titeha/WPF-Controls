// Ti-Soft.Avalonia.DataGridEx — презентер футера (порт WPF DataGridFooterPresenter).
// Горизонтальный offset биндится в шаблоне к Value PART_HorizontalScrollbar
// (публичная точка синхронизации: DataGrid.HorizontalOffset — internal).

using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.VisualTree;

namespace TiSoft.Avalonia.Controls;

/// <summary>
/// Презентер футера: лента ячеек <see cref="DataGridFooterCell"/>, зафиксированная
/// по вертикали и синхронная с колонками по горизонтали. Размещается в шаблоне
/// <see cref="DataGridEx"/> между строками и горизонтальным скроллом.
/// </summary>
public class DataGridFooterPresenter : ItemsControl
{
    /// <summary>Горизонтальный offset прокрутки (binding на Value горизонтального скроллбара грида).</summary>
    public static readonly StyledProperty<double> HorizontalOffsetProperty =
        AvaloniaProperty.Register<DataGridFooterPresenter, double>(nameof(HorizontalOffset));

    public double HorizontalOffset
    {
        get => GetValue(HorizontalOffsetProperty);
        set => SetValue(HorizontalOffsetProperty, value);
    }

    private DataGrid? _watchedGrid;
    private readonly List<DataGridColumn> _watchedColumns = new();
    private (int Count, double Width, int DisplaySum, int Frozen, double Offset) _layoutSignature;

    public DataGridFooterPresenter()
    {
        ItemsPanel = new FuncTemplate<Panel?>(() => new DataGridFooterPanel());
        Focusable = false;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == HorizontalOffsetProperty)
            InvalidateFooterLayout();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        StartWatching();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopWatching();
        base.OnDetachedFromVisualTree(e);
    }

    private void StartWatching()
    {
        StopWatching();
        _watchedGrid = this.GetVisualAncestors().OfType<DataGrid>().FirstOrDefault();
        if (_watchedGrid == null) return;

        _watchedGrid.Columns.CollectionChanged += OnColumnsCollectionChanged;
        foreach (var column in _watchedGrid.Columns) WatchColumn(column);
        // DisplayIndex — CLR-свойство без Avalonia-уведомлений; грид сообщает о смене порядка событиями.
        _watchedGrid.ColumnDisplayIndexChanged += OnColumnOrderChanged;
        _watchedGrid.ColumnReordered += OnColumnOrderChanged;
        // ActualWidth меняется при авто-сайзинге и ресайзе без смены свойств колонки —
        // отслеживаем завершение layout с защитой от цикла (сигнатура).
        _watchedGrid.LayoutUpdated += OnGridLayoutUpdated;
        _layoutSignature = ComputeSignature();
    }

    private void StopWatching()
    {
        if (_watchedGrid != null)
        {
            _watchedGrid.Columns.CollectionChanged -= OnColumnsCollectionChanged;
            _watchedGrid.ColumnDisplayIndexChanged -= OnColumnOrderChanged;
            _watchedGrid.ColumnReordered -= OnColumnOrderChanged;
            _watchedGrid.LayoutUpdated -= OnGridLayoutUpdated;
            _watchedGrid = null;
        }
        foreach (var column in _watchedColumns) column.PropertyChanged -= OnColumnPropertyChanged;
        _watchedColumns.Clear();
    }

    private void WatchColumn(DataGridColumn column)
    {
        column.PropertyChanged += OnColumnPropertyChanged;
        _watchedColumns.Add(column);
    }

    private void OnColumnsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            foreach (var column in _watchedColumns.ToArray()) column.PropertyChanged -= OnColumnPropertyChanged;
            _watchedColumns.Clear();
            if (_watchedGrid != null)
                foreach (var column in _watchedGrid.Columns) WatchColumn(column);
        }
        else
        {
            if (e.OldItems != null)
                foreach (DataGridColumn column in e.OldItems)
                {
                    column.PropertyChanged -= OnColumnPropertyChanged;
                    _watchedColumns.Remove(column);
                }
            if (e.NewItems != null)
                foreach (DataGridColumn column in e.NewItems) WatchColumn(column);
        }
        InvalidateFooterLayout();
    }

    private void OnColumnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e) => InvalidateFooterLayout();

    private void OnColumnOrderChanged(object? sender, DataGridColumnEventArgs e) => InvalidateFooterLayout();

    private void OnGridLayoutUpdated(object? sender, EventArgs e)
    {
        var signature = ComputeSignature();
        if (signature != _layoutSignature)
        {
            _layoutSignature = signature;
            InvalidateFooterLayout();
        }
    }

    private (int, double, int, int, double) ComputeSignature()
    {
        if (_watchedGrid == null) return default;
        double width = 0;
        int displaySum = 0;
        foreach (var column in _watchedGrid.Columns)
        {
            if (column.IsVisible) width += column.ActualWidth;
            displaySum += column.DisplayIndex;
        }
        return (_watchedGrid.Columns.Count, width, displaySum, _watchedGrid.FrozenColumnCount, HorizontalOffset);
    }

    private void InvalidateFooterLayout()
    {
        InvalidateMeasure();
        InvalidateArrange();
        if (this.GetVisualDescendants().OfType<DataGridFooterPanel>().FirstOrDefault() is { } panel)
        {
            panel.InvalidateMeasure();
            panel.InvalidateArrange();
        }
    }
}