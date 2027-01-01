// Ti-Soft.Avalonia.Markdown — рендеринг AST парсера Markdown.Core в визуальное дерево Avalonia.
// Рендерер строит обычный набор контролов (без IDataTemplate на каждый тип) — так структура
// дерева предсказуема для headless-тестов, а поведение определяется кодом, а не XAML.

using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Markdown.Core;

namespace TiSoft.Avalonia.Controls;

/// <summary>
/// Рендерит <see cref="MarkdownDocument"/> (из встроенного парсера) в дочерние контролы контейнера
/// <see cref="MarkdownView"/>. Покрывает все типы блоков и инлинов модели. Ссылки рендерятся
/// отдельными кликабельными <see cref="HyperlinkButton"/> (в Avalonia нет hyperlink-инлайна для
/// <see cref="TextBlock.Inlines"/>; обычный текст/форматирование — единым
/// <see cref="TextBlock" /> с <see cref="Run"/> (плоско, с накопленным стилем) и
/// <see cref="LineBreak"/>.
/// </summary>
internal static class MarkdownRenderer
{
    // Моноширинный шрифт для кода (запасной — системный моноширинный при отсутствии Consolas).
    internal const string MonospaceFont = "Consolas";

    // Шкала размеров заголовков h1..h6.
    private static readonly double[] HeadingSizes = { 28, 24, 20, 17, 15, 14 };

    // Акцентный цвет ссылок из ресурсов темы (запасной — синий).
    // Цвет ссылок — классический синий ссылок (в v1 стилизация в коде рендерера, а не в темах).
    private const string LinkColorHex = "#267ef4";

    /// <summary>Строит дочерние контролы блока в <paramref name="panel"/>.</summary>
    public static void Build(string markdown, StackPanel panel)
    {
        var document = MarkdownParser.Parse(markdown);
        foreach (var block in document.Blocks)
            panel.Children.Add(RenderBlock(block));
    }

    private static Control RenderBlock(MarkdownBlock block) => block switch
    {
        HeadingBlock heading => RenderHeading(heading),
        ParagraphBlock paragraph => RenderParagraph(paragraph),
        ListBlock list => RenderList(list),
        CodeBlock code => RenderCode(code),
        ThematicBreakBlock _ => RenderHorizontalRule(),
        QuoteBlock quote => RenderQuote(quote),
        ImageBlock image => RenderImage(image),
        TableBlock table => RenderTable(table),
        _ => new StackPanel(),
    };

    // --- Заголовки -----------------------------------------------------------

    private static Control RenderHeading(HeadingBlock heading)
    {
        var size = heading.Level is >= 1 and <= 6 ? HeadingSizes[heading.Level - 1] : HeadingSizes[0];
        var block = RunBlock(heading.Inlines);
        block.FontSize = size;
        block.FontWeight = FontWeight.Bold;
        // Отступ сверху (растёт с уровнем заголовка) и снизу; справа/слева — 0.
        block.Margin = new Thickness(0, (heading.Level + 1) * 4, 0, (heading.Level + 1) * 2);
        return block;
    }

    // --- Абзацы и инлайны ----------------------------------------------------

    private static Control RenderParagraph(ParagraphBlock paragraph)
        => BuildInlineContent(paragraph.Inlines);

    /// <summary>
    /// Строит инлайн-контент: единый <see cref="TextBlock"/> (правильное переносы строк), если нет
    /// ссылок, иначе горизонтальный стек из фрагментов и кликабельных <see cref="HyperlinkButton"/>.
    /// </summary>
    private static Control BuildInlineContent(IReadOnlyList<MarkdownInline> inlines)
        => ContainsLink(inlines) || ContainsImage(inlines)
            ? BuildInlineStack(inlines)
            : RunBlock(inlines);

    private static TextBlock RunBlock(IReadOnlyList<MarkdownInline> inlines)
    {
        var block = new TextBlock { TextWrapping = TextWrapping.Wrap };
        foreach (var inline in BuildRuns(inlines))
            block.Inlines!.Add(inline);
        return block;
    }

