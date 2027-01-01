using System.Text;
using System.Text.RegularExpressions;

namespace Markdown.Core;

/// <summary>
/// Лёгкий Markdown-парсер: подмножество, покрывающее документацию проекта (memo.md)
/// и разумное расширение CommonMark-lite. Без зависимостей, без состояния;
/// принимает CRLF/LF/CR.
///
/// Покрыто: ATX-заголовки (h1–h6), абзацы (мягкие переносы склеиваются пробелом),
/// маркированные (-/*/+) и нумерованные (1./1)) списки с продолжениями и вложенностью,
/// fenced-код (``` и ~~~, с языком и без; незакрытая ограда = до конца текста),
/// тематические разделители (---/***/___), GFM-таблицы (заголовок + строка-разделитель,
/// выравнивание :---:---:---, экранирование \|), цитаты (&gt;, вложенные, до 3 пробелов отступа);
/// инлайны: `код`, **жирный**, *курсив*/_курсив_, ~~зачёркивание~~,
/// reference-ссылки [текст][ref] / [текст][] / [ref] (определения [ref]: url "title"), [текст](url).
///
/// Не покрыто (осознанно): сноски, HTML, определения ссылок внутри вложенных блоков (цитат/пунктов
/// списка), инлайновые reference-картинки; другие пограничные случаи CommonMark оставлены за рамками
/// лёгкого парсера.
/// </summary>
public static class MarkdownParser
{
    private const int MaxNestingDepth = 32;

    // Блочное определение ссылки: [label]: url "title" (до 3 пробелов отступа; destination и title
    // разбираются отдельно — см. TryParseDestinationAndTitle). Определение — блочный уровень:
    // распознаётся только на отдельной строке в начале блока, не внутри абзаца.
    private static readonly Regex ReferenceDefRegex =
        new(@"^\s{0,3}\[(?<label>[^\]]*)\]\s*:\s*(?<rest>.*)$", RegexOptions.Compiled);

    /// <summary>Разрешённая ссылка-определение: destination (url) и необязательный title.</summary>
    private sealed record ReferenceDefinition(string Url, string? Title);

    private static readonly Regex HeadingRegex =
        new(@"^\s{0,3}(#{1,6})(?:[ \t]+(.*))?$", RegexOptions.Compiled);

    private static readonly Regex FenceOpenRegex =
        new(@"^\s{0,3}(?<fence>`{3,}|~{3,})(?<info>.*)$", RegexOptions.Compiled);

    private static readonly Regex ThematicRegex =
        new(@"^\s{0,3}(?<c>[-*_])(?:[ \t]*\k<c>){2,}[ \t]*$", RegexOptions.Compiled);

    // Подчёркивание setext-заголовка: === (h1) или --- (h2), до 3 пробелов отступа.
    private static readonly Regex SetextUnderlineRegex =
        new(@"^\s{0,3}(=+|-+)\s*$", RegexOptions.Compiled);

    // Ячейка строки-разделителя GFM-таблицы: необязательные : по краям и от одного дефиса.
    private static readonly Regex DelimiterCellRegex =
        new(@"^:?-+:?$", RegexOptions.Compiled);

    // Блочная картинка: строка целиком ![alt](url "title"), до 3 пробелов отступа.
    private static readonly Regex ImageLineRegex =
        new(@"^\s{0,3}!\[(?<alt>[^\]]*)\]\((?<url>[^)\s]*)(?:\s+""(?<title>[^""]*)"")?\)\s*$", RegexOptions.Compiled);

    private static readonly Regex BulletRegex =
        new(@"^(?<indent> *)(?<marker>[-*+])(?<space>[ \t]+|$)(?<content>.*)$", RegexOptions.Compiled);

    private static readonly Regex OrderedRegex =
        new(@"^(?<indent> *)(?<number>\d{1,9})(?<delim>[.)])(?<space>[ \t]+|$)(?<content>.*)$", RegexOptions.Compiled);

    // Маркер task list (GFM) в начале первой строки пункта: [ ] / [x] (регистр не важен).
    private static readonly Regex TaskMarkerRegex =
        new(@"^\s*\[(?<mark>[ xX])\](?=\s|$)", RegexOptions.Compiled);

