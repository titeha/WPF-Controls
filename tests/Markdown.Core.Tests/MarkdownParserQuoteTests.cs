using Markdown.Core;

using Xunit;

namespace Markdown.Core.Tests
{
  /// <summary>
  /// Тесты цитат (&gt;): вложенность, список внутри, прерывание абзаца,
  /// завершение на не-цитатной строке, пустая строка цитаты как разделитель абзацев.
  /// </summary>
  public class MarkdownParserQuoteTests
  {
    [Fact]
    public void Parse_SimpleQuote_ProducesQuoteBlockWithParagraph()
    {
      var doc = MarkdownParser.Parse("> цитата");

      var quote = Assert.IsType<QuoteBlock>(Assert.Single(doc.Blocks));
      Assert.Equal("цитата", SingleText(Assert.IsType<ParagraphBlock>(quote.Blocks[0]).Inlines));
    }

    [Fact]
    public void Parse_NestedQuote_ProducesNestedQuoteBlock()
    {
      var doc = MarkdownParser.Parse("> > вложенно");

      var outer = Assert.IsType<QuoteBlock>(Assert.Single(doc.Blocks));
      var inner = Assert.IsType<QuoteBlock>(Assert.Single(outer.Blocks));
      Assert.Equal("вложенно", SingleText(Assert.IsType<ParagraphBlock>(inner.Blocks[0]).Inlines));
    }

    [Fact]
    public void Parse_QuoteWithListInside_ParsesList()
    {
      var doc = MarkdownParser.Parse("> - пункт");

      var quote = Assert.IsType<QuoteBlock>(Assert.Single(doc.Blocks));
      var list = Assert.IsType<ListBlock>(Assert.Single(quote.Blocks));
      Assert.False(list.IsOrdered);
      Assert.Single(list.Items);
    }

    [Fact]
    public void Parse_QuoteInterruptsParagraph()
    {
      var doc = MarkdownParser.Parse("текст\n> цитата");

      Assert.Equal(2, doc.Blocks.Count);
      Assert.Equal("текст", SingleText(Assert.IsType<ParagraphBlock>(doc.Blocks[0]).Inlines));
      var quote = Assert.IsType<QuoteBlock>(doc.Blocks[1]);
      Assert.Equal("цитата", SingleText(Assert.IsType<ParagraphBlock>(quote.Blocks[0]).Inlines));
    }

    [Fact]
    public void Parse_QuoteEndsAtNonQuoteLine()
    {
      var doc = MarkdownParser.Parse("> а\nобычная строка");

      Assert.Equal(2, doc.Blocks.Count);
      Assert.IsType<QuoteBlock>(doc.Blocks[0]);
      Assert.Equal("обычная строка", SingleText(Assert.IsType<ParagraphBlock>(doc.Blocks[1]).Inlines));
    }

    [Fact]
    public void Parse_QuoteWithBlankQuoteLine_SplitsParagraphs()
    {
      var doc = MarkdownParser.Parse("> а\n>\n> б");

      var quote = Assert.IsType<QuoteBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(2, quote.Blocks.Count);
      Assert.Equal("а", SingleText(Assert.IsType<ParagraphBlock>(quote.Blocks[0]).Inlines));
      Assert.Equal("б", SingleText(Assert.IsType<ParagraphBlock>(quote.Blocks[1]).Inlines));
    }

    [Fact]
    public void Parse_QuoteWithUpToThreeSpacesIndent_Quotes()
    {
      var doc = MarkdownParser.Parse("   > цитата");

      Assert.IsType<QuoteBlock>(Assert.Single(doc.Blocks));
    }

    [Fact]
    public void Parse_QuoteWithFourSpacesIndent_IsNotQuote()
    {
      var doc = MarkdownParser.Parse("    > цитата");

      Assert.DoesNotContain(doc.Blocks, b => b is QuoteBlock);
    }

    private static string SingleText(IReadOnlyList<MarkdownInline> inlines)
    {
      Assert.Single(inlines);
      return Assert.IsType<TextRun>(inlines[0]).Text;
    }
  }
}
