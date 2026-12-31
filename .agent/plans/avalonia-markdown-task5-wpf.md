# Задание 5: пакет Ti-Soft.Wpf.Markdown (WPF-контрол MarkdownView)

Репозиторий / cwd: `W:/Projects/Windows/Ti-Soft.Wpf-Controls`
Ветка: `feature/avalonia-markdown` (продолжаем на ней поверх ed30e78; имя историческое, не переключай).
Прочитай: `.agent/plans/avalonia-markdown.md` (конвенции, API-факты), `.agent/plans/markdown-ecosystem.md`.

## Цель
Создать NuGet-пакет `Ti-Soft.Wpf.Markdown`: WPF-контрол `MarkdownView`, рендерящий Markdown через
наш парсер (shared-source `src/Markdown.Core`), с темой, STA-тестами, тестером, publish-workflow,
интеграцией в sln/README. Образец упаковки — `src/Avalonia.Markdown` (симметричный Avalonia-пакет).

## Референс рендерера (читать, НЕ менять чужой репо)
`W:/Projects/Windows/LLMScanHelper/UI/LlmScanHelper.UI.Windows/Rendering/MarkdownTextRenderer.cs`
(309 строк, обкатанный WPF-рендерер AST → StackPanel из TextBlock; там же Linux-версия для сравнения).
Портируй и улучшай (см. ниже). В комментарии файла укажи происхождение (LLMScanHelper, Ti-Soft).

## Шаг 0 — baseline
`dotnet build Ti-Soft.Wpf-Controls.sln --no-incremental` → 0/0; `dotnet test` sln → **259 зелёных**
(Markdown.Core 119, DataGridEx 60, Avalonia.DataGridEx 21, UpDown 22, MaskedEdit 13, Avalonia.Markdown 24).
Не совпало — стоп и сообщи.

## Разрешено
- Создавать: `src/Wpf.Markdown/**`, `tests/Wpf.Markdown.Tests/**`, `tests/Wpf.Markdown.TestApp/**`,
  `.github/workflows/publish-wpf-markdown.yml`.
- Править: `Ti-Soft.Wpf-Controls.sln` (вручную, Project+EndProject парами, GUID, Any CPU, NestedProjects),
  `README.md` (состав/CI). ci.yml: windows-джоб собирает весь sln — проверь, что новые проекты покрыты,
  правки обычно не нужны.

## Запрещено
- Править опубликованные пакеты (src/Markdown.Core, src/UpDown, src/DataGridEx, src/MaskedEdit,
  src/Avalonia.*, src/DataGrid.Core), существующие тесты, репо LLMScanHelper.
- Пуши/теги/публикация; коммит до всех зелёных проверок.

## Архитектура (решено архитектором)
- TFM `net8.0-windows` + `UseWPF`; Nullable/ImplicitUsings enable; LangVersion latest.
- PackageId `Ti-Soft.Wpf.Markdown`; AssemblyName `TiSoft.Wpf.Markdown`; RootNamespace `TiSoft.Wpf.Controls`;
  MinVerTagPrefix `wpfmarkdown/v`; MinVerMinimumMajorMinor 0.1; MinVer 6.0.0 PrivateAssets=all;
  MIT/Authors/Company/Copyright/RepositoryUrl — как в src/Avalonia.Markdown/Avalonia.Markdown.csproj;
  PackageReadmeFile README.md (создай: подключение, пример, ограничения); IncludeSymbols/snupkg;
  GenerateDocumentationFile + NoWarn 1591.
- Парсер: `<Compile Include="..\Markdown.Core\*.cs" Link="Markdown.Core\%(Filename)%(Extension)" />`
  (shared-source; зависимости Ti-Soft.Markdown нет; runtime-зависимостей у пакета НОЛЬ).
- Контрол `MarkdownView : System.Windows.Controls.Control`; static ctor:
  `DefaultStyleKeyProperty.OverrideMetadata(typeof(MarkdownView), new FrameworkPropertyMetadata(typeof(MarkdownView)))`;
  DependencyProperty `Markdown` (string?, PropertyChangedCallback → Render);
  `Themes/Generic.xaml` (ResourceDictionary; Style TargetType local:MarkdownView; шаблон
  ScrollViewer > StackPanel PART_Content); AssemblyInfo ThemeInfo(SourceAssembly) — образец src/DataGridEx.
- Рендерер `internal static class MarkdownRenderer` (порт референса + улучшения):
  - заголовки H1–H6 (шкала размеров, Bold), абзацы — TextBlock с Inlines;
  - инлайн: Run/Bold/Italic, код — Run monospace, strikethrough — TextDecorations,
    **ссылки — нативный WPF Hyperlink** (NavigateUri + RequestNavigate → Process.Start UseShellExecute;
    единый текстовый поток, БЕЗ стека фрагментов — преимущество WPF перед Avalonia v1);
  - списки: маркер/номер от StartNumber, вложенность, отступы; task-item — CheckBox (визуальный,
    IsHitTestVisible=false); код-блок — Border + TextBlock monospace; цитата — Border с левой полосой;
    разделитель; **картинки — Image + BitmapImage(new Uri(http))** (WPF грузит async сам;
    ImageFailed → замена на alt-текст); таблицы — Grid (заголовок Bold, alignment из TableColumn).
- Тесты `tests/Wpf.Markdown.Tests`: net8.0-windows UseWPF; xunit 2.9.2 + runner 2.8.2 +
  Test.Sdk 17.12.0 (конвенция репо); STA-инфраструктура — образец `tests/DataGridEx.Tests/Sta.cs`
  (прочитай и повтори паттерн). Структурные проверки: каждый тип блока/инлайна, смена Markdown
  перерисовывает (в т.ч. через SetValue/Binding), null/empty, Hyperlink-инлайн (не кнопка),
  task-item, fallback картинки. Осмысленные assert'ы, не «не упало».
- Тестер `tests/Wpf.Markdown.TestApp`: WPF-приложение (образец tests/DataGridEx.TestApp),
  демо всех типов блоков (markdown-строка как в Avalonia-тестере).
- Workflow `publish-wpf-markdown.yml`: зеркало `publish-datagridex.yml` (windows-latest,
  тег `wpfmarkdown/v*`, тесты Wpf.Markdown.Tests → pack → SBOM CycloneDX 6.3.1 → NuGet/login@v1 →
  push nupkg+snupkg → release notes из аннотации → gh-release).

## Обязательные проверки (фактические числа в отчёт)
1. `dotnet build sln --no-incremental` → 0 ошибок / 0 предупреждений.
2. `dotnet test sln` → 259 + новые WPF-тесты, все зелёные (числа по проектам).
3. `dotnet pack src/Wpf.Markdown -c Release` → nuspec: README внутри, **runtime-зависимостей нет**.
4. YAML workflow валиден; sln: Project/EndProject парами.
5. `git status`: запрещённые файлы не тронуты.

## Коммит
После всех зелёных: точечный git add + коммит на feature/avalonia-markdown (русское сообщение:
что создано, чем проверено). НЕ пушить.

## Стоп / отчёт
Неожиданный сбой вне твоих файлов, неоднозначное решение → стоп и сообщи (не костылить, не отключать тесты).
Отчёт: `.agent/report/wpf-markdown-task5-report.md` — файлы, проверки с числами, решения (ссылки/картинки),
ограничения, хеш коммита. Конвенции: CRLF, русский, без CJK-символов.