using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using Xunit;

namespace UpDown.Tests;

internal static class Sta
{
    public static void Run(Action action)
    {
        Exception? ex = null;
        var t = new Thread(() => { try { action(); } catch (Exception e) { ex = e; } });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        if (ex != null) ExceptionDispatchInfo.Capture(ex).Throw();
    }
}

public class ClampTests
{
    [Theory]
    [InlineData(5, 0, 10, 5)]
    [InlineData(-5, 0, 10, 0)]
    [InlineData(15, 0, 10, 10)]
    [InlineData(0, 0, 10, 0)]
    [InlineData(10, 0, 10, 10)]
    [InlineData(-1, -10, 10, -1)]
    [InlineData(100, -10, 10, 10)]
    public void Clamp_LimitsToRange(decimal value, decimal min, decimal max, decimal expected)
        => Assert.Equal(expected, UpDown.Clamp(value, min, max));
}

public class UpDownTests
{
    [Fact]
    public void DefaultValue_IsZero() => Sta.Run(() =>
    {
        var up = new UpDown();
        Assert.Equal(0m, up.Value);
    });

    [Fact]
    public void Value_WithinRange_IsKept() => Sta.Run(() =>
    {
        var up = new UpDown { Minimum = 0, Maximum = 10, Value = 5 };
        Assert.Equal(5m, up.Value);
    });

    [Fact]
    public void Value_AboveMaximum_IsClamped() => Sta.Run(() =>
    {
        var up = new UpDown { Minimum = 0, Maximum = 10, Value = 15 };
        Assert.Equal(10m, up.Value);
    });

    [Fact]
    public void Value_BelowMinimum_IsClamped() => Sta.Run(() =>
    {
        var up = new UpDown { Minimum = 0, Maximum = 10, Value = -5 };
        Assert.Equal(0m, up.Value);
    });

    [Fact]
    public void Maximum_Change_RecoercesValue() => Sta.Run(() =>
    {
        var up = new UpDown { Minimum = 0, Maximum = 100, Value = 50 };
        Assert.Equal(50m, up.Value);
        up.Maximum = 10;
        Assert.Equal(10m, up.Value);
    });

    [Fact]
    public void StepUp_IncreasesByIncrement() => Sta.Run(() =>
    {
        var up = new UpDown { Minimum = 0, Maximum = 10, Increment = 2, Value = 3 };
        up.StepUp();
        Assert.Equal(5m, up.Value);
    });

    [Fact]
    public void StepDown_DecreasesByIncrement() => Sta.Run(() =>
    {
        var up = new UpDown { Minimum = 0, Maximum = 10, Increment = 2, Value = 3 };
        up.StepDown();
        Assert.Equal(1m, up.Value);
    });

    [Fact]
    public void StepUp_AtMaximum_Stays() => Sta.Run(() =>
    {
        var up = new UpDown { Minimum = 0, Maximum = 10, Value = 10 };
        up.StepUp();
        Assert.Equal(10m, up.Value);
    });

    [Fact]
    public void StepDown_AtMinimum_Stays() => Sta.Run(() =>
    {
        var up = new UpDown { Minimum = 0, Maximum = 10, Value = 0 };
        up.StepDown();
        Assert.Equal(0m, up.Value);
    });

    [Fact]
    public void CoerceValue_WhenMinimumGreaterThanMaximum_ReturnsMaximum() => Sta.Run(() =>
    {
        var up = new UpDown { Minimum = 10, Maximum = 5, Value = 7 };
        Assert.Equal(5m, up.Value);
    });

    [Fact]
    public void StepUp_NearMaximum_NoOverflow() => Sta.Run(() =>
    {
        var up = new UpDown
        {
            Minimum = 0,
            Maximum = decimal.MaxValue,
            Increment = 10,
            Value = decimal.MaxValue - 1
        };
        up.StepUp();
        Assert.Equal(decimal.MaxValue, up.Value);
    });

    [Fact]
    public void StepDown_AtMinimum_NoUnderflow() => Sta.Run(() =>
    {
        var up = new UpDown
        {
            Minimum = decimal.MinValue,
            Maximum = 0,
            Increment = 10,
            Value = decimal.MinValue + 1
        };
        up.StepDown();
        Assert.Equal(decimal.MinValue, up.Value);
    });

    [Fact]
    public void Step_HugeIncrement_NoOverflow() => Sta.Run(() =>
    {
        // Огромный Increment: «Maximum - Increment» при отрицательном Maximum
        // выходит за decimal.MinValue, «Minimum + Increment» при положительном
        // Minimum — за decimal.MaxValue. Шаг должен доводить до границы без исключения.
        var up = new UpDown { Minimum = -200, Maximum = -100, Increment = decimal.MaxValue, Value = -150 };
        up.StepUp();
        Assert.Equal(-100m, up.Value);

        var down = new UpDown { Minimum = 100, Maximum = 200, Increment = decimal.MaxValue, Value = 150 };
        down.StepDown();
        Assert.Equal(100m, down.Value);
    });

    [Fact]
    public void DefaultMaximum_DoesNotClampLargeValue() => Sta.Run(() =>
    {
        // Дефолт Maximum = decimal.MaxValue (с 0.2.0): значения без явного Maximum не режутся.
        Assert.Equal(500m, new UpDown { Value = 500m }.Value);
        Assert.Equal(1_000_000_000m, new UpDown { Value = 1_000_000_000m }.Value);
        Assert.Equal(1_000_000_000m, new UpDown { Value = 1_000_000_000m }.Value);
    });

    [Fact]
    public void StepUp_FromAboveOldDefault_PreservesSource() => Sta.Run(() =>
    {
        // Источник (500) не теряется: первый StepUp даёт 501, а не 100.
        var up = new UpDown { Value = 500m };
        up.StepUp();
        Assert.Equal(501m, up.Value);
    });
}

/// <summary>
/// Регрессионные тесты на то, что WPF находит шаблон из <c>Themes/Generic.xaml</c>.
/// Это работает только при наличии атрибута <c>ThemeInfo</c> в сборке (п.1 задания S1):
/// без него implicit-стиль с шаблоном не подключается и <c>up.Template</c> равен null.
/// Шаблон применяется только когда элемент находится в визуальном дереве (headless-факт WPF),
/// поэтому элемент показываем в <c>Window</c> — это стандартный способ прогрузки
/// тематических словарей ресурсов из ThemeInfo в безоконном тесте.
/// </summary>
public class TemplateTests
{
    private static UpDown ShowUpDown() =>
        (UpDown)new Window { Content = new UpDown() }.Content;

    [Fact]
    public void Template_IsFound_ViaThemeInfo() => Sta.Run(() =>
    {
        var win = new Window { Content = ShowUpDown() };
        var up = (UpDown)win.Content;
        win.Show();
        try
        {
            up.ApplyTemplate();
            Assert.NotNull(up.Template);
            Assert.IsType<TextBox>(up.Template!.FindName(UpDown.PART_TextBox, up));
        }
        finally { win.Close(); }
    });

    [Fact]
    public void Template_TextBox_ShowsCurrentValue() => Sta.Run(() =>
    {
        var win = new Window { Content = ShowUpDown() };
        var up = (UpDown)win.Content;
        win.Show();
        try
        {
            up.ApplyTemplate();
            var textBox = Assert.IsType<TextBox>(up.Template!.FindName(UpDown.PART_TextBox, up));
            Assert.Equal("0", textBox.Text);

            up.Value = 5;
            Assert.Equal("5", textBox.Text);
        }
        finally { win.Close(); }
    });
}

public class StringFormatTests
{
    private static readonly CultureInfo RuCulture = new("ru-RU");

    // Считывает текст в PART_TextBox после применения шаблона (элемент в дереве Window).
    private static string ReadText(Action<UpDown> configure)
    {
        string text = string.Empty;
        Sta.Run(() =>
        {
            var win = new Window { Content = new UpDown() };
            var up = (UpDown)win.Content;
            configure(up);
            win.Show();
            try
            {
                up.ApplyTemplate();
                var textBox = Assert.IsType<TextBox>(up.Template!.FindName(UpDown.PART_TextBox, up));
                text = textBox.Text ?? string.Empty;
            }
            finally { win.Close(); }
        });
        return text;
    }

    // Устанавливает детерминированную культуру (ru-RU) на время действия и возвращает прежнюю.
    private static void WithCulture(CultureInfo culture, Action action)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = culture;
            action();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void StringFormat_ZeroTwo_Decimals() => WithCulture(RuCulture, () =>
    {
        Assert.Equal("0,80", ReadText(u =>
        {
            u.StringFormat = "0.00";
            u.Value = 0.8m;
        }));
        Assert.Equal("3,00", ReadText(u =>
        {
            u.StringFormat = "0.00";
            u.Value = 3m;
        }));
    });

    [Fact]
    public void StringFormat_ZeroHashHash() => WithCulture(RuCulture, () =>
    {
        Assert.Equal("0,8", ReadText(u =>
        {
            u.StringFormat = "0.##";
            u.Value = 0.8m;
        }));
        Assert.Equal("3", ReadText(u =>
        {
            u.StringFormat = "0.##";
            u.Value = 3m;
        }));
    });

    [Fact]
    public void StringFormat_Null_UsesCultureDefault() => WithCulture(RuCulture, () =>
    {
        Assert.Equal("3", ReadText(u => { u.Value = 3m; }));
    });

    [Fact]
    public void StringFormat_Change_OnTheFly_Reformats() => WithCulture(RuCulture, () =>
    {
        string text = string.Empty;
        Sta.Run(() =>
        {
            var win = new Window { Content = new UpDown() };
            var up = (UpDown)win.Content;
            up.StringFormat = "0.00";
            up.Value = 3m;
            win.Show();
            try
            {
                up.ApplyTemplate();
                var textBox = Assert.IsType<TextBox>(up.Template!.FindName(UpDown.PART_TextBox, up));
                text = textBox.Text ?? string.Empty;
                // Сменяем формат без переприменения шаблона — текст переформатируется сразу.
                up.StringFormat = "0.##";
                text = textBox.Text ?? string.Empty;
            }
            finally { win.Close(); }
        });
        Assert.Equal("3", text);
    });

    [Fact]
    public void StringFormat_BeforeTemplate_Applied_OnApplyTemplate() => WithCulture(RuCulture, () =>
    {
        // Формат задан до применения шаблона (как привязка в XAML) — применяется на OnApplyTemplate.
        Assert.Equal("3,00", ReadText(u =>
        {
            u.StringFormat = "0.00";
            u.Value = 3m;
        }));
    });

    [Fact]
    public void StringFormat_Invalid_FallsBack_NoFormat() => WithCulture(RuCulture, () =>
    {
        // «X» — шестнацатеричный стандартный формат, не поддерживаемый decimal: вызывает
        // FormatException, который ловится и даёт вывод без формата (не роняем приложение).
        Assert.Equal("3", ReadText(u =>
        {
            u.StringFormat = "X";
            u.Value = 3m;
        }));
    });
}
