// Ti-Soft.Avalonia.DataGridEx — панель раскладки ячеек футера.
// Математика зеркалит DataGridColumnHeadersPresenter (Avalonia.Controls.DataGrid):
// замороженные слоты от 0, скроллящиеся от -HorizontalOffset с клипом у замороженной кромки.
// Спаны и state machine граничных ячеек портированы из WPF DataGridFooterPanel.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace TiSoft.Avalonia.Controls;

/// <summary>
/// Панель раскладки ячеек футера. Без виртуализации (ячеек мало).
/// Ширина ячейки = сумма ActualWidth перекрываемых колонок в display-порядке.
/// </summary>
public class DataGridFooterPanel : Panel
{
    private DataGrid? FindGrid() => this.GetVisualAncestors().OfType<DataGrid>().FirstOrDefault();

    private DataGridFooterPresenter? FindPresenter() =>
        this.GetVisualAncestors().OfType<DataGridFooterPresenter>().FirstOrDefault();

    /// <summary>Сумма ActualWidth видимых колонок.</summary>
    private static double TotalColumnsWidth(DataGrid grid)
    {
        double sum = 0;
        foreach (var column in grid.Columns)
            if (column.IsVisible) sum += column.ActualWidth;
        return sum;
    }

    /// <summary>
    /// Стартовые ширины для каждого display-слота. Скрытые колонки занимают слот,
    /// но не дают ширины (как в раскладке заголовков).
    /// </summary>
    private static DataGridColumn?[] BuildDisplayOrder(DataGrid grid, out double[] widths)
    {
        int count = grid.Columns.Count;
        var byDisplay = new DataGridColumn?[count];
        foreach (var column in grid.Columns)
        {
            int displayIndex = column.DisplayIndex;
            if (displayIndex >= 0 && displayIndex < count)
                byDisplay[displayIndex] = column;
        }
        widths = new double[count];
        for (int i = 0; i < count; i++)
            widths[i] = byDisplay[i] is { IsVisible: true } column ? column.ActualWidth : 0;
        return byDisplay;
    }

    private static double SpanWidth(double[] widths, int start, int span)
    {
        double sum = 0;
        int end = Math.Min(widths.Length, start + span);
        for (int i = Math.Max(0, start); i < end; i++) sum += widths[i];
        return sum;
    }

    /// <summary>Ширина ячейки: сумма ширин перекрываемых display-слотов (с усечением по концу).</summary>
    private static double CellWidth(DataGridFooterCell cell, DataGrid grid, double[] widths)
    {
        int columnIndex = cell.ColumnIndex;
        if (columnIndex < 0 || columnIndex >= grid.Columns.Count) return 0;
        var anchor = grid.Columns[columnIndex];
        int displayIndex = anchor.DisplayIndex;
        if (displayIndex < 0 || displayIndex >= widths.Length || !anchor.IsVisible) return 0;
        return SpanWidth(widths, displayIndex, cell.ColumnSpan);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var grid = FindGrid();
        if (grid == null) return default;

        BuildDisplayOrder(grid, out var widths);

        double maxHeight = 0;
        foreach (var child in Children)
        {
            if (child is DataGridFooterCell cell)
            {
                double width = CellWidth(cell, grid, widths);
                cell.Measure(width > 0 ? new Size(width, double.PositiveInfinity) : new Size(0, 0));
                if (width > 0) maxHeight = Math.Max(maxHeight, cell.DesiredSize.Height);
            }
        }

        return new Size(TotalColumnsWidth(grid), maxHeight);
    }

    /// <summary>
    /// Раскладка: замороженные ячейки фиксированы; скроллящиеся стартуют с -HorizontalOffset.
    /// Ячейка со span, пересекающая границу заморозки, скроллится своим «хвостом»
    /// и клипается у замороженной кромки (как в WPF-версии).
    /// </summary>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var grid = FindGrid();
        if (grid == null) return finalSize;

