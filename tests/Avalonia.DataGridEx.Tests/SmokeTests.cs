using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Xunit;

namespace TiSoft.Avalonia.Controls.Tests;

/// <summary>Smoke: тема резолвится, шаблон применяется, строки генерируются.</summary>
public class SmokeTests
{
    private sealed class Item
    {
        public string Name { get; init; } = "";
        public int Value { get; init; }
    }

    private static DataGridEx CreateGrid(int rowCount = 5)
    {
        var items = Enumerable.Range(1, rowCount).Select(i => new Item { Name = $"Item {i}", Value = i }).ToList();
        var grid = new DataGridEx
        {
            ItemsSource = items,
            AutoGenerateColumns = false,
            Width = 600,
            Height = 400,
        };
        grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name") });
        grid.Columns.Add(new DataGridTextColumn { Header = "Value", Binding = new Binding("Value") });
        return grid;
    }

    [AvaloniaFact]
    public void Grid_Applies_Template_And_Generates_Rows()
    {
        var grid = CreateGrid();
        var window = new Window { Content = grid, Width = 800, Height = 600 };
        window.Show();

        // Шаблон применён: есть презентер строк из темы DataGrid.
        var rowsPresenter = grid.GetVisualDescendants().OfType<DataGridRowsPresenter>().FirstOrDefault();
        Assert.NotNull(rowsPresenter);

        var rows = grid.GetVisualDescendants().OfType<DataGridRow>().ToList();
        Assert.Equal(5, rows.Count);
    }
}