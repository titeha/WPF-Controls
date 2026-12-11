using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MaskedEdit;

/// <summary>
/// Маскированный ввод для WPF (аналог WinForms MaskedTextBox, базовый набор масок).
/// Маска: 0 обяз. цифра; 9 и # опц. цифра/пробел/знак; L и ? буква; A и a буква/цифра; амперсанд и C любой;
/// прочие символы — литералы; обратный слэш экранирует следующий символ.
/// </summary>
public class MaskedTextBox : TextBox
{
    private MaskSlot[] _slots = Array.Empty<MaskSlot>();
    private char[] _display = Array.Empty<char>();
    private bool _updating;

    static MaskedTextBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(MaskedTextBox), new FrameworkPropertyMetadata(typeof(TextBox)));
    }

    public MaskedTextBox()
    {
        DataObject.AddPastingHandler(this, OnPasting);
    }

    #region Mask / PromptChar

    public static readonly DependencyProperty MaskProperty =
        DependencyProperty.Register(nameof(Mask), typeof(string), typeof(MaskedTextBox),
            new FrameworkPropertyMetadata(string.Empty, OnMaskChanged));

    /// <summary>Маска ввода (см. описание класса).</summary>
    public string Mask
    {
        get => (string)GetValue(MaskProperty);
        set => SetValue(MaskProperty, value);
    }

    public static readonly DependencyProperty PromptCharProperty =
        DependencyProperty.Register(nameof(PromptChar), typeof(char), typeof(MaskedTextBox),
            new FrameworkPropertyMetadata('_', OnMaskChanged));

    /// <summary>Символ-заполнитель незаполненных позиций (по умолчанию '_').</summary>
    public char PromptChar
    {
        get => (char)GetValue(PromptCharProperty);
        set => SetValue(PromptCharProperty, value);
    }

    private static void OnMaskChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((MaskedTextBox)d).Rebuild();

    #endregion

    #region Value / IsMaskComplete

    private static readonly DependencyPropertyKey ValuePropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Value), typeof(string), typeof(MaskedTextBox),
            new FrameworkPropertyMetadata(string.Empty));
    public static readonly DependencyProperty ValueProperty = ValuePropertyKey.DependencyProperty;
    /// <summary>Введённые символы редактируемых позиций (без литералов и промптов).</summary>
    public string Value => (string)GetValue(ValueProperty);

    private static readonly DependencyPropertyKey IsMaskCompletePropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsMaskComplete), typeof(bool), typeof(MaskedTextBox),
            new FrameworkPropertyMetadata(false));
    public static readonly DependencyProperty IsMaskCompleteProperty = IsMaskCompletePropertyKey.DependencyProperty;
    /// <summary>Все обязательные позиции заполнены.</summary>
    public bool IsMaskComplete => (bool)GetValue(IsMaskCompleteProperty);

    #endregion

    private void Rebuild()
    {
        _slots = string.IsNullOrEmpty(Mask) ? Array.Empty<MaskSlot>() : MaskParser.Parse(Mask);
        _display = MaskParser.Template(_slots, PromptChar).ToCharArray();
        if (_slots.Length > 0)
            Commit(NextEditable(0));
        UpdateValue();
    }

    private int NextEditable(int from)
    {
        for (int i = Math.Max(0, from); i < _slots.Length; i++)
            if (!_slots[i].IsLiteral) return i;
        return -1;
    }

    private int PrevEditable(int from)
    {
        for (int i = Math.Min(_slots.Length - 1, from); i >= 0; i--)
            if (!_slots[i].IsLiteral) return i;
        return -1;
    }

    private void Commit(int caret)
    {
        _updating = true;
        Text = new string(_display);
        _updating = false;
        SelectionStart = caret < 0 ? _display.Length : caret;
        SelectionLength = 0;
        UpdateValue();
    }

    private void UpdateValue()
    {
        var sb = new System.Text.StringBuilder();
        bool complete = true;
        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].IsLiteral) continue;
            char c = _display[i];
            if (c != PromptChar) sb.Append(c);
            if (_slots[i].Required && c == PromptChar) complete = false;
        }
        SetValue(ValuePropertyKey, sb.ToString());
        SetValue(IsMaskCompletePropertyKey, complete && _slots.Length > 0);
    }

    protected override void OnPreviewTextInput(TextCompositionEventArgs e)
    {
        if (_slots.Length == 0) { base.OnPreviewTextInput(e); return; }
        int pos = NextEditable(SelectionStart);
        foreach (char c in e.Text)
        {
            if (pos < 0) break;
            if (_slots[pos].Accepts(c))
            {
                _display[pos] = c;
                pos = NextEditable(pos + 1);
            }
        }
        Commit(pos);
        e.Handled = true;
        base.OnPreviewTextInput(e);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (_slots.Length > 0)
        {
            if (e.Key == Key.Back)
            {
                int idx = PrevEditable(SelectionStart - 1);
                if (idx >= 0) { _display[idx] = PromptChar; Commit(idx); }
                e.Handled = true;
            }
            else if (e.Key == Key.Delete)
            {
                int idx = NextEditable(SelectionStart);
                if (idx >= 0) { _display[idx] = PromptChar; Commit(idx); }
                e.Handled = true;
            }
        }
        base.OnPreviewKeyDown(e);
    }

    private void OnPasting(object sender, DataObjectPastingEventArgs e)
    {
        if (_slots.Length > 0 && e.DataObject.GetDataPresent(DataFormats.Text))
        {
            var text = (string)e.DataObject.GetData(DataFormats.Text);
            int pos = NextEditable(SelectionStart);
            foreach (char c in text)
            {
                if (pos < 0) break;
                if (_slots[pos].Accepts(c))
                {
                    _display[pos] = c;
                    pos = NextEditable(pos + 1);
                }
            }
            Commit(pos);
        }
        e.CancelCommand();
    }

    protected override void OnTextChanged(TextChangedEventArgs e)
    {
        base.OnTextChanged(e);
        if (_slots.Length > 0 && !_updating && Text != new string(_display))
        {
            _updating = true;
            Text = new string(_display);
            _updating = false;
        }
    }
}