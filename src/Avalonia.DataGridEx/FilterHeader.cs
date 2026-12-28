// Ti-Soft.Avalonia.DataGridEx — заголовок колонки с UI фильтра.
// Оборачивает исходный Header колонки: контент + кнопка с Flyout (или TextBox для Simple).
// DataContext контрола = ColumnFilterState, поэтому контент Flyout биндится напрямую.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.LogicalTree;
using DataGridEx;

namespace TiSoft.Avalonia.Controls;

/// <summary>
/// Заголовок колонки с фильтром: исходный контент + кнопка-drop-down (Flyout) с поиском,
/// списком значений, диапазоном дат; для <see cref="FilterKind.Simple"/> — строка ввода под заголовком.
/// Создаётся контролом <see cref="DataGridEx"/> при установке <see cref="DataGridFilter.KindProperty"/>.
/// </summary>
public class FilterHeader : ContentControl
{
    /// <summary>UI-состояние фильтра (DataContext контрола и контента Flyout).</summary>
    public static readonly StyledProperty<ColumnFilterState?> StateProperty =
        AvaloniaProperty.Register<FilterHeader, ColumnFilterState?>(nameof(State));

    public ColumnFilterState? State
    {
        get => GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    /// <summary>Тип фильтра (видимость кнопки/строки/дат).</summary>
    public static readonly StyledProperty<FilterKind> KindProperty =
        AvaloniaProperty.Register<FilterHeader, FilterKind>(nameof(Kind));

    public FilterKind Kind
    {
        get => GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    /// <summary>Исходный Header колонки.</summary>
    public static readonly StyledProperty<object?> OriginalContentProperty =
        AvaloniaProperty.Register<FilterHeader, object?>(nameof(OriginalContent));

    public object? OriginalContent
    {
        get => GetValue(OriginalContentProperty);
        set => SetValue(OriginalContentProperty, value);
    }

    /// <summary>Исходный HeaderTemplate колонки.</summary>
    public static readonly StyledProperty<IDataTemplate?> OriginalTemplateProperty =
        AvaloniaProperty.Register<FilterHeader, IDataTemplate?>(nameof(OriginalTemplate));

    public IDataTemplate? OriginalTemplate
    {
        get => GetValue(OriginalTemplateProperty);
        set => SetValue(OriginalTemplateProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == StateProperty)
            DataContext = change.NewValue;
        else if (change.Property == KindProperty)
            SyncKindVisuals();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        SyncKindVisuals();
    }

    private void SyncKindVisuals()
    {
        var kind = Kind;
        if (GetChild("PART_FilterButton") is Button btn)
        {
            btn.IsVisible = kind != FilterKind.None && kind != FilterKind.Simple;
            // Части внутри Flyout недоступны через GetTemplateChildren — ищем в контенте Flyout.
            if (btn.Flyout is Flyout flyout && flyout.Content is Control flyoutRoot)
            {
                if (FindNamed(flyoutRoot, "PART_DateRange") is Control dates)
                    dates.IsVisible = kind == FilterKind.Date;
                if (FindNamed(flyoutRoot, "PART_FilterHint") is TextBlock hint)
                    hint.Text = kind switch
                    {
                        FilterKind.Number => "Число или диапазон: 10..20, ..20, 10.. (также 10-20). Галочки — выбор значений; поле — доп. условие (И).",
                        FilterKind.Date => "Дата или диапазон: 15.01.2026, 01.01.2026..31.01.2026, ..31.01.2026. Галочки — выбор; поле — доп. условие (И).",
                        _ => "Поиск по подстроке (без учёта регистра). Галочки — выбор значений; поле — доп. условие (И).",
                    };
            }
        }
        if (GetChild("PART_SimpleFilter") is Control simple)
            simple.IsVisible = kind == FilterKind.Simple;
    }

    private Control? GetChild(string name) => this.GetTemplateDescendants().OfType<Control>().FirstOrDefault(c => c.Name == name);

    private static Control? FindNamed(Control root, string name)
    {
        if (root.Name == name) return root;
        foreach (var descendant in root.GetLogicalDescendants())
            if (descendant is Control c && c.Name == name) return c;
        return null;
    }
}