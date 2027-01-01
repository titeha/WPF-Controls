// Ti-Soft.Wpf.Markdown — рендеринг AST парсера Markdown.Core в визуальное дерево WPF.
// Происхождение: порт обкатанного WPF-рендерера из LLMScanHelper
// (UI/LlmScanHelper.UI.Windows/Rendering/MarkdownTextRenderer.cs, Ti-Soft).
// Улучшения относительно референса:
//   - ссылки — НАТИВНЫЙ WPF Hyperlink в едином текстовом потоке (System.Windows.Documents),
//     а не стек фрагментов (в Avalonia-версии был отдельной кнопкой из-за отсутствия hyperlink-инлайна);
//   - картинки — реальный Image + BitmapImage с async-загрузкой и graceful fallback на alt-текст.
// Рендерер строит обычный набор контролов (без DataTemplate на каждый тип) — так структура
// дерева предсказуема для headless-тестов, а поведение определяется кодом, а не XAML.

using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using Markdown.Core;

// WPF имеет собственный System.Windows.Documents.TableRow — алиас снимает коллизию с Markdown.Core.TableRow.
using MarkdownTableRow = Markdown.Core.TableRow;

namespace TiSoft.Wpf.Controls;

/// <summary>
/// Рендерит <see cref="MarkdownDocument"/> (из встроенного парсера) в дочерние контролы контейнера
/// <see cref="MarkdownView"/>. Покрывает все типы блоков и инлинов модели. Ссылки рендерятся
/// нативными <see cref="Hyperlink"/> внутри единого <see cref="TextBlock.Inlines"/> потока —
/// без стека фрагментов (преимущество WPF перед Avalonia v1).
/// </summary>
internal static class MarkdownRenderer
{
    // Consolas с запасным шрифтом: FontFamily поддерживает список через запятую.
    private static readonly FontFamily CodeFont = new("Consolas, Courier New");

    private const double BaseFontSize = 14;
    private const double CodeFontSize = 13;
    private const double ListIndent = 16;
    private const double DepthIndent = 20;

    // Акцентный цвет ссылок — классический синий (в v1 стилизация в коде рендерера, а не в теме).
    private static readonly Brush LinkBrush = new SolidColorBrush(Color.FromRgb(0x26, 0x7E, 0xF4));

    /// <summary>Строит дочерние контролы блока в <paramref name="panel"/>.</summary>
    public static void Build(string markdown, StackPanel panel)
    {
        ArgumentNullException.ThrowIfNull(panel);

        var document = MarkdownParser.Parse(markdown);
        foreach (var block in document.Blocks)
            panel.Children.Add(RenderBlock(block, 0));
    }

    private static UIElement RenderBlock(MarkdownBlock block, int depth) => block switch
    {
        HeadingBlock heading => RenderHeading(heading),
        ParagraphBlock paragraph => RenderParagraph(paragraph.Inlines, indent: 0, bottomMargin: 8),
        ListBlock list => RenderList(list, depth),
        CodeBlock code => RenderCode(code, depth),
        ThematicBreakBlock _ => RenderHorizontalRule(),
        QuoteBlock quote => RenderQuote(quote, depth),
        ImageBlock image => RenderImage(image),
        TableBlock table => RenderTable(table, depth),
        _ => new StackPanel(),
    };

    // --- Заголовки -----------------------------------------------------------

