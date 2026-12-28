using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.Controls.Templates;
using DataGridEx;
using Xunit;

namespace TiSoft.Avalonia.Controls.Tests;

/// <summary>Колоночные фильтры: каналы ввода/галочек, диапазоны, делегат, обёртка заголовка.</summary>
public class FilterTests
{
    private sealed class Item
    {
        public string Name { get; init; } = "";
        public string Category { get; init; } = "";
        public decimal Price { get; init; }
        public DateTime Date { get; init; }
    }

    private static readonly IReadOnlyList<Item> Items = new List<Item>
    {
        new() { Name = "Кабель ВВГ", Category = "Кабель", Price = 15m, Date = new DateTime(2026, 1, 10) },
        new() { Name = "Автомат 16А", Category = "Электрика", Price = 25m, Date = new DateTime(2026, 1, 20) },
        new() { Name = "Труба ПВХ", Category = "Монтаж", Price = 35m, Date = new DateTime(2026, 2, 5) },
    };

    private static DataGridEx CreateGrid()
    {
        var grid = new DataGridEx
        {
            ItemsSource = Items,
            AutoGenerateColumns = false,
            IsReadOnly = true,
            Width = 600,
            Height = 400,
        };
        grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name") });
        grid.Columns.Add(new DataGridTextColumn { Header = "Category", Binding = new Binding("Category") });
        grid.Columns.Add(new DataGridTextColumn { Header = "Price", Binding = new Binding("Price") });
        grid.Columns.Add(new DataGridTextColumn { Header = "Date", Binding = new Binding("Date") });
        var window = new Window { Content = grid, Width = 700, Height = 500 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return grid;
    }

    private static DataGridCollectionView View(DataGridEx grid) => (DataGridCollectionView)grid.ItemsSource;

    [AvaloniaFact]
    public void StringFilter_SearchText_Filters_Rows()
    {
        var grid = CreateGrid();
        var column = grid.Columns[0];
        DataGridFilter.SetKind(column, FilterKind.String);
        Dispatcher.UIThread.RunJobs();

        DataGridFilter.GetState(column).SearchText = "каб";
        Dispatcher.UIThread.RunJobs();

        Assert.Single(View(grid));
        Assert.Equal("Кабель ВВГ", ((Item)View(grid)[0]!).Name);
    }

    [AvaloniaFact]
    public void NumberFilter_Range()
    {
        var grid = CreateGrid();
        var column = grid.Columns[2];
        DataGridFilter.SetKind(column, FilterKind.Number);
        Dispatcher.UIThread.RunJobs();

        DataGridFilter.GetState(column).SearchText = "10..20";
        Dispatcher.UIThread.RunJobs();

        Assert.Single(View(grid));
        Assert.Equal(15m, ((Item)View(grid)[0]!).Price);
    }

    [AvaloniaFact]
    public void CheckedSet_Excludes_Unchecked_Values()
    {
        var grid = CreateGrid();
        var column = grid.Columns[1];
        DataGridFilter.SetKind(column, FilterKind.String);
        Dispatcher.UIThread.RunJobs();

        var state = DataGridFilter.GetState(column);
        Assert.Equal(3, state.Values.Count); // distinct: Кабель, Электрика, Монтаж
        var item = state.Values.Single(v => (string)v.Value! == "Монтаж");
        item.IsChecked = false;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2, View(grid).Count);
        Assert.All(View(grid).Cast<Item>(), i => Assert.NotEqual("Монтаж", i.Category));
    }

    [AvaloniaFact]
    public void DateFilter_Bounds()
    {
        var grid = CreateGrid();
        var column = grid.Columns[3];
        DataGridFilter.SetKind(column, FilterKind.Date);
        Dispatcher.UIThread.RunJobs();

        var state = DataGridFilter.GetState(column);
        state.DateFrom = new DateTime(2026, 1, 15);
        state.DateTo = new DateTime(2026, 1, 31);
        Dispatcher.UIThread.RunJobs();

        Assert.Single(View(grid));
        Assert.Equal(new DateTime(2026, 1, 20), ((Item)View(grid)[0]!).Date);
    }

