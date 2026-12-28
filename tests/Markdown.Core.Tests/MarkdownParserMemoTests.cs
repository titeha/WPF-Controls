using Markdown.Core;

using Xunit;

namespace Markdown.Core.Tests
{
  /// <summary>
  /// Интеграционные тесты на реальную памятку (tests/Markdown.Core.Tests/Fixtures/memo.md)
  /// и краевые случаи: переносы строк только CR, пустой fenced-блок, вложенный
  /// нумерованный список.
  /// </summary>
  public class MarkdownParserMemoTests
  {
    [Fact]
    public void Parse_RealMemoFile_ProducesExpectedStructure()
    {
      var doc = MarkdownParser.Parse(File.ReadAllText(FindMemoPath()));

      var h1 = doc.Blocks.Count(b => b is HeadingBlock { Level: 1 });
      var h2 = doc.Blocks.Count(b => b is HeadingBlock { Level: 2 });
      var h3 = doc.Blocks.Count(b => b is HeadingBlock { Level: 3 });
      var codeBlocks = doc.Blocks.OfType<CodeBlock>().Count();
      var lists = doc.Blocks.OfType<ListBlock>().Count();
      var paragraphs = doc.Blocks.OfType<ParagraphBlock>().Count();

      Assert.Equal(1, h1);
      Assert.True(h2 >= 10, $"ожидалось не менее 10 h2, получено {h2}");
      Assert.True(h3 >= 3, $"ожидалось не менее 3 h3, получено {h3}");
      Assert.True(codeBlocks >= 1, $"ожидался хотя бы один код-блок, получено {codeBlocks}");
      Assert.True(lists >= 3, $"ожидалось не менее 3 списков, получено {lists}");
      Assert.True(paragraphs >= 10, $"ожидалось не менее 10 абзацев, получено {paragraphs}");
    }

    [Fact]
    public void Parse_RealMemoFile_ContainsFormattedInlinesWithoutFalseLinks()
    {
      var doc = MarkdownParser.Parse(File.ReadAllText(FindMemoPath()));

      // memo.md использует жирный и код; ссылок в нём нет — фиксируем отсутствие ложных срабатываний.
      Assert.Contains(doc.Blocks, b => Walk(b).Any(i => i is StrongRun));
      Assert.Contains(doc.Blocks, b => Walk(b).Any(i => i is CodeRun));
      Assert.DoesNotContain(doc.Blocks, b => Walk(b).Any(i => i is LinkRun));
    }

    [Fact]
    public void Parse_CrOnlyLineEndings_TreatedAsLineSeparators()
    {
      // CR-only: соседние строки склеиваются в один абзац (soft-wrap через пробел),
      // пустые строки разделяют абзацы — как при LF.
      var doc = MarkdownParser.Parse("первый\rвторой\r\r\rтретий");

      Assert.Equal(2, doc.Blocks.Count);
      Assert.Equal(
        "первый второй",
        SingleText(Assert.IsType<ParagraphBlock>(doc.Blocks[0]).Inlines));
      Assert.Equal("третий", SingleText(Assert.IsType<ParagraphBlock>(doc.Blocks[1]).Inlines));
    }

    [Fact]
    public void Parse_EmptyFencedCode_ProducesEmptyCodeBlock()
    {
      var doc = MarkdownParser.Parse("```\n```");

      var code = Assert.IsType<CodeBlock>(Assert.Single(doc.Blocks));
      Assert.Equal("", code.Content);
      Assert.Null(code.Language); // без info-string язык не определён
    }

    [Fact]
    public void Parse_NestedOrderedList_PreservesNesting()
    {
      var doc = MarkdownParser.Parse("1. первый\n   1. вложенный\n2. второй");

      var list = Assert.IsType<ListBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(2, list.Items.Count);

      var nested = Assert.Single(list.Items[0].Blocks.OfType<ListBlock>());
      Assert.True(nested.IsOrdered);
      Assert.Single(nested.Items);
      Assert.Equal(
        "вложенный",
        SingleText(Assert.IsType<ParagraphBlock>(nested.Items[0].Blocks[0]).Inlines));
    }

    private static string FindMemoPath()
    {
      var dir = new DirectoryInfo(AppContext.BaseDirectory);
      while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Ti-Soft.Wpf-Controls.sln")))
        dir = dir.Parent;

      Assert.NotNull(dir);
      var memo = Path.Combine(
        dir!.FullName, "tests", "Markdown.Core.Tests", "Fixtures", "memo.md");
      Assert.True(File.Exists(memo), $"memo.md не найден: {memo}");
      return memo;
    }

    private static IEnumerable<MarkdownInline> Walk(MarkdownBlock block)
    {
      switch (block)
      {
        case HeadingBlock heading:
          foreach (var inline in heading.Inlines)
            yield return inline;
          break;

        case ParagraphBlock paragraph:
          foreach (var inline in paragraph.Inlines)
            yield return inline;
          break;

        case ListBlock list:
          foreach (var item in list.Items)
            foreach (var child in item.Blocks)
              foreach (var inline in Walk(child))
                yield return inline;
          break;
      }
    }

    private static string SingleText(IReadOnlyList<MarkdownInline> inlines)
    {
      Assert.Single(inlines);
      return Assert.IsType<TextRun>(inlines[0]).Text;
    }
  }
}