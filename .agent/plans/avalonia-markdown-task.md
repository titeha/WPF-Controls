# Задание: пакет Ti-Soft.Avalonia.Markdown (Avalonia-контрол рендеринга Markdown)

Репозиторий / cwd: `W:/Projects/Windows/Ti-Soft.Wpf-Controls`
Ветка: `feature/avalonia-markdown` (уже создана и переключена; не переключай и не создавай новую).
Первым делом прочитай целиком `.agent/plans/avalonia-markdown.md` — анализ, решения архитектора,
проверенные API-факты Avalonia 12, конвенции. Этот бриф самодостаточен, но план — первоисточник.

## Цель
Создать NuGet-пакет `Ti-Soft.Avalonia.Markdown`: Avalonia-контрол `MarkdownView`, рендерящий Markdown
через наш парсер (`src/Markdown.Core`, AST `MarkdownDocument`), с Fluent-темой, headless-тестами,
тестером, publish-workflow и интеграцией в sln/CI/README.

## Шаг 0 — baseline (до любых изменений)
- `dotnet build Ti-Soft.Wpf-Controls.sln --no-incremental` → ожидаемо 0 ошибок / 0 предупреждений.
- `dotnet test Ti-Soft.Wpf-Controls.sln` → ожидаемо **232 зелёных**.
Если не совпало — остановись и сообщи, чужой код не чини.

## Разрешено
- Создавать: `src/Avalonia.Markdown/**`, `tests/Avalonia.Markdown.Tests/**`,
  `tests/Avalonia.Markdown.TestApp/**`, `.github/workflows/publish-avalonia-markdown.yml`.
- Править: `Ti-Soft.Wpf-Controls.sln` (вручную: `dotnet sln add` багует с папками решения src/tests —
  GUID, Debug/Release Any CPU, NestedProjects), `.github/workflows/ci.yml` (linux-джоб: добавить новый
  тест-проект), `README.md` (состав/CI).

## Запрещено
- Править `src/Markdown.Core`, `src/UpDown`, `src/DataGridEx`, `src/MaskedEdit`,
  `src/Avalonia.DataGridEx`, `src/DataGrid.Core` и существующие тесты.
- Пуши, теги, публикация NuGet, глобальная установка инструментов.
- Коммит до прохождения всех проверок.

## Архитектура (решено архитектором)
- TFM **net8.0**; Avalonia **12.1.2** (DataGrid-пакет не нужен).
- Парсер — shared-source embed (образец `.agent/plans/embed-core.md`): в csproj
  `<Compile Include="../Markdown.Core/*.cs" Link="Markdown.Core/%(Filename)%(Extension)" />`;
  исходники парсера НЕ копировать и НЕ править; зависимости на Ti-Soft.Markdown нет.
- `MarkdownView : TemplatedControl`; `StyledProperty<string?> Markdown`; при изменении →
  `MarkdownParser.Parse` → перестроение визуального дерева.
- Тема `Themes/Fluent.xaml`: ControlTheme внутри `Styles.Resources/ResourceDictionary`;
  потребитель подключает после FluentTheme.
- Рендерер покрывает ВСЕ типы AST (см. `src/Markdown.Core/MarkdownDocument.cs`):
  Heading (шкала размеров), Paragraph (TextBlock.Inlines: Run/Bold/Italic, код — monospace,
  Strikethrough — TextDecorations, HardBreak — LineBreak), List (маркер/номер от StartNumber,
  вложенность, отступ; task-item — визуальный CheckBox), CodeBlock (Border + monospace TextBlock),
  Quote (левая акцентная полоса), ThematicBreak, Image (async-загрузка http(s), при неудаче — alt-текст),
  Table (Grid, заголовок, alignment из TableColumn).
- Ссылки: визуально отличимы (цвет/подчёркивание), клик открывает URL через TopLevel.Launcher;
  подход выбери сам и обоснуй в отчёте.
- Образцы: `src/Avalonia.DataGridEx` (csproj/тема/тесты/тестер), `tests/Avalonia.DataGridEx.Tests`
  (headless-сетап), `.github/workflows/publish-avalonia-datagridex.yml`.

## Пакет (csproj)
- PackageId `Ti-Soft.Avalonia.Markdown`; AssemblyName `TiSoft.Avalonia.Markdown`;
  RootNamespace `TiSoft.Avalonia.Controls`.
