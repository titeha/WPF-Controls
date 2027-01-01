using Markdown.Core;

using Xunit;

namespace Markdown.Core.Tests
{
  /// <summary>
  /// Тесты референсных ссылок и инлайновых картинок.
  /// Референс: определение [label]: url "title" (блочный уровень, до 3 пробелов) + shortcut
  /// [label], collapsed [text][] и full [text][ref] ссылки; метка нормализуется
  /// (lowercase + сжатие пробелов). Инлайн: ![alt](url "title"). Нерешённая ссылка — буквальный текст.
  /// </summary>
  public class MarkdownParserReferenceTests
  {
    [Fact]
    public void Parse_ReferenceDefinition_ShortcutLink_Resolves()
    {
      // Определение до ссылки (блочный уровень). shortcut-ссылка берёт текст из метки.
      var doc = MarkdownParser.Parse("[ref]: https://example.com \"Заголовок\"\n\n[ref]");

      var para = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var link = Assert.IsType<LinkRun>(Assert.Single(para.Inlines));
      Assert.Equal("https://example.com", link.Url);
      Assert.Equal("Заголовок", link.Title);
      Assert.Equal("ref", Assert.IsType<TextRun>(link.Inlines[0]).Text);
    }

    [Fact]
    public void Parse_ReferenceDefinition_FullLink_Resolves()
    {
      // full reference: произвольный текст + отдельная метка.
      var doc = MarkdownParser.Parse("[ref]: https://example.com\n\n[пример][ref]");

      var para = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var link = Assert.IsType<LinkRun>(Assert.Single(para.Inlines));
      Assert.Equal("https://example.com", link.Url);
      Assert.Null(link.Title);
      Assert.Equal("пример", Assert.IsType<TextRun>(link.Inlines[0]).Text);
    }

    [Fact]
    public void Parse_ReferenceDefinition_CollapsedLink_Resolves()
    {
      // collapsed reference: метка совпадает с текстом ссылки [text][].
      var doc = MarkdownParser.Parse("[ref]: https://example.com\n\n[ref][]");

      var para = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var link = Assert.IsType<LinkRun>(Assert.Single(para.Inlines));
      Assert.Equal("https://example.com", link.Url);
      Assert.Equal("ref", Assert.IsType<TextRun>(link.Inlines[0]).Text);
    }

    [Fact]
    public void Parse_ReferenceDefinition_AfterLink_Resolves()
    {
      // Определение после ссылки всё равно резолвит (двухходный разбор определений).
      var doc = MarkdownParser.Parse("[ref]\n\n[ref]: https://example.com");

      var para = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var link = Assert.IsType<LinkRun>(Assert.Single(para.Inlines));
      Assert.Equal("https://example.com", link.Url);
    }

    [Fact]
    public void Parse_ReferenceLabel_CaseInsensitive_WhitespaceCollapsed()
    {
      // Метка нормализуется: case-insensitive и сжатие внутренних пробелов.
      var doc = MarkdownParser.Parse("[My Link]: https://example.com\n\n[my  link]");

      var para = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var link = Assert.IsType<LinkRun>(Assert.Single(para.Inlines));
      Assert.Equal("https://example.com", link.Url);
    }

    [Fact]
    public void Parse_UnresolvedReference_StaysLiteral()
    {
      // Нет определения — ссылка не резолвится и остаётся букальным текстом (graceful fallback).
      var doc = MarkdownParser.Parse("[пример][missing]");

      var para = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Equal("[пример][missing]", Assert.IsType<TextRun>(para.Inlines[0]).Text);
    }

    [Fact]
    public void Parse_InlineImage_ProducesImageInline()
    {
      var doc = MarkdownParser.Parse("пример ![alt](url.png \"подсказка\")");

      var para = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.DoesNotContain(doc.Blocks, b => b is ImageBlock);
      Assert.Equal("пример ", Assert.IsType<TextRun>(para.Inlines[0]).Text);
      var image = Assert.IsType<ImageInline>(para.Inlines[1]);
      Assert.Equal("url.png", image.Url);
      Assert.Equal("alt", image.AltText);
      Assert.Equal("подсказка", image.Title);
    }

    [Fact]
    public void Parse_InlineImage_WithoutTitle_NoTitle()
    {
      // В абзаце — инлайновая картинка (на отдельной строке «![]» был бы ImageBlock).
      var doc = MarkdownParser.Parse("пример ![](https://example.com/pic.png)");

      var para = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      // Текст до картинки + сама инлайновая картинка.
      var image = Assert.IsType<ImageInline>(para.Inlines[1]);
      Assert.Equal("https://example.com/pic.png", image.Url);
      Assert.Equal(string.Empty, image.AltText);
      Assert.Null(image.Title);
    }

    [Fact]
    public void Parse_InlineImage_MissingCloseBracket_StaysLiteral()
    {
      // Разорванное изображение — весь остаток остаётся букальным текстом.
      var doc = MarkdownParser.Parse("пример ![alt url.png");

      var para = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Equal("пример ![alt url.png", Assert.IsType<TextRun>(para.Inlines[0]).Text);
    }
  }
}
