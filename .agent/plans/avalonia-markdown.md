# План: Avalonia Markdown (Ti-Soft.Avalonia.Markdown) + проверка UpDown/MaskEdit

Авторизация: пользователь («надо проверить, если чего-то нет — сделать и опубликовать, механизм тот же;
ты только формируешь задание и принимаешь работу от локальных моделей»).
Роль текущей сессии: архитектор/супервизор — ТОЛЬКО спецификация и приёмка.
**Уточнение пользователя (2026-12-30): «ты сам ничего не запускаешь», «Я запущу, ты только задание подготовь»** —
супервизор не выполняет команды (build/test/git/pack) и НЕ диспетчеризует детей: исполнителя запускает
пользователь сам. Приёмка: отчёт исполнителя + чтение файлов (read-only); проверки при приёмке
запускает исполнитель/reviewer по заданию, не супервизор.
Реализацию выполняет локальная модель-исполнитель; публикация — после приёмки и подтверждения пользователя.
Бриф исполнителя (готов к передаче): **`.agent/plans/avalonia-markdown-task.md`**.

## Анализ стандартной библиотеки Avalonia (факты, источники)
- **UpDown**: в Avalonia есть встроенный `NumericUpDown` (Avalonia.Controls; Value/Minimum/Maximum/
  Increment/FormatString, событие ValueChanged, спиннеры/клавиши/колесо). Покрывает наш WPF UpDown
  (Value/Minimum/Maximum/Increment + ValueChanged). Решение прежнего плана add-markdown-updown.md
  подтверждено: **порт не нужен**. Docs: docs.avaloniaui.net/controls/input/selectors/numericupdown.
- **MaskEdit**: в Avalonia есть встроенный `MaskedTextBox : TextBox` (Mask/PromptChar/AsciiOnly/Culture/
  HidePromptOnLeave/ResetOnPrompt/ResetOnSpace + **MaskCompleted/MaskFull** — аналоги нашего
  IsMaskComplete; доступ к значению без литералов через MaskProvider). Покрывает наш WPF MaskedEdit.
  **Порт не нужен** (решение avalonia-port.md подтверждено). API: api-docs.avaloniaui.net
  T_Avalonia_Controls_MaskedTextBox.
- **Markdown**: встроенного Markdown-контрола в Avalonia НЕТ. Наш `Ti-Soft.Markdown` (src/Markdown.Core,
  опубликован 0.1.0) — парсер без UI: `MarkdownParser.Parse(string) → MarkdownDocument` (AST:
  Heading/Paragraph/List(вкл. task-items)/Code(с Language)/ThematicBreak/Quote/Image/Table(с alignment),
  инлайн: TextRun/HardBreak/Strong/Emphasis/Code/Link(с Title)/Strikethrough).
  → **Единственная реальная работа: Avalonia-контрол рендеринга Markdown поверх нашего парсера.**

## Решения архитектора
- Пакет `Ti-Soft.Avalonia.Markdown`, сборка `TiSoft.Avalonia.Markdown`, namespace `TiSoft.Avalonia.Controls`
  (конвенция Avalonia.DataGridEx). TFM **net8.0**. Avalonia **12.1.2** (без DataGrid-пакета).
- Парсер — **shared-source embed** по образцу embed-core.md: `Compile Include ../Markdown.Core/*.cs (Link)`;
  исходники парсера НЕ копировать и НЕ править; зависимости на Ti-Soft.Markdown нет (net10 TFM несовместим).
- Контрол `MarkdownView : TemplatedControl`, свойство `Markdown` (string?): Parse → рендер визуального дерева.
  Тема Themes/Fluent.xaml (ControlTheme в Styles.Resources), подключается после FluentTheme.
  Рендерер строит Controls из AST (заголовки/абзацы с Inlines/списки/код/цитаты/таблицы/картинки/hr).
  Ссылки: визуально отличимы, клик открывает URL (TopLevel.Launcher); подход выбирает исполнитель.
  Картинки: async-загрузка http(s), при неудаче — alt-текст (graceful fallback).
  Task-items: CheckBox как визуальное отображение состояния (без интерактива в v1).
- Тесты: headless (Avalonia.Headless.XUnit 12.1.2 = xunit v3 3.2.2 + runner.visualstudio 3.1.5 +
  Test.Sdk 18.13.0; [assembly: AvaloniaTestApplication] из Avalonia.Headless) — структурные проверки
  визуального дерева по блокам/инлайнам, смена Markdown перерисовывает, null/empty безопасны.
- Тестер tests/Avalonia.Markdown.TestApp (Avalonia.Desktop + Themes.Fluent 12.1.2), демо всех блоков.
- publish-avalonia-markdown.yml (ubuntu, тег `avaloniamarkdown/v*`) — зеркало publish-avalonia-datagridex.yml.
  MinVerTagPrefix `avaloniamarkdown/v`, MinVerMinimumMajorMinor 0.1.
- Ветка `feature/avalonia-markdown` (от main). Исполнитель НЕ коммитит/НЕ пушит/НЕ публикует —
  git и публикация за супервизором/пользователем.

## Проверенные API-факты Avalonia 12 (передать исполнителю, чтобы не переоткрывал)
- `DataTemplate` переехал в `Avalonia.Markup.Xaml.Templates`; `IDataTemplate` — Avalonia.Controls.Templates.
- Namespace `TiSoft.Avalonia.*` затеняет `Avalonia.*` внутри себя → using вне namespace или `global::`.
- ControlTheme с x:Key — только внутри `Styles.Resources/ResourceDictionary`.
- Compiled bindings включены по умолчанию → `x:DataType` на шаблонах/контейнерах с {Binding}.
- `StyleInclude` в коде: `new StyleInclude((Uri?)null) { Source = new Uri("avares://...") }`.
- `TextBox.Watermark` obsolete → `PlaceholderText`; `GetTemplateChildren` obsolete →
  `GetTemplateDescendants` (возвращает Visual, фильтровать OfType<Control>).
