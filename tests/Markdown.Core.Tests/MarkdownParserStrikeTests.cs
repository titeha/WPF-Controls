using Markdown.Core;

using Xunit;

namespace Markdown.Core.Tests
{
  /// <summary>
  /// Тесты зачёркивания `~~текст~~` (GFM): вложенное форматирование, незакрытая тильда,
  /// пустое содержимое, несколько зачёркиваний в строке, тройные тильды — не зачёркивание.
  /// </summary>
  public class MarkdownParserStrikeTests
  {
    [Fact]
    public void Parse_Strikethrough_ProducesStrikethroughRun()
    {
      var doc = MarkdownParser.Parse("~~старое~~");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var strike = Assert.IsType<StrikethroughRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal("старое", SingleText(strike.Inlines));
    }

    [Fact]
    public void Parse_StrikethroughWithBoldInside_ParsesNested()
    {
      var doc = MarkdownParser.Parse("~~**важное**~~");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var strike = Assert.IsType<StrikethroughRun>(Assert.Single(paragraph.Inlines));
      var strong = Assert.IsType<StrongRun>(Assert.Single(strike.Inlines));
      Assert.Equal("важное", SingleText(strong.Inlines));
    }

    [Fact]
    public void Parse_UnclosedStrikethrough_StaysLiteral()
    {
      var doc = MarkdownParser.Parse("~~без конца");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Equal("~~без конца", SingleText(paragraph.Inlines));
    }

    [Fact]
    public void Parse_EmptyStrikethrough_StaysLiteral()
    {
      // Пробел после открывающих тильд — не зачёркивание (отдельный «~~~~» — это fence).
      var doc = MarkdownParser.Parse("~~ ~~");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Equal("~~ ~~", SingleText(paragraph.Inlines));
    }

    [Fact]
    public void Parse_TwoStrikethroughs_SeparatedByText()
    {
      var doc = MarkdownParser.Parse("~~a~~b~~c~~");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(3, paragraph.Inlines.Count);
      Assert.Equal("a", SingleText(Assert.IsType<StrikethroughRun>(paragraph.Inlines[0]).Inlines));
      Assert.Equal("b", Assert.IsType<TextRun>(paragraph.Inlines[1]).Text);
      Assert.Equal("c", SingleText(Assert.IsType<StrikethroughRun>(paragraph.Inlines[2]).Inlines));
    }

    [Fact]
    public void Parse_TripleTilde_IsNotStrikethrough()
    {
      // Тройные тильды не зачёркивание; инлайновые (не в начале строки, иначе это fence).
      var doc = MarkdownParser.Parse("текст ~~~тройная~~~ конец");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.DoesNotContain(paragraph.Inlines, i => i is StrikethroughRun);
      Assert.Equal("текст ~~~тройная~~~ конец", SingleText(paragraph.Inlines));
    }

    private static string SingleText(IReadOnlyList<MarkdownInline> inlines)
    {
      Assert.Single(inlines);
      return Assert.IsType<TextRun>(inlines[0]).Text;
    }
  }
}
