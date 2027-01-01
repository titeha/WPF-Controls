using Markdown.Core;

using Xunit;

namespace Markdown.Core.Tests
{
  /// <summary>
  /// Тесты блочных картинок `![alt](url "title")`: url/alt/title, пустой alt,
  /// картинка внутри цитаты, отступ до 3 пробелов, картинка в абзаце остаётся текстом.
  /// </summary>
  public class MarkdownParserImageTests
  {
    [Fact]
    public void Parse_BlockImage_ProducesImageBlock()
    {
      var doc = MarkdownParser.Parse("![логотип](images/logo.png)");

      var image = Assert.IsType<ImageBlock>(Assert.Single(doc.Blocks));
      Assert.Equal("images/logo.png", image.Url);
      Assert.Equal("логотип", image.AltText);
      Assert.Null(image.Title);
    }

    [Fact]
    public void Parse_ImageWithTitle_ParsesTitle()
    {
      var doc = MarkdownParser.Parse("![alt](url.png \"подсказка\")");

      var image = Assert.IsType<ImageBlock>(Assert.Single(doc.Blocks));
      Assert.Equal("url.png", image.Url);
      Assert.Equal("подсказка", image.Title);
    }

    [Fact]
    public void Parse_ImageWithoutAlt_EmptyAltText()
    {
      var doc = MarkdownParser.Parse("![](url.png)");

      var image = Assert.IsType<ImageBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(string.Empty, image.AltText);
    }

    [Fact]
    public void Parse_ImageInsideQuote_ParsesImageBlock()
    {
      var doc = MarkdownParser.Parse("> ![alt](url.png)");

      var quote = Assert.IsType<QuoteBlock>(Assert.Single(doc.Blocks));
      Assert.IsType<ImageBlock>(Assert.Single(quote.Blocks));
    }

    [Fact]
    public void Parse_ImageWithThreeSpacesIndent_IsImage()
    {
      var doc = MarkdownParser.Parse("   ![alt](url.png)");

      Assert.IsType<ImageBlock>(Assert.Single(doc.Blocks));
    }

    [Fact]
    public void Parse_ImageAfterText_StaysInParagraph()
    {
      // В CommonMark картинка инлайновая: внутри абзаца она не становится ImageBlock, а
      // разбирается как ImageInline; текст до неё — отдельный TextRun.
      var doc = MarkdownParser.Parse("текст ![alt](url.png)");

      Assert.DoesNotContain(doc.Blocks, b => b is ImageBlock);
      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(2, paragraph.Inlines.Count);
      Assert.Equal("текст ", Assert.IsType<TextRun>(paragraph.Inlines[0]).Text);
      var image = Assert.IsType<ImageInline>(paragraph.Inlines[1]);
      Assert.Equal("url.png", image.Url);
      Assert.Equal("alt", image.AltText);
      Assert.Null(image.Title);
    }
  }
}