- `dotnet sln add` багует с папками решения (src/tests) → править sln вручную (GUID, Any CPU, NestedProjects).
- Инкрементальная сборка может скрывать XAML-ошибки → проверять `--no-incremental`.
- Headless: window.Show() + Dispatcher.UIThread.RunJobs() выполняет layout синхронно.

## Задание исполнителю (бриф)
Цель: создать пакет Ti-Soft.Avalonia.Markdown (контрол MarkdownView + тема + headless-тесты + тестер +
publish-workflow + интеграция в sln/CI/README) по решениям выше.
Разрешённые пути: НОВЫЕ src/Avalonia.Markdown/**, tests/Avalonia.Markdown.Tests/**,
tests/Avalonia.Markdown.TestApp/**, .github/workflows/publish-avalonia-markdown.yml;
ПРАВКИ Ti-Soft.Wpf-Controls.sln, .github/workflows/ci.yml (linux-джоб: +новый тест-проект), README.md (состав).
Запрещено: править src/Markdown.Core, src/UpDown, src/DataGridEx, src/MaskedEdit, src/Avalonia.DataGridEx,
src/DataGrid.Core и опубликованные тесты; коммиты/пуши/теги/публикация; установка пакетов глобально.
Образцы: src/Avalonia.DataGridEx (csproj/тема/тесты/тестер), .agent/plans/embed-core.md,
.github/workflows/publish-avalonia-datagridex.yml.
Проверки исполнителя: `dotnet build` sln --no-incremental 0/0; `dotnet test` sln — baseline 232 + новые
зелёные; `dotnet pack src/Avalonia.Markdown -c Release` — nuspec (README внутри, deps только Avalonia 12.1.2);
YAML workflow валиден. Конвенции: CRLF, комментарии/доки по-русски, без CJK-символов.
Стоп/эскалация: неожиданный сбой сборки/тестов, несовместимость парсера с net8, неоднозначное API-решение —
остановиться и сообщить супервизору (contact_supervisor), не обходить костылями.
Ожидаемый результат: отчёт — файлы, выполненные проверки с результатами, принятые решения, ограничения.

## Рекомендации моделей (каталог local; профиль сессии cloud, но пользователь явно запросил local)
| Шаг | Тип/риск | Исполнитель | Ревью | Причина |
|---|---|---|---|---|
| M1 реализация | standard (новый UI-контрол) | **llama-local/ornith-1.5-122b** (аттестована владельцем 2026-11-16: «работает хорошо, только медленно»; допущена на сложные долгие шаги) | супервизор: build/test/pack/diff + при необходимости reviewer-дитя | единственный аттестованный local-кандидат; задача не срочная |
| M2 приёмка | standard | текущая сессия (супервизор) | независимый reviewer (fresh context) по diff | правила verify-before-done |
Прочие local-записи каталога: enabled=false, id=null, qualified=false — не готовы к вызову без проверки.

## Шаги
- M0: ветка feature/avalonia-markdown создана (до уточнения роли); baseline build 0/0 проверен.
  Baseline-тесты (232) перенесены в шаг 0 задания исполнителя. Статус: done (частично делегировано).
- M1: фаза 1 выполнена исполнителем (отчёт в `.agent/plans/avalonia-markdown-task.md`, раздел «Статус»).
  Приёмка супервизором (read-only инспекция, команды не запускались): контрол/рендерер/тема/20 тестов/
  тестер/sln на месте; запрещённые файлы не тронуты; коммита нет. **Не завершено**: pack/nuspec,
  publish-workflow, ci.yml, корневой README, финальный --no-incremental build/test, коммит.
  **Дефекты приёмки**: (1) sln malformed — 3 Project без своих EndProject внутри блока
  Avalonia.DataGridEx.Tests; (2) MarkdownView рендерит только в CLR-сеттере — биндинг/SetValue
  не перерисовывают; (3) BuildInlineStack: style.Reset() в TextRun теряет bold/italic в абзацах
  со ссылками; (4) OpenUrlCommand.CanExecuteChanged — риск CS0067; (5) цвет ссылки #a00000 hardcoded
  с ложным комментарием, отступ заголовка right вместо bottom; (6) отчёт фазы 1 с ошибочными числами
  (255/«DataGridEx 21»; фактически ожидается 232+20=252). Статус: принята частично.
- M1b: доработка исполнителем — **бриф готов: `.agent/plans/avalonia-markdown-task2.md`**
  (фиксы A1–A6 + шаги B7–B9 + проверки C + коммит D). Запускает пользователь. Статус: ожидает запуска.
- M2: финальная приёмка супервизором (отчёт + read-only инспекция). Статус: pending.
- M3: пуш ветки + инструкция релиза (политика NuGet Ti-Soft.Avalonia.Markdown → workflow
  publish-avalonia-markdown.yml; тег avaloniamarkdown/v0.1.0 пушить ПО ОДИНОКЕ — урок release-prep).
  Исполнение git — отдельным заданием локальной модели после подтверждения пользователя.
  Публикация — после подтверждения пользователя. Статус: pending.

## Статус
- Анализ: done. Фаза 1: принята частично (дефекты зафиксированы).
- Next: пользователь запускает исполнителя с `.agent/plans/avalonia-markdown-task2.md`;
  по завершении — финальная приёмка M2, затем M3 (пуш/релиз после подтверждения).