// Ti-Soft.Avalonia.DataGridEx — ячейка футера (порт WPF DataGridFooterCell).

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace TiSoft.Avalonia.Controls;

/// <summary>
/// Ячейка футера <see cref="DataGridEx"/>. Привязана к колонке грида (<see cref="ColumnIndex"/>)
/// и может перекрывать несколько колонок в display-порядке (<see cref="ColumnSpan"/>).
/// Стилизация — штатными свойствами Control; выделение — <see cref="IsHighlighted"/>.
/// </summary>
public class DataGridFooterCell : ContentControl
{
    /// <summary>Индекс колонки-якоря в Columns грида (не display-индекс).</summary>
    public static readonly StyledProperty<int> ColumnIndexProperty =
        AvaloniaProperty.Register<DataGridFooterCell, int>(nameof(ColumnIndex), coerce: CoerceColumnIndex);

    public int ColumnIndex
    {
        get => GetValue(ColumnIndexProperty);
        set => SetValue(ColumnIndexProperty, value);
    }

    private static int CoerceColumnIndex(AvaloniaObject d, int value) => Math.Max(0, value);

    /// <summary>Сколько колонок в display-порядке перекрывает ячейка (начиная с якоря). Минимум 1.</summary>
    public static readonly StyledProperty<int> ColumnSpanProperty =
        AvaloniaProperty.Register<DataGridFooterCell, int>(nameof(ColumnSpan), 1, coerce: CoerceColumnSpan);

    public int ColumnSpan
    {
        get => GetValue(ColumnSpanProperty);
        set => SetValue(ColumnSpanProperty, value);
    }

    private static int CoerceColumnSpan(AvaloniaObject d, int value) => Math.Max(1, value);

    /// <summary>Визуальное выделение ячейки (стиль в теме).</summary>
    public static readonly StyledProperty<bool> IsHighlightedProperty =
        AvaloniaProperty.Register<DataGridFooterCell, bool>(nameof(IsHighlighted));

    public bool IsHighlighted
    {
        get => GetValue(IsHighlightedProperty);
        set => SetValue(IsHighlightedProperty, value);
    }

    /// <summary>Кисть правого разделителя колонки. Чтобы скрыть — задайте Transparent.</summary>
    public static readonly StyledProperty<IBrush?> SeparatorBrushProperty =
        AvaloniaProperty.Register<DataGridFooterCell, IBrush?>(nameof(SeparatorBrush),
            new SolidColorBrush(Color.FromRgb(0xC0, 0xC0, 0xC0)));

    public IBrush? SeparatorBrush
    {
        get => GetValue(SeparatorBrushProperty);
        set => SetValue(SeparatorBrushProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ColumnIndexProperty || change.Property == ColumnSpanProperty)
        {
            // Раскладка зависит от привязки к колонкам — панели нужен повторный measure/arrange.
            if (this.GetVisualParent() is Panel panel)
            {
                panel.InvalidateMeasure();
                panel.InvalidateArrange();
            }
        }
    }
}