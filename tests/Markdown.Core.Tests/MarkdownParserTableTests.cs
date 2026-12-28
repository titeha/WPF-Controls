using Markdown.Core;

using Xunit;

namespace Markdown.Core.Tests
{
  /// <summary>
  /// Тесты GFM-таблиц: заголовок + строка-разделитель, выравнивание, недостающие/лишние
  /// ячейки, экранированный |, инлайн-форматирование внутри ячеек, защита от ложных
  /// срабатываний («текст + ---» — не таблица).
  /// </summary>
  public class MarkdownParserTableTests
  {
    [Fact]
    public void Parse_SimpleTable_ProducesTableBlockWithHeaderAndRows()
    {
      var doc = MarkdownParser.Parse("| имя | роль |\n|---|---|\n| Я | парсер |\n| Ты | тесты |");

      var table = Assert.IsType<TableBlock>(Assert.Single(doc.Blocks, b => b is TableBlock));
      Assert.Equal(2, table.Columns.Count);
      Assert.Equal("имя", SingleText(table.Header.Cells[0]));
      Assert.Equal("роль", SingleText(table.Header.Cells[1]));
      Assert.Equal(2, table.Rows.Count);
      Assert.Equal("Я", SingleText(table.Rows[0].Cells[0]));
      Assert.Equal("тесты", SingleText(table.Rows[1].Cells[1]));
    }

    [Fact]
    public void Parse_TableWithAlignmentMarkers_DetectsAlignment()
    {
      var doc = MarkdownParser.Parse("| a | b | c | d |\n|:---|:---:|---:|---|\n| 1 | 2 | 3 | 4 |");

      var table = Assert.IsType<TableBlock>(Assert.Single(doc.Blocks, b => b is TableBlock));
      Assert.Equal(
          new[] { TableAlignment.Left, TableAlignment.Center, TableAlignment.Right, TableAlignment.None },
          table.Columns.Select(c => c.Alignment).ToArray());
    }

    [Fact]
    public void Parse_TableWithoutOuterPipes_Parses()
    {
      var doc = MarkdownParser.Parse("a | b\n--- | ---\n1 | 2");

      var table = Assert.IsType<TableBlock>(Assert.Single(doc.Blocks, b => b is TableBlock));
      Assert.Equal(2, table.Columns.Count);
      Assert.Equal("a", SingleText(table.Header.Cells[0]));
      Assert.Equal("2", SingleText(table.Rows[0].Cells[1]));
    }

    [Fact]
    public void Parse_TableCellWithEscapedPipe_KeepsLiteralPipe()
    {
      var doc = MarkdownParser.Parse("| a\\|b | c |\n|---|---|\n| 1 | 2 |");

      var table = Assert.IsType<TableBlock>(Assert.Single(doc.Blocks, b => b is TableBlock));
      Assert.Equal(2, table.Columns.Count);
      Assert.Equal("a|b", SingleText(table.Header.Cells[0]));
    }

    [Fact]
    public void Parse_TableRowWithMissingCells_PadsWithEmpty()
    {
      var doc = MarkdownParser.Parse("| a | b |\n|---|---|\n| 1 |");

      var table = Assert.IsType<TableBlock>(Assert.Single(doc.Blocks, b => b is TableBlock));
      var row = table.Rows[0];
      Assert.Equal(2, row.Cells.Count);
      Assert.Equal("1", SingleText(row.Cells[0]));
      Assert.Empty(row.Cells[1]);
    }

    [Fact]
    public void Parse_TableRowWithExtraCells_TruncatesExtra()
    {
      var doc = MarkdownParser.Parse("| a | b |\n|---|---|\n| 1 | 2 | 3 |");

      var table = Assert.IsType<TableBlock>(Assert.Single(doc.Blocks, b => b is TableBlock));
      var row = table.Rows[0];
      Assert.Equal(2, row.Cells.Count);
      Assert.Equal("2", SingleText(row.Cells[1]));
    }

    [Fact]
    public void Parse_TextThenDashes_IsNotTable()
    {
      var doc = MarkdownParser.Parse("foo\n---");

      Assert.DoesNotContain(doc.Blocks, b => b is TableBlock);
      // Setext: "---" под абзацем — заголовок h2, а не тематический разделитель.
      var heading = Assert.IsType<HeadingBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(2, heading.Level);
      Assert.Equal("foo", SingleText(heading.Inlines));
    }

    [Fact]
    public void Parse_TableWithInlineFormatting_ParsesInlines()
    {
      var doc = MarkdownParser.Parse("| **жирный** | `код` |\n|---|---|\n| текст | ещё |");

      var table = Assert.IsType<TableBlock>(Assert.Single(doc.Blocks, b => b is TableBlock));
      var strong = Assert.IsType<StrongRun>(table.Header.Cells[0][0]);
      Assert.Equal("жирный", SingleText(strong.Inlines));
      var code = Assert.IsType<CodeRun>(table.Header.Cells[1][0]);
      Assert.Equal("код", code.Text);
    }

    [Fact]
    public void Parse_TableStopsAtBlankLine()
    {
      var doc = MarkdownParser.Parse("| a |\n|---|\n| 1 |\n\nабзац после");

      var table = Assert.IsType<TableBlock>(Assert.Single(doc.Blocks, b => b is TableBlock));
      Assert.Single(table.Rows);
      Assert.Equal("абзац после", SingleText(Assert.IsType<ParagraphBlock>(doc.Blocks[1]).Inlines));
    }

    [Fact]
    public void Parse_TableInterruptsParagraph()
    {
      var doc = MarkdownParser.Parse("текст\n| a |\n|---|\n| 1 |");

      Assert.Equal(2, doc.Blocks.Count);
      Assert.Equal("текст", SingleText(Assert.IsType<ParagraphBlock>(doc.Blocks[0]).Inlines));
      var table = Assert.IsType<TableBlock>(doc.Blocks[1]);
      Assert.Equal("a", SingleText(table.Header.Cells[0]));
    }

    private static string SingleText(IReadOnlyList<MarkdownInline> inlines)
    {
      Assert.Single(inlines);
      return Assert.IsType<TextRun>(inlines[0]).Text;
    }
  }
}
