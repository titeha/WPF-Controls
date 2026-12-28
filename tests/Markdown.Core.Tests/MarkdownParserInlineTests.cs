using Markdown.Core;

using Xunit;

namespace Markdown.Core.Tests
{
  /// <summary>
  /// Тесты инлайн-разбора <see cref="MarkdownParser"/>: код-спаны (приоритет),
  /// жирный/курсив (включая вложенность и подчёркивания), ссылки, защитные правила
  /// для snake_case и несопоставленных разделителей.
  /// </summary>
  public class MarkdownParserInlineTests
  {
    [Fact]
    public void Parse_BoldText_ProducesStrongRun()
    {
      var doc = MarkdownParser.Parse("**ВАЖНО:** текст");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var inlines = paragraph.Inlines;
      Assert.Equal(2, inlines.Count);
      var strong = Assert.IsType<StrongRun>(inlines[0]);
      Assert.Equal("ВАЖНО:", SingleText(strong.Inlines));
      Assert.Equal(" текст", TextOf(inlines[1]));
    }

    [Fact]
    public void Parse_UnderscoreBold_ProducesStrongRun()
    {
      var doc = MarkdownParser.Parse("__важно__");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var strong = Assert.IsType<StrongRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal("важно", SingleText(strong.Inlines));
    }

    [Fact]
    public void Parse_ItalicText_ProducesEmphasisRun()
    {
      var doc = MarkdownParser.Parse("*курсив*");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var em = Assert.IsType<EmphasisRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal("курсив", SingleText(em.Inlines));
    }

    [Fact]
    public void Parse_IntraWordUnderscore_StaysLiteralText()
    {
      // snake_case-идентификаторы из технической документации не должны становиться курсивом.
      var doc = MarkdownParser.Parse("ключ general.file_type и split.no");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var text = Assert.IsType<TextRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal("ключ general.file_type и split.no", text.Text);
    }

    [Fact]
    public void Parse_CodeSpan_NoFormattingInside()
    {
      var doc = MarkdownParser.Parse("`**не жирный**`");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var code = Assert.IsType<CodeRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal("**не жирный**", code.Text);
    }

    [Fact]
    public void Parse_DoubleBacktickCodeSpan_ContainsSingleBacktick()
    {
      var doc = MarkdownParser.Parse("``код с ` внутри``");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var code = Assert.IsType<CodeRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal("код с ` внутри", code.Text);
    }

    [Fact]
    public void Parse_CodeSpanWithSurroundingSpaces_TrimsOneSpacePerSide()
    {
      var doc = MarkdownParser.Parse("` код `");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var code = Assert.IsType<CodeRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal("код", code.Text);
    }

    [Fact]
    public void Parse_BoldWithCodeInside_NestsCorrectly()
    {
      var doc = MarkdownParser.Parse("**жирный `код` текст**");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var strong = Assert.IsType<StrongRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal(3, strong.Inlines.Count);
      Assert.Equal("жирный ", TextOf(strong.Inlines[0]));
      Assert.Equal("код", Assert.IsType<CodeRun>(strong.Inlines[1]).Text);
      Assert.Equal(" текст", TextOf(strong.Inlines[2]));
    }

    [Fact]
    public void Parse_ItalicInsideBold_NestsCorrectly()
    {
      var doc = MarkdownParser.Parse("**жирный *курсив* хвост**");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var strong = Assert.IsType<StrongRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal(3, strong.Inlines.Count);
      var em = Assert.IsType<EmphasisRun>(strong.Inlines[1]);
      Assert.Equal("курсив", SingleText(em.Inlines));
    }

    [Fact]
    public void Parse_TripleAsterisk_ProducesStrongWithEmphasis()
    {
      var doc = MarkdownParser.Parse("***both***");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var strong = Assert.IsType<StrongRun>(Assert.Single(paragraph.Inlines));
      var em = Assert.IsType<EmphasisRun>(Assert.Single(strong.Inlines));
      Assert.Equal("both", SingleText(em.Inlines));
    }

    [Fact]
    public void Parse_Link_ProducesLinkRun()
    {
      var doc = MarkdownParser.Parse("[документация](https://example.com/docs)");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var link = Assert.IsType<LinkRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal("https://example.com/docs", link.Url);
      Assert.Equal("документация", SingleText(link.Inlines));
    }

