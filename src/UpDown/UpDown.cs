using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace UpDown;

/// <summary>
/// Числовой spinner для WPF в духе WinForms NumericUpDown: поле ввода и кнопка справа,
/// разделённая пополам, со стрелками вверх/вниз. Значение всегда удерживается в диапазоне
/// [Minimum, Maximum], шаг — Increment. Поддерживает двустороннюю привязку к <see cref="Value"/>.
/// Элементы шаблона: <c>PART_TextBox</c>, <c>PART_UpButton</c>, <c>PART_DownButton</c>.
/// </summary>
[TemplatePart(Name = PART_TextBox, Type = typeof(TextBox))]
[TemplatePart(Name = PART_UpButton, Type = typeof(RepeatButton))]
[TemplatePart(Name = PART_DownButton, Type = typeof(RepeatButton))]
public class UpDown : Control
{
    /// <summary>Имя поля ввода в шаблоне control.</summary>
    public const string PART_TextBox = "PART_TextBox";
    /// <summary>Имя кнопки «вверх» в шаблоне control.</summary>
    public const string PART_UpButton = "PART_UpButton";
    /// <summary>Имя кнопки «вниз» в шаблоне control.</summary>
    public const string PART_DownButton = "PART_DownButton";

    private TextBox? _textBox;
    private RepeatButton? _upButton;
    private RepeatButton? _downButton;

