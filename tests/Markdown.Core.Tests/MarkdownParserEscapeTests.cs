using Markdown.Core;

using Xunit;

namespace Markdown.Core.Tests
{
  /// <summary>
  /// Тесты backslash-эскейпов: \* \_ \` \[ \\ и прочая ASCII-пунктуация → литерал;
  /// не-пунктуация после \ остаётся как есть.
  /// </summary>
  public class MarkdownParserEscapeTests
  {
    [Fact]
    public void Parse_EscapedAsterisks_StaysLiteral()
    {
      var doc = MarkdownParser.Parse(@"\*не жирный\*");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.DoesNotContain(paragraph.Inlines, i => i is StrongRun or EmphasisRun);
      Assert.Equal("*не жирный*", SingleText(paragraph.Inlines));
    }

    [Fact]
    public void Parse_EscapedUnderscore_StaysLiteral()
    {
      var doc = MarkdownParser.Parse(@"\_snake\_case");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.DoesNotContain(paragraph.Inlines, i => i is EmphasisRun);
      Assert.Equal("_snake_case", SingleText(paragraph.Inlines));
    }

    [Fact]
    public void Parse_EscapedBacktick_StaysLiteral()
    {
      var doc = MarkdownParser.Parse(@"\`код\`");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.DoesNotContain(paragraph.Inlines, i => i is CodeRun);
      Assert.Equal("`код`", SingleText(paragraph.Inlines));
    }

    [Fact]
    public void Parse_EscapedBracket_StaysLiteral()
    {
      var doc = MarkdownParser.Parse(@"\[текст](url)");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.DoesNotContain(paragraph.Inlines, i => i is LinkRun);
      Assert.Equal("[текст](url)", SingleText(paragraph.Inlines));
    }

    [Fact]
    public void Parse_EscapedBackslash_StaysLiteral()
    {
      var doc = MarkdownParser.Parse(@"путь\\файл");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(@"путь\файл", SingleText(paragraph.Inlines));
    }

    [Fact]
    public void Parse_BackslashBeforeLetter_StaysAsIs()
    {
      var doc = MarkdownParser.Parse(@"\a");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(@"\a", SingleText(paragraph.Inlines));
    }

    [Fact]
    public void Parse_EscapedTildes_StaysLiteral()
    {
      var doc = MarkdownParser.Parse(@"\~\~не зачёркнуто\~\~");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.DoesNotContain(paragraph.Inlines, i => i is StrikethroughRun);
      Assert.Equal("~~не зачёркнуто~~", SingleText(paragraph.Inlines));
    }

    private static string SingleText(IReadOnlyList<MarkdownInline> inlines)
    {
      Assert.Single(inlines);
      return Assert.IsType<TextRun>(inlines[0]).Text;
    }
  }
}