    /// <summary>Есть ли в дереве инлинов хотя бы одна ссылка (в т.ч. внутри форматирования).</summary>
    private static bool ContainsLink(IReadOnlyList<MarkdownInline> inlines)
    {
        foreach (var inline in inlines)
            switch (inline)
            {
                case LinkRun:
                    return true;
                case StrongRun strong:
                    return ContainsLink(strong.Inlines);
                case EmphasisRun emphasis:
                    return ContainsLink(emphasis.Inlines);
                case StrikethroughRun strike:
                    return ContainsLink(strike.Inlines);
            }

        return false;
    }

    /// <summary>Есть ли в дереве инлинов хотя бы одна инлайновая картинка (в т.ч. внутри форматирования).</summary>
    private static bool ContainsImage(IReadOnlyList<MarkdownInline> inlines)
    {
        foreach (var inline in inlines)
            switch (inline)
            {
                case ImageInline:
                    return true;
                case StrongRun strong:
                    return ContainsImage(strong.Inlines);
                case EmphasisRun emphasis:
                    return ContainsImage(emphasis.Inlines);
                case StrikethroughRun strike:
                    return ContainsImage(strike.Inlines);
            }

        return false;
    }

    /// <summary>
    /// Плоский набор <see cref="Run"/>/<see cref="LineBreak"/> для одного <see cref="TextBlock"/>.
    /// Ожидает отсутствие ссылок (см. <see cref="ContainsLink"/>); вложенное форматирование
    /// сворачивается в один фрагмент с накопленным стилем.
    /// </summary>
    private static List<Inline> BuildRuns(IReadOnlyList<MarkdownInline> inlines)
    {
        var result = new List<Inline>();
        Collect(inlines, false, false, false, false, result);
        return result;
    }

    private static void Collect(
        IReadOnlyList<MarkdownInline> inlines, bool bold, bool italic, bool strike, bool code, List<Inline> output)
    {
        foreach (var inline in inlines)
            switch (inline)
            {
                case TextRun text:
                    AppendSegment(output, text.Text, bold, italic, strike, code);
                    break;
                case StrongRun strong:
                    Collect(strong.Inlines, true, italic, strike, code, output);
                    break;
                case EmphasisRun emphasis:
                    Collect(emphasis.Inlines, bold, true, strike, code, output);
                    break;
                case StrikethroughRun srike:
                    Collect(srike.Inlines, bold, italic, true, code, output);
                    break;
                case CodeRun codeRun:
                    AppendSegment(output, codeRun.Text, false, false, false, true);
                    break;
                case HardBreakInline _:
                    output.Add(new LineBreak());
                    break;
                case LinkRun link:
                    // Ссылки здесь не ожидаются — рендерим как обычный текст (graceful fallback).
                    AppendSegment(output, ConcatText(link.Inlines), bold, italic, strike, code);
                    break;
            }
    }

    private static void AppendSegment(List<Inline> output, string text, bool bold, bool italic, bool strike, bool code)
    {
        if (text.Length == 0)
            return;

        var run = new Run { Text = text };
        if (bold)
            run.FontWeight = FontWeight.Bold;
        if (italic)
            run.FontStyle = FontStyle.Italic;
        if (strike)
            run.TextDecorations = TextDecorations.Strikethrough;
        if (code)
            run.FontFamily = new FontFamily(MonospaceFont);
        output.Add(run);
    }