    private static TextBlock RenderHeading(HeadingBlock heading)
    {
        var (fontSize, top, bottom) = heading.Level switch
        {
            1 => (26.0, 0.0, 10.0),
            2 => (20.0, 16.0, 8.0),
            3 => (16.0, 12.0, 6.0),
            4 => (14.0, 10.0, 4.0),
            5 => (13.0, 8.0, 4.0),
            6 => (12.0, 6.0, 4.0),
            _ => (BaseFontSize, 6.0, 4.0),
        };

        var textBlock = new TextBlock
        {
            FontSize = fontSize,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, top, 0, bottom),
            TextWrapping = TextWrapping.Wrap,
        };
        AddInlines(textBlock.Inlines, heading.Inlines);
        return textBlock;
    }

    private static TextBlock RenderParagraph(IReadOnlyList<MarkdownInline> inlines, double indent, double bottomMargin)
    {
        var textBlock = NewTextBlock(indent, bottomMargin);
        AddInlines(textBlock.Inlines, inlines);
        return textBlock;
    }

    private static TextBlock NewTextBlock(double indent, double bottomMargin)
        => new()
        {
            FontSize = BaseFontSize,
            Margin = new Thickness(indent, 0, 0, bottomMargin),
            TextWrapping = TextWrapping.Wrap,
        };

    // --- Списки --------------------------------------------------------------

    private static UIElement RenderList(ListBlock list, int depth)
    {
        var panel = new StackPanel();
        var number = list.StartNumber;
        foreach (var item in list.Items)
            panel.Children.Add(RenderListItem(item, list.IsOrdered, ref number, depth));
        return panel;
    }

    private static UIElement RenderListItem(MarkdownListItem item, bool isOrdered, ref int number, int depth)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };

        if (item.IsChecked is bool checkedState)
        {
            // Task list (GFM): галочка отображает состояние (в v1 — без интерактива).
            row.Children.Add(new CheckBox
            {
                IsChecked = checkedState,
                Margin = new Thickness(0, 2, 6, 2),
                IsHitTestVisible = false,
            });
        }
        else if (isOrdered)
        {
            // Нумерация от StartNumber с инкрементом для каждого пункта.
            row.Children.Add(new TextBlock
            {
                Text = $"{number}. ",
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 2, 6, 2),
            });
            number++;
        }
        else
        {
            row.Children.Add(new TextBlock
            {
                Text = "• ",
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 2, 6, 2),
            });
        }

        // Содержимое пункта: абзацы/код плюс вложенные списки (с отступом).
        var content = new StackPanel { Margin = new Thickness(0, 2, 0, 6) };
        foreach (var block in item.Blocks)
            content.Children.Add(RenderBlock(block, depth + 1));
        row.Children.Add(content);
        return Indent(row, depth);
    }

    // --- Код -----------------------------------------------------------------

    private static UIElement RenderCode(CodeBlock code, int depth)
    {
        var sb = new StringBuilder();
        if (code.Language is not null)
            sb.Append(code.Language).Append('\n');
        sb.Append(code.Content);

        var border = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0xF5, 0xF5, 0xF5)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(3),
            Padding = new Thickness(8),
            Child = new TextBlock
            {
                Text = sb.ToString(),
                FontFamily = CodeFont,
                FontSize = CodeFontSize,
                TextWrapping = TextWrapping.NoWrap,
            },
        };
        return Indent(border, depth);
    }

    // --- Разделитель ---------------------------------------------------------

    private static UIElement RenderHorizontalRule()
        => new Border
        {
            Height = 1,
            Margin = new Thickness(0, 8, 0, 8),
            Background = new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC)),
        };

    // --- Цитата --------------------------------------------------------------

    private static UIElement RenderQuote(QuoteBlock quote, int depth)
    {
        var inner = new StackPanel();
        foreach (var b in quote.Blocks)
            inner.Children.Add(RenderBlock(b, depth + 1));

        var border = new Border
        {
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xC0, 0xC0, 0xC0)),
            BorderThickness = new Thickness(3, 0, 0, 0),
            Margin = new Thickness(4, 4, 0, 8),
            Padding = new Thickness(8, 4, 4, 4),
            Child = inner,
        };
        return Indent(border, depth);
    }

    // --- Картинка ------------------------------------------------------------

    private static UIElement RenderImage(ImageBlock image)
    {
        var container = new StackPanel();
        var alt = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 4),
            Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88)),
        };

        if (image.AltText is { Length: > 0 })
            alt.Text = image.AltText;
        else if (Uri.TryCreate(image.Url, UriKind.Absolute, out var uri) && IsHttp(uri))
            alt.Text = image.Url;
        else
            alt.Text = "[изображение недоступно]";

        container.Children.Add(alt);

        // Async-загрузка http(s) через нативный WPF Image (браузер декодит сам); при неудаче —
        // фолбэком остаётся alt-текст (ImageFailed заменяет изображение на текст).
        if (Uri.TryCreate(image.Url, UriKind.Absolute, out var loadUri) && IsHttp(loadUri))
            AttachImage(loadUri, container, alt);

        return container;
    }

    private static void AttachImage(Uri uri, StackPanel container, TextBlock alt)
    {
        var image = new Image { MaxWidth = 640, MaxHeight = 480, Margin = new Thickness(0, 4, 0, 4) };
        var bitmap = new BitmapImage
        {
            DecodePixelWidth = 640,
            CacheOption = BitmapCacheOption.OnLoad,
        };
        bitmap.BeginInit();
        bitmap.UriSource = uri;
        bitmap.EndInit();
        image.Source = bitmap;

        // Неудачная загрузка: показываем alt-текст вместо битого изображения (WPF вызывает
        // ImageFailed после попытки декода — ошибка ловится автоматически).
        image.ImageFailed += (_, e) => ReplaceImageWithAlt(container, alt, image);

        container.Children.Add(image);
    }

    private static void ReplaceImageWithAlt(StackPanel container, TextBlock alt, Image image)
    {
        if (container.Children.Contains(image))
            container.Children.Remove(image);
    }

    // --- Таблица -------------------------------------------------------------

    private static UIElement RenderTable(TableBlock table, int depth)
    {
        var grid = new Grid();
        for (var c = 0; c < table.Columns.Count; c++)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var rowIndex = 0;
        AddTableRow(grid, table, table.Header, rowIndex, isHeader: true);
        foreach (var row in table.Rows)
            AddTableRow(grid, table, row, ++rowIndex, isHeader: false);

        return Indent(grid, depth);
    }

    private static void AddTableRow(Grid grid, TableBlock table, MarkdownTableRow row, int rowIndex, bool isHeader)
    {
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (var c = 0; c < row.Cells.Count && c < table.Columns.Count; c++)
        {
            var cell = NewTextBlock(indent: 0, bottomMargin: 2);
            cell.Margin = new Thickness(0, 0, 12, 2); // зазор между колонками
            if (isHeader)
                cell.FontWeight = FontWeights.Bold;
            cell.HorizontalAlignment = table.Columns[c].Alignment switch
            {
                TableAlignment.Center => HorizontalAlignment.Center,
                TableAlignment.Right => HorizontalAlignment.Right,
                _ => HorizontalAlignment.Left,
            };
            AddInlines(cell.Inlines, row.Cells[c]);
            Grid.SetRow(cell, rowIndex);
            Grid.SetColumn(cell, c);
            grid.Children.Add(cell);
        }
    }

    // --- Инлайны -------------------------------------------------------------

    private static void AddInlines(InlineCollection target, IReadOnlyList<MarkdownInline> inlines)
    {
        foreach (var inline in inlines)
        {
            switch (inline)
            {
                case TextRun text:
                    target.Add(new Run(text.Text));
                    break;

                case StrongRun strong:
                    var bold = new Bold();
                    AddInlines(bold.Inlines, strong.Inlines);
                    target.Add(bold);
                    break;

                case EmphasisRun emphasis:
                    var italic = new Italic();
                    AddInlines(italic.Inlines, emphasis.Inlines);
                    target.Add(italic);
                    break;

                case CodeRun code:
                    target.Add(new Run(code.Text) { FontFamily = CodeFont, FontSize = CodeFontSize });
                    break;

                case LinkRun link:
                    if (Uri.TryCreate(link.Url, UriKind.Absolute, out var uri))
                    {
                        // Нативный WPF Hyperlink в едином потоке: NavigateUri + RequestNavigate.
                        var hyperlink = new Hyperlink
                        {
                            NavigateUri = uri,
                            ToolTip = link.Title,
                            Foreground = LinkBrush,
                        };
                        hyperlink.RequestNavigate += OnRequestNavigate;
                        AddInlines(hyperlink.Inlines, link.Inlines);
                        target.Add(hyperlink);
                    }
                    else
                    {
                        // Относительный URL — показываем текст без гиперссылки (graceful fallback).
                        AddInlines(target, link.Inlines);
                    }

                    break;

                case StrikethroughRun strike:
                    target.Add(RenderStrikethrough(strike));
                    break;

                case HardBreakInline:
                    target.Add(new LineBreak());
                    break;

                case ImageInline image:
                    // Инлайновая картинка в потоке текста — WPF не встраивает Image прямо в
                    // Inline, поэтому через InlineUIContainer (v1 без async-загрузки/фолбэка).
                    target.Add(RenderInlineImage(image));
                    break;
            }
        }
    }

    private static Inline RenderInlineImage(ImageInline image)
    {
        if (Uri.TryCreate(image.Url, UriKind.Absolute, out var uri) && IsHttp(uri))
        {
            var bitmap = new BitmapImage
            {
                UriSource = uri,
                CacheOption = BitmapCacheOption.OnLoad,
            };
            var imageElement = new Image
            {
                Source = bitmap,
                MaxHeight = 96,
                VerticalAlignment = VerticalAlignment.Bottom,
                ToolTip = string.IsNullOrWhiteSpace(image.AltText) ? image.Title : image.AltText,
            };
            return new InlineUIContainer(imageElement);
        }

        // Не-URL или неразрешимый адрес — показываем alt-текст (graceful fallback).
        var alt = string.IsNullOrWhiteSpace(image.AltText) ? image.Url : image.AltText;
        return new Run(alt);
    }

    private static void OnRequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        if (e.Uri is null)
            return;

        // Открываем URL в системном браузерe. UseShellExecute — без лишнего процесса.
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
            // Неудача открытия ссылки — тихо (в v1 без логов/уведомлений).
        }
    }

    /// <summary>
    /// Зачёркивание: простой случай (только текст) — Run с TextDecorations, он полностью
    /// наследует шрифт родителя; вложенное форматирование — InlineUIContainer с TextBlock.
    /// </summary>
    private static Inline RenderStrikethrough(StrikethroughRun strike)
    {
        if (strike.Inlines.All(i => i is TextRun))
        {
            var text = string.Concat(strike.Inlines.OfType<TextRun>().Select(t => t.Text));
            return new Run(text) { TextDecorations = TextDecorations.Strikethrough };
        }

        var inner = new TextBlock
        {
            TextDecorations = TextDecorations.Strikethrough,
            TextWrapping = TextWrapping.Wrap,
        };
        AddInlines(inner.Inlines, strike.Inlines);
        return new InlineUIContainer(inner);
    }

    // --- Вспомогательные -----------------------------------------------------

    private static bool IsHttp(Uri uri) => uri.Scheme is "http" or "https";

    /// <summary>Применяет левый отступ (индукцию по глубине вложенности) к блоку и возвращает его.</summary>
    private static UIElement Indent(UIElement element, int depth)
    {
        if (element is FrameworkElement fe)
            fe.Margin = new Thickness(ListIndent + depth * DepthIndent, 0, 0, 0);
        return element;
    }
}
