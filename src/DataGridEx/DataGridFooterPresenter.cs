// DataGridEx — WPF DataGrid с исправлениями и расширениями.
// Основано на исходниках dotnet/wpf (MIT, .NET Foundation).
// Механика Measure/Arrange/GetLayoutClip зеркалит DataGridColumnHeadersPresenter
// из dotnet/wpf (release/8.0): лента сдвигается на -HorizontalOffset и всегда клипается.

using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DataGridEx;

/// <summary>
/// Презентер футера: лента ячеек <see cref="DataGridFooterCell"/>, зафиксированная
/// по вертикали и синхронная с колонками по горизонтали. Размещается в шаблоне
/// <see cref="DataGridEx"/> между таблицей и горизонтальным скроллом.
/// <see cref="HorizontalOffset"/> привязывается к ContentHorizontalOffset ScrollViewer'а.
/// </summary>
public class DataGridFooterPresenter : ItemsControl
{
    private static readonly DependencyPropertyDescriptor[] ColumnDescriptors =
    {
        DependencyPropertyDescriptor.FromProperty(DataGridColumn.ActualWidthProperty, typeof(DataGridColumn)),
        DependencyPropertyDescriptor.FromProperty(DataGridColumn.VisibilityProperty, typeof(DataGridColumn)),
        DependencyPropertyDescriptor.FromProperty(DataGridColumn.DisplayIndexProperty, typeof(DataGridColumn)),
    };

    private DataGrid? _watchedGrid;
    private readonly List<DataGridColumn> _watchedColumns = new();

