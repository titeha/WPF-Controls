namespace Markdown.Core;

/// <summary>
/// Распарсенный Markdown-документ: блоки верхнего уровня.
/// Модель платформенно-независима; рендеринг (WPF/Avalonia FlowDocument и т.п.)
/// выполняется отдельными рендерерами на стороне UI.
/// </summary>
public sealed record MarkdownDocument(IReadOnlyList<MarkdownBlock> Blocks)
{
    /// <summary>Пустой документ (нет ни одного блока).</summary>
    public static MarkdownDocument Empty { get; } = new([]);
}

/// <summary>Блок верхнего уровня или содержимое пункта списка.</summary>
public abstract record MarkdownBlock;

/// <summary>ATX-заголовок: уровень 1–6 (# … ######).</summary>
public sealed record HeadingBlock(int Level, IReadOnlyList<MarkdownInline> Inlines) : MarkdownBlock;

/// <summary>Абзац; мягкие переносы строк исходника склеены в пробелы.</summary>
public sealed record ParagraphBlock(IReadOnlyList<MarkdownInline> Inlines) : MarkdownBlock;

/// <summary>Список: маркированный или нумерованный.</summary>
public sealed record ListBlock(bool IsOrdered, int StartNumber, IReadOnlyList<MarkdownListItem> Items) : MarkdownBlock;

/// <summary>Блок кода с оградой (``` или ~~~); язык может отсутствовать.</summary>
public sealed record CodeBlock(string? Language, string Content) : MarkdownBlock;

/// <summary>Тематический разделитель (---, *** или ___).</summary>
public sealed record ThematicBreakBlock : MarkdownBlock;

/// <summary>Цитата (строки с &gt;); содержимое разбирается рекурсивно, вложенные цитаты поддерживаются.</summary>
public sealed record QuoteBlock(IReadOnlyList<MarkdownBlock> Blocks) : MarkdownBlock;

/// <summary>Блочная картинка `![alt](url "title")`; загрузка изображения — забота потребителя.</summary>
public sealed record ImageBlock(string Url, string? AltText, string? Title) : MarkdownBlock;

/// <summary>GFM-таблица: заголовок, выравнивание колонок и строки тела.</summary>
public sealed record TableBlock(IReadOnlyList<TableColumn> Columns, TableRow Header, IReadOnlyList<TableRow> Rows) : MarkdownBlock;

/// <summary>Колонка таблицы: выравнивание ячеек из строки-разделителя.</summary>
public sealed record TableColumn(TableAlignment Alignment);

/// <summary>Строка таблицы: ячейки как инлайн-содержимое (форматирование внутри ячеек работает).</summary>
public sealed record TableRow(IReadOnlyList<IReadOnlyList<MarkdownInline>> Cells);

/// <summary>Выравнивание колонки (`:---` — слева, `---:` — справа, `:---:` — по центру, `---` — нет).</summary>
public enum TableAlignment
{
    None,
    Left,
    Center,
    Right,
}

/// <summary>
/// Пункт списка: список блоков (один или несколько абзацев плюс вложенные списки),
/// а не только строка инлайн-текста — так поддерживаются «рваные» пункты
/// с продолжениями с отступом. IsChecked — состояние task list (GFM): null —
/// обычный пункт, true/false — отмечен/не отмечен.
/// </summary>
public sealed record MarkdownListItem(IReadOnlyList<MarkdownBlock> Blocks, bool? IsChecked = null);

/// <summary>Инлайн-содержимое текстовых блоков.</summary>
public abstract record MarkdownInline;

/// <summary>Обычный текст.</summary>
public sealed record TextRun(string Text) : MarkdownInline;

/// <summary>Жёсткий перенос строки (2 пробела или \ в конце строки): &lt;br/&gt;.</summary>
public sealed record HardBreakInline : MarkdownInline;

/// <summary>Полужирный (**…__…).</summary>
public sealed record StrongRun(IReadOnlyList<MarkdownInline> Inlines) : MarkdownInline;

/// <summary>Курсив (*…* или _…_).</summary>
public sealed record EmphasisRun(IReadOnlyList<MarkdownInline> Inlines) : MarkdownInline;

/// <summary>Инлайн-код (`…`); содержимое не форматируется.</summary>
public sealed record CodeRun(string Text) : MarkdownInline;

/// <summary>Ссылка [текст](url "title"); текст может содержать форматирование; Title — всплывающая подсказка.</summary>
public sealed record LinkRun(string Url, IReadOnlyList<MarkdownInline> Inlines, string? Title = null) : MarkdownInline;

/// <summary>Инлайновая картинка `![alt](url "title")`. Загрузка изображения — забота потребителя AST (рендерера). Ссылки-определения для инлайнов не используются.</summary>
public sealed record ImageInline(string Url, string? AltText, string? Title) : MarkdownInline;

/// <summary>Зачёркнутый текст `~~текст~~` (GFM).</summary>
public sealed record StrikethroughRun(IReadOnlyList<MarkdownInline> Inlines) : MarkdownInline;
