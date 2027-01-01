using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using TiSoft.Wpf.Controls;
using Xunit;

namespace Wpf.Markdown.Tests;

/// <summary>
/// Структурные тесты рендерера Markdown.Core -> визуальное дерево WPF.
/// WPF-объекты привязаны к потоку создания, поэтому сборка и все проверки выполняются
/// в едином STA-потоке (см. Sta) — ни один DependencyElement не покидает этот поток.
/// Текст инлинов читается по Runs, а гиперссылки — через обход Inlines (их нет в Visual-дереве).
/// </summary>
public class RendererTests
{
    // Собрать дерево на STA-потоке и выполнить проверку внутри того же потока.
    private static void Render(string markdown, Action<StackPanel> assert) => Sta.Run(() =>
    {
        var panel = new StackPanel();
        MarkdownRenderer.Build(markdown, panel);
        assert(panel);
    });

    // Рекурсивно собирает всех потомков заданного типа по Visual-дереву.
    private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : class
    {
        foreach (var child in Enumerate(root))
        {
            if (child is T typed)
                yield return typed;
            foreach (var d in Descendants<T>(child))
                yield return d;
        }
    }

    private static IEnumerable<DependencyObject> Enumerate(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
            yield return VisualTreeHelper.GetChild(root, i);
    }

    // Ссылки — нативные Hyperlink внутри TextBlock.Inlines, их нет в Visual-дереве.
    private static IEnumerable<Hyperlink> AllHyperlinks(DependencyObject root)
    {
        foreach (var tb in Descendants<TextBlock>(root))
            foreach (var h in InlineHyperlinks(tb.Inlines))
                yield return h;
    }

    private static IEnumerable<Hyperlink> InlineHyperlinks(InlineCollection coll)
    {
        foreach (var inline in coll)
        {
            if (inline is Hyperlink h)
                yield return h;

            // .Inlines есть только у подклассов (Bold/Italic/Hyperlink), не у базового Inline.
            switch (inline)
            {
                case Bold bold:
                    foreach (var x in InlineHyperlinks(bold.Inlines))
                        yield return x;
                    break;
                case Italic italic:
                    foreach (var x in InlineHyperlinks(italic.Inlines))
                        yield return x;
                    break;
                case Hyperlink link:
                    foreach (var x in InlineHyperlinks(link.Inlines))
                        yield return x;
                    break;
            }
        }
    }

