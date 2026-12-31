// Ti-Soft.Wpf.Markdown — WPF-контрол рендеринга Markdown.
// Происхождение рендерера: порт обкатанного WPF-рендерера из LLMScanHelper
// (UI/LlmScanHelper.UI.Windows/Rendering/MarkdownTextRenderer.cs, Ti-Soft); улучшения — нативный
// Hyperlink в едином текстовом потоке и загрузка картинок с fallback на alt-текст.
//
// Контрол рендерит Markdown в визуальное дерево. Свойство <see cref="Markdown"/> (текст);
// при изменении вызывается встроенный парсер <c>MarkdownParser.Parse</c> и дерево перестраивается.
// Рендеринг всех типов блоков/инлинов — в <see cref="MarkdownRenderer"/>.
// Тема контрола — в Themes/Generic.xaml (Style TargetType=MarkdownView; шаблон ScrollViewer >
// StackPanel PART_Content; подключается автоматически через ThemeInfo(SourceAssembly)).

using System.Windows;
using System.Windows.Controls;

namespace TiSoft.Wpf.Controls;

/// <summary>
/// WPF-контрол, рендерящий Markdown в визуальное дерево. Свойство <see cref="Markdown"/> (текст);
/// при изменении вызывается встроенный парсер и визуальное дерево перестраивается.
/// </summary>
public class MarkdownView : Control
{
    /// <summary>Содержимое Markdown (исходный текст). Пустое или null — пустой контент.</summary>
    public static readonly DependencyProperty MarkdownProperty = DependencyProperty.Register(
        nameof(Markdown),
        typeof(string),
        typeof(MarkdownView),
        new PropertyMetadata(default(string)));

    /// <summary>Содержимое Markdown (исходный текст). Пустое или null — пустой контент.</summary>
    public string? Markdown
    {
        get => (string?)GetValue(MarkdownProperty);
        set => SetValue(MarkdownProperty, value);
    }

    /// <summary>
    /// Контейнер содержимого из шаблона (PART_Content): сюда рендерер кладёт блоки.
    /// Заполняется в <see cref="Render"/> после применения шаблона.
    /// </summary>
    private StackPanel? _content;

    /// <summary>
    /// Резервный контейнер: применяется, если шаблон ещё не применён (headless-тесты без окна).
    /// Гарантирует, что <see cref="RenderTarget"/> всегда доступен для структурных проверок.
    /// </summary>
    private readonly StackPanel _fallbackContent = new();

    /// <summary>Контейнер, в который сейчас рендерится содержимое (PART_Content или резервный).</summary>
    internal StackPanel RenderTarget => _content ?? _fallbackContent;

    /// <summary>Статический конструктор: подключаем стиль по умолчанию из Generic.xaml.</summary>
    static MarkdownView()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(MarkdownView),
            new FrameworkPropertyMetadata(typeof(MarkdownView)));
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        // Шблон применён системой (обычный XAML-сценарий): переносим контент из fallback в
        // PART_Content. Markdown мог быть задан ранее — перерендериваем текущий.
        _content = GetTemplateChild("PART_Content") as StackPanel;
        Render();
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        // {Binding} и SetValue проходят мимо CLR-сеттера — перерисовываем по событию свойства.
        if (e.Property == MarkdownProperty)
            Render();
    }

    /// <summary>
    /// Перестраивает визуальное дерево из текущего <see cref="Markdown"/> в <see cref="RenderTarget"/>.
    /// Если шаблон ещё не применён — используется резервный контейнер (<see cref="_fallbackContent"/>);
    /// при применении шаблона (window/visual tree) рендеринг повторяется в PART_Content.
    /// </summary>
    private void Render()
    {
        // Применяем шаблон, чтобы найти PART_Content (безопасно даже без live-window:
        // ApplyTemplate применяет шаблон и возвращает именованные части).
        ApplyTemplate();
        _content = GetTemplateChild("PART_Content") as StackPanel;

        // Шблон применён — переходим на PART_Content и очищаем резервный контейнер, чтобы в нём
        // не оставался старый контент (контент мог быть рендерится в fallback до шаблона).
        if (_content is not null)
            _fallbackContent.Children.Clear();

        var target = RenderTarget;
        target.Children.Clear();
        MarkdownRenderer.Build(Markdown ?? string.Empty, target);
    }

    /// <summary>Принудительно перерисовывает контент (например, после асинхронной загрузки картинки).</summary>
    public void Refresh() => Render();
}
