using Markdown.Core;

using Xunit;

namespace Markdown.Core.Tests
{
  /// <summary>
  /// Тесты жёстких переносов: 2+ пробела или нечётный слэш в конце строки → HardBreakInline;
  /// одинарный пробел и обычный перенос — мягкий (пробел, сливается в текст).
  /// </summary>
  public class MarkdownParserHardBreakTests
  {
    [Fact]
    public void Parse_TwoTrailingSpaces_ProducesHardBreak()
    {
      var doc = MarkdownParser.Parse("перенос  \nвторая строка");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(3, paragraph.Inlines.Count);
      Assert.Equal("перенос", Assert.IsType<TextRun>(paragraph.Inlines[0]).Text);
      Assert.IsType<HardBreakInline>(paragraph.Inlines[1]);
      Assert.Equal("вторая строка", Assert.IsType<TextRun>(paragraph.Inlines[2]).Text);
    }

    [Fact]
    public void Parse_TrailingBackslash_ProducesHardBreak()
    {
      var doc = MarkdownParser.Parse("перенос\\\nвторая строка");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(3, paragraph.Inlines.Count);
      Assert.Equal("перенос", Assert.IsType<TextRun>(paragraph.Inlines[0]).Text);
      Assert.IsType<HardBreakInline>(paragraph.Inlines[1]);
      Assert.Equal("вторая строка", Assert.IsType<TextRun>(paragraph.Inlines[2]).Text);
    }

    [Fact]
    public void Parse_SingleTrailingSpace_StaysSoftBreak()
    {
      var doc = MarkdownParser.Parse("перенос \nвторая строка");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Single(paragraph.Inlines);
      Assert.Equal("перенос вторая строка", Assert.IsType<TextRun>(paragraph.Inlines[0]).Text);
    }

    [Fact]
    public void Parse_PlainNewline_StaysSoftBreak()
    {
      var doc = MarkdownParser.Parse("перенос\nвторая строка");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Single(paragraph.Inlines);
      Assert.Equal("перенос вторая строка", Assert.IsType<TextRun>(paragraph.Inlines[0]).Text);
    }

    [Fact]
    public void Parse_HardBreakAfterFormatting_KeepsBoth()
    {
      var doc = MarkdownParser.Parse("**жирный**  \nтекст");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(3, paragraph.Inlines.Count);
      Assert.IsType<StrongRun>(paragraph.Inlines[0]);
      Assert.IsType<HardBreakInline>(paragraph.Inlines[1]);
      Assert.Equal("текст", Assert.IsType<TextRun>(paragraph.Inlines[2]).Text);
    }

    [Fact]
    public void Parse_TrailingSpacesOnLastLine_NoHardBreak()
    {
      var doc = MarkdownParser.Parse("текст  ");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Single(paragraph.Inlines);
      Assert.Equal("текст", Assert.IsType<TextRun>(paragraph.Inlines[0]).Text);
    }

    [Fact]
    public void Parse_EscapedBackslashAtEnd_NoHardBreak()
    {
      var doc = MarkdownParser.Parse("путь\\\\\nфайл");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      // \\ в конце — литерал (чётное число слэшей), перенос мягкий.
      Assert.Single(paragraph.Inlines);
      Assert.Equal(@"путь\ файл", Assert.IsType<TextRun>(paragraph.Inlines[0]).Text);
    }
  }
}