    // Считает связный текст из коллекции инлинов (учитывает вложенные гиперссылки).
    private static string InlineText(InlineCollection inlines)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var inline in inlines)
        {
            if (inline is Run run)
                sb.Append(run.Text);
            else if (inline is Hyperlink link)
                sb.Append(InlineText(link.Inlines));
        }
        return sb.ToString();
    }

    // Инлайновые картинки лежат в TextBlock.Inlines (InlineUIContainer), а не в Visual-дереве —
    // обходим инлины рекурсивно и вынимает Image из InlineUIContainer.
    private static IEnumerable<Image> InlineImages(InlineCollection inlines)
    {
        foreach (var inline in inlines)
        {
            if (inline is InlineUIContainer container && container.Child is Image image)
                yield return image;
            else if (inline is Hyperlink link)
                foreach (var x in InlineImages(link.Inlines))
                    yield return x;
        }
    }

    // --- Блоки ---------------------------------------------------------------

    [Fact]
    public void Empty_Markdown_Produces_NoContent() =>
        Render(string.Empty, p => Assert.Empty(p.Children));

    [Fact]
    public void Blank_Markdown_Produces_NoContent() =>
        Render("   \n  \n", p => Assert.Empty(p.Children));

    [Fact]
    public void Single_Heading_IsBold_TextBlock() =>
        Render("# Заголовок", p =>
        {
            // Заголовок — один TextBlock с Bold; текст в инлинах.
            var bolds = Descendants<TextBlock>(p)
                .Where(t => t.FontWeight == FontWeights.Bold)
                .ToList();
            var text = Assert.Single(bolds);
            Assert.Equal("Заголовок", InlineText(text.Inlines));
        });

    [Fact]
    public void Paragraph_Is_TextBlock_With_Text() =>
        Render("Простой абзац текста.", p =>
        {
            // Текст лежит в инлинах (Runs), не в свойстве TextBlock.Text.
            var blocks = Descendants<TextBlock>(p).ToList();
            var text = Assert.Single(blocks);
            Assert.Equal("Простой абзац текста.", InlineText(text.Inlines));
        });

    [Fact]
    public void Unordered_List_Has_Two_Items() =>
        Render("- Первый\n- Второй", p =>
        {
            var bullets = Descendants<TextBlock>(p)
                .Where(b => b.Text.Contains("•"))
                .ToList();
            Assert.Equal(2, bullets.Count);
        });

    [Fact]
    public void Task_List_Shows_Checkboxes_For_All_Items() =>
        Render("- [x] Сделано\n- [ ] Не сделано", p =>
        {
            var checkboxes = Descendants<CheckBox>(p).ToList();
            Assert.Equal(2, checkboxes.Count);
            Assert.True(checkboxes[0].IsChecked);
            Assert.False(checkboxes[1].IsChecked);
        });

    [Fact]
    public void Ordered_List_Starts_From_N() =>
        Render("1. Раз\n2. Два", p =>
        {
            // Маркер пункта — «1. » / «2. » (цифра + точка + пробел).
            var numbers = Descendants<TextBlock>(p)
                .Where(b => b.Text.Length >= 2 && char.IsDigit(b.Text[0]) && b.Text.EndsWith(". "))
                .Select(b => b.Text)
                .ToList();
            Assert.Contains("1. ", numbers);
            Assert.Contains("2. ", numbers);
        });

    [Fact]
    public void Code_Block_Is_Bordered_TextBlock() =>
        Render("```\nvar x = 1;\n```", p =>
        {
            var borders = Descendants<Border>(p).ToList();
            Assert.NotEmpty(borders);
            var code = Descendants<TextBlock>(p)
                .First(b => b.Text.Contains("var x = 1;"));
            Assert.Equal("var x = 1;", code.Text);
        });

    [Fact]
    public void Quote_Block_Produces_Bordered_Panel() =>
        Render("> Цитата в строку", p =>
        {
            // Цитата обёрнута в Border с левой полосой (BorderThickness 3,0,0,0).
            var quoteBorders = Descendants<Border>(p)
                .Where(b => b.BorderThickness.Left == 3)
                .ToList();
            Assert.Single(quoteBorders);
        });

    [Fact]
    public void ThematicBreak_Is_Horizontal_Border() =>
        Render("---", p =>
        {
            var rules = Descendants<Border>(p)
                .Where(b => b.Height == 1)
                .ToList();
            Assert.Single(rules);
        });

    [Fact]
    public void Image_NonHttp_Url_Use_Fallback_Alt_No_Image() =>
        Render("![Лого](images/logo.png)", p =>
        {
            // Не-http URL: Image НЕ создаётся (сеть не трогается), показываем alt-текст.
            Assert.Empty(Descendants<Image>(p));
            var alt = Descendants<TextBlock>(p).First(t => t.Text.Contains("Лого"));
            Assert.Equal("Лого", alt.Text);
        });

    // --- Инлайн --------------------------------------------------------------

    [Fact]
    public void Link_Is_Hyperlink_Inside_Paragraph() =>
        Render("См. [документацию](https://example.com).", p =>
        {
            // Абсолютный URL — нативный Hyperlink в инлинах абзаца.
            var links = AllHyperlinks(p).ToList();
            var link = Assert.Single(links);
            Assert.Equal("документацию", InlineText(link.Inlines));
        });

    [Fact]
    public void Reference_Link_Resolves_To_Hyperlink() =>
        Render("См. [документацию][doc].\n\n[doc]: https://example.com", p =>
        {
            // Определение ссылки на блочном уровне резолвит shortcut/full-ссылку в Hyperlink.
            var links = AllHyperlinks(p).ToList();
            var link = Assert.Single(links);
            Assert.NotNull(link.NavigateUri);
            Assert.Equal("https", link.NavigateUri.Scheme);
            Assert.Equal("example.com", link.NavigateUri.Host);
            Assert.Equal("документацию", InlineText(link.Inlines));
        });

    [Fact]
    public void Inline_Image_Produces_InlineUIContainer_With_Image() =>
        Render("пример ![лого](https://example.com/logo.png)", p =>
        {
            // Инлайновая картинка — InlineUIContainer с Image внутри инлихов абзаца.
            var paragraphs = Descendants<TextBlock>(p).ToList();
            var images = paragraphs.SelectMany(p => InlineImages(p.Inlines)).ToList();
            Assert.Single(images);
            Assert.Equal(96d, images[0].MaxHeight);
        });

    [Fact]
    public void Table_Produces_Grid_With_Columns() =>
        Render("| A | B |\n|---|---|\n| 1 | 2 |", p =>
        {
            var grids = Descendants<Grid>(p).ToList();
            var grid = Assert.Single(grids);
            // Заголовок + строка данных = 2 ряда; столбцов = число ячеек заголовка.
            Assert.Equal(2, grid.RowDefinitions.Count);
            Assert.Equal(2, grid.ColumnDefinitions.Count);
        });

    [Fact]
    public void Nested_List_Is_Indented_More_Than_Parent() =>
        Render("- Внешний\n  - Внутренний", p =>
        {
            // Пункт — горизонтальный StackPanel с левым отступом; вложенный пункт отождее.
            var rows = Descendants<StackPanel>(p)
                .Where(sp => Descendants<TextBlock>(sp).Any(t => t.Text.Contains("•")))
                .Select(sp => sp.Margin.Left)
                .Where(l => l > 0)
                .Distinct()
                .OrderBy(l => l)
                .ToList();

            Assert.True(rows.Count >= 2, "Ожидается минимум два уровня отступа (внешний + внутренний). Got: " + string.Join(",", rows));
            Assert.True(rows[^1] > rows[0]);
        });
}