    [Fact]
    public void Parse_LinkWithFormattedText_KeepsInlines()
    {
      var doc = MarkdownParser.Parse("[**срочно** читай](https://example.com)");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var link = Assert.IsType<LinkRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal(2, link.Inlines.Count);
      var strong = Assert.IsType<StrongRun>(link.Inlines[0]);
      Assert.Equal("срочно", SingleText(strong.Inlines));
      Assert.Equal(" читай", TextOf(link.Inlines[1]));
    }

    [Fact]
    public void Parse_BracketsWithoutParenthesis_StaysLiteralText()
    {
      // Кейс из memo.md: `[TOOL_CALLS]` без скобок — не ссылка.
      var doc = MarkdownParser.Parse("спец-токены вида `[TOOL_CALLS]`, а не [ссылка");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(3, paragraph.Inlines.Count);
      Assert.Equal("спец-токены вида ", TextOf(paragraph.Inlines[0]));
      Assert.Equal("[TOOL_CALLS]", Assert.IsType<CodeRun>(paragraph.Inlines[1]).Text);
      Assert.Equal(", а не [ссылка", TextOf(paragraph.Inlines[2]));
    }

    [Fact]
    public void Parse_UnmatchedAsterisk_StaysLiteralText()
    {
      var doc = MarkdownParser.Parse("2 * 3 = 6, шаблон chat_template*");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var text = Assert.IsType<TextRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal("2 * 3 = 6, шаблон chat_template*", text.Text);
    }

    [Fact]
    public void Parse_EmphasisBodyStartsWithSpace_StaysLiteral()
    {
      // После открывающего разделителя идёт пробел — это не акцент, а литералы.
      var doc = MarkdownParser.Parse("** текст**");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var text = Assert.IsType<TextRun>(Assert.Single(paragraph.Inlines));
      Assert.Equal("** текст**", text.Text);
    }

    [Fact]
    public void Parse_MixedParagraph_AllInlineKinds()
    {
      var doc = MarkdownParser.Parse("Текст **жирный** *курсив* `код` [ссылка](https://a.b)");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      // Текст, жирный, пробел, курсив, пробел, код, пробел, ссылка.
      Assert.Equal(8, paragraph.Inlines.Count);
      Assert.IsType<TextRun>(paragraph.Inlines[0]);
      Assert.IsType<StrongRun>(paragraph.Inlines[1]);
      Assert.IsType<TextRun>(paragraph.Inlines[2]);
      Assert.IsType<EmphasisRun>(paragraph.Inlines[3]);
      Assert.IsType<TextRun>(paragraph.Inlines[4]);
      Assert.IsType<CodeRun>(paragraph.Inlines[5]);
      Assert.IsType<TextRun>(paragraph.Inlines[6]);
      Assert.IsType<LinkRun>(paragraph.Inlines[7]);
    }

    [Fact]
    public void Parse_HeadingWithInlines_ParsesInlines()
    {
      var doc = MarkdownParser.Parse("## KV-кэш и `контекст`");

      var heading = Assert.IsType<HeadingBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(2, heading.Level);
      Assert.Equal(2, heading.Inlines.Count);
      Assert.Equal("KV-кэш и ", TextOf(heading.Inlines[0]));
      Assert.Equal("контекст", Assert.IsType<CodeRun>(heading.Inlines[1]).Text);
    }

    [Fact]
    public void Parse_ListItemsWithInlines_ParsesInlines()
    {
      var doc = MarkdownParser.Parse("- **полный** пул `-c`\n- лимит");

      var list = Assert.IsType<ListBlock>(Assert.Single(doc.Blocks));
      var first = Assert.IsType<ParagraphBlock>(list.Items[0].Blocks[0]);
      Assert.Equal(3, first.Inlines.Count);
      Assert.IsType<StrongRun>(first.Inlines[0]);
      Assert.Equal(" пул ", TextOf(first.Inlines[1]));
      Assert.IsType<CodeRun>(first.Inlines[2]);
    }

    private static string SingleText(IReadOnlyList<MarkdownInline> inlines)
    {
      Assert.Single(inlines);
      return Assert.IsType<TextRun>(inlines[0]).Text;
    }

    private static string TextOf(MarkdownInline inline)
      => Assert.IsType<TextRun>(inline).Text;
  }
}
