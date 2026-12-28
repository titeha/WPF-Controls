using Markdown.Core;

using Xunit;

namespace Markdown.Core.Tests
{
  /// <summary>
  /// Тесты кода с отступом 4 пробела: блок на границе, снятие отступа,
  /// пустые строки внутри, невозможность прервать абзац.
  /// </summary>
  public class MarkdownParserIndentedCodeTests
  {
    [Fact]
    public void Parse_IndentedLine_AfterBlank_IsCodeBlock()
    {
      var doc = MarkdownParser.Parse("текст\n\n    индентированный код");

      Assert.Equal(2, doc.Blocks.Count);
      Assert.IsType<ParagraphBlock>(doc.Blocks[0]);
      var code = Assert.IsType<CodeBlock>(doc.Blocks[1]);
      Assert.Null(code.Language);
      Assert.Equal("индентированный код", code.Content);
    }

    [Fact]
    public void Parse_MultipleIndentedLines_SingleCodeBlock()
    {
      var doc = MarkdownParser.Parse("    строка1\n    строка2");

      var code = Assert.IsType<CodeBlock>(Assert.Single(doc.Blocks));
      Assert.Equal("строка1\nстрока2", code.Content);
    }

    [Fact]
    public void Parse_ExtraIndent_PreservedAfterStrippingFour()
    {
      var doc = MarkdownParser.Parse("    код\n      доп");

      var code = Assert.IsType<CodeBlock>(Assert.Single(doc.Blocks));
      Assert.Equal("код\n  доп", code.Content);
    }

    [Fact]
    public void Parse_IndentedLine_DoesNotInterruptParagraph()
    {
      var doc = MarkdownParser.Parse("текст\n    ещё");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Equal("текст ещё", SingleText(paragraph.Inlines));
    }

    [Fact]
    public void Parse_BlankLineInsideCode_StaysInCode()
    {
      var doc = MarkdownParser.Parse("    строка1\n\n    строка2");

      var code = Assert.IsType<CodeBlock>(Assert.Single(doc.Blocks));
      Assert.Equal("строка1\n\nстрока2", code.Content);
    }

    [Fact]
    public void Parse_CodeEndsAtNonIndented()
    {
      var doc = MarkdownParser.Parse("    код\nпосле");

      Assert.Equal(2, doc.Blocks.Count);
      var code = Assert.IsType<CodeBlock>(doc.Blocks[0]);
      Assert.Equal("код", code.Content);
      Assert.Equal("после", SingleText(Assert.IsType<ParagraphBlock>(doc.Blocks[1]).Inlines));
    }

    [Fact]
    public void Parse_ThreeSpaceIndent_IsParagraph()
    {
      var doc = MarkdownParser.Parse("   код");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Equal("код", SingleText(paragraph.Inlines));
    }

    private static string SingleText(IReadOnlyList<MarkdownInline> inlines)
    {
      Assert.Single(inlines);
      return Assert.IsType<TextRun>(inlines[0]).Text;
    }
  }
}
