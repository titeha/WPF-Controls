namespace DataGridEx;

/// <summary>
/// Неинвазивное описание колонки (модель данных остаётся чистой).
/// Задаётся в presentation-слое: кодом, XAML или JSON. Применяется контролом при автогенерации.
/// </summary>
public sealed class ColumnDefinition
{
    /// <summary>Имя свойства (путь) элемента ItemsSource.</summary>
    public string Property { get; set; } = string.Empty;

    /// <summary>Заголовок колонки.</summary>
    public string? Name { get; set; }

    /// <summary>Порядок (меньше — левее; -1 = без порядка).</summary>
    public int Order { get; set; } = -1;

    /// <summary>Отображать колонку.</summary>
    public bool Browse { get; set; } = true;

    /// <summary>Только чтение.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Формат строки.</summary>
    public string? StringFormat { get; set; }

    /// <summary>Ширина в пикселях (NaN = авто).</summary>
    public double Width { get; set; } = double.NaN;
}