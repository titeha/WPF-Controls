using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace TiSoft.Avalonia.Controls.Tests;

/// <summary>
/// Структурные headless-проверки рендеринга Markdown в визуальное дерево. Каждый тест кладёт
/// исходник в <see cref="MarkdownView"/> и проверяет фактическую структуру сгенерированных контролов.
/// </summary>
public class RendererTests
{
    /// <summary>Создаёт <see cref="MarkdownView"/> в окне (headless), применяет шаблон, возвращает PART_Content.</summary>
    private static StackPanel NewView(string markdown, out MarkdownView view)
    {
        view = new MarkdownView { Markdown = markdown };
        var window = new Window { Content = view, Width = 800, Height = 600 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return ContentOf(view);
    }

    /// <summary>Возвращает контейнер содержимого (PART_Content) из шаблона через ScrollViewer.</summary>
    private static StackPanel ContentOf(MarkdownView view)
    {
        var scroll = view.GetVisualDescendants()!.OfType<ScrollViewer>().Single();
        return scroll.Content as StackPanel
            ?? throw new InvalidOperationException("PART_Content (StackPanel) не найден в дереве");
    }

    // --- Пустое содержимое ---------------------------------------------------

    [AvaloniaFact]
    public void Null_Markdown_Produces_Empty_Content()
    {
        var content = NewView(null!, out _);
        Assert.Empty(content.Children);
    }

    [AvaloniaFact]
    public void Empty_Markdown_Produces_Empty_Content()
    {
        var content = NewView(string.Empty, out _);
        Assert.Empty(content.Children);
    }

    // --- Заголовки -----------------------------------------------------------

    [AvaloniaFact]
    public void Heading_H1_Produces_Bold_TextBlock_Size28()
    {
        var content = NewView("# Заголовок", out _);
        var block = Assert.IsType<TextBlock>(content.Children[0]);
        var run = Assert.Single(block.Inlines!.OfType<Run>());
        Assert.Equal(FontWeight.Bold, block.FontWeight);
        Assert.Equal(28d, block.FontSize);
        Assert.Equal("Заголовок", run.Text);
    }

    [AvaloniaFact]
    public void Heading_H2_Is_Smaller_Than_H1()
    {
        var content = NewView("## Раздел", out _);
        var block = Assert.IsType<TextBlock>(content.Children[0]);
        Assert.Equal(24d, block.FontSize);
    }

    // --- Абзацы и инлайны ----------------------------------------------------

    [AvaloniaFact]
    public void Paragraph_Produces_TextBlock_With_Text()
    {
        var content = NewView("Простой абзац.", out _);
        var block = Assert.IsType<TextBlock>(content.Children[0]);
        Assert.Equal("Простой абзац.", ((Run)block.Inlines![0]).Text);
    }

    [AvaloniaFact]
    public void Bold_Inline_Produces_Bold_Run()
    {
        var content = NewView("Текст со **жирным**.", out _);
        var block = Assert.IsType<TextBlock>(content.Children[0]);
        var run = block.Inlines!.OfType<Run>().First(r => r.Text == "жирным");
        Assert.Equal(FontWeight.Bold, run.FontWeight);
    }

    [AvaloniaFact]
    public void Italic_Inline_Produces_Italic_Run()
    {
        var content = NewView("Текст с *курсивом*.", out _);
        var block = Assert.IsType<TextBlock>(content.Children[0]);
        var run = block.Inlines!.OfType<Run>().First(r => r.Text == "курсивом");
        Assert.Equal(FontStyle.Italic, run.FontStyle);
    }

    [AvaloniaFact]
    public void Strikethrough_Inline_Produces_Strike_Run()
    {
        var content = NewView("Удалённый ~~текст~~.", out _);
        var block = Assert.IsType<TextBlock>(content.Children[0]);
        var run = block.Inlines!.OfType<Run>().First(r => r.Text == "текст");
        Assert.NotEmpty(run.TextDecorations!);
    }

    [AvaloniaFact]
    public void Code_Inline_Produces_Distinct_Run()
    {
        var content = NewView("Параметр `code` тут.", out _);
        var block = Assert.IsType<TextBlock>(content.Children[0]);
        var run = block.Inlines!.OfType<Run>().First(r => r.Text == "code");
        Assert.False(run.FontFamily is null);
    }

    [AvaloniaFact]
    public void Link_Produces_HyperlinkButton_With_Command()
    {
        var content = NewView("См. [сайт](https://example.com).", out _);
        var buttons = content.GetVisualDescendants()!.OfType<HyperlinkButton>().ToList();
        Assert.Single(buttons);
        var button = buttons[0];
        Assert.IsType<OpenUrlCommand>(button.Command);
        Assert.NotNull(button.Content);
    }

    [AvaloniaFact]
    public void Reference_Link_Resolves_To_HyperlinkButton()
    {
        var content = NewView("См. [документацию][doc].\n\n[doc]: https://example.com", out _);
        // Определение на блочном уровне резолвит shortcut-ссылку в HyperlinkButton.
        var buttons = content.GetVisualDescendants()!.OfType<HyperlinkButton>().ToList();
        Assert.Single(buttons);
        Assert.Contains("документацию", (buttons[0].Content as TextBlock)?.Text);
    }

    [AvaloniaFact]
    public void Inline_Image_Produces_Image_Control()
    {
        var content = NewView("пример ![лого](https://example.com/logo.png)", out _);
        // Инлайновая картинка — Image (MaxHeight 96) в строке-фрагменте абзаца.
        var images = content.GetVisualDescendants()!.OfType<Image>().ToList();
        Assert.Single(images);
        Assert.Equal(96d, images[0].MaxHeight);
    }

    // --- Списки --------------------------------------------------------------

    [AvaloniaFact]
    public void Bullet_List_Marker_Is_TextBlock_Bullet()
    {
        var content = NewView("- Первый\n- Второй", out _);
        var listPanel = Assert.IsType<StackPanel>(content.Children[0]);
        var rows = listPanel.Children.OfType<StackPanel>().ToList(); // каждый пункт — горизонтальный стек
        Assert.Equal(2, rows.Count);
        Assert.Equal("• ", (rows[0].Children[0] as TextBlock)?.Text);
    }

    [AvaloniaFact]
    public void Ordered_List_Markers_Are_Numerated_From_One()
    {
        var content = NewView("1. раз\n2. два", out _);
        var listPanel = Assert.IsType<StackPanel>(content.Children[0]);
        var rows = listPanel.Children.OfType<StackPanel>().ToList();
        Assert.Equal(2, rows.Count);
        Assert.Equal("1. ", (rows[0].Children[0] as TextBlock)?.Text);
        Assert.Equal("2. ", (rows[1].Children[0] as TextBlock)?.Text);
    }

    [AvaloniaFact]
    public void TaskItem_Unchecked_Produces_Unchecked_Checkbox()
    {
        var content = NewView("- [ ] задача", out _);
        var checkbox = Assert.Single(content.GetVisualDescendants()!.OfType<CheckBox>());
        Assert.False(checkbox.IsChecked);
    }

    [AvaloniaFact]
    public void TaskItem_Checked_Produces_Checked_Checkbox()
    {
        var content = NewView("- [x] готово", out _);
        var checkbox = Assert.Single(content.GetVisualDescendants()!.OfType<CheckBox>());
        Assert.True(checkbox.IsChecked);
    }

    // --- Код -----------------------------------------------------------------

    [AvaloniaFact]
    public void CodeBlock_Produces_Border_With_Text()
    {
        var content = NewView("```csharp\nint x = 0;\n```", out _);
        var border = Assert.IsType<Border>(content.Children[0]);
        var textblock = Assert.IsType<TextBlock>(border.Child);
        Assert.Contains("int x = 0;", textblock.Text);
    }

    // --- Разделитель ---------------------------------------------------------

    [AvaloniaFact]
    public void ThematicBreak_Produces_Horizontal_Border()
    {
        var content = NewView("---", out _);
        var border = Assert.IsType<Border>(content.Children[0]);
        Assert.Equal(1d, border.Height);
    }

    // --- Цитата --------------------------------------------------------------

    [AvaloniaFact]
    public void Quote_Produces_Border_With_LeftBorder()
    {
        var content = NewView("> цитата", out _);
        var border = Assert.IsType<Border>(content.Children[0]);
        Assert.Equal(4d, border.BorderThickness.Left);
    }

    // --- Картинка ------------------------------------------------------------

    [AvaloniaFact]
    public void Image_Without_Link_Produces_Alt_Text()
    {
        var content = NewView("![описание](image.png)", out _);
        // Картинка рендерится как контейнер-панель с текстом описания (alt), без кнопки-ссылки.
        var panel = Assert.IsType<StackPanel>(content.Children[0]);
        var alt = Assert.IsType<TextBlock>(panel.Children[0]);
        Assert.Equal("описание", alt.Text);
        var buttons = content.GetVisualDescendants()!.OfType<HyperlinkButton>().ToList();
        Assert.Empty(buttons);
    }

    // --- Талица --------------------------------------------------------------

    [AvaloniaFact]
    public void Table_Produces_Grid_With_Bold_Headers()
    {
        var content = NewView("| H1 | H2 |\n|----|----|\n| a  | b  |", out _);
        var grid = Assert.Single(content.GetVisualDescendants()!.OfType<Grid>());
        var cells = grid.Children.OfType<TextBlock>().ToList();
        // 2 заголовка (жирные) + 2 ячейки тела.
        Assert.Equal(4, cells.Count);
        Assert.Equal(2, cells.Count(t => t.FontWeight == FontWeight.Bold));
    }

    // --- Перерисовка по смене Markdown --------------------------------------

    [AvaloniaFact]
    public void Changing_Markdown_Rerenders_Content()
    {
        var view = new MarkdownView { Markdown = "X" };
        var window = new Window { Content = view, Width = 800, Height = 600 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var content = ContentOf(view);

        Assert.Equal("X", ((Run)((TextBlock)content.Children[0]).Inlines![0]).Text);

        view.Markdown = "Y";
        Assert.Equal("Y", ((Run)((TextBlock)content.Children[0]).Inlines![0]).Text);
    }

    // --- Регрессионные тесты задания 2 --------------------------------------

    /// <summary>Обходит всё дерево и собирает все <see cref="Run"/> из Inlines контролов.</summary>
    private static IEnumerable<Run> AllRuns(Visual root)
    {
        foreach (var textblock in root.GetVisualDescendants()!.OfType<TextBlock>())
            foreach (var run in textblock.Inlines!.OfType<Run>())
                yield return run;
    }

    [AvaloniaFact]
    public void SetValue_Markdown_Rerenders_Content()
    {
        // B2: {Binding}/SetValue проходят мимо CLR-сеттера — перерисовка должна идти через
        // OnPropertyChanged, а не только через CLR-сеттер.
        var view = new MarkdownView();
        var window = new Window { Content = view, Width = 800, Height = 600 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var content = ContentOf(view);

        view.SetValue(MarkdownView.MarkdownProperty, "Первое");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Первое", ((Run)((TextBlock)content.Children[0]).Inlines![0]).Text);

        view.SetValue(MarkdownView.MarkdownProperty, "Второе");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Второе", ((Run)((TextBlock)content.Children[0]).Inlines![0]).Text);
    }

    [AvaloniaFact]
    public void Paragraph_With_Link_Preserves_Bold_In_Inline_Stack()
    {
        // A3: в абзаце со ссылкой жирный текст не должен терять FontWeight (был style.Reset()).
        var content = NewView("См. [сайт](https://example.com) и **жирным**.", out _);
        var boldRun = AllRuns(content).First(r => r.Text == "жирным");
        Assert.Equal(FontWeight.Bold, boldRun.FontWeight);
    }

    [AvaloniaFact]
    public void Paragraph_With_Link_Preserves_Italic_In_Inline_Stack()
    {
        var content = NewView("См. [сайт](https://example.com) и *курсивом*.", out _);
        var italicRun = AllRuns(content).First(r => r.Text == "курсивом");
        Assert.Equal(FontStyle.Italic, italicRun.FontStyle);
    }

    [AvaloniaFact]
    public void HyperlinkButton_Has_Link_Foreground()
    {
        var content = NewView("См. [сайт](https://example.com).", out _);
        var button = Assert.Single(content.GetVisualDescendants()!.OfType<HyperlinkButton>());
        var brush = Assert.IsType<SolidColorBrush>(button.Foreground);
        Assert.Equal(Color.Parse("#267ef4"), brush.Color);
    }
}
