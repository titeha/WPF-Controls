using Markdown.Core;

using Xunit;

namespace Markdown.Core.Tests
{
  /// <summary>
  /// Тесты блочного разбора <see cref="MarkdownParser"/>: заголовки, абзацы, списки
  /// (продолжения, вложенность, смена типа), fenced-код, разделители, переносы строк.
  /// Инлайн-форматирование на этом шаге — заглушка (один TextRun), проверяется в
  /// MarkdownParserInlineTests.
  /// </summary>
  public class MarkdownParserBlockTests
  {
    [Fact]
    public void Parse_EmptyText_ReturnsEmptyDocument()
    {
      var doc = MarkdownParser.Parse(string.Empty);

      Assert.Same(MarkdownDocument.Empty, doc);
    }

    [Fact]
    public void Parse_SoftWrappedLines_JoinsIntoOneParagraph()
    {
      var doc = MarkdownParser.Parse("первая строка\nвторая строка");

      var block = Assert.Single(doc.Blocks);
      var paragraph = Assert.IsType<ParagraphBlock>(block);
      Assert.Equal("первая строка вторая строка", SingleText(paragraph.Inlines));
    }

    [Fact]
    public void Parse_BlankLineSeparatedParagraphs_TwoBlocks()
    {
      var doc = MarkdownParser.Parse("абзац один\n\nабзац два");

      Assert.Equal(2, doc.Blocks.Count);
      Assert.Equal("абзац один", SingleText(Assert.IsType<ParagraphBlock>(doc.Blocks[0]).Inlines));
      Assert.Equal("абзац два", SingleText(Assert.IsType<ParagraphBlock>(doc.Blocks[1]).Inlines));
    }

    [Fact]
    public void Parse_AtxHeadingsOfDifferentLevels_ProducesHeadingBlocks()
    {
      var doc = MarkdownParser.Parse("# Заголовок 1\n\n### Заголовок 3\n\n###### Заголовок 6");

      Assert.Equal(3, doc.Blocks.Count);
      Assert.Equal(1, Assert.IsType<HeadingBlock>(doc.Blocks[0]).Level);
      Assert.Equal(3, Assert.IsType<HeadingBlock>(doc.Blocks[1]).Level);
      Assert.Equal(6, Assert.IsType<HeadingBlock>(doc.Blocks[2]).Level);
      Assert.Equal("Заголовок 1", SingleText(Assert.IsType<HeadingBlock>(doc.Blocks[0]).Inlines));
    }

    [Fact]
    public void Parse_HashWithoutSpace_StaysParagraph()
    {
      var doc = MarkdownParser.Parse("#безпробела");

      var block = Assert.Single(doc.Blocks);
      var paragraph = Assert.IsType<ParagraphBlock>(block);
      Assert.Equal("#безпробела", SingleText(paragraph.Inlines));
    }

    [Fact]
    public void Parse_HeadingClosingSequence_StripsTrailingHashes()
    {
      var doc = MarkdownParser.Parse("## Заголовок ##");

      var heading = Assert.IsType<HeadingBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(2, heading.Level);
      Assert.Equal("Заголовок", SingleText(heading.Inlines));
    }

    [Fact]
    public void Parse_BulletList_ProducesItemsWithParagraphs()
    {
      var doc = MarkdownParser.Parse("- один\n- два\n- три");

      var list = Assert.IsType<ListBlock>(Assert.Single(doc.Blocks));
      Assert.False(list.IsOrdered);
      Assert.Equal(3, list.Items.Count);
      Assert.Equal("один", FirstParagraphText(list.Items[0]));
      Assert.Equal("два", FirstParagraphText(list.Items[1]));
      Assert.Equal("три", FirstParagraphText(list.Items[2]));
    }

    [Fact]
    public void Parse_OrderedList_KeepsStartNumber()
    {
      var doc = MarkdownParser.Parse("2. два\n3. три");

      var list = Assert.IsType<ListBlock>(Assert.Single(doc.Blocks));
      Assert.True(list.IsOrdered);
      Assert.Equal(2, list.StartNumber);
      Assert.Equal(2, list.Items.Count);
    }

    [Fact]
    public void Parse_ItemWithIndentedContinuation_SingleItemJoinedParagraph()
    {
      // Кейс из memo.md: «0. Новая модель…» с продолжениями с отступом 3 пробела.
      var doc = MarkdownParser.Parse(
        "0. Новая модель: сначала профиль\n   рабочим столом, если модель небольшая.\n1. Следующий пункт");

      var list = Assert.IsType<ListBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(2, list.Items.Count);
      Assert.Equal(
        "Новая модель: сначала профиль рабочим столом, если модель небольшая.",
        FirstParagraphText(list.Items[0]));
      Assert.Equal("Следующий пункт", FirstParagraphText(list.Items[1]));
    }