    [AvaloniaFact]
    public void ClearFilter_Restores_All_Rows()
    {
        var grid = CreateGrid();
        var column = grid.Columns[0];
        DataGridFilter.SetKind(column, FilterKind.String);
        Dispatcher.UIThread.RunJobs();

        var state = DataGridFilter.GetState(column);
        state.SearchText = "каб";
        Dispatcher.UIThread.RunJobs();
        Assert.Single(View(grid));

        state.ClearFilterCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        // Фильтр снят — ItemsSource возвращён к исходной коллекции.
        Assert.Same(Items, grid.ItemsSource);
    }

    [AvaloniaFact]
    public void SimpleFilter_SearchText_Filters_Rows()
    {
        var grid = CreateGrid();
        var column = grid.Columns[0];
        DataGridFilter.SetKind(column, FilterKind.Simple);
        Dispatcher.UIThread.RunJobs();

        DataGridFilter.GetState(column).SearchText = "труба";
        Dispatcher.UIThread.RunJobs();

        Assert.Single(View(grid));
        Assert.Equal("Труба ПВХ", ((Item)View(grid)[0]!).Name);
    }

    [AvaloniaFact]
    public void InputFilter_Delegate_Overrides_Builtin()
    {
        var grid = CreateGrid();
        var column = grid.Columns[2];
        DataGridFilter.SetKind(column, FilterKind.Number);
        // Делегат: ввод "odd" → только нечётные цены (встроенный предикат не используется).
        DataGridFilter.SetInputFilter(column, (_, input) =>
            input == "odd" ? Items.Where(i => i.Price % 2 != 0).Select(i => (object?)i.Price).ToList() : Enumerable.Empty<object?>());
        Dispatcher.UIThread.RunJobs();

        DataGridFilter.GetState(column).SearchText = "odd";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(3, View(grid).Count); // 15, 25, 35 — все нечётные
    }

    [AvaloniaFact]
    public void Kind_Wraps_Header_And_None_Unwraps()
    {
        var grid = CreateGrid();
        var column = grid.Columns[0];

        DataGridFilter.SetKind(column, FilterKind.String);
        Dispatcher.UIThread.RunJobs();

        var header = Assert.IsType<FilterHeader>(column.Header);
        Assert.Equal("Name", header.OriginalContent);
        Assert.Same(DataGridFilter.GetState(column), header.State);

        DataGridFilter.SetKind(column, FilterKind.None);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Name", column.Header);
    }

    [AvaloniaFact]
    public void Flyout_SearchBox_Updates_State_And_Filters()
    {
        var grid = CreateGrid();
        var column = grid.Columns[0];
        DataGridFilter.SetKind(column, FilterKind.String);
        Dispatcher.UIThread.RunJobs();

        var header = (FilterHeader)column.Header!;
        var btn = header.GetTemplateDescendants().OfType<Button>().First(b => b.Name == "PART_FilterButton");
        btn.Flyout!.ShowAt(btn);
        Dispatcher.UIThread.RunJobs();

        // DataContext контента Flyout наследуется от FilterHeader (= ColumnFilterState).
        var flyoutContent = (Control)((Flyout)btn.Flyout).Content!;
        var searchBox = flyoutContent.GetLogicalDescendants().OfType<TextBox>().First();
        searchBox.Text = "каб";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("каб", DataGridFilter.GetState(column).SearchText);
        Assert.Single(View(grid));
    }

    [AvaloniaFact]
    public void Values_AutoFilled_Distinct_And_Sorted()
    {
        var grid = CreateGrid();
        var column = grid.Columns[1];
        DataGridFilter.SetKind(column, FilterKind.String);
        Dispatcher.UIThread.RunJobs();

        var state = DataGridFilter.GetState(column);
        // Порядок важен: Values должны быть отсортированы (не в порядке источника).
        var displays = state.Values.Select(v => v.Display).ToArray();
        Assert.Equal(new[] { "Кабель", "Монтаж", "Электрика" }, displays);
        Assert.True(state.IsAllSelected == true);
        Assert.False(state.IsActive);
    }

