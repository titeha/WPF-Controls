namespace DataGridExTestApp;

using System.ComponentModel;
using DataGridEx;

/// <summary>Строка тестовых данных.</summary>
public sealed class RowItem
{
    public required string Code { get; init; }
    public required string Name { get; init; }
    public required string Category { get; init; }
    public decimal Price { get; init; }
    public int Quantity { get; init; }
    public decimal Sum => Price * Quantity;
    public DateTime Date { get; init; }
    public required string Comment { get; init; }
}

/// <summary>Модель с атрибутами колонок (демо автогенерации без code-behind).</summary>
public sealed class AttrRow
{
    [DataGridColumn(Name = "Код", Order = 0, Width = 70)] public string Code { get; init; } = "";
    [DataGridColumn(Name = "Наименование", Order = 1)] public string Name { get; init; } = "";
    [System.ComponentModel.DataAnnotations.Display(Name = "Категория", Order = 2)] public string Category { get; init; } = "";
    [DataGridColumn(Name = "Цена", Order = 3, StringFormat = "N2")] public decimal Price { get; init; }
    [System.ComponentModel.Browsable(false)] public string Internal { get; init; } = "";
    [DataGridColumn(Browse = false)] public string Hidden { get; init; } = "";
}

/// <summary>Данные тестера: строки и итоги для футера.</summary>
public sealed class TestViewModel : INotifyPropertyChanged
{
    private IReadOnlyList<RowItem> _rows = BuildRows();
    public IReadOnlyList<RowItem> Rows => _rows;

    public void SetRowCount(int count)
    {
        _rows = BuildRows().Take(count).ToList();
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Rows)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TotalCount)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TotalQuantity)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TotalSum)));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private static List<RowItem> BaseRows() => new()
    {
        new() { Code = "A-01", Name = "Кабель силовой ВВГнг 3x2.5", Category = "Кабель", Price = 182.50m, Quantity = 120, Date = new DateTime(2026, 1, 12), Comment = "бухта 100 м" },
        new() { Code = "A-02", Name = "Автоматический выключатель 16А", Category = "Электрика", Price = 349.00m, Quantity = 34, Date = new DateTime(2026, 1, 14), Comment = "однополюсный" },
        new() { Code = "B-01", Name = "Труба гофрированная ПВХ 20 мм", Category = "Монтаж", Price = 28.90m, Quantity = 400, Date = new DateTime(2026, 1, 15), Comment = "с зондом" },
        new() { Code = "B-02", Name = "Коробка распределительная", Category = "Монтаж", Price = 95.00m, Quantity = 60, Date = new DateTime(2026, 1, 18), Comment = "IP55" },
        new() { Code = "C-01", Name = "Светильник LED 36 Вт", Category = "Свет", Price = 1240.00m, Quantity = 18, Date = new DateTime(2026, 1, 20), Comment = "595x595" },
        new() { Code = "C-02", Name = "Лампа LED E27 11 Вт", Category = "Свет", Price = 152.00m, Quantity = 90, Date = new DateTime(2026, 1, 21), Comment = "тёплый свет" },
        new() { Code = "D-01", Name = "Розетка двойная с заземлением", Category = "Электрика", Price = 215.00m, Quantity = 45, Date = new DateTime(2026, 1, 24), Comment = "скрытая установка" },
        new() { Code = "D-02", Name = "Выключатель одноклавишный", Category = "Электрика", Price = 178.00m, Quantity = 38, Date = new DateTime(2026, 1, 25), Comment = "белый" },
        new() { Code = "E-01", Name = "Щит навесной на 12 модулей", Category = "Щиты", Price = 1690.00m, Quantity = 6, Date = new DateTime(2026, 2, 2), Comment = "с DIN-рейкой" },
        new() { Code = "E-02", Name = "УЗО 40А 30мА", Category = "Электрика", Price = 1450.00m, Quantity = 12, Date = new DateTime(2026, 2, 3), Comment = "двухполюсное" },
        new() { Code = "F-01", Name = "Клеммник WAGO 222-413", Category = "Монтаж", Price = 34.50m, Quantity = 250, Date = new DateTime(2026, 2, 5), Comment = "3 провода" },
        new() { Code = "F-02", Name = "Изолента ПВХ 19 мм", Category = "Расходники", Price = 42.00m, Quantity = 150, Date = new DateTime(2026, 2, 6), Comment = "чёрная" },
    };

    private static List<RowItem> BuildRows()
    {
        var rows = BaseRows();
        string[] categories = { "Кабель", "Электрика", "Монтаж", "Свет", "Щиты", "Расходники" };
        for (int i = 0; i < 68; i++)
        {
            rows.Add(new RowItem
            {
                Code = $"G-{i + 1:00}",
                Name = $"Сгенерированная позиция {i + 1}",
                Category = categories[i % categories.Length],
                Price = 10 + (i * 7) % 900,
                Quantity = 1 + i % 40,
                Date = new DateTime(2026, 3, 1).AddDays(i % 28),
                Comment = "авто-строка для вертикального скролла"
            });
        }
        return rows;
    }

    public int TotalCount => Rows.Count;

    public IReadOnlyList<AttrRow> AttrRows { get; } = new List<AttrRow>
    {
        new() { Code = "A-01", Name = "Кабель", Category = "Кабель", Price = 182.5m, Internal = "x", Hidden = "y" },
        new() { Code = "C-01", Name = "Светильник", Category = "Свет", Price = 1240m, Internal = "x", Hidden = "y" },
    };
    public int TotalQuantity => Rows.Sum(r => r.Quantity);
    public decimal TotalSum => Rows.Sum(r => r.Sum);
}