    /// <summary>Ссылки + жёсткие переносы: вертикальный стек строк (горизонтальные фрагменты).</summary>
    private static Control BuildInlineStack(IReadOnlyList<MarkdownInline> inlines)
    {
        var root = new StackPanel { Orientation = Orientation.Vertical };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        root.Children.Add(row);

        var buffer = new StringBuilder();
        var style = new StyleFlags();

        void AppendText()
        {
            if (buffer.Length == 0)
                return;

            var text = buffer.ToString();
            buffer.Clear();

            var run = new Run { Text = text };
            style.Apply(run);

            var textblock = new TextBlock();
            textblock.Inlines!.Add(run);
            row.Children.Add(textblock);
        }

        void Walk(IReadOnlyList<MarkdownInline> list)
        {
            foreach (var inline in list)
                switch (inline)
                {
                    case TextRun text:
                        // Style-флаги симметрично устанавливаются/сбрасываются вокруг форматирования,
                        // поэтому глобальный Reset() здесь не нужен (он ломал жирный/курив в абзацах
                        // со ссылками — сбрасывал флаги перед применением к фрагменту).
                        buffer.Append(text.Text);
                        break;
                    case StrongRun strong:
                        AppendText();
                        style.Bold = true;
                        Walk(strong.Inlines);
                        AppendText(); // Стираем фрагмент, пока стиль ещё применён (жирный).
                        style.Bold = false;
                        break;
                    case EmphasisRun emphasis:
                        AppendText();
                        style.Italic = true;
                        Walk(emphasis.Inlines);
                        AppendText(); // Ксив: стираем пока стиль применён.
                        style.Italic = false;
                        break;
                    case StrikethroughRun srike:
                        AppendText();
                        style.Strike = true;
                        Walk(srike.Inlines);
                        AppendText(); // Зачёркивание: стираем пока стиль применён.
                        style.Strike = false;
                        break;
                    case CodeRun codeRun:
                        AppendText();
                        style.Code = true;
                        buffer.Append(codeRun.Text);
                        AppendText(); // Моноширинный: стираем пока стиль применён.
                        style.Code = false;
                        break;
                    case HardBreakInline _:
                        AppendText();
                        row = new StackPanel { Orientation = Orientation.Horizontal };
                        root.Children.Add(row);
                        break;
                    case LinkRun link:
                        AppendText();
                        row.Children.Add(BuildLink(link));
                        break;
                    case ImageInline image:
                        AppendText();
                        row.Children.Add(RenderInlineImage(image));
                        break;
                }
        }

        Walk(inlines);
        AppendText();
        return root;
    }

    /// <summary>
    /// Инлайновая картинка — простой <see cref="Image"/> в фрагменте строки (ограничение v1,
    /// без обёртки-контейнера); асинхронная загрузка http(s), при неудаче фолбэком остаётся alt-текст.
    /// </summary>
    private static Control RenderInlineImage(ImageInline image)
    {
        var alt = new TextBlock { TextWrapping = TextWrapping.Wrap };

        if (image.AltText is { Length: > 0 })
            alt.Text = image.AltText;
        else if (Uri.TryCreate(image.Url, UriKind.Absolute, out var uri) &&
                 (uri.Scheme == "http" || uri.Scheme == "https"))
            alt.Text = image.Url;
        else
            alt.Text = "[изображение недоступно]";

        if (Uri.TryCreate(image.Url, UriKind.Absolute, out var loadUri) &&
            (loadUri.Scheme == "http" || loadUri.Scheme == "https"))
        {
            var imageControl = new Image { MaxHeight = 96, VerticalAlignment = VerticalAlignment.Center };
            var container = new StackPanel { Orientation = Orientation.Horizontal };
            container.Children.Add(imageControl);
            container.Children.Add(alt);
            _ = LoadImageAsync(loadUri, container, alt);
            return container;
        }

        return alt;
    }

    private static HyperlinkButton BuildLink(LinkRun link)
    {
        var text = new TextBlock { TextDecorations = TextDecorations.Underline };
        foreach (var inline in link.Inlines)
            if (inline is TextRun textRun)
                text.Text += textRun.Text;

        var button = new HyperlinkButton
        {
            Content = text,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            Margin = new Thickness(0),
            Foreground = new SolidColorBrush(Color.Parse(LinkColorHex)),
        };
        ToolTip.SetTip(button, link.Title ?? link.Url);
        button.Command = new OpenUrlCommand(button, link.Url);
        return button;
    }

    // --- Списки --------------------------------------------------------------

    private static Control RenderList(ListBlock list)
    {
        var panel = new StackPanel();
        var number = list.StartNumber;
        foreach (var item in list.Items)
            panel.Children.Add(RenderListItem(item, list.IsOrdered, ref number));
        return panel;
    }

