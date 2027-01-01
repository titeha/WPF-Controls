# Задание X1: расширение парсера — reference-ссылки + инлайн-картинки

Репозиторий / cwd: `W:/Projects/Windows/Ti-Soft.Wpf-Controls`
Ветка: создать `feature/markdown-x1` от main (03c03fd): `git checkout -b feature/markdown-x1 main`
(если main занят другим worktree — не трогать чужой worktree, ветку создать от коммита main).
Контекст: `.agent/plans/markdown-parser-extension.md` (roadmap), `.agent/plans/markdown-ecosystem.md`
(критерий самодостаточности, конвенции, проверенные API-факты).

## Цель
Фаза X1 roadmap: закрыть две самые заметные дыры парсера — **reference-ссылки/определения** и
**инлайновые картинки**. Парсер ОБЩИЙ (shared-source): правки в `src/Markdown.Core` автоматически
покрывают Ti-Soft.Markdown (WPF) и Ti-Soft.Avalonia.Markdown. Рендереры обоих пакетов обновить.

## Шаг 0 — baseline
`dotnet build sln --no-incremental` → 0/0; `dotnet test sln` → **279 зелёных**
(Markdown.Core 119, Wpf.Markdown 20, DataGridEx 60, UpDown 22, MaskedEdit 13,
Avalonia.Markdown 24, Avalonia.DataGridEx 21). Не совпало — стоп и сообщи.

## Парсер (src/Markdown.Core/MarkdownParser.cs + MarkdownDocument.cs)
1. **Reference-определения** (блочный уровень, потребляются, не рендерятся):
   `[label]: url "title"` / `[label]: <url> 'title'` / без title; title в кавычках `"`, `'` или `(...)`.
   Метка: case-insensitive нормализация (регистр + схлопывание пробелов, по CommonMark).
   Допустимо до 3 пробелов отступа. Определение внутри абзаца не распознаётся (отдельная строка).
2. **Reference-ссылки** → существующий `LinkRun(url, inlines, title)`:
   - full `[text][label]`; collapsed `[text][]`; shortcut `[label]` (если определение существует).
   - Не разрешённая ссылка → литеральный текст (поведение CommonMark), НЕ ошибка.
   - Форматирование внутри текста ссылки сохраняется; эскейпы `\ [`/`\]` учитываются.
3. **Инлайн-картинки**: `![alt](url "title")` ВНУТРИ абзаца → НОВЫЙ record
   `ImageInline(string Url, string? AltText, string? Title) : MarkdownInline` (аддитивно!).
   Блочный `ImageBlock` не менять. Приоритет `!` перед `[` корректный (картинка vs ссылка).
4. Ограничения сохранить: stateless, глубина ≤ 32, табы → 4 пробела.
5. AST — ТОЛЬКО аддитивные изменения (новый record); существующие records/сигнатуры не менять
   (совместимость с опубликованными 0.1.0/0.2.0).
6. Комментарий «Не покрыто (осознанно)» в MarkdownParser.cs обновить (убрать reference-ссылки
   и инлайновые картинки; остаются сноски, HTML).

## Рендереры
- **WPF** (`src/Markdown.Core/Wpf/MarkdownRenderer.cs`): `ImageInline` → `InlineUIContainer` с
  `Image` (BitmapImage http(s) async; ImageFailed → замена на alt-Run); единый поток Inlines
  не разрывать. Reference-ссылки уже LinkRun → существующий Hyperlink-путь (проверить тестом).
- **Avalonia** (`src/Avalonia.Markdown/MarkdownRenderer.cs`): `ImageInline` в RunBlock-пути →
  `InlineUIContainer` с `Image` (async загрузка, fallback alt); в BuildInlineStack-пути → Image
  во фрагменте. Reference-ссылки → существующий HyperlinkButton-путь (проверить тестом).
- Ограничения v1 (стек фрагментов для абзацев со ссылками в Avalonia) не менять в этой фазе.

## Тесты (аддитивно; существующие НЕ менять)
- `tests/Markdown.Core.Tests`: reference-кейсы (full/collapsed/shortcut, регистронезависимость,
  unresolved → литерал, title-варианты, `<url>`, эскейпы, определение не внутри абзаца);
  инлайн-картинки (в абзаце, с title, рядом с форматированием, `![...]` vs `[...]`).
  Образцы — из CommonMark spec (адаптированные, с комментарием источника).
- `tests/Wpf.Markdown.Tests`: инлайн-картинка → InlineUIContainer/Image; reference → Hyperlink
  с NavigateUri; unresolved → литерал.
- `tests/Avalonia.Markdown.Tests`: инлайн-картинка → InlineUIContainer; reference → HyperlinkButton;
  структурные assert'ы (headless, window.Show + RunJobs).

## Документация (критерий самодостаточности)
- `src/Markdown.Core/README.md`: новые возможности + рабочие примеры (reference + инлайн-картинка).
- `src/Avalonia.Markdown/README.md`: обновить список покрытого/ограничений.
- Примеры copy-paste рабочие (без литеральных \n в XAML-атрибутах).

## Запрещено
- Ломать существующий API/тесты (119 parser + остальные); править другие пакеты
  (DataGridEx, MaskedEdit, UpDown, Avalonia.DataGridEx), LLMScanHelper.
- Веб-движки/новые runtime-зависимости. Пуши/теги/публикация (релиз — после приёмки).

## Обязательные проверки (фактические числа по проектам в отчёт)
1. `dotnet build sln --no-incremental` → 0/0.
2. `dotnet test sln` → 279 + новые, все зелёные.
3. `dotnet pack src/Markdown.Core -c Release` и `src/Avalonia.Markdown -c Release` → nuspec:
   README внутри, зависимости как были (Markdown: 3 TFM без внешних; Avalonia: только Avalonia 12.1.2).
4. git status: запрещённые файлы не тронуты.

## Коммит / отчёт
Точечный git add, русское сообщение (что добавлено, чем проверено), на feature/markdown-x1. НЕ пушить.
Отчёт: `.agent/report/markdown-x1-report.md` — файлы, проверки с числами, принятые решения
(нормализация меток, unresolved-поведение), ограничения, хеш. Конвенции: CRLF, русский, без CJK,
0 предупреждений. Стоп при неожиданном — сообщить, не костылить.

## Релиз после приёмки (отдельное задание, не здесь)
Скоординированные теги: `markdown/v0.3.0` + `avaloniamarkdown/v0.2.0` (по одному; политики
существующие). Версии X1 в roadmap скорректированы (0.2.0 занят WPF-слиянием).