    [Fact]
    public void Parse_NestedBulletList_ItemContainsListBlock()
    {
      var doc = MarkdownParser.Parse("- внешний\n  - вложенный");

      var outer = Assert.IsType<ListBlock>(Assert.Single(doc.Blocks));
      Assert.Single(outer.Items);
      var inner = Assert.IsType<ListBlock>(outer.Items[0].Blocks[^1]);
      Assert.False(inner.IsOrdered);
      Assert.Single(inner.Items);
      Assert.Equal("вложенный", FirstParagraphText(inner.Items[0]));
    }

    [Fact]
    public void Parse_FencedCodeWithLanguage_ExtractsContentAndLanguage()
    {
      var doc = MarkdownParser.Parse("```csharp\nvar x = 1;\nvar y = 2;\n```");

      var code = Assert.IsType<CodeBlock>(Assert.Single(doc.Blocks));
      Assert.Equal("csharp", code.Language);
      Assert.Equal("var x = 1;\nvar y = 2;", code.Content);
    }

    [Fact]
    public void Parse_UnclosedFencedCode_RunsToEndOfText()
    {
      var doc = MarkdownParser.Parse("текст\n```\nкод без ограды");

      Assert.Equal(2, doc.Blocks.Count);
      var code = Assert.IsType<CodeBlock>(doc.Blocks[1]);
      Assert.Null(code.Language);
      Assert.Equal("код без ограды", code.Content);
    }

    [Fact]
    public void Parse_TildeFence_ClosesOnlyWithSameCharacter()
    {
      var doc = MarkdownParser.Parse("~~~\nстрока\n```\nне ограда\n~~~");

      var code = Assert.IsType<CodeBlock>(Assert.Single(doc.Blocks));
      Assert.Equal("строка\n```\nне ограда", code.Content);
    }

    [Fact]
    public void Parse_ThematicBreak_ProducesThematicBreakBlock()
    {
      var doc = MarkdownParser.Parse("текст\n\n---\n\nпосле");

      Assert.Equal(3, doc.Blocks.Count);
      Assert.IsType<ThematicBreakBlock>(doc.Blocks[1]);
    }

    [Fact]
    public void Parse_CrlfInput_ProducesSameBlocksAsLf()
    {
      const string lf = "# Заголовок\n\n- пункт\n- другой";
      var crlf = MarkdownParser.Parse(lf.Replace("\n", "\r\n"));
      var lfDoc = MarkdownParser.Parse(lf);

      Assert.Equal(lfDoc.Blocks.Count, crlf.Blocks.Count);
      Assert.IsType<HeadingBlock>(crlf.Blocks[0]);
      Assert.IsType<ListBlock>(crlf.Blocks[1]);
      Assert.Equal(2, Assert.IsType<ListBlock>(crlf.Blocks[1]).Items.Count);
    }

    [Fact]
    public void Parse_ListFollowedByUnindentedParagraph_ListEnds()
    {
      var doc = MarkdownParser.Parse("- пункт\n\nобычный текст");

      Assert.Equal(2, doc.Blocks.Count);
      Assert.IsType<ListBlock>(doc.Blocks[0]);
      Assert.Equal("обычный текст", SingleText(Assert.IsType<ParagraphBlock>(doc.Blocks[1]).Inlines));
    }

    [Fact]
    public void Parse_MixedListTypes_ProducesTwoLists()
    {
      var doc = MarkdownParser.Parse("- маркированный\n\n1. нумерованный");

      Assert.Equal(2, doc.Blocks.Count);
      Assert.False(Assert.IsType<ListBlock>(doc.Blocks[0]).IsOrdered);
      Assert.True(Assert.IsType<ListBlock>(doc.Blocks[1]).IsOrdered);
    }

    [Fact]
    public void Parse_HeadingInterruptsParagraph_SplitsBlocks()
    {
      var doc = MarkdownParser.Parse("абзац\n## заголовок");

      Assert.Equal(2, doc.Blocks.Count);
      Assert.IsType<ParagraphBlock>(doc.Blocks[0]);
      Assert.IsType<HeadingBlock>(doc.Blocks[1]);
    }

    [Fact]
    public void Parse_ListWithBlankLineInsideItem_KeepsTwoParagraphsInItem()
    {
      var doc = MarkdownParser.Parse("- первый абзац\n\n  второй абзац\n- следующий пункт");

      var list = Assert.IsType<ListBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(2, list.Items.Count);
      Assert.Equal(2, list.Items[0].Blocks.Count);
      Assert.Equal("первый абзац", FirstParagraphText(list.Items[0]));
      Assert.Equal("второй абзац", SingleText(Assert.IsType<ParagraphBlock>(list.Items[0].Blocks[1]).Inlines));
      Assert.Equal("следующий пункт", FirstParagraphText(list.Items[1]));
    }

    private static string SingleText(IReadOnlyList<MarkdownInline> inlines)
    {
      Assert.Single(inlines);
      return Assert.IsType<TextRun>(inlines[0]).Text;
    }

    private static string FirstParagraphText(MarkdownListItem item)
      => SingleText(Assert.IsType<ParagraphBlock>(item.Blocks[0]).Inlines);
  }
}