    /// <summary>Разбирает текст Markdown в документ (блоки верхнего уровня).</summary>
    public static MarkdownDocument Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var lines = SplitLines(text);
        // Определения ссылок — блочный уровень; в CommonMark они допустимы до и после ссылки,
        // поэтому два прохода по одним и тем же строкам: первый собирает определения (и заодно
        // формирует структуру блоков, потребляя строки-определения), второй — полный разбор уже
        // с доступным словарём определений для резолва инлайновых reference-ссылок.
        var references = new Dictionary<string, ReferenceDefinition>(StringComparer.Ordinal);
        ParseBlocks(lines, 0, lines.Count, 0, references); // сбор определений (результат отбрасывается)
        var blocks = ParseBlocks(lines, 0, lines.Count, 0, references);
        return blocks.Count == 0 ? MarkdownDocument.Empty : new MarkdownDocument(blocks);
    }

    /// <summary>CRLF/CR/LF — все варианты строк эквивалентны; табы — 4 пробела.</summary>
    private static List<string> SplitLines(string text)
    {
        var normalized = text.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\t", "    ");
        var lines = new List<string>(normalized.Split('\n'));
        return lines;
    }

    private static List<MarkdownBlock> ParseBlocks(
        List<string> lines, int start, int end, int depth, Dictionary<string, ReferenceDefinition> references)
    {
        if (depth > MaxNestingDepth)
            throw new InvalidOperationException($"Вложенность Markdown больше {MaxNestingDepth} — вероятнее всего, ошибочный вход.");

        var blocks = new List<MarkdownBlock>();
        var i = start;
        while (i < end)
        {
            var line = lines[i];

            if (line.Trim().Length == 0)
            {
                i++;
                continue;
            }

            // Определение ссылки: [label]: url "title". Блочный уровень, отдельная строка —
            // определение внутри абзаца не распознаётся. Потребляется (в словарь), не рендерится.
            if (TryParseReferenceDefinition(line, out var refLabel, out var refUrl, out var refTitle))
            {
                references[refLabel] = new ReferenceDefinition(refUrl, refTitle);
                i++;
                continue;
            }

            // Fenced-код: ограда открывается и закрывается одним символом (` или ~),
            // закрывающая — не короче открывающей и без содержимого.
            var fenceOpen = FenceOpenRegex.Match(line);
            if (fenceOpen.Success)
            {
                var consumed = ConsumeFencedCode(lines, i, end, fenceOpen, out var codeBlock);
                blocks.Add(codeBlock);
                i = consumed;
                continue;
            }

            if (ThematicRegex.IsMatch(line))
            {
                blocks.Add(new ThematicBreakBlock());
                i++;
                continue;
            }

            var heading = HeadingRegex.Match(line);
            if (heading.Success)
            {
                blocks.Add(ParseHeading(heading, references));
                i++;
                continue;
            }

            // GFM-таблица: строка заголовка с | и строка-разделитель под ней.
            if (TryParseTable(lines, i, end, out var table, out var tableEnd, references))
            {
                blocks.Add(table);
                i = tableEnd;
                continue;
            }

            // Цитата: строка с > (до 3 пробелов отступа); внутренности рекурсивно.
            if (IsQuoteStart(lines, i))
            {
                i = ParseQuote(lines, i, end, depth, blocks, references);
                continue;
            }

            // Блочная картинка: строка целиком ![alt](url "title").
            // Внутри абзаца картинка остаётся текстом (в CommonMark она инлайновая).
            if (ImageLineRegex.IsMatch(line))
            {
                blocks.Add(ParseImageLine(line));
                i++;
                continue;
            }

            if (TryGetListMarker(line) is { })
            {
                var consumed = ParseList(lines, i, end, depth, blocks, references);
                i = consumed;
                continue;
            }

            // Код с отступом: строка с отступом ≥4 пробела. Маркеры списков с отступом >3
            // списком не считаются, а абзац вбирает строки с отступом — сюда попадаем
            // только на границе блока (после пустой строки или другого блока).
            if (CountLeadingSpaces(line) >= 4)
            {
                blocks.Add(ConsumeIndentedCode(lines, i, end, out var indentedEnd));
                i = indentedEnd;
                continue;
            }

            // Абзац: собираем строки до пустой строки или до строки, начинающей новый блок.
            var paraStart = i;
            i++;
            var setextLevel = 0;
            while (i < end)
            {
                var next = lines[i];

                // Setext-подчёркивание под непустым абзацем → заголовок (=== h1, --- h2).
                // --- при открытом абзаце — setext h2, а не тематический разделитель.
                if (TryGetSetextLevel(next) is int lvl)
                {
                    setextLevel = lvl;
                    i++; // съесть строку-подчёркивание
                    break;
                }

                if (next.Trim().Length == 0 ||
                    FenceOpenRegex.IsMatch(next) ||
                    ThematicRegex.IsMatch(next) ||
                    HeadingRegex.IsMatch(next) ||
                    IsTableStart(lines, i) ||
                    IsQuoteStart(lines, i) ||
                    TryGetListMarker(next) is not null)
                    break;
                i++;
            }

            if (setextLevel > 0)
            {
                // Подчёркивание уже съедено: строки заголовка — paraStart..i-2.
                blocks.Add(new HeadingBlock(setextLevel, ParseInlines(JoinParagraph(lines, paraStart, i - 1), 0, references)));
                continue;
            }

            var paragraphInlines = ParseParagraphInlines(lines, paraStart, i, references);
            if (paragraphInlines.Count > 0)
                blocks.Add(new ParagraphBlock(paragraphInlines));
        }

        return blocks;
    }

    /// <summary>Разбирает строку блочной картинки (вызывается только при совпадении ImageLineRegex).</summary>
    private static ImageBlock ParseImageLine(string line)
    {
        var match = ImageLineRegex.Match(line);
        return new ImageBlock(
            match.Groups["url"].Value,
            match.Groups["alt"].Value,
            match.Groups["title"].Success ? match.Groups["title"].Value : null);
    }

    /// <summary>
    /// Разбирает строку блочного определения [label]: destination "title"; destination — в угих скобках
    /// либо как первое слово без пробелов (см. TryParseDestinationAndTitle).
    /// Определение — блочный уровень и отдельная строка: вызывается только в начале блока,
    /// поэтому определение внутри абзаца не распознаётся. Возвращает нормализованную метку.
    /// </summary>
    private static bool TryParseReferenceDefinition(
        string line, out string label, out string url, out string? title)
    {
        label = string.Empty;
        url = string.Empty;
        title = null;

        var match = ReferenceDefRegex.Match(line);
        if (!match.Success)
            return false;

        label = NormalizeReferenceLabel(match.Groups["label"].Value);
        if (label.Length == 0)
            return false; // пустая метка — не определение

        return TryParseDestinationAndTitle(match.Groups["rest"].Value, out url, out title);
    }

    /// <summary>
    /// Разбирает destination и необязательный title после «label»:
    /// destination — в угих скобках либо как первое слово без пробелов;
    /// title — в «...», '...' или (...) после пробела. Пустой destination — ошибка.
    /// </summary>
    private static bool TryParseDestinationAndTitle(string rest, out string url, out string? title)
    {
        url = string.Empty;
        title = null;

        var i = 0;
        while (i < rest.Length && char.IsWhiteSpace(rest[i]))
            i++;
        if (i >= rest.Length)
            return false; // нет destination

        string destination;
        if (rest[i] == '<')
        {
            var close = rest.IndexOf('>', i + 1);
            if (close < 0)
                return false;
            destination = rest[(i + 1)..close];
            i = close + 1;
        }
        else
        {
            var end = i;
            while (end < rest.Length && !char.IsWhiteSpace(rest[end]))
                end++;
            destination = rest[i..end];
            i = end;
        }

        if (destination.Length == 0)
            return false;
        url = destination;

        // Необязательный title: пробел, затем «...», '...' или (...).
        while (i < rest.Length && char.IsWhiteSpace(rest[i]))
            i++;
        if (i >= rest.Length)
            return true; // title отсутствует — корректно

        var closer = rest[i] switch
        {
            '"' => '"',
            '\'' => '\'',
            '(' => ')',
            _ => '\0',
        };
        if (closer == '\0')
            return false; // title не в разрешённых кавычках

        for (var k = i + 1; k < rest.Length; k++)
        {
            if (rest[k] == '\\' && k + 1 < rest.Length)
            {
                k++; // пропускаем экранированный символ
                continue;
            }

            if (rest[k] == closer)
            {
                title = rest[(i + 1)..k];
                return true;
            }
        }

        return false; // незакрытый заглавный текст
    }

    /// <summary>Нормализует метку ссылки по CommonMark: lowerInvariant + сжатие внутренних пробелов в один.</summary>
    private static string NormalizeReferenceLabel(string label)
        => Regex.Replace(label.Trim().ToLowerInvariant(), @"\s+", string.Empty);

    /// <summary>Строка цитаты: до 3 пробелов отступа, затем &gt;. Ленивые продолжения строк не поддерживаются.</summary>
    private static bool IsQuoteStart(List<string> lines, int i)
        => i < lines.Count && StripQuoteMarker(lines[i]) is not null;

    /// <summary>Снимает маркер цитаты («>» плюс один необязательный пробел); null — строка не цитата.</summary>
    private static string? StripQuoteMarker(string line)
    {
        var idx = 0;
        var spaces = 0;
        while (idx < line.Length && line[idx] == ' ' && spaces < 3)
        {
            idx++;
            spaces++;
        }

        if (idx >= line.Length || line[idx] != '>')
            return null;

        idx++;
        if (idx < line.Length && line[idx] == ' ')
            idx++;

        return line[idx..];
    }

    /// <summary>Цитата: собирает строки до первой не-цитатной и рекурсивно разбирает внутренности.</summary>
    private static int ParseQuote(
        List<string> lines, int start, int end, int depth, List<MarkdownBlock> blocks,
        Dictionary<string, ReferenceDefinition> references)
    {
        var innerLines = new List<string>();
        var i = start;
        while (i < end)
        {
            var stripped = StripQuoteMarker(lines[i]);
            if (stripped is null)
                break;

            innerLines.Add(stripped);
            i++;
        }

        blocks.Add(new QuoteBlock(ParseBlocks(innerLines, 0, innerLines.Count, depth + 1, references)));
        return i;
    }

    /// <summary>
    /// Таблица начинается со строки, содержащей |, под которой идёт строка-разделитель.
    /// Требуется | в заголовке, иначе «текст + ---» ложно стало бы таблицей.
    /// </summary>
    private static bool IsTableStart(List<string> lines, int i)
        => i + 1 < lines.Count && lines[i].Contains('|') && TryParseDelimiterRow(lines[i + 1], out _);

    private static bool TryParseTable(
        List<string> lines, int i, int end, out TableBlock table, out int consumed,
        Dictionary<string, ReferenceDefinition> references)
    {
        table = null!;
        consumed = i;
        if (!IsTableStart(lines, i))
            return false;

        if (!TryParseDelimiterRow(lines[i + 1], out var alignments))
            return false;

        var columns = alignments.Select(a => new TableColumn(a)).ToList();
        var header = new TableRow(NormalizeCells(SplitTableRow(lines[i]), columns.Count, references));

        // Строки тела: любая непустая строка до пустой строки или строки, начинающей новый блок.
        var rows = new List<TableRow>();
        var j = i + 2;
        while (j < end)
        {
            var line = lines[j];
            if (line.Trim().Length == 0 ||
                FenceOpenRegex.IsMatch(line) ||
                ThematicRegex.IsMatch(line) ||
                HeadingRegex.IsMatch(line) ||
                TryGetListMarker(line) is not null)
                break;

            rows.Add(new TableRow(NormalizeCells(SplitTableRow(line), columns.Count, references)));
            j++;
        }

        table = new TableBlock(columns, header, rows);
        consumed = j;
        return true;
    }

    /// <summary>
    /// Строка-разделитель: ячейки вида :?—+:? через |; внешние | по краям необязательны.
    /// Пустых ячеек и ячеек вне шаблона быть не может — иначе это не таблица.
    /// </summary>
    private static bool TryParseDelimiterRow(string line, out List<TableAlignment> alignments)
    {
        alignments = [];
        var trimmed = line.Trim();
        if (trimmed.Length == 0 || !trimmed.Contains('-'))
            return false;

        if (trimmed.StartsWith('|'))
            trimmed = trimmed[1..];
        if (trimmed.EndsWith('|'))
            trimmed = trimmed[..^1];

        var result = new List<TableAlignment>();
        foreach (var raw in trimmed.Split('|'))
        {
            var cell = raw.Trim();
            if (cell.Length == 0 || !DelimiterCellRegex.IsMatch(cell))
                return false;

            var left = cell.StartsWith(':');
            var right = cell.EndsWith(':');
            result.Add((left, right) switch
            {
                (true, true) => TableAlignment.Center,
                (true, false) => TableAlignment.Left,
                (false, true) => TableAlignment.Right,
                _ => TableAlignment.None,
            });
        }

        if (result.Count == 0)
            return false;

        alignments = result;
        return true;
    }

    /// <summary>
    /// Разбивает строку таблицы на ячейки по неэкранированным |; \| даёт литеральный |.
    /// Внешние | по краям необязательны.
    /// </summary>
    private static List<string> SplitTableRow(string line)
    {
        var cells = new List<string>();
        var sb = new StringBuilder();
        var trimmed = line.Trim();
        if (trimmed.StartsWith('|'))
            trimmed = trimmed[1..];
        if (trimmed.EndsWith('|'))
            trimmed = trimmed[..^1];

        for (var k = 0; k < trimmed.Length; k++)
        {
            var ch = trimmed[k];
            if (ch == '\\' && k + 1 < trimmed.Length && trimmed[k + 1] == '|')
            {
                sb.Append('|');
                k++;
            }
            else if (ch == '|')
            {
                cells.Add(sb.ToString().Trim());
                sb.Clear();
            }
            else
            {
                sb.Append(ch);
            }
        }

        cells.Add(sb.ToString().Trim());
        return cells;
    }

    /// <summary>Приводит ячейки строки к числу колонок: недостающие — пустые, лишние — отбрасываются.</summary>
    private static List<IReadOnlyList<MarkdownInline>> NormalizeCells(
        List<string> cells, int columnCount, Dictionary<string, ReferenceDefinition> references)
    {
        var result = new List<IReadOnlyList<MarkdownInline>>(columnCount);
        for (var c = 0; c < columnCount; c++)
            result.Add(ParseInlines(c < cells.Count ? cells[c] : string.Empty, 0, references));
        return result;
    }

    private static HeadingBlock ParseHeading(Match match, Dictionary<string, ReferenceDefinition> references)
    {
        var level = match.Groups[1].Value.Length;
        var content = match.Groups[2].Success ? match.Groups[2].Value : string.Empty;

        // Закрытая последовательность решёток: «## Заголовок ##» → содержимое без «##».
        content = Regex.Replace(content.TrimEnd(), @"\s+#+$", string.Empty);

        return new HeadingBlock(level, ParseInlines(content.Trim(), 0, references));
    }

    /// <summary>Setext-подчёркивание: === → уровень 1, --- → уровень 2; null, если не подчёркивание.</summary>
    private static int? TryGetSetextLevel(string line)
    {
        var match = SetextUnderlineRegex.Match(line);
        if (!match.Success)
            return null;

        return match.Groups[1].Value[0] == '=' ? 1 : 2;
    }

    /// <summary>
    /// Код с отступом 4 пробела: подряд идущие строки с отступом ≥4 (пустые между — часть кода,
    /// только если за ними следует ещё одна строка с отступом). Отступ снимается по 4 пробелам.
    /// </summary>
    private static CodeBlock ConsumeIndentedCode(List<string> lines, int start, int end, out int next)
    {
        var contentLines = new List<string>();
        var i = start;
        while (i < end)
        {
            var line = lines[i];
            if (line.Trim().Length == 0)
            {
                // Пустая строка: часть кода, только если за ней следует строка с отступом ≥4.
                var nextNonBlank = NextNonBlank(lines, i, end);
                if (nextNonBlank < 0 || CountLeadingSpaces(lines[nextNonBlank]) < 4)
                    break;
                contentLines.Add(string.Empty);
                i++;
                continue;
            }

            if (CountLeadingSpaces(line) < 4)
                break;

            contentLines.Add(StripLeadingSpaces(line, 4));
            i++;
        }

        next = i;
        return new CodeBlock(null, string.Join("\n", contentLines));
    }

    /// <summary>Возвращает индекс строки сразу после fenced-блока.</summary>
    private static int ConsumeFencedCode(
        List<string> lines, int start, int end, Match fenceOpen, out CodeBlock codeBlock)
    {
        var fenceChar = fenceOpen.Groups["fence"].Value[0];
        var openLength = fenceOpen.Groups["fence"].Value.Length;
        var indent = CountLeadingSpaces(lines[start]);

        var info = fenceOpen.Groups["info"].Value.Trim();
        string? language = null;
        if (info.Length > 0)
        {
            var spaceIndex = info.IndexOfAny([' ', '\t']);
            language = spaceIndex < 0 ? info : info[..spaceIndex];
        }

        var contentLines = new List<string>();
        var i = start + 1;
        var closed = false;
        while (i < end)
        {
            var line = lines[i];
            if (IsFenceClose(line, fenceChar, openLength))
            {
                closed = true;
                i++;
                break;
            }

            contentLines.Add(StripLeadingSpaces(line, indent));
            i++;
        }

        // Незакрытая ограда: код тянется до конца текста (решение CommonMark).
        codeBlock = new CodeBlock(language, string.Join("\n", contentLines));
        return closed ? i : end;
    }

    private static bool IsFenceClose(string line, char fenceChar, int openLength)
    {
        var indent = CountLeadingSpaces(line);
        if (indent > 3)
            return false;

        var trimmed = line.TrimStart();
        var runLength = 0;
        while (runLength < trimmed.Length && trimmed[runLength] == fenceChar)
            runLength++;

        return runLength >= openLength && runLength >= 3 && trimmed[runLength..].Trim().Length == 0;
    }

    private static (bool IsOrdered, int Indent, int Number, int ContentIndent, string FirstLine)? TryGetListMarker(string line)
    {
        var bullet = BulletRegex.Match(line);
        if (bullet.Success)
        {
            var indent = bullet.Groups["indent"].Value.Length;
            if (indent > 3)
                return null;
            var markerLen = bullet.Groups["marker"].Value.Length;
            var spaceLen = bullet.Groups["space"].Value.Length;
            var contentIndent = indent + markerLen + Math.Max(spaceLen, 1);
            return (false, indent, 1, contentIndent, bullet.Groups["content"].Value);
        }

        var ordered = OrderedRegex.Match(line);
        if (ordered.Success)
        {
            var indent = ordered.Groups["indent"].Value.Length;
            if (indent > 3)
                return null;
            var number = int.Parse(ordered.Groups["number"].Value);
            var markerLen = ordered.Groups["number"].Value.Length + ordered.Groups["delim"].Value.Length;
            var spaceLen = ordered.Groups["space"].Value.Length;
            var contentIndent = indent + markerLen + Math.Max(spaceLen, 1);
            return (true, indent, number, contentIndent, ordered.Groups["content"].Value);
        }

        return null;
    }

    /// <summary>
    /// Разбирает список, начиная с <paramref name="start"/>, и добавляет ListBlock в <paramref name="blocks"/>.
    /// Возвращает индекс строки после списка. Пункты одного типа и уровня (indent ≤ 3) —
    /// «братья»; смена типа завершает список (следующий разберёт основной цикл как новый список).
    /// </summary>
    private static int ParseList(
        List<string> lines, int start, int end, int depth, List<MarkdownBlock> blocks,
        Dictionary<string, ReferenceDefinition> references)
    {
        var firstMarker = TryGetListMarker(lines[start])!.Value;
        var items = new List<MarkdownListItem>();

        var i = start;
        List<string>? currentItemLines = null;

        while (i < end)
        {
            var line = lines[i];

            if (line.Trim().Length == 0)
            {
                // Пустая строка: список продолжается, только если за ней следует
                // продолжение пункта или новый пункт; иначе список закончен.
                var next = NextNonBlank(lines, i, end);
                if (next < 0)
                    break;
                var nextLine = lines[next];
                var nextIndent = CountLeadingSpaces(nextLine);
                var isContinuation = nextIndent >= firstMarker.ContentIndent;
                var isSibling = !isContinuation &&
                    nextIndent <= 3 &&
                    TryGetListMarker(nextLine) is { } sib &&
                    sib.IsOrdered == firstMarker.IsOrdered;
                if (!isContinuation && !isSibling)
                    break;

                // Пустая строка перед продолжением — граница абзацев внутри пункта;
                // кладём пустую строку в содержимое, чтобы рекурсия увидела разрыв.
                if (isContinuation)
                    (currentItemLines ??= []).Add(string.Empty);

                i = next;
                continue;
            }

            var lineIndent = CountLeadingSpaces(line);

            if (lineIndent >= firstMarker.ContentIndent)
            {
                // Продолжение текущего пункта (включая вложенные списки с большим отступом):
                // срезаем отступ пункта и копим строки для рекурсивного разбора.
                currentItemLines ??= [];
                currentItemLines.Add(StripLeadingSpaces(line, firstMarker.ContentIndent));
                i++;
                continue;
            }

            // Пункт на уровне списка: закрываем предыдущий (если копилось продолжение)
            // и начинаем новый; строка маркера хранится как первая строка содержимого пункта.
            var marker = TryGetListMarker(line);
            if (marker is { } m && m.IsOrdered == firstMarker.IsOrdered && m.Indent <= 3)
            {
                if (currentItemLines is not null)
                    items.Add(BuildListItem(currentItemLines, depth, references));

                currentItemLines = [m.FirstLine];
                i++;
                continue;
            }

            // Любая другая строка с меньшим отступом — список закончен.
            break;
        }

        if (currentItemLines is not null)
            items.Add(BuildListItem(currentItemLines, depth, references));

        if (items.Count > 0)
            blocks.Add(new ListBlock(firstMarker.IsOrdered, firstMarker.Number, items));

        return i;
    }

    private static MarkdownListItem BuildListItem(List<string> itemLines, int depth, Dictionary<string, ReferenceDefinition> references)
    {
        // Первая строка пункта уже лежит в currentItemLines без маркера списка;
        // task list: [ ] / [x] в начале первой строки — маркер состояния, срезается из текста.
        var isChecked = TryGetTaskState(itemLines, out var contentLines);
        var inner = ParseBlocks(contentLines, 0, contentLines.Count, depth + 1, references);
        return new MarkdownListItem(inner, isChecked);
    }

    /// <summary>
    /// Маркер task list (GFM) в начале первой строки пункта: [ ] — не отмечен, [x]/[X] — отмечен.
    /// Возвращает состояние и копию строк срезанным маркером из первой строки;
    /// если маркера нет — null и исходные строки.
    /// </summary>
    private static bool? TryGetTaskState(List<string> itemLines, out List<string> contentLines)
    {
        contentLines = itemLines;
        if (itemLines.Count == 0)
            return null;

        var match = TaskMarkerRegex.Match(itemLines[0]);
        if (!match.Success)
            return null;

        var isChecked = match.Groups["mark"].Value.ToLowerInvariant() == "x";
        contentLines = new List<string>(itemLines.Count) { itemLines[0][match.Length..] };
        for (var k = 1; k < itemLines.Count; k++)
            contentLines.Add(itemLines[k]);

        return isChecked;
    }

    private static int NextNonBlank(List<string> lines, int from, int end)
    {
        for (var i = from; i < end; i++)
            if (lines[i].Trim().Length > 0)
                return i;
        return -1;
    }

    /// <summary>Склеивает строки абзаца:trim каждой строки, склейка одним пробелом (soft wrap).</summary>
    /// <summary>
    /// Абзац построчно: жёсткий перенос (2+ пробела или нечётное число слэшей на конце строки)
    /// → HardBreakInline, мягкий перенос → пробел между строками. Соседние TextRun сливаются,
    /// поэтому абзац только с мягкими переносами остаётся одним TextRun (как раньше).
    /// </summary>
    private static IReadOnlyList<MarkdownInline> ParseParagraphInlines(
        List<string> lines, int start, int end, Dictionary<string, ReferenceDefinition> references)
    {
        var result = new List<MarkdownInline>();
        var prevHardBreak = false;
        for (var li = start; li < end; li++)
        {
            var raw = lines[li];
            var isLast = li == end - 1;
            var hardBreak = !isLast && IsHardBreakEnd(raw);

            // Мягкий перенос: пробел между строками, но не после жёсткого и не перед первой.
            if (result.Count > 0 && !prevHardBreak)
                result.Add(new TextRun(" "));

            result.AddRange(ParseInlines(hardBreak ? TrimHardBreakEnd(raw) : raw.Trim(), 0, references));

            if (hardBreak)
                result.Add(new HardBreakInline());

            prevHardBreak = hardBreak;
        }

        return MergeTextRuns(result);
    }

    /// <summary>Жёсткий перенос в конце строки: 2+ пробельных символа или нечётное число слэшей.</summary>
    private static bool IsHardBreakEnd(string line)
    {
        if (line.Length == 0)
            return false;

        var trimmedEnd = line.TrimEnd();
        if (line.Length - trimmedEnd.Length >= 2)
            return true;

        var backslashes = 0;
        for (var k = trimmedEnd.Length - 1; k >= 0 && trimmedEnd[k] == '\\'; k--)
            backslashes++;

        return backslashes > 0 && backslashes % 2 == 1;
    }

    /// <summary>Срезает маркер жёсткого переноса с конца строки (пробелы или последний слэш) и тримит.</summary>
    private static string TrimHardBreakEnd(string line)
    {
        var trimmed = line.TrimEnd();
        if (trimmed.Length > 0 && trimmed[^1] == '\\')
            trimmed = trimmed[..^1];

        return trimmed.TrimEnd();
    }

    private static string JoinParagraph(List<string> lines, int start, int end)
    {
        var sb = new StringBuilder();
        for (var i = start; i < end; i++)
        {
            var line = lines[i].Trim();
            if (line.Length == 0)
                continue;
            if (sb.Length > 0)
                sb.Append(' ');
            sb.Append(line);
        }

        return sb.ToString();
    }

    private static int CountLeadingSpaces(string line)
    {
        var count = 0;
        while (count < line.Length && line[count] == ' ')
            count++;
        return count;
    }

    private static string StripLeadingSpaces(string line, int count)
    {
        var i = 0;
        while (i < line.Length && i < count && line[i] == ' ')
            i++;
        return line[i..];
    }

    /// <summary>
    /// Инлайн-разбор: код (\`…\`) приоритетнее форматирования (внутри не форматируется),
    /// \*\*жирный\*\__/__жирный__, \*курсив\*_/\_курсив\_, \[текст](url), \~\~зачёркнутый\~\~.
    /// Приближённые flanking-правила: \_ внутри слова (snake_case) — не акцент;
    /// закрывающий разделитель не должен примыкать к пробелу слева.
    /// Backslash-эскейп: \* \_ \` \[ и прочая ASCII-пунктуация после \ — литерал.
    /// </summary>
    private static IReadOnlyList<MarkdownInline> ParseInlines(string text, int depth, Dictionary<string, ReferenceDefinition> references)
    {
        if (text.Length == 0)
            return [];

        // Ограничение глубины инлайн-разбора: при превышении MaxNestingDepth разделители
        // трактуются как литеральный текст (graceful degradation, в отличие от блоков, где
        // бросается исключение). Это не даёт патологическому вложению * / ~~ / [...] вызвать
        // переполнение стека. Публичный Parse() лимит не меняет — он работает с блоками.
        if (depth > MaxNestingDepth)
            return [new TextRun(text)];

        var inlines = new List<MarkdownInline>();
        var buffer = new StringBuilder();
        var i = 0;

        while (i < text.Length)
        {
            var c = text[i];

            // Backslash-эскейп: \* \_ \` \[ и т.д. перед ASCII-пунктуацией — литерал.
            if (c == '\\' && i + 1 < text.Length && IsAsciiPunctuation(text[i + 1]))
            {
                buffer.Append(text[i + 1]);
                i += 2;
                continue;
            }

            if (c == '`')
            {
                var run = CountRepeat(text, i, '`');
                var close = FindClosingRun(text, i + run, '`', run);
                if (close >= 0)
                {
                    FlushText(inlines, buffer);
                    inlines.Add(new CodeRun(TrimCodeSpan(text[(i + run)..close])));
                    i = close + run;
                    continue;
                }

                buffer.Append(c);
                i++;
                continue;
            }

            if (c == '<' && TryParseAutolink(text, i, out var autolink, out var afterAutolink))
            {
                FlushText(inlines, buffer);
                inlines.Add(autolink);
                i = afterAutolink;
                continue;
            }

            // Инлайновая картинка: ![alt](url "title"). Маркер «!» только вместе с «[»; при
            // неудаче «!» остаётся литералом. Приоритет над ссылкой — «!» не участвует в ссылках.
            if (c == '!' && i + 1 < text.Length && text[i + 1] == '[' && TryParseImageInline(text, i, out var image, out var afterImage))
            {
                FlushText(inlines, buffer);
                inlines.Add(image);
                i = afterImage;
                continue;
            }

            // Ссылка: сначала инлайновая [текст](url) (имеет приоритет над shortcut-референсом),
            // затем reference-ссылки [текст][ref] / [текст][] / [ref] через словарь определений.
            if (c == '[' && TryParseLink(text, i, out var link, out var afterLink, depth, references))
            {
                FlushText(inlines, buffer);
                inlines.Add(link);
                i = afterLink;
                continue;
            }

            if (c == '[' && TryParseReferenceLink(text, i, out var refLink, out var afterRefLink, depth, references))
            {
                FlushText(inlines, buffer);
                inlines.Add(refLink);
                i = afterRefLink;
                continue;
            }

            if (c == '~' && TryParseStrikethrough(text, i, out var strike, out var afterStrike, depth, references))
            {
                FlushText(inlines, buffer);
                inlines.Add(strike);
                i = afterStrike;
                continue;
            }

            if ((c == '*' || c == '_') && TryParseEmphasis(text, i, out var emphasis, out var afterEmphasis, depth, references))
            {
                FlushText(inlines, buffer);
                inlines.Add(emphasis);
                i = afterEmphasis;
                continue;
            }

            buffer.Append(c);
            i++;
        }

        FlushText(inlines, buffer);
        return MergeTextRuns(inlines);
    }

    /// <summary>ASCII-пунктуация по CommonMark: экранируется обратным слэшем.</summary>
    private static bool IsAsciiPunctuation(char c)
        => c is >= '!' and <= '/' or >= ':' and <= '@' or >= '[' and <= '`' or >= '{' and <= '~';

    /// <summary>~~текст~~ (GFM): ровно две тильды, содержимое разбирается рекурсивно.</summary>
    private static bool TryParseStrikethrough(string text, int start, out MarkdownInline result, out int after, int depth, Dictionary<string, ReferenceDefinition> references)
    {
        result = null!;
        after = start;

        // Ровно две тильды и не середина более длинной последовательности (~~~… — не зачёркивание).
        if (CountRepeat(text, start, '~') != 2)
            return false;

        if (start > 0 && text[start - 1] == '~')
            return false;

        var bodyStart = start + 2;
        if (bodyStart >= text.Length || text[bodyStart] == ' ')
            return false;

        var close = text.IndexOf("~~", bodyStart, StringComparison.Ordinal);
        if (close < 0)
            return false;

        var inlines = ParseInlines(text[bodyStart..close], depth + 1, references);
        if (inlines.Count == 0)
            return false; // пустое содержимое — оставляем литералы

        result = new StrikethroughRun(inlines);
        after = close + 2;
        return true;
    }

    private static bool TryParseEmphasis(string text, int start, out MarkdownInline result, out int after, int depth, Dictionary<string, ReferenceDefinition> references)
    {
        result = null!;
        after = start;

        var openChar = text[start];
        var openRun = CountRepeat(text, start, openChar);
        if (openRun > 3)
            return false;

        var bodyStart = start + openRun;
        if (bodyStart >= text.Length || text[bodyStart] == ' ')
            return false;

        // \_ внутри слова (snake_case) — не акцент.
        if (openChar == '_' && start > 0 && char.IsLetterOrDigit(text[start - 1]))
            return false;

        var close = FindClosingDelimiter(text, bodyStart, openChar, openRun);
        if (close < 0)
            return false;

        var inlines = ParseInlines(text[bodyStart..close], depth + 1, references);
        if (inlines.Count == 0)
            return false; // пустое содержимое — оставляем литералы

        if (openRun == 3)
        {
            result = new StrongRun([new EmphasisRun(inlines)]);
            after = close + openRun;
            return true;
        }

        if (openRun == 2)
        {
            result = new StrongRun(inlines);
            after = close + openRun;
            return true;
        }

        result = new EmphasisRun(inlines);
        after = close + 1;
        return true;
    }

    /// <summary>\[текст](url "title") — title в двойных или одинарных кавычках; без вложенных скобок; текст разбирается рекурсивно.</summary>
    private static bool TryParseLink(string text, int start, out MarkdownInline result, out int after, int depth, Dictionary<string, ReferenceDefinition> references)
    {
        result = null!;
        after = start;

        var closeBracket = text.IndexOf(']', start + 1);
        if (closeBracket < 0 || closeBracket + 1 >= text.Length || text[closeBracket + 1] != '(')
            return false;

        var closeParen = text.IndexOf(')', closeBracket + 2);
        if (closeParen < 0)
            return false;

        var raw = text[(closeBracket + 2)..closeParen].Trim();
        var url = raw;
        string? title = null;
        foreach (var quote in new[] { '"', '\'' })
        {
            // "title" или 'title' в конце после пробела.
            var sep = raw.LastIndexOf(" " + quote);
            if (sep > 0 && raw.EndsWith(quote) && raw.Length > sep + 2)
            {
                url = raw[..sep].Trim();
                title = raw[(sep + 2)..^1];
                break;
            }
        }

        result = new LinkRun(url, ParseInlines(text[(start + 1)..closeBracket], depth + 1, references), title);
        after = closeParen + 1;
        return true;
    }

    /// <summary>
    /// [текст][ref] / [текст][] / [ref]: full, collapsed и shortcut reference-ссылки. Метка резолвит
    /// через словарь определений; unresolved-ссылка остаётся литералом. Инлайновая ссылка
    /// [текст](url) проверяется выше и имеет приоритет (в т.ч. над shortcut-референсом «[текст]»).
    /// </summary>
    private static bool TryParseReferenceLink(
        string text, int start, out MarkdownInline result, out int after, int depth, Dictionary<string, ReferenceDefinition> references)
    {
        result = null!;
        after = start;

        var closeBracket = text.IndexOf(']', start + 1);
        if (closeBracket < 0)
            return false;

        var labelText = text[(start + 1)..closeBracket];
        var body = ParseInlines(labelText, depth + 1, references);
        if (body.Count == 0)
            return false; // пустое текст-содержимое — оставляем литералы

        var nextPos = closeBracket + 1;

        // Full [текст][ref] или collapsed [текст][]: вторая группа скобок. Пустая внутренность —
        // collapsed (метка = текст ссылки), непустая — full (отдельная метка).
        if (nextPos < text.Length && text[nextPos] == '[')
        {
            var closeRef = text.IndexOf(']', nextPos + 1);
            if (closeRef < 0)
                return false;

            var refLabel = NormalizeReferenceLabel(text[(nextPos + 1)..closeRef]);
            if (refLabel.Length == 0)
                refLabel = NormalizeReferenceLabel(labelText); // Collapsed reference.

            if (!references.TryGetValue(refLabel, out var def))
                return false;

            result = new LinkRun(def.Url, body, def.Title);
            after = closeRef + 1;
            return true;
        }

        // Shortcut reference: [ref].
        if (!references.TryGetValue(NormalizeReferenceLabel(labelText), out var def2))
            return false;

        result = new LinkRun(def2.Url, body, def2.Title);
        after = closeBracket + 1;
        return true;
    }

    /// <summary>
    /// Инлайновая картинка (формат: ![alt](url "title")); без вложенных скобок; alt разбирается рекурсивно.
    /// Вызывается, когда текущий символ «!» за ним «[». При неудаче «!» остаётся литералом.
    /// </summary>
    private static bool TryParseImageInline(string text, int start, out MarkdownInline result, out int after)
    {
        result = null!;
        after = start;

        // start указывает на «!»; «[» — на start + 1.
        var closeBracket = text.IndexOf(']', start + 2);
        if (closeBracket < 0 || closeBracket + 1 >= text.Length || text[closeBracket + 1] != '(')
            return false;

        var closeParen = text.IndexOf(')', closeBracket + 2);
        if (closeParen < 0)
            return false;

        var raw = text[(closeBracket + 2)..closeParen].Trim();
        var url = raw;
        string? title = null;
        foreach (var quote in new[] { '"', '\'' })
        {
            var sep = raw.LastIndexOf(" " + quote);
            if (sep > 0 && raw.EndsWith(quote) && raw.Length > sep + 2)
            {
                url = raw[..sep].Trim();
                title = raw[(sep + 2)..^1];
                break;
            }
        }

        result = new ImageInline(url, text[(start + 2)..closeBracket], title);
        after = closeParen + 1;
        return true;
    }

    /// <summary>
    /// Автолинк CommonMark: &lt;scheme:...&gt; (валидная схема) или &lt;user@host&gt; (email → href mailto:).
    /// Пробелы и &lt;/&gt; внутри запрещены.
    /// </summary>
    private static bool TryParseAutolink(string text, int start, out MarkdownInline result, out int after)
    {
        result = null!;
        after = start;

        var close = text.IndexOf('>', start + 1);
        if (close < 0)
            return false;

        var content = text[(start + 1)..close];
        if (content.Length == 0)
            return false;

        foreach (var ch in content)
        {
            if (char.IsWhiteSpace(ch) || ch == '<' || ch == '>')
                return false;
        }

        var colon = content.IndexOf(':');
        if (colon > 0 && IsValidScheme(content[..colon]))
        {
            result = new LinkRun(content, [new TextRun(content)]);
            after = close + 1;
            return true;
        }

        var at = content.IndexOf('@');
        if (at > 0 && IsValidEmail(content))
        {
            result = new LinkRun("mailto:" + content, [new TextRun(content)]);
            after = close + 1;
            return true;
        }

        return false;
    }

    /// <summary>Схема автолинлка: буква, затем буквы/цифры/+/-/. — всего 2–32 символа.</summary>
    private static bool IsValidScheme(string scheme)
        => scheme.Length is >= 2 and <= 32
           && char.IsAsciiLetter(scheme[0])
           && scheme.All(c => char.IsAsciiLetterOrDigit(c) || c is '+' or '-' or '.');

    /// <summary>Email-автолинк: локальная часть без @ и домен хотя бы с одной точкой (не по краям).</summary>
    private static bool IsValidEmail(string email)
    {
        var at = email.IndexOf('@');
        var local = email[..at];
        var domain = email[(at + 1)..];
        return local.Length > 0
               && domain.Contains('.')
               && !domain.StartsWith('.')
               && !domain.EndsWith('.');
    }

    /// <summary>
    /// Ищет закрывающий разделитель (run длиной ≥ minRun), пропуская code span'ы.
    /// Требования: перед разделителем не-пробел; для \_ — после разделителя не-буква/не-цифра.
    /// </summary>
    private static int FindClosingDelimiter(string text, int start, char openChar, int minRun)
    {
        var i = start;
        while (i < text.Length)
        {
            if (text[i] == '`')
            {
                var run = CountRepeat(text, i, '`');
                var close = FindClosingRun(text, i + run, '`', run);
                i = close >= 0 ? close + run : i + run;
                continue;
            }

            if (text[i] == openChar)
            {
                var run = CountRepeat(text, i, openChar);
                if (run >= minRun && i > start && text[i - 1] != ' ' &&
                    !(openChar == '_' && i + run < text.Length && char.IsLetterOrDigit(text[i + run])))
                    return i;

                i += Math.Max(run, 1);
                continue;
            }

            i++;
        }

        return -1;
    }

    /// <summary>Ищет закрывающий run из ровно runLen символов c (для code span).</summary>
    private static int FindClosingRun(string text, int start, char c, int runLen)
    {
        var i = start;
        while (i < text.Length)
        {
            if (text[i] == c)
            {
                var run = CountRepeat(text, i, c);
                if (run == runLen)
                    return i;
                i += run;
                continue;
            }

            i++;
        }

        return -1;
    }

    private static int CountRepeat(string text, int start, char c)
    {
        var n = 0;
        while (start + n < text.Length && text[start + n] == c)
            n++;
        return n;
    }

    /// <summary>Code span: по CommonMark срезаются по пробелу с каждого края, если оба края — пробелы.</summary>
    private static string TrimCodeSpan(string content)
        => content.Length >= 2 && content[0] == ' ' && content[^1] == ' ' && content.Trim(' ').Length > 0
            ? content.Trim(' ')
            : content;

    private static void FlushText(List<MarkdownInline> inlines, StringBuilder buffer)
    {
        if (buffer.Length > 0)
        {
            inlines.Add(new TextRun(buffer.ToString()));
            buffer.Clear();
        }
    }

    private static IReadOnlyList<MarkdownInline> MergeTextRuns(List<MarkdownInline> inlines)
    {
        var merged = new List<MarkdownInline>(inlines.Count);
        foreach (var inline in inlines)
        {
            if (inline is TextRun text && merged.Count > 0 && merged[^1] is TextRun prev)
            {
                merged[^1] = new TextRun(prev.Text + text.Text);
                continue;
            }

            merged.Add(inline);
        }

        return merged;
    }
}
