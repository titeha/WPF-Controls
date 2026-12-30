using System.Windows;
using TiSoft.Wpf.Controls;

namespace Wpf.Markdown.TestApp;

public partial class MainWindow : Window
{
    private static readonly string SampleMarkdown = """
        # Ti-Soft.Wpf.Markdown — Демо

        Рендеринг **Markdown** в визуальное дерево *WPF*.

        ## Возможности

        - Нативные <see cref="MarkdownView"/> и ссылки,
        - списки задач: `[x] готово`, `[ ] в работе`,
        - вложенные и пронумерованные списки.

        ### Таблица

        | Компонент | Тип       | Готов? |
        |:----------|:---------:|-------:|
        | MarkdownView | Control | да |
        | MarkdownRenderer | static | да |

        > Цитата обёрнута в левую полосу и применяется к блоку с отступом.

        ```csharp
        var view = new MarkdownView { Markdown = "# Привет" };
        ```

        См. подробнее в [README](https://github.com/Ti-Soft/Wpf.Markdown).
        """;

    public MainWindow()
    {
        InitializeComponent();
        SourceBox.Text = SampleMarkdown;
        Preview.Markdown = SampleMarkdown;
    }

    private void OnRender(object sender, RoutedEventArgs e) =>
        Preview.Markdown = SourceBox.Text ?? string.Empty;
}