    static DataGridFooterPresenter()
    {
        Type ownerType = typeof(DataGridFooterPresenter);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        FocusableProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));

        var factory = new FrameworkElementFactory(typeof(DataGridFooterPanel));
        ItemsPanelProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(new ItemsPanelTemplate(factory)));
    }

    public DataGridFooterPresenter()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    #region HorizontalOffset

    /// <summary>
    /// Горизонтальный offset прокрутки (binding на ContentHorizontalOffset ScrollViewer'а
    /// в шаблоне DataGridEx). Лента arrange'ится на -HorizontalOffset.
    /// </summary>
    public static readonly DependencyProperty HorizontalOffsetProperty =
        DependencyProperty.Register(
            nameof(HorizontalOffset),
            typeof(double),
            typeof(DataGridFooterPresenter),
            new FrameworkPropertyMetadata(
                0d,
                FrameworkPropertyMetadataOptions.AffectsArrange,
                OnHorizontalOffsetChanged));

    /// <inheritdoc cref="HorizontalOffsetProperty"/>
    public double HorizontalOffset
    {
        get => (double)GetValue(HorizontalOffsetProperty);
        set => SetValue(HorizontalOffsetProperty, value);
    }

    private static void OnHorizontalOffsetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Позиции замороженных ячеек зависят от offset — панели нужен повторный arrange.
        ((DataGridFooterPresenter)d).FindPanel()?.InvalidateArrange();
    }

    #endregion

    #region Layout (зеркало DataGridColumnHeadersPresenter)

    protected override Size MeasureOverride(Size availableSize)
    {
        Size childConstraint = availableSize;
        childConstraint.Width = double.PositiveInfinity;

        Size desiredSize = base.MeasureOverride(childConstraint);
        desiredSize.Width = Math.Min(availableSize.Width, desiredSize.Width);
        return desiredSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (VisualTreeHelper.GetChildrenCount(this) > 0 &&
            VisualTreeHelper.GetChild(this, 0) is UIElement child)
        {
            Rect childRect = new Rect(finalSize);
            double totalWidth = FindDataGrid() is DataGrid dataGrid
                ? DataGridFooterPanel.TotalColumnsWidth(dataGrid)
                : 0d;
            childRect.X = -HorizontalOffset;
            childRect.Width = Math.Max(finalSize.Width, totalWidth);
            child.Arrange(childRect);
        }
        return finalSize;
    }

    /// <summary>Всегда клипаем по собственному размеру, независимо от ClipToBounds (как заголовок).</summary>
    protected override Geometry GetLayoutClip(Size layoutSlotSize)
    {
        var clip = new RectangleGeometry(new Rect(RenderSize));
        clip.Freeze();
        return clip;
    }

    #endregion

    #region Containers

    protected override DependencyObject GetContainerForItemOverride() => new DataGridFooterCell();

    protected override bool IsItemItsOwnContainerOverride(object item) => item is DataGridFooterCell;

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is DataGridFooterCell cell)
        {
            if (!ReferenceEquals(cell, item))
            {
                cell.Content = item;
            }
            if (FindDataGridEx() is DataGridEx grid)
            {
                DataGridEx.ApplyFooterCellStyle(grid, cell);
            }
        }
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        // Ячейка-итем принадлежит пользователю — её свойства не очищаем.
        if (!ReferenceEquals(element, item))
        {
            base.ClearContainerForItemOverride(element, item);
        }
    }

    #endregion

    #region Column watching

    private void OnLoaded(object sender, RoutedEventArgs e) => StartWatching();

    private void OnUnloaded(object sender, RoutedEventArgs e) => StopWatching();

    private void StartWatching()
    {
        StopWatching();
        _watchedGrid = FindDataGrid();
        if (_watchedGrid == null)
        {
            return;
        }
        _watchedGrid.Columns.CollectionChanged += OnColumnsCollectionChanged;
        foreach (DataGridColumn column in _watchedGrid.Columns)
        {
            WatchColumn(column);
        }
    }

    private void StopWatching()
    {
        if (_watchedGrid != null)
        {
            _watchedGrid.Columns.CollectionChanged -= OnColumnsCollectionChanged;
            _watchedGrid = null;
        }
        foreach (DataGridColumn column in _watchedColumns)
        {
            UnwatchColumn(column);
        }
        _watchedColumns.Clear();
    }

    private void WatchColumn(DataGridColumn column)
    {
        foreach (DependencyPropertyDescriptor descriptor in ColumnDescriptors)
        {
            descriptor.AddValueChanged(column, OnColumnPropertyChanged);
        }
        _watchedColumns.Add(column);
    }

    private void UnwatchColumn(DataGridColumn column)
    {
        foreach (DependencyPropertyDescriptor descriptor in ColumnDescriptors)
        {
            descriptor.RemoveValueChanged(column, OnColumnPropertyChanged);
        }
        _watchedColumns.Remove(column);
    }

    private void OnColumnsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            foreach (DataGridColumn column in _watchedColumns.ToArray())
            {
                UnwatchColumn(column);
            }
            if (_watchedGrid != null)
            {
                foreach (DataGridColumn column in _watchedGrid.Columns)
                {
                    WatchColumn(column);
                }
            }
        }
        else
        {
            if (e.OldItems != null)
            {
                foreach (DataGridColumn column in e.OldItems)
                {
                    UnwatchColumn(column);
                }
            }
            if (e.NewItems != null)
            {
                foreach (DataGridColumn column in e.NewItems)
                {
                    WatchColumn(column);
                }
            }
        }
        InvalidateFooterLayout();
    }

    private void OnColumnPropertyChanged(object? sender, EventArgs e) => InvalidateFooterLayout();

    private void InvalidateFooterLayout()
    {
        InvalidateMeasure();
        InvalidateArrange();
        if (FindPanel() is DataGridFooterPanel panel)
        {
            panel.InvalidateMeasure();
            panel.InvalidateArrange();
        }
    }

    #endregion

    #region Visual tree helpers

    private DataGrid? FindDataGrid() => FindAncestor<DataGrid>(this);

    private DataGridEx? FindDataGridEx() => FindAncestor<DataGridEx>(this);

    private static T? FindAncestor<T>(DependencyObject start) where T : DependencyObject
    {
        DependencyObject? current = VisualTreeHelper.GetParent(start);
        while (current != null)
        {
            if (current is T match)
            {
                return match;
            }
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }

    private DataGridFooterPanel? FindPanel() => FindDescendant<DataGridFooterPanel>(this);

    private static T? FindDescendant<T>(DependencyObject start) where T : DependencyObject
    {
        int count = VisualTreeHelper.GetChildrenCount(start);
        for (int i = 0; i < count; i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(start, i);
            if (child is T match)
            {
                return match;
            }
            if (FindDescendant<T>(child) is T deeper)
            {
                return deeper;
            }
        }
        return null;
    }

    #endregion
}