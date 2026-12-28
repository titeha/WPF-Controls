using Markdown.Core;

using Xunit;

namespace Markdown.Core.Tests
{
  /// <summary>
  /// Тесты setext-заголовков: === (h1) и --- (h2) под текстом абзаца.
  /// </summary>
  public class MarkdownParserSetextTests
  {
    [Fact]
    public void Parse_UnderlineEquals_ParsesLevelOne()
    {
      var doc = MarkdownParser.Parse("Заголовок\n========");

      var heading = Assert.IsType<HeadingBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(1, heading.Level);
      Assert.Equal("Заголовок", SingleText(heading.Inlines));
    }

    [Fact]
    public void Parse_UnderlineDashes_ParsesLevelTwo()
    {
      var doc = MarkdownParser.Parse("Заголовок\n--------");

      var heading = Assert.IsType<HeadingBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(2, heading.Level);
      Assert.Equal("Заголовок", SingleText(heading.Inlines));
    }

    [Fact]
    public void Parse_MultipleLines_JoinsIntoHeading()
    {
      var doc = MarkdownParser.Parse("строка один\nстрока два\n===");

      var heading = Assert.IsType<HeadingBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(1, heading.Level);
      Assert.Equal("строка один строка два", SingleText(heading.Inlines));
    }

    [Fact]
    public void Parse_DashesAlone_IsThematicBreak()
    {
      var doc = MarkdownParser.Parse("---");

      Assert.IsType<ThematicBreakBlock>(Assert.Single(doc.Blocks));
    }

    [Fact]
    public void Parse_HeadingThenText_SplitsBlocks()
    {
      var doc = MarkdownParser.Parse("текст\n---\nпосле");

      Assert.Equal(2, doc.Blocks.Count);
      var heading = Assert.IsType<HeadingBlock>(doc.Blocks[0]);
      Assert.Equal(2, heading.Level);
      Assert.Equal("текст", SingleText(heading.Inlines));
      Assert.Equal("после", SingleText(Assert.IsType<ParagraphBlock>(doc.Blocks[1]).Inlines));
    }

    [Fact]
    public void Parse_SetextWithFormatting_ParsesInlines()
    {
      var doc = MarkdownParser.Parse("**жирный**\n===");

      var heading = Assert.IsType<HeadingBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(1, heading.Level);
      Assert.IsType<StrongRun>(Assert.Single(heading.Inlines));
    }

    [Fact]
    public void Parse_EqualsAlone_IsParagraph()
    {
      var doc = MarkdownParser.Parse("===");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Equal("===", SingleText(paragraph.Inlines));
    }

    [Fact]
    public void Parse_ThematicBreakWithBlankLines_StaysThematicBreak()
    {
      var doc = MarkdownParser.Parse("текст\n\n---\n\nпосле");

      Assert.Equal(3, doc.Blocks.Count);
      Assert.IsType<ParagraphBlock>(doc.Blocks[0]);
      Assert.IsType<ThematicBreakBlock>(doc.Blocks[1]);
      Assert.IsType<ParagraphBlock>(doc.Blocks[2]);
    }

    private static string SingleText(IReadOnlyList<MarkdownInline> inlines)
    {
      Assert.Single(inlines);
      return Assert.IsType<TextRun>(inlines[0]).Text;
    }
  }
}
