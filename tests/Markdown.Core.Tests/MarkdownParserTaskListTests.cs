using Markdown.Core;

using Xunit;

namespace Markdown.Core.Tests
{
  /// <summary>
  /// Тесты task lists (GFM): - [ ] / - [x] / - [X] → состояние в MarkdownListItem.IsChecked;
  /// обычные пункты и пункты со ссылками состоянием не помечаются.
  /// </summary>
  public class MarkdownParserTaskListTests
  {
    [Fact]
    public void Parse_UncheckedTask_ParsesFalseState()
    {
      var doc = MarkdownParser.Parse("- [ ] задача");

      var list = Assert.IsType<ListBlock>(Assert.Single(doc.Blocks));
      var item = Assert.Single(list.Items);
      Assert.False(item.IsChecked);
      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(item.Blocks));
      Assert.Equal("задача", SingleText(paragraph.Inlines));
    }

    [Fact]
    public void Parse_CheckedTask_ParsesTrueState()
    {
      var doc = MarkdownParser.Parse("- [x] задача");

      var list = Assert.IsType<ListBlock>(Assert.Single(doc.Blocks));
      var item = Assert.Single(list.Items);
      Assert.True(item.IsChecked);
      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(item.Blocks));
      Assert.Equal("задача", SingleText(paragraph.Inlines));
    }

    [Fact]
    public void Parse_CheckedTaskUppercase_ParsesTrueState()
    {
      var doc = MarkdownParser.Parse("- [X] задача");

      var list = Assert.IsType<ListBlock>(Assert.Single(doc.Blocks));
      Assert.True(Assert.Single(list.Items).IsChecked);
    }

    [Fact]
    public void Parse_NormalItem_IsCheckedNull()
    {
      var doc = MarkdownParser.Parse("- обычный пункт");

      var list = Assert.IsType<ListBlock>(Assert.Single(doc.Blocks));
      Assert.Null(Assert.Single(list.Items).IsChecked);
    }

    [Fact]
    public void Parse_LinkItem_IsNotTask()
    {
      var doc = MarkdownParser.Parse("- [ссылка](https://x.dev)");

      var list = Assert.IsType<ListBlock>(Assert.Single(doc.Blocks));
      Assert.Null(Assert.Single(list.Items).IsChecked);
    }

    [Fact]
    public void Parse_MixedTasks_KeepsStates()
    {
      var doc = MarkdownParser.Parse("- [ ] сделано нет\n- [x] сделано да");

      var list = Assert.IsType<ListBlock>(Assert.Single(doc.Blocks));
      Assert.Equal(2, list.Items.Count);
      Assert.False(list.Items[0].IsChecked);
      Assert.True(list.Items[1].IsChecked);
    }

    private static string SingleText(IReadOnlyList<MarkdownInline> inlines)
    {
      Assert.Single(inlines);
      return Assert.IsType<TextRun>(inlines[0]).Text;
    }
  }
}
