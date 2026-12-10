using System.Runtime.ExceptionServices;
using Xunit;

namespace MaskedEdit.Tests;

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

public class MaskParserTests
{
    [Fact]
    public void Parse_Phone_LiteralsAndSlots()
    {
        var slots = MaskParser.Parse("+7 (000) 000-00-00");
        Assert.Equal(18, slots.Length);
        Assert.True(slots[0].IsLiteral); Assert.Equal('+', slots[0].Literal);
        Assert.False(slots[4].IsLiteral); Assert.Equal('0', slots[4].MaskChar); Assert.True(slots[4].Required);
    }

    [Fact]
    public void Template_UsesPrompt()
    {
        var slots = MaskParser.Parse("+7 (000) 000-00-00");
        Assert.Equal("+7 (___) ___-__-__", MaskParser.Template(slots, '_'));
    }

    [Theory]
    [InlineData('0', '5', true)]
    [InlineData('0', 'a', false)]
    [InlineData('9', ' ', true)]
    [InlineData('#', '-', true)]
    [InlineData('L', 'a', true)]
    [InlineData('L', '1', false)]
    [InlineData('A', '1', true)]
    [InlineData('&', '#', true)]
    public void Accepts_Rules(char mask, char input, bool expected)
    {
        var slot = new MaskSlot { MaskChar = mask };
        Assert.Equal(expected, slot.Accepts(input));
    }

    [Fact]
    public void Escape_MakesLiteral()
    {
        var slots = MaskParser.Parse("\\00");
        Assert.True(slots[0].IsLiteral); Assert.Equal('0', slots[0].Literal);
        Assert.False(slots[1].IsLiteral);
    }
}

public class MaskedTextBoxTests
{
    [Fact]
    public void Mask_SetsTemplateAndEmptyValue() => Sta.Run(() =>
    {
        var box = new MaskedTextBox { Mask = "+7 (000) 000-00-00" };
        Assert.Equal("+7 (___) ___-__-__", box.Text);
        Assert.Equal(string.Empty, box.Value);
        Assert.False(box.IsMaskComplete);
    });

    [Fact]
    public void NoMask_BehavesLikeTextBox() => Sta.Run(() =>
    {
        var box = new MaskedTextBox();
        box.Text = "free text";
        Assert.Equal("free text", box.Text);
    });
}