    private static Control RenderListItem(MarkdownListItem item, bool isOrdered, ref int number)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };

        if (item.IsChecked is bool checkedState)
        {
            // Task-item: галочка отображает состояние (в v1 — без интерактива).
            var check = new CheckBox
            {
                IsChecked = checkedState,
                Margin = new Thickness(0, 2, 6, 2),
            };
            row.Children.Add(check);
        }
        else if (isOrdered)
        {
            // Нумерация от StartNumber с инкрементом для каждого пункта.
            row.Children.Add(new TextBlock
            {
                Text = $"{number}. ",
                FontWeight = FontWeight.Bold,
                Margin = new Thickness(0, 2, 6, 2),
            });
            number++;
        }
        else
        {
            row.Children.Add(new TextBlock
            {
                Text = "• ",
                FontWeight = FontWeight.Bold,
                Margin = new Thickness(0, 2, 6, 2),
            });
        }

        // Содержимое пункта: один или несколько абзацев плюс вложенные списки (с отступом).
        var content = new StackPanel { Margin = new Thickness(0, 2, 0, 6) };
        foreach (var block in item.Blocks)
            content.Children.Add(RenderBlock(block));
        row.Children.Add(content);
        return row;
    }

    // --- Код -----------------------------------------------------------------

    private static Control RenderCode(CodeBlock code)
    {
        var sb = new StringBuilder();
        if (code.Language is not null)
            sb.Append(code.Language).Append('\n');
        sb.Append(code.Content);

        return new Border
        {
            Background = new SolidColorBrush(Color.Parse("#f5f5f5")),
            BorderBrush = new SolidColorBrush(Color.Parse("#cccccc")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(3),
            Padding = new Thickness(8),
            Margin = new Thickness(0, 4, 0, 4),
            Child = new TextBlock
            {
                Text = sb.ToString(),
                FontFamily = new FontFamily(MonospaceFont),
                TextWrapping = TextWrapping.NoWrap,
            },
        };
    }

    // --- Разделитель ---------------------------------------------------------

    private static Control RenderHorizontalRule()
        => new Border
        {
            Height = 1,
            Margin = new Thickness(0, 8, 0, 8),
            Background = new SolidColorBrush(Color.Parse("#cccccc")),
        };

    // --- Цитата --------------------------------------------------------------

    private static Control RenderQuote(QuoteBlock quote)
    {
        var content = new StackPanel { Margin = new Thickness(8, 0, 0, 0) };
        foreach (var block in quote.Blocks)
            content.Children.Add(RenderBlock(block));

        return new Border
        {
            Margin = new Thickness(0, 4, 0, 4),
            Padding = new Thickness(8, 4, 8, 4),
            BorderBrush = new SolidColorBrush(Color.Parse("#999999")),
            BorderThickness = new Thickness(4, 0, 0, 0),
            Child = content,
        };
    }

    // --- Картинка ------------------------------------------------------------

    private static Control RenderImage(ImageBlock image)
    {
        var container = new StackPanel();
        var alt = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };

        if (image.AltText is { Length: > 0 })
            alt.Text = image.AltText;
        else if (Uri.TryCreate(image.Url, UriKind.Absolute, out var uri) &&
                 (uri.Scheme == "http" || uri.Scheme == "https"))
            alt.Text = image.Url;
        else
            alt.Text = "[изображение недоступно]";

        container.Children.Add(alt);

        // Async-загрузка http(s); при неудаче — фолбэком остаётся alt-текст.
        if (Uri.TryCreate(image.Url, UriKind.Absolute, out var loadUri) &&
            (loadUri.Scheme == "http" || loadUri.Scheme == "https"))
            _ = LoadImageAsync(loadUri, container, alt);

        return container;
    }

    private static async Task LoadImageAsync(Uri uri, StackPanel container, TextBlock alt)
    {
        try
        {
            await using var stream = await new HttpClient().GetStreamAsync(uri).ConfigureAwait(false);
            var bitmap = new Bitmap(stream);

            Dispatcher.UIThread.Invoke(() =>
            {
                var image = new Image { MaxWidth = 640, MaxHeight = 480, Margin = new Thickness(0, 4, 0, 4) };
                image.Source = bitmap;
                container.Children.Insert(0, image);
                container.Children.Remove(alt);
            });
        }
        catch
        {
            // Неудачная загрузка: alt-текст остаётся видимым (graceful fallback).
        }
    }

    // --- Таблица -------------------------------------------------------------

    private static Control RenderTable(TableBlock table)
    {
        var grid = new Grid();
        foreach (var column in table.Columns)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        // Заголовок (строка 0).
        for (var c = 0; c < table.Columns.Count; c++)
        {
            var cell = new TextBlock
            {
                FontWeight = FontWeight.Bold,
                HorizontalAlignment = AlignmentFromAlignment(table.Columns[c].Alignment),
                Margin = new Thickness(6, 4),
            };
            foreach (var inline in BuildRuns(table.Header.Cells[c]))
                cell.Inlines!.Add(inline);
            Grid.SetColumn(cell, c);
            grid.Children.Add(cell);
        }

        // Разделительная линия под заголовком (строка 1).
        var separator = new Rectangle
        {
            Height = 1,
            Fill = new SolidColorBrush(Color.Parse("#cccccc")),
        };
        Grid.SetRow(separator, 1);
        Grid.SetColumnSpan(separator, table.Columns.Count);
        grid.Children.Add(separator);

        // Строки тела (с инкрементом номера строки и выравниванием колонок).
        var bodyRow = 2;
        foreach (var row in table.Rows)
        {
            for (var c = 0; c < table.Columns.Count; c++)
            {
                var cell = new TextBlock
                {
                    HorizontalAlignment = AlignmentFromAlignment(table.Columns[c].Alignment),
                    Margin = new Thickness(6, 4),
                };
                foreach (var inline in BuildRuns(row.Cells[c]))
                    cell.Inlines!.Add(inline);
                Grid.SetColumn(cell, c);
                Grid.SetRow(cell, bodyRow);
                grid.Children.Add(cell);
            }

            bodyRow++;
        }

        return new Border
        {
            Margin = new Thickness(0, 4, 0, 4),
            BorderBrush = new SolidColorBrush(Color.Parse("#cccccc")),
            BorderThickness = new Thickness(1),
            Child = grid,
        };
    }

    private static HorizontalAlignment AlignmentFromAlignment(TableAlignment alignment)
        => alignment switch
        {
            TableAlignment.Center => HorizontalAlignment.Center,
            TableAlignment.Right => HorizontalAlignment.Right,
            _ => HorizontalAlignment.Left,
        };

    // --- Вспомогательные -----------------------------------------------------

    private static string ConcatText(IReadOnlyList<MarkdownInline> inlines)
    {
        var sb = new StringBuilder();
        foreach (var inline in inlines)
            switch (inline)
            {
                case TextRun text:
                    sb.Append(text.Text);
                    break;
                case StrongRun strong:
                    sb.Append(ConcatText(strong.Inlines));
                    break;
                case EmphasisRun emphasis:
                    sb.Append(ConcatText(emphasis.Inlines));
                    break;
                case StrikethroughRun strike:
                    sb.Append(ConcatText(strike.Inlines));
                    break;
                case CodeRun code:
                    sb.Append(code.Text);
                    break;
            }

        return sb.ToString();
    }
}

