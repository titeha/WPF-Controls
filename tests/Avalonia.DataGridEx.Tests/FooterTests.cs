using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace TiSoft.Avalonia.Controls.Tests;

/// <summary>Раскладка футера: позиции/ширины по колонкам, спаны, скролл, заморозка.</summary>
public class FooterTests
{
    private sealed class Item
    {
        public string Name { get; init; } = "";
    }

    /// <summary>Грид с фиксированными ширинами колонок 100/200/150 и футером.</summary>
    private static (DataGridEx Grid, Window Window) CreateGrid(params DataGridFooterCell[] cells)
    {
        var items = Enumerable.Range(1, 3).Select(i => new Item { Name = $"Item {i}" }).ToList();
        var grid = new DataGridEx
        {
            ItemsSource = items,
            AutoGenerateColumns = false,
            Width = 400,
            Height = 300,
        };
        grid.Columns.Add(new DataGridTextColumn { Header = "A", Width = new DataGridLength(100), Binding = new Binding("Name") });
        grid.Columns.Add(new DataGridTextColumn { Header = "B", Width = new DataGridLength(200), Binding = new Binding("Name") });
        grid.Columns.Add(new DataGridTextColumn { Header = "C", Width = new DataGridLength(150), Binding = new Binding("Name") });
        foreach (var cell in cells) grid.FooterCells.Add(cell);
        var window = new Window { Content = grid, Width = 500, Height = 400 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (grid, window);
    }

    private static DataGridFooterPresenter Presenter(DataGridEx grid) =>
        grid.GetVisualDescendants().OfType<DataGridFooterPresenter>().Single();

    private static ScrollBar HScrollBar(DataGridEx grid) =>
        grid.GetVisualDescendants().OfType<ScrollBar>().First(s => s.Name == "PART_HorizontalScrollbar");

    [AvaloniaFact]
    public void Cells_Align_With_Columns()
    {
        var a = new DataGridFooterCell { ColumnIndex = 0, Content = "a" };
        var b = new DataGridFooterCell { ColumnIndex = 1, Content = "b" };
        var c = new DataGridFooterCell { ColumnIndex = 2, Content = "c" };
        var (grid, _) = CreateGrid(a, b, c);

        // Ячейки — прямые дети панели (ItemsControl использует Control-итемы как контейнеры).
        Assert.Same(a, Presenter(grid).GetVisualDescendants().OfType<DataGridFooterPanel>().Single().Children[0]);

        Assert.Equal(0, a.Bounds.X);
        Assert.Equal(100, a.Bounds.Width);
        Assert.Equal(100, b.Bounds.X);
        Assert.Equal(200, b.Bounds.Width);
        Assert.Equal(300, c.Bounds.X);
        Assert.Equal(150, c.Bounds.Width);
        Assert.True(a.Bounds.Height > 0);
    }

    [AvaloniaFact]
    public void ColumnSpan_Sums_Widths()
    {
        var span = new DataGridFooterCell { ColumnIndex = 0, ColumnSpan = 2, Content = "итого" };
        var last = new DataGridFooterCell { ColumnIndex = 2, Content = "c" };
        var (grid, _) = CreateGrid(span, last);

        Assert.Equal(0, span.Bounds.X);
        Assert.Equal(300, span.Bounds.Width);
        Assert.Equal(300, last.Bounds.X);
        Assert.Equal(150, last.Bounds.Width);
    }

    [AvaloniaFact]
    public void DisplayIndex_Reorder_Moves_Cells()
    {
        var a = new DataGridFooterCell { ColumnIndex = 0, Content = "a" };
        var b = new DataGridFooterCell { ColumnIndex = 1, Content = "b" };
        var (grid, _) = CreateGrid(a, b);

        // Меняем display-порядок: B становится первой.
        grid.Columns[1].DisplayIndex = 0;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, b.Bounds.X);
        Assert.Equal(200, b.Bounds.Width);
        Assert.Equal(200, a.Bounds.X);
        Assert.Equal(100, a.Bounds.Width);
    }

    [AvaloniaFact]
    public void HorizontalScroll_Shifts_Scrolling_Cells()
    {
        var a = new DataGridFooterCell { ColumnIndex = 0, Content = "a" };
        var b = new DataGridFooterCell { ColumnIndex = 1, Content = "b" };
        var (grid, _) = CreateGrid(a, b);

        var scrollBar = HScrollBar(grid);
        Assert.True(scrollBar.Maximum > 0, "горизонтальный скролл должен быть доступен (450 > 400)");
        scrollBar.Value = 30;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(30, Presenter(grid).HorizontalOffset);
        Assert.Equal(-30, a.Bounds.X);
        Assert.Equal(70, b.Bounds.X);
    }

    [AvaloniaFact]
    public void FrozenCells_Stay_Fixed_While_Scrolling()
    {
        var frozen = new DataGridFooterCell { ColumnIndex = 0, Content = "frozen" };
        var scrolling = new DataGridFooterCell { ColumnIndex = 1, Content = "scroll" };
        var (grid, _) = CreateGrid(frozen, scrolling);
        grid.FrozenColumnCount = 1;
        Dispatcher.UIThread.RunJobs();

        HScrollBar(grid).Value = 30;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, frozen.Bounds.X);
        Assert.Equal(100, frozen.Bounds.Width);
        // Скроллящаяся ячейка уезжает под заморозку и клипается у её кромки.
        Assert.Equal(-30, scrolling.Bounds.X);
        Assert.NotNull(scrolling.Clip);
    }

    [AvaloniaFact]
    public void Empty_Footer_Takes_No_Space()
    {
        var (grid, _) = CreateGrid();
        Assert.Equal(0, Presenter(grid).Bounds.Height);
    }

    [AvaloniaFact]
    public void IsFooterVisible_False_Hides_Footer()
    {
        var cell = new DataGridFooterCell { ColumnIndex = 0, Content = "a" };
        var (grid, _) = CreateGrid(cell);
        Assert.True(Presenter(grid).Bounds.Height > 0);

        grid.IsFooterVisible = false;
        Dispatcher.UIThread.RunJobs();
        Assert.False(Presenter(grid).IsVisible);
    }
}