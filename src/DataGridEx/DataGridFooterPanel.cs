// DataGridEx — WPF DataGrid с исправлениями и расширениями.
// Основано на исходниках dotnet/wpf (MIT, .NET Foundation).

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DataGridEx;

/// <summary>
/// Панель раскладки ячеек футера. Без виртуализации (ячеек мало, логики нет).
/// Математика зеркалит DataGridCellsPanel: ширина ячейки = сумма ActualWidth
/// перекрываемых колонок в display-порядке; незамороженные стартуют с
/// -CellsPanelHorizontalOffset, замороженные — с +HorizontalOffset
/// (компенсация сдвига ленты презентером).
/// </summary>
public class DataGridFooterPanel : Panel
{
    private DataGrid? FindDataGrid()
    {
        DependencyObject? current = this;
        while (current != null)
        {
            if (current is DataGrid dataGrid)
            {
                return dataGrid;
            }
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }

    private DataGridFooterPresenter? FindPresenter()
    {
        // Как DataGridCellsPanel.ParentPresenter: панель -> ItemsPresenter -> презентер.
        return (TemplatedParent as FrameworkElement)?.TemplatedParent as DataGridFooterPresenter;
    }

    /// <summary>Сумма ActualWidth видимых колонок (аналог DataGrid.CellsPanelActualWidth).</summary>
    internal static double TotalColumnsWidth(DataGrid dataGrid)
    {
        double sum = 0d;
        foreach (DataGridColumn column in dataGrid.Columns)
        {
            if (column.Visibility == Visibility.Visible)
            {
                sum += column.ActualWidth;
            }
        }
        return sum;
    }

    /// <summary>
    /// Стартовые X и ширины для каждого display-слота. Скрытые колонки занимают
    /// слот, но не дают ширины (как в DataGridCellsPanel).
    /// </summary>
    private static DataGridColumn?[] BuildDisplayOrder(DataGrid dataGrid, out double[] widths)
    {
        int count = dataGrid.Columns.Count;
        var byDisplay = new DataGridColumn?[count];
        foreach (DataGridColumn column in dataGrid.Columns)
        {
            int displayIndex = column.DisplayIndex;
            if (displayIndex >= 0 && displayIndex < count)
            {
                byDisplay[displayIndex] = column;
            }
        }
        widths = new double[count];
        for (int i = 0; i < count; i++)
        {
            DataGridColumn? column = byDisplay[i];
            widths[i] = column != null && column.Visibility == Visibility.Visible ? column.ActualWidth : 0d;
        }
        return byDisplay;
    }

    private static double SpanWidth(double[] widths, int start, int span) =>
        widths.Skip(start).Take(span).Sum();

    /// <summary>Ширина ячейки: сумма ширин перекрываемых display-слотов (с усечением по концу).</summary>
    private static double CellWidth(DataGridFooterCell cell, DataGrid dataGrid, double[] widths)
    {
        int columnIndex = cell.ColumnIndex;
        if (columnIndex < 0 || columnIndex >= dataGrid.Columns.Count)
        {
            return 0d;
        }
        DataGridColumn anchor = dataGrid.Columns[columnIndex];
        int displayIndex = anchor.DisplayIndex;
        if (displayIndex < 0 || displayIndex >= widths.Length || anchor.Visibility != Visibility.Visible)
        {
            return 0d;
        }
        double width = 0d;
        int end = Math.Min(widths.Length, displayIndex + cell.ColumnSpan);
        for (int i = displayIndex; i < end; i++)
        {
            width += widths[i];
        }
        return width;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        DataGrid? dataGrid = FindDataGrid();
        if (dataGrid == null)
        {
            return new Size(0d, 0d);
        }

        BuildDisplayOrder(dataGrid, out double[] widths);

        double maxHeight = 0d;
        foreach (UIElement child in InternalChildren)
        {
            if (child is DataGridFooterCell cell)
            {
                double width = CellWidth(cell, dataGrid, widths);
                cell.Measure(width > 0d ? new Size(width, double.PositiveInfinity) : new Size(0d, 0d));
                if (width > 0d)
                {
                    maxHeight = Math.Max(maxHeight, cell.DesiredSize.Height);
                }
            }
        }

        return new Size(TotalColumnsWidth(dataGrid), maxHeight);
    }

    /// <summary>
    /// Раскладка зеркалит ArrangeChild из DataGridCellsPanel (upstream): это state machine.
    /// Замороженные слоты стоят на offset + накопленная ширина; незамороженные стартуют
    /// с -CellsPanelHorizontalOffset, но ячейка, заехавшая под замороженную зону,
    /// выталкивается к её краю и клипается. Ячейка со span, пересекающая границу
    /// заморозки, ведёт себя как незамороженная (скроллится и клипается у края).
    /// </summary>
    protected override Size ArrangeOverride(Size finalSize)
    {
        DataGrid? dataGrid = FindDataGrid();
        if (dataGrid == null)
        {
            return finalSize;
        }

        double offset = FindPresenter()?.HorizontalOffset ?? 0d;
        double cellsPanelOffset = dataGrid.CellsPanelHorizontalOffset;
        double viewportStartX = offset - cellsPanelOffset;
        int frozenCount = dataGrid.FrozenColumnCount;

        DataGridColumn?[] byDisplay = BuildDisplayOrder(dataGrid, out double[] widths);
        int count = widths.Length;
        double frozenEdge = offset + SpanWidth(widths, 0, Math.Min(frozenCount, count));

        // Ячейки по display-слоту обработки: якорь, а для пересекающих границу
        // заморозки — первый незамороженный слот (ячейка скроллится своим «хвостом»).
        var cellByDisplay = new Dictionary<int, (DataGridFooterCell Cell, int Anchor)>();
        var invalidCells = new List<DataGridFooterCell>();
        foreach (UIElement child in InternalChildren)
        {
            if (child is not DataGridFooterCell cell)
            {
                continue;
            }
            cell.Clip = null;
            int columnIndex = cell.ColumnIndex;
            if (columnIndex < 0 || columnIndex >= dataGrid.Columns.Count)
            {
                invalidCells.Add(cell);
                continue;
            }
            DataGridColumn anchor = dataGrid.Columns[columnIndex];
            int displayIndex = anchor.DisplayIndex;
            if (displayIndex < 0 || displayIndex >= count || anchor.Visibility != Visibility.Visible)
            {
                invalidCells.Add(cell);
                continue;
            }
            int spanEnd = Math.Min(count, displayIndex + cell.ColumnSpan);
            int key = displayIndex < frozenCount && spanEnd > frozenCount ? frozenCount : displayIndex;
            if (!cellByDisplay.ContainsKey(key))
            {
                cellByDisplay[key] = (cell, displayIndex);
            }
            else
            {
                invalidCells.Add(cell);
            }
        }

        double childHeight = finalSize.Height;
        double nextFrozenStart = offset;
        double nextNonFrozenStart = -cellsPanelOffset;
        var consumed = new bool[count];

        for (int i = 0; i < count; i++)
        {
            double columnWidth = widths[i];
            bool isFrozenSlot = i < frozenCount;
            if (isFrozenSlot)
            {
                nextFrozenStart += columnWidth;
            }
            if (consumed[i])
            {
                continue;
            }

            if (cellByDisplay.TryGetValue(i, out var entry))
            {
                DataGridFooterCell cell = entry.Cell;
                int anchor = entry.Anchor;
                int spanEnd = Math.Min(count, anchor + cell.ColumnSpan);
                for (int j = anchor; j < spanEnd; j++)
                {
                    consumed[j] = true;
                }

                if (spanEnd <= frozenCount)
                {
                    // Целиком в замороженной зоне: фиксирована.
                    double width = SpanWidth(widths, i, spanEnd - i);
                    cell.Arrange(new Rect(nextFrozenStart - columnWidth, 0d, width, childHeight));
                }
                else
                {
                    // Левая часть (в замороженной зоне) + скроллящийся хвост.
                    double leftPart = SpanWidth(widths, anchor, i - anchor);
                    double tailWidth = SpanWidth(widths, i, spanEnd - i);
                    (double tailX, double chopped) = ArrangeNonFrozen(
                        tailWidth, ref nextNonFrozenStart, viewportStartX, frozenEdge);
                    double fullWidth = leftPart + tailWidth;
                    if (chopped > 0d)
                    {
                        cell.Clip = new RectangleGeometry(new Rect(
                            chopped + leftPart, 0d, fullWidth - chopped - leftPart, childHeight));
                    }
                    cell.Arrange(new Rect(tailX - leftPart, 0d, fullWidth, childHeight));
                }
            }
            else if (!isFrozenSlot && columnWidth > 0d)
            {
                // Колонка без ячейки футера: state machine всё равно advancing.
                AdvanceNonFrozen(columnWidth, ref nextNonFrozenStart, viewportStartX, frozenEdge);
            }
        }

        foreach (DataGridFooterCell cell in invalidCells)
        {
            cell.Arrange(new Rect(0d, 0d, 0d, 0d));
        }

        return finalSize;
    }

    /// <summary>Ветви ArrangeChild для незамороженного «хвоста»; возвращает X и величину клипа.</summary>
    private static (double X, double Chopped) ArrangeNonFrozen(double width,
        ref double nextNonFrozenStart, double viewportStartX, double frozenEdge)
    {
        double x;
        double chopped = 0d;
        if (nextNonFrozenStart <= viewportStartX)
        {
            if (nextNonFrozenStart + width <= viewportStartX)
            {
                // Полностью уехало под заморозку — arrange за кадром (клип презентера).
                x = nextNonFrozenStart;
                nextNonFrozenStart += width;
            }
            else
            {
                chopped = viewportStartX - nextNonFrozenStart;
                if (chopped == 0d)
                {
                    x = frozenEdge;
                    nextNonFrozenStart = frozenEdge + width;
                }
                else
                {
                    x = frozenEdge - chopped;
                    nextNonFrozenStart = frozenEdge + (width - chopped);
                }
            }
        }
        else
        {
            x = nextNonFrozenStart;
            nextNonFrozenStart += width;
        }
        return (x, chopped);
    }

    /// <summary>То же движение state machine для колонки без ячейки.</summary>
    private static void AdvanceNonFrozen(double width,
        ref double nextNonFrozenStart, double viewportStartX, double frozenEdge)
    {
        if (nextNonFrozenStart <= viewportStartX)
        {
            if (nextNonFrozenStart + width <= viewportStartX)
            {
                nextNonFrozenStart += width;
            }
            else
            {
                double chopped = viewportStartX - nextNonFrozenStart;
                nextNonFrozenStart = frozenEdge + (width - chopped);
            }
        }
        else
        {
            nextNonFrozenStart += width;
        }
    }
}