/// <summary>Накопный стиль инлайн-фрагмента (жирный/курсив/зачёркивание/код). Применяется к Run.</summary>
internal sealed class StyleFlags
{
    public bool Bold;
    public bool Italic;
    public bool Strike;
    public bool Code;

    public void Reset()
    {
        Bold = false;
        Italic = false;
        Strike = false;
        Code = false;
    }

    public void Apply(Run run)
    {
        if (Bold)
            run.FontWeight = FontWeight.Bold;
        if (Italic)
            run.FontStyle = FontStyle.Italic;
        if (Strike)
            run.TextDecorations = TextDecorations.Strikethrough;
        if (Code)
            run.FontFamily = new FontFamily(MarkdownRenderer.MonospaceFont);
    }
}

/// <summary>Открывает URL в браузере через <see cref="TopLevel.Launcher"/>. Привязан к кнопке-отправителю.</summary>
internal sealed class OpenUrlCommand : ICommand
{
    private readonly HyperlinkButton _button;
    private readonly string _url;

    public OpenUrlCommand(HyperlinkButton button, string url)
    {
        _button = button;
        _url = url;
    }

    // System.Windows.Input.ICommand требует член; команда всегда исполнима — уведомлений нет.
    // System.Windows.Input.ICommand требует член события. Команда всегда исполнима, поэтому
    // уведомления подаваны пустыми акссарами add/remove (иначе CS0067: «never raised»).
    // Образец — RelayCommand в src/DataGrid.Core/ColumnFilterState.cs.
    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter)
    {
        var url = parameter is string p ? p : _url;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return;

        _ = LaunchAsync(uri);
    }

    private async Task LaunchAsync(Uri uri)
    {
        // Уровень запуска — верхний окно/приложение, содержащее кнопку.
        var top = TopLevel.GetTopLevel(_button);
        if (top is null)
            return;

        try
        {
            await top.Launcher.LaunchUriAsync(uri).ConfigureAwait(false);
        }
        catch
        {
            // Неудача открытия ссылки — тихо (в v1 без логов/уведомлений).
        }
    }
}
