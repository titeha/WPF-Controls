using Markdown.Core;

using Xunit;

namespace Markdown.Core.Tests
{
  /// <summary>
  /// Тесты автолинков (&lt;scheme:...&gt;, &lt;user@host&gt;) и title ссылок [t](u "title").
  /// </summary>
  public class MarkdownParserAutolinkTests
  {
    [Fact]
    public void Parse_HttpAutolink_ProducesLinkRun()
    {
      var doc = MarkdownParser.Parse("<https://example.com>");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var link = Assert.IsType<LinkRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal("https://example.com", link.Url);
      Assert.Null(link.Title);
      Assert.Equal("https://example.com", SingleText(link.Inlines));
    }

    [Fact]
    public void Parse_MailtoAutolink_ProducesLinkRun()
    {
      var doc = MarkdownParser.Parse("<mailto:anna@example.com>");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var link = Assert.IsType<LinkRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal("mailto:anna@example.com", link.Url);
    }

    [Fact]
    public void Parse_EmailAutolink_PrefixesMailto()
    {
      var doc = MarkdownParser.Parse("<anna@example.com>");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var link = Assert.IsType<LinkRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal("mailto:anna@example.com", link.Url);
      Assert.Equal("anna@example.com", SingleText(link.Inlines));
    }

    [Fact]
    public void Parse_AutolinkInsideText_SplitsAround()
    {
      var doc = MarkdownParser.Parse("см. <https://x.dev> далее");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(3, paragraph.Inlines.Count);
      Assert.Equal("см. ", Assert.IsType<TextRun>(paragraph.Inlines[0]).Text);
      Assert.IsType<LinkRun>(paragraph.Inlines[1]);
      Assert.Equal(" далее", Assert.IsType<TextRun>(paragraph.Inlines[2]).Text);
    }

    [Fact]
    public void Parse_AutolinkWithSpace_StaysLiteral()
    {
      var doc = MarkdownParser.Parse("<не ссылка>");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.DoesNotContain(paragraph.Inlines, i => i is LinkRun);
      Assert.Equal("<не ссылка>", SingleText(paragraph.Inlines));
    }

    [Fact]
    public void Parse_AutolinkWithInvalidScheme_StaysLiteral()
    {
      var doc = MarkdownParser.Parse("<123://x>");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.DoesNotContain(paragraph.Inlines, i => i is LinkRun);
    }

    [Fact]
    public void Parse_LinkWithDoubleQuotedTitle_ParsesTitle()
    {
      var doc = MarkdownParser.Parse("[текст](https://x.dev \"подсказка\")");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var link = Assert.IsType<LinkRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal("https://x.dev", link.Url);
      Assert.Equal("подсказка", link.Title);
    }

    [Fact]
    public void Parse_LinkWithSingleQuotedTitle_ParsesTitle()
    {
      var doc = MarkdownParser.Parse("[текст](https://x.dev 'подсказка')");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var link = Assert.IsType<LinkRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal("подсказка", link.Title);
    }

    [Fact]
    public void Parse_LinkWithoutTitle_TitleIsNull()
    {
      var doc = MarkdownParser.Parse("[текст](https://x.dev)");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var link = Assert.IsType<LinkRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal("https://x.dev", link.Url);
      Assert.Null(link.Title);
    }

    private static string SingleText(IReadOnlyList<MarkdownInline> inlines)
    {
      Assert.Single(inlines);
      return Assert.IsType<TextRun>(inlines[0]).Text;
    }
  }
}