- MinVerTagPrefix `avaloniamarkdown/v`; MinVerMinimumMajorMinor `0.1`; MinVer 6.0.0 PrivateAssets=all.
- MIT; Authors Artemy Sobolev; Company Ti-Soft; Copyright (c) 2026 Artemy Sobolev (Ti-Soft);
  RepositoryUrl/PackageProjectUrl https://github.com/titeha/WPF-Controls;
  PackageReadmeFile README.md (создай, с примером использования); IncludeSymbols + snupkg;
  GenerateDocumentationFile + NoWarn 1591; Nullable enable; ImplicitUsings enable; LangVersion latest.

## Тесты (headless, структурные проверки поведения)
- Пакеты: Microsoft.NET.Test.Sdk 18.13.0, xunit.v3 3.2.2, xunit.runner.visualstudio 3.1.5,
  Avalonia.Headless.XUnit 12.1.2, Avalonia.Themes.Fluent 12.1.2.
- `[assembly: AvaloniaTestApplication(typeof(TestApplication))]` — атрибут из `Avalonia.Headless`;
  TestApplication : Application, в Initialize() Styles.Add(new FluentTheme()) + StyleInclude
  с явным Source.
- Покрытие: каждый тип блока даёт ожидаемую структуру визуального дерева; инлайн-форматирование;
  смена Markdown перерисовывает; null/empty безопасны; состояние task-item; fallback картинки.
- Layout в headless: `window.Show()` + `Dispatcher.UIThread.RunJobs()`.

## Тестер
`tests/Avalonia.Markdown.TestApp` — Avalonia.Desktop 12.1.2 + Avalonia.Themes.Fluent 12.1.2,
демо всех типов блоков (WinExe; Program.cs/App.axaml/MainWindow.axaml по образцу
`tests/Avalonia.DataGridEx.TestApp`).

## Workflow
`.github/workflows/publish-avalonia-markdown.yml` — зеркало `publish-avalonia-datagridex.yml`:
ubuntu-latest, тег `avaloniamarkdown/v*`, permissions id-token/contents write, checkout fetch-depth 0,
setup-dotnet global.json, тесты → pack → SBOM (CycloneDX 6.3.1) → NuGet/login@v1 (vars.NUGET_USER) →
push nupkg+snupkg → release notes из аннотации тега → softprops/action-gh-release@v2.

## Статус (обновлено)
- **Переписаны `MarkdownView.cs` и `MarkdownRenderer.cs` под реальную API Avalonia 12.1.2 — пакет
  компилируется: `dotnet build .../Avalonia.Markdown -c Debug` и `-c Release` → 0 ошибок.
- Все ранее мёртвые API заменены на подтверждённые (см. раздел «Доп. проверенные факты» ниже).

### Фаза 1 — headless-тесты + тестер (ГОТОВО)
- `tests/Avalonia.Markdown.Tests/` создан: `Avalonia.Markdown.Tests.csproj` (net8.0, xunit.v3 3.2.2,
  Avalonia.Headless.XUnit + Themes.Fluent 12.1.2), `TestApplication.cs` (Fluent + StyleInclude темы
  Markdown), `RendererTests.cs` — **20 `[AvaloniaFact]`, все зелёные**.
- Покрытие: null/empty; заголовки H1/H2; абзац; bold/italic/strikethrough/code-inline;
  ссылка → `HyperlinkButton` + `OpenUrlCommand`; булет/нумер./task-list (CheckBox); code-block;
  thematic-break; quote; image (без кнопки); table (жирные заголовки); перерисовка по смене Markdown.
- `tests/Avalonia.Markdown.TestApp/` создан (Avalonia.Desktop + Fluent, WinExe) — демо всех типов
  блоков; добавлен в sln (GUID `{7C9E4B2A-5D31-4F8E-9A6C-1B2C3D4E5F06}`), компилируется.
- **Итоговая проверка:** `dotnet build Ti-Soft.Wpf-Controls.sln -c Debug` → 0 ошибок / только NU1900
  (offline); `dotnet test ...sln -c Debug --no-build` → **0 падений**: MaskedEdit 13, DataGridEx 60,
  Markdown.Core 119, UpDown 22, **Markdown 20**, DataGridEx 21 (всего 255).

### Решения по тестам (важно для следующих фаз)
- `AvaloniaObject` из `MarkdownView.cs` убран — стал не нужен после перехода на явную перерисовку.
- MarkdownView: рендеринг по смене Markdown — ЯВНО в сеттере (`SetValue` + `Render()`), а не через
  `coerce:`. Причина: `coerce` перерисовку при ПОВТОРНОМ присвоении после применения шаблона не
  гарантировал (тест `Changing_Markdown_Rerenders_Content` падал, оставляя старое значение). Сеттер
  надёжен и до, и после применения шаблона (`Render()` падает в early-return, пока `_content` null).