        double offset = FindPresenter()?.HorizontalOffset ?? 0;
        BuildDisplayOrder(grid, out var widths);
        int count = widths.Length;
        int frozenCount = Math.Min(grid.FrozenColumnCount, count);
        double frozenWidth = SpanWidth(widths, 0, frozenCount);
        // В координатах Avalonia скроллящаяся зона начинается у замороженной кромки.
        double viewportStartX = frozenWidth;
        double frozenEdge = frozenWidth;

        var cellByDisplay = new Dictionary<int, (DataGridFooterCell Cell, int Anchor)>();
        var invalidCells = new List<DataGridFooterCell>();
        foreach (var child in Children)
        {
            if (child is not DataGridFooterCell cell) continue;
            cell.Clip = null;
            int columnIndex = cell.ColumnIndex;
            if (columnIndex < 0 || columnIndex >= grid.Columns.Count) { invalidCells.Add(cell); continue; }
            var anchor = grid.Columns[columnIndex];
            int displayIndex = anchor.DisplayIndex;
            if (displayIndex < 0 || displayIndex >= count || !anchor.IsVisible) { invalidCells.Add(cell); continue; }
            int spanEnd = Math.Min(count, displayIndex + cell.ColumnSpan);
            int key = displayIndex < frozenCount && spanEnd > frozenCount ? frozenCount : displayIndex;
            if (!cellByDisplay.TryAdd(key, (cell, displayIndex))) invalidCells.Add(cell);
        }

        double childHeight = finalSize.Height;
        double nextFrozenStart = 0;
        double nextNonFrozenStart = -offset;
        var consumed = new bool[count];

        for (int i = 0; i < count; i++)
        {
            double columnWidth = widths[i];
            bool isFrozenSlot = i < frozenCount;
            if (isFrozenSlot) nextFrozenStart += columnWidth;
            if (consumed[i]) continue;

            if (cellByDisplay.TryGetValue(i, out var entry))
            {
                var cell = entry.Cell;
                int anchor = entry.Anchor;
                int spanEnd = Math.Min(count, anchor + cell.ColumnSpan);
                for (int j = anchor; j < spanEnd; j++) consumed[j] = true;

                if (spanEnd <= frozenCount)
                {
                    // Целиком в замороженной зоне: фиксирована.
                    double width = SpanWidth(widths, i, spanEnd - i);
                    cell.Arrange(new Rect(nextFrozenStart - columnWidth, 0, width, childHeight));
                }
                else
                {
                    // Левая часть (в замороженной зоне) + скроллящийся хвост.
                    double leftPart = SpanWidth(widths, anchor, i - anchor);
                    double tailWidth = SpanWidth(widths, i, spanEnd - i);
                    var (tailX, chopped) = ArrangeNonFrozen(
                        tailWidth, ref nextNonFrozenStart, viewportStartX, frozenEdge);
                    double fullWidth = leftPart + tailWidth;
                    if (chopped > 0)
                    {
                        cell.Clip = new RectangleGeometry(new Rect(
                            chopped + leftPart, 0, fullWidth - chopped - leftPart, childHeight));
                    }
                    cell.Arrange(new Rect(tailX - leftPart, 0, fullWidth, childHeight));
                }
            }
            else if (!isFrozenSlot && columnWidth > 0)
            {
                // Колонка без ячейки футера: state machine всё равно advancing.
                AdvanceNonFrozen(columnWidth, ref nextNonFrozenStart, viewportStartX, frozenEdge);
            }
        }

        foreach (var cell in invalidCells) cell.Arrange(new Rect(0, 0, 0, 0));

        return finalSize;
    }

    /// <summary>Ветви раскладки для незамороженного «хвоста»; возвращает X и величину клипа.</summary>
    private static (double X, double Chopped) ArrangeNonFrozen(double width,
        ref double nextNonFrozenStart, double viewportStartX, double frozenEdge)
    {
        double x;
        double chopped = 0;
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
                if (chopped == 0)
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