    [AvaloniaFact]
    public void ItemsSource_Swapped_While_Filter_Active_Shows_New_Source()
    {
        var grid = CreateGrid();
        var column = grid.Columns[0];
        DataGridFilter.SetKind(column, FilterKind.String);
        Dispatcher.UIThread.RunJobs();

        DataGridFilter.GetState(column).SearchText = "каб";
        Dispatcher.UIThread.RunJobs();
        Assert.Single(View(grid));
        Assert.Equal ("Кабель ВВГ", ((Item)View(grid)[0]!).Name); // фильтр ловит старую коллекцию

        // Меняем ItemsSource, пока фильтр ещё активен.
        var newSource = new List<Item>
        {
            new() { Name = "Кабель АСК", Category = "Кабель", Price = 40m, Date = new DateTime(2026, 3, 1) },
            new() { Name = "Самолёт", Category = "Авиа", Price = 99m, Date = new DateTime(2026, 3, 2) },
        };
        grid.ItemsSource = newSource;
        Dispatcher.UIThread.RunJobs();

        // Источник в _view пересоздан под новые данные: старый элемент исчез, фильтр на новых.
        Assert.IsType<DataGridCollectionView>(grid.ItemsSource);
        var view = View(grid);
        Assert.Single(view); // "Кабель АСК" из нового списка; "Кабель ВВГ" (старый) не показывается
        Assert.Equal ("Кабель АСК", ((Item)view[0]!).Name);

        // После очистки фильтра ItemsSource == новый список, обоих новых элементов видно по двое.
        DataGridFilter.GetState(column).ClearFilterCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        Assert.Same(newSource, grid.ItemsSource);
        var visible = ((System.Collections.IEnumerable)grid.ItemsSource).Cast<Item>().ToList();
        Assert.Equal(2, visible.Count);
        Assert.All(visible, i => Assert.Contains(new[] { "Кабель АСК", "Самолёт"}, n => i.Name == n));
    }

    [AvaloniaFact]
    public void FilterValues_MixedTypes_DoesNotThrow_And_Fills_Values()
    {
        // Разные анонимные типы с общим свойством Tag: значения string и int в одном пути.
        var grid = new DataGridEx
        {
            ItemsSource = new object[]
            {
                new { Tag = "banana" }, new { Tag = 42 },
                new { Tag = "apple" }, new { Tag = 7 },
            },
            AutoGenerateColumns = false,
            IsReadOnly = true,
            Width = 600,
            Height = 400,
        };
        grid.Columns.Add(new DataGridTextColumn { Header = "Tag", Binding = new Binding("Tag") });
        var window = new Window { Content = grid, Width = 700, Height = 500 };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        DataGridFilter.SetKind(grid.Columns[0], FilterKind.String);
        Dispatcher.UIThread.RunJobs();

        // Грид жив (сортировка не бросила исключение), значения заполнены (4 различных).
        var state = DataGridFilter.GetState(grid.Columns[0]);
        Assert.Equal(4, state.Values.Count);
    }

    [AvaloniaFact]
    public void Columns_Reset_Then_Readded_FilterWorks_WithoutDuplicates()
    {
        var grid = CreateGrid();
        var column = grid.Columns[0];
        DataGridFilter.SetKind(column, FilterKind.String);
        Dispatcher.UIThread.RunJobs();

        // Очищаем коллекцию колонок (Reset) и заново добавляем колонку с фильтром.
        grid.Columns.Clear();
        Dispatcher.UIThread.RunJobs();
        grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name") });
        DataGridFilter.SetKind(grid.Columns[0], FilterKind.String);
        DataGridFilter.GetState(grid.Columns[0]).SearchText = "каб";
        Dispatcher.UIThread.RunJobs();

        // Фильтрация работает, дублей в автозаполненных значениях нет.
        var state = DataGridFilter.GetState(grid.Columns[0]);
        Assert.Equal(3, state.Values.Count);
        Assert.Equal(new[] { "Автомат 16А", "Кабель ВВГ", "Труба ПВХ" }, state.Values.Select(v => v.Display).OrderBy(x => x).ToArray());
        Assert.Single(View(grid));
        Assert.Equal("Кабель ВВГ", ((Item)View(grid)[0]!).Name);
    }
}