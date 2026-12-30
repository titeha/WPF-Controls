// Ti-Soft.Avalonia.Markdown — Avalonia-контрол рендеринга Markdown.
// Используем using вне namespace (наверху файла), чтобы объявление TiSoft.Avalonia.* не затеняло
// Avalonia.* — см. проверенные API-факты в .agent/plans/avalonia-markdown.md.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Threading;

namespace TiSoft.Avalonia.Controls;

/// <summary>
/// Контрол, рендерящий Markdown в визуальное дерево. Свойство <see cref="Markdown"/> (текст);
/// при изменении вызывается встроенный парсер <c>MarkdownParser.Parse</c> и визуальное дерево
/// перестраивается. Рендеринг всех типов блоков/инлинов — в <see cref="MarkdownRenderer"/>.
/// Тема контрола — в Themes/Fluent.xaml (ControlTheme; подключать после FluentTheme).
/// </summary>
public class MarkdownView : TemplatedControl
{
    /// <summary>Содержимое Markdown (исходный текст). Пустое или null — пустой контент.</summary>
    public static readonly StyledProperty<string?> MarkdownProperty =
        AvaloniaProperty.Register<MarkdownView, string?>(
            nameof(Markdown),
            defaultValue: default);

    /// <summary>Содержимое Markdown (исходный текст). Пустое или null — пустой контент.</summary>
    public string? Markdown
    {
        get => GetValue(MarkdownProperty);
        set => SetValue(MarkdownProperty, value); // CLR-сеттер стандартный; рендер — в OnPropertyChanged.
    }

    /// <summary>Контейнер содержимого из шаблона (PART_Content): сюда рендерер кладёт блоки.</summary>
    private StackPanel? _content;

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        // {Binding} и SetValue проходят мимо CLR-сеттера — перерисовываем по событию свойства.
        if (change.Property == MarkdownProperty)
            Render();
    }

    /// <inheritdoc />
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _content = e.NameScope.Find("PART_Content") as StackPanel;
        Render();
    }

    /// <summary>
    /// Перестраивает визуальное дерево из текущего <see cref="Markdown"/> в PART_Content.
    /// Если шаблон ещё не применён (CONTENT пуст) — значение <see cref="Markdown"/> сохраняется,
    /// рендеринг выполняется в OnApplyTemplate (значение свойства переживает применение шаблона).
    /// </summary>
    private void Render()
    {
        if (_content is null)
            return;

        _content.Children.Clear();
        MarkdownRenderer.Build(Markdown ?? string.Empty, _content);
    }

    /// <summary>Принудительно перерисовывает контент (например, после асинхронной загрузки картинки).</summary>
    public void Refresh() => Render();
}