- `StyleInclude`/`StyleInclude` в коде: namespace `Avalonia.Markup.Xaml.Styling` (ОШИБКА «Markup» vs
  «Markpile» — смотреть байты в DataGridEx.Tests/TestApplication.cs; `cat -A`/`xxd`); `FontStyle.Italic`
  и `FontWeight.Bold` — статические члены; `Inline`→`Run` через каст.

### Следующие шаги (не коммитить, пока не пройдут)
- `dotnet pack src/Avalonia.Markdown -c Release` → проверить: README внутри nuspec, deps только
  Avalonia 12.1.2.
- `.github/workflows/publish-avalonia-markdown.yml` (зеркало datagridex).
- Интеграция в `ci.yml` (linux-джоб) и `README.md`.
- Финальная сборка `--no-incremental` → 0/0, затем точечный `git add` + коммит на
  `feature/avalonia-markdown` (НЕ пушить).

## Проверенные API-факты Avalonia 12 (не переисследуй)
- `DataTemplate` переехал в `Avalonia.Markup.Xaml.Templates` (IDataTemplate — Avalonia.Controls.Templates).
- Namespace `TiSoft.Avalonia.*` затеняет `Avalonia.*` изнутри → using вне namespace или `global::`.
- Compiled bindings включены по умолчанию → `x:DataType` на шаблонах/контейнерах с {Binding}.
- ControlTheme с x:Key — только внутри `Styles.Resources`.
- StyleInclude в коде: `new StyleInclude((Uri?)null) { Source = new Uri("avares://...") }`.
- `TextBox.Watermark` obsolete → `PlaceholderText`; `GetTemplateChildren` obsolete →
  `GetTemplateDescendants` (возвращает Visual — фильтруй OfType<Control>).
- `e.NameScope.Find("PART_")` (тип `Avalonia.Controls.INameScope`) — замена `GetTemplateChild<T>`;
  возвращает находимый объект (каст к нужному типу).
- `ILauncher.LaunchUriAsync(Uri)` → `Task<bool>`; методов `UriAsync`/`LaunchAsync` НЕ существует.
- `FontWeight.Bold` / `FontStyle.Italic` — статические члены (НЕ `new FontWeight("Bold")`; у
  `FontWeight`/`FontStyle` нет 1-арг конструктора).
- `AvaloniaProperty.Register<TOwner,TProp>(name, defaultValue: default, coerce: MyCoerce)`; coerce-
  делегат ВЯЗАН к типу свойства (для `string?` — возвращает `string?`, как
  `CoerceColumnSpan(AvaloniaObject, int)->int` в проекте). Реакция на изменение свойства без
  System.Reactive — через `coerce:` (System.Reactive в NuGet-кэше недоступен).
- `HorizontalScrollMode`/`VerticalScrollMode` на `ScrollViewer` отсутствуют в этой версии → не писать.
- Инициализатор после вызова метода (`RunBlock(x) { … }`) НЕ допустим в C# — использовать локальную
  переменную.
- Инкрементальная сборка скрывает XAML-ошибки → проверяй `--no-incremental`.
- Owner в `RegisterAttached` не может быть static-классом.

## Конвенции
CRLF; комментарии/доки по-русски; без CJK-символов; 0 предупреждений; стиль существующего кода.

## Обязательные проверки (выполни сам, зафиксируй фактические результаты)
1. `dotnet build Ti-Soft.Wpf-Controls.sln --no-incremental` → 0/0.
2. `dotnet test Ti-Soft.Wpf-Controls.sln` → 232 + новые, все зелёные.
3. `dotnet pack src/Avalonia.Markdown -c Release` → nuspec: README внутри, deps только Avalonia 12.1.2.
4. YAML нового workflow валиден.

После всех зелёных проверок: точечный `git add` своих файлов + коммит на `feature/avalonia-markdown`
(русское сообщение: что изменено и чем проверено). НЕ пушить.

## Стоп и сообщи (не обходи костылями, не отключай тесты)
- baseline не совпал; парсер не компилируется под net8; неожиданный сбой вне твоих файлов;
  неоднозначное API-решение.

## Отчёт (ожидаемый результат)
Список созданных/изменённых файлов; выполненные проверки с фактическими числами; принятые решения
(особенно ссылки/картинки); ограничения; хеш коммита.