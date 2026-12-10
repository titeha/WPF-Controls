using System;

namespace DataGridEx;

/// <summary>
/// Атрибут колонки для автогенерации DataGridEx: имя заголовка, порядок, видимость,
/// read-only, формат и ширина. Логика применения живёт в контроле (code-behind не нужен).
/// Также поддерживаются стандартные [Display(Name/Order)] и [Browsable(false)].
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class DataGridColumnAttribute : Attribute
{
    /// <summary>Заголовок колонки (если пусто — имя свойства).</summary>
    public string? Name { get; set; }

    /// <summary>Порядок отображения (меньше — левее; -1 = без порядка).</summary>
    public int Order { get; set; } = -1;

    /// <summary>Отображать колонку (false = скрыть).</summary>
    public bool Browse { get; set; } = true;

    /// <summary>Только чтение.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Формат строки (StringFormat привязки).</summary>
    public string? StringFormat { get; set; }

    /// <summary>Ширина в пикселях (NaN = авто).</summary>
    public double Width { get; set; } = double.NaN;
}