    static UpDown()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(UpDown), new FrameworkPropertyMetadata(typeof(UpDown)));
    }

    #region Value

    /// <summary>Идентификатор маршрутного события изменения значения.</summary>
    public static readonly RoutedEvent ValueChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(ValueChanged), RoutingStrategy.Bubble,
        typeof(RoutedPropertyChangedEventHandler<decimal>), typeof(UpDown));

    /// <summary>Возникает после изменения <see cref="Value"/>.</summary>
    public event RoutedPropertyChangedEventHandler<decimal> ValueChanged
    {
        add => AddHandler(ValueChangedEvent, value);
        remove => RemoveHandler(ValueChangedEvent, value);
    }

    /// <summary>Дополнительные метаданные свойства <see cref="ValueProperty"/>.</summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(decimal), typeof(UpDown),
            new FrameworkPropertyMetadata(0m,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnValueChanged, new CoerceValueCallback(CoerceValue)));

    /// <summary>Численное значение; при присваивании ограничивается диапазоном [Minimum, Maximum].
    /// Если <see cref="Minimum"/> больше <see cref="Maximum"/>, значение ограничивается <see cref="Maximum"/>.
    /// При шаге сложение защищено от переполнения <see cref="decimal"/>.</summary>
    public decimal Value
    {
        get => (decimal)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    #endregion

    #region Minimum / Maximum / Increment

    /// <summary>Метаданные свойства <see cref="MinimumProperty"/>.</summary>
    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(nameof(Minimum), typeof(decimal), typeof(UpDown),
            new FrameworkPropertyMetadata(0m, OnRangeChanged));

    /// <summary>Минимально возможное значение.</summary>
    public decimal Minimum
    {
        get => (decimal)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    /// <summary>Метаданные свойства <see cref="MaximumProperty"/>.</summary>
    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(decimal), typeof(UpDown),
            new FrameworkPropertyMetadata(decimal.MaxValue, OnRangeChanged));

    /// <summary>
    /// Максимально возможное значение. По умолчанию <see cref="decimal.MaxValue"/> (с 0.2.0),
    /// то есть значение не ограничивается сверху, если максимум задан явно. Ранее (до 0.2.0) значение по
    /// умолчанию было «100» и значения выше «100» молча ограничивались — задайте <see cref="Maximum"/>
    /// явно, если нужен верхний предел.
    /// </summary>
    public decimal Maximum
    {
        get => (decimal)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>Метаданные свойства <see cref="IncrementProperty"/>.</summary>
    public static readonly DependencyProperty IncrementProperty =
        DependencyProperty.Register(nameof(Increment), typeof(decimal), typeof(UpDown),
            new FrameworkPropertyMetadata(1m));

    /// <summary>Шаг изменения значения при нажатии кнопок или стрелок вверх/вниз.</summary>
    public decimal Increment
    {
        get => (decimal)GetValue(IncrementProperty);
        set => SetValue(IncrementProperty, value);
    }

    private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        // При смене границ пересчитываем текущее значение в новый диапазон.
        ((UpDown)d).CoerceValue(ValueProperty);

    #endregion

    #region StringFormat

    /// <summary>Метаданные свойства <see cref="StringFormat"/>.</summary>
    public static readonly DependencyProperty StringFormatProperty =
        DependencyProperty.Register(nameof(StringFormat), typeof(string), typeof(UpDown),
            new FrameworkPropertyMetadata(null, OnStringFormatChanged));

    /// <summary>
    /// Формат строки для отображения <see cref="Value"/> в поле ввода (например «0.00» или «0.##»).
    /// <see langword="null"/> или пустая строка — значение выводится без формата по культуре
    /// <see cref="System.Globalization.CultureInfo.CurrentCulture"/> (поведение по умолчанию).
    /// При смене свойства текст переформатируется; если шаблон ещё не применён — форматируется
    /// при его применении.
    /// </summary>
    public string? StringFormat
    {
        get => (string?)GetValue(StringFormatProperty);
        set => SetValue(StringFormatProperty, value);
    }

    private static void OnStringFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        // При смене формата переформатируем текущее значение в поле ввода.
        ((UpDown)d).SyncText();

    #endregion

    /// <summary>Ограничивает значение включительно диапазоном [minimum, maximum].</summary>
    public static decimal Clamp(decimal value, decimal minimum, decimal maximum)
    {
        if (value < minimum) return minimum;
        if (value > maximum) return maximum;
        return value;
    }

    private static object CoerceValue(DependencyObject d, object baseValue)
    {
        var control = (UpDown)d;
        // Инвертированный диапазон: верхняя граница недействительна, удерживаем Maximum.
        if (control.Minimum > control.Maximum)
            return control.Maximum;
        return Clamp((decimal)baseValue, control.Minimum, control.Maximum);
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (UpDown)d;
        control.SyncText();
        control.RaiseEvent(new RoutedPropertyChangedEventArgs<decimal>(
            (decimal)e.OldValue, (decimal)e.NewValue, ValueChangedEvent));
    }

    /// <summary>Увеличивает значение на <see cref="Increment"/> (с ограничением сверху).</summary>
    public void StepUp() => Step(1);

    /// <summary>Уменьшает значение на <see cref="Increment"/> (с ограничением снизу).</summary>
    public void StepDown() => Step(-1);

    private void Step(int direction)
    {
        // Сначала коммитим неподтверждённый текст, чтобы шаг применялся от фактического значения.
        CommitText();
        // Сложение защищено от переполнения decimal: при выходе за пределы типа
        // удерживаем границу диапазона по направлению шага. Сравнения вида
        // «Maximum - Increment» не используем — они сами переполняются при огромном Increment.
        decimal result;
        try
        {
            result = Value + direction * Increment;
        }
        catch (OverflowException)
        {
            result = direction > 0 ? Maximum : Minimum;
        }
        Value = Clamp(result, Minimum, Maximum);
    }

    private string FormatValue()
    {
        if (string.IsNullOrEmpty(StringFormat))
            return Value.ToString(CultureInfo.CurrentCulture);
        try
        {
            // Та же культура, что и в CommitText (decimal.TryParse), чтобы ввод и вывод были
            // согласованы.
            return Value.ToString(StringFormat, CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            // Невалидный формат (например опечатка в XAML) — не роняем приложение: выводим
            // значение без формата.
            return Value.ToString(CultureInfo.CurrentCulture);
        }
    }

    private void SyncText()
    {
        if (_textBox is null) return;
        _textBox.Text = FormatValue();
    }

    private void CommitText()
    {
        if (_textBox is null) return;
        if (decimal.TryParse(_textBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var parsed))
            Value = Clamp(parsed, Minimum, Maximum);
        // После коммита всегда показываем отформатированное значение (даже если фокус ещё «внутри»).
        _textBox.Text = FormatValue();
    }

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // Отписываемся от старых частей: шаблон может быть применён повторно.
        if (_upButton is not null) _upButton.Click -= OnUpClick;
        if (_downButton is not null) _downButton.Click -= OnDownClick;
        if (_textBox is not null)
        {
            _textBox.LostFocus -= OnTextBoxLostFocus;
            _textBox.KeyDown -= OnTextBoxKeyDown;
        }

        _upButton = GetTemplateChild(PART_UpButton) as RepeatButton;
        _downButton = GetTemplateChild(PART_DownButton) as RepeatButton;
        _textBox = GetTemplateChild(PART_TextBox) as TextBox;

        if (_upButton is not null) _upButton.Click += OnUpClick;
        if (_downButton is not null) _downButton.Click += OnDownClick;
        if (_textBox is not null)
        {
            _textBox.LostFocus += OnTextBoxLostFocus;
            _textBox.KeyDown += OnTextBoxKeyDown;
            _textBox.Text = FormatValue();
        }
    }

    private void OnUpClick(object sender, RoutedEventArgs e) => StepUp();

    private void OnDownClick(object sender, RoutedEventArgs e) => StepDown();

    private void OnTextBoxLostFocus(object sender, RoutedEventArgs e) => CommitText();

    private void OnTextBoxKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Up:
                StepUp();
                e.Handled = true;
                break;
            case Key.Down:
                StepDown();
                e.Handled = true;
                break;
            case Key.Enter:
                CommitText();
                e.Handled = true;
                break;
        }
    }
}