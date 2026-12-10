// DataGridEx — WPF DataGrid с исправлениями и расширениями.
// Основано на исходниках dotnet/wpf (MIT, .NET Foundation).

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DataGridEx;

/// <summary>
/// Ячейка футера <see cref="DataGridEx"/>. Привязана к колонке грида и может
/// перекрывать несколько колонок. Стилизация — штатными свойствами Control
/// (Background, Foreground, Font*, Border*, Padding, выравнивание содержимого);
/// Foreground и Font* наследуются от грида. Выделение — <see cref="IsHighlighted"/>.
/// </summary>
public class DataGridFooterCell : ContentControl
{
    static DataGridFooterCell()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(DataGridFooterCell),
            new FrameworkPropertyMetadata(typeof(DataGridFooterCell)));
    }

    #region ColumnIndex

    /// <summary>Индекс колонки-якоря в <see cref="DataGrid.Columns"/> (не display-индекс).</summary>
    public static readonly DependencyProperty ColumnIndexProperty =
        DependencyProperty.Register(
            nameof(ColumnIndex),
            typeof(int),
            typeof(DataGridFooterCell),
            new FrameworkPropertyMetadata(
                0,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure | FrameworkPropertyMetadataOptions.AffectsParentArrange,
                null,
                CoerceColumnIndex));

    /// <inheritdoc cref="ColumnIndexProperty"/>
    public int ColumnIndex
    {
        get => (int)GetValue(ColumnIndexProperty);
        set => SetValue(ColumnIndexProperty, value);
    }

    private static object CoerceColumnIndex(DependencyObject d, object baseValue) =>
        Math.Max(0, (int)baseValue);

    #endregion

    #region ColumnSpan

    /// <summary>Сколько колонок в display-порядке перекрывает ячейка (начиная с якоря). Минимум 1.</summary>
    public static readonly DependencyProperty ColumnSpanProperty =
        DependencyProperty.Register(
            nameof(ColumnSpan),
            typeof(int),
            typeof(DataGridFooterCell),
            new FrameworkPropertyMetadata(
                1,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure | FrameworkPropertyMetadataOptions.AffectsParentArrange,
                null,
                CoerceColumnSpan));

    /// <inheritdoc cref="ColumnSpanProperty"/>
    public int ColumnSpan
    {
        get => (int)GetValue(ColumnSpanProperty);
        set => SetValue(ColumnSpanProperty, value);
    }

    private static object CoerceColumnSpan(DependencyObject d, object baseValue) =>
        Math.Max(1, (int)baseValue);

    #endregion

    #region IsHighlighted

    /// <summary>Визуальное выделение ячейки (триггер в стандартном стиле).</summary>
    public static readonly DependencyProperty IsHighlightedProperty =
        DependencyProperty.Register(
            nameof(IsHighlighted),
            typeof(bool),
            typeof(DataGridFooterCell),
            new FrameworkPropertyMetadata(false));

    /// <inheritdoc cref="IsHighlightedProperty"/>
    public bool IsHighlighted
    {
        get => (bool)GetValue(IsHighlightedProperty);
        set => SetValue(IsHighlightedProperty, value);
    }

    #endregion

    #region SeparatorBrush

    /// <summary>
    /// Кисть правого разделителя колонки (как SeparatorBrush у заголовка).
    /// У объединённой ячейки разделитель только по правому краю span.
    /// Чтобы скрыть — задайте Transparent.
    /// </summary>
    public static readonly DependencyProperty SeparatorBrushProperty =
        DependencyProperty.Register(
            nameof(SeparatorBrush),
            typeof(Brush),
            typeof(DataGridFooterCell),
            new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromRgb(0xC0, 0xC0, 0xC0))));

    /// <inheritdoc cref="SeparatorBrushProperty"/>
    public Brush SeparatorBrush
    {
        get => (Brush)GetValue(SeparatorBrushProperty);
        set => SetValue(SeparatorBrushProperty, value);
    }

    #endregion
}