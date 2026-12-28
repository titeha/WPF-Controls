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