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

## Покрытие спецификации Markdown (факты по коду, 2026-12-31)
- Парсер ОБЩИЙ для обеих версий (shared-source): WPF-пакет Ti-Soft.Markdown = только парсер (UI-контрола
  в WPF-репо нет); Avalonia = тот же парсер + рендерер MarkdownView (покрыты все типы AST).
- Это ОСОЗНАННО лёгкий парсер (не CommonMark-сертифицированный), комментарий MarkdownParser.cs:
  «Не покрыто (осознанно): сноски, HTML, reference-ссылки, инлайновые картинки».
- Покрыто: ATX+setext заголовки, абзацы, списки (маркер/нумер/задачи, вложенность), цитаты,
  fenced ```/~~~ + indented код, GFM-таблицы, блочные картинки, разделители; инлайн: strong/emphasis
  (* и _), code, ссылки с title, strikethrough, автолинки <https://…>/<user@host>, эскейпы,
  жёсткие переносы; табы → 4 пробела; глубина ≤ 32.
- Не покрыто: сноски, HTML (блоки/инлайн), reference-ссылки/определения, инлайновые картинки,
  entity-refs; bare-URL автолинки (www без <>) не заявлены; бэклог release-prep: GFM-краевые случаи,
  табы в code-блоках. Формальной прогонки CommonMark-spec suite нет.
- Рендерер v1 (Avalonia): все типы AST; ограничения — абзацы со ссылками стеком фрагментов
  (без единого word-wrap), язык code-блока первой строкой, без подсветки синтаксиса,
  стилизация в коде (не в ресурсах темы), картинки async+alt-fallback.
- Если нужна полная CommonMark/GFM — варианты: бэкенд Markdig (MIT, зрелый) или расширение
  своего парсера + spec-тесты. Решение пользователя; в текущий объём не входит.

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
- M1b: **done** — исполнитель завершил доработку (отчёт `.agent/report/avalonia-markdown-task2-report.md`,
  коммит **ed30e78** на feature/avalonia-markdown, 21 файл +1793/-4, только разрешённые пути).
- M2: **done — приёмка принята** (read-only инспекция супервизором, команды не запускались):
  - Все 6 дефектов исправлены в коде: OnPropertyChanged → Render (биндинг работает), style.Reset убран,
    add/remove у CanExecuteChanged (CS0067), цвет ссылок #267ef4, отступы заголовков top/bottom,
    README пакета с «Ограничения v1». 4 регрессионных теста на месте (всего 24).
  - sln: 20 Project / 20 EndProject — структура исправлена. Workflow publish-avalonia-markdown.yml —
    корректное зеркало (ubuntu, тег avaloniamarkdown/v*, тесты→pack→SBOM→OIDC→push→Release).
    ci.yml: linux-джоб тестирует Avalonia.Markdown. Корневой README обновлён.
  - Проверки исполнителя (фактические): Release build --no-incremental 0 ошибок/0 предупреждений кода
    (NU1900 offline-restore отдельно); test sln **259 зелёных**: Markdown.Core 119 + DataGridEx 60 +
    Avalonia.DataGridEx 21 + UpDown 22 + MaskedEdit 13 + Avalonia.Markdown 24;
    pack: nuspec deps только Avalonia 12.1.2, README внутри, snupkg.
  - **ИСПРАВЛЕНИЕ записи приёмки фазы 1**: дефект «ошибочные числа 255/DataGridEx 21» ОТЗЫВАН —
    baseline Avalonia.DataGridEx.Tests действительно 21 (3 теста добавлены сессией ревью F2/F3/F5,
    коммит 350ab87: FilterTests 13 + FooterTests 7 + Smoke 1). Baseline sln = 235, не 232.
    Числа фазы 1 (255) и фазы 2 (259) корректны. Ошибка супервизора — памятка на будущее.
  - Мелочь (не блокирует): опечатка «Иправления» в сообщении коммита; историю не переписываем.
  - Запрещённые файлы не тронуты (git show --stat подтверждает), дерево чистое.
- M3: релиз — **бриф готов: `.agent/plans/avalonia-markdown-task3.md`** (R1 пуш/merge; стоп-точка:
  пользователь создаёт политику NuGet; R2 тег avaloniamarkdown/v0.1.0 по одному + мониторинг).
  Статус: ожидает запуска пользователем.
- M2b (опционально, до R1): проверка в WSL — **бриф готов: `.agent/plans/avalonia-markdown-task4-wsl.md`**
  (репетиция CI linux-джоба: SDK≥10 в WSL, клон в ФС WSL, свой NuGet-кеш/сеть, тесты 21+24).
  Альтернатива — CI проверит на пуш R1. Статус: решение пользователя.
- M3: пуш ветки + инструкция релиза (политика NuGet Ti-Soft.Avalonia.Markdown → workflow
  publish-avalonia-markdown.yml; тег avaloniamarkdown/v0.1.0 пушить ПО ОДИНОКЕ — урок release-prep).
  Исполнение git — отдельным заданием локальной модели после подтверждения пользователя.
  Публикация — после подтверждения пользователя. Статус: pending.

## Статус
- Анализ: done. Фаза 1: принята частично → дефекты исправлены в фазе 2. M2: **принято** (ed30e78).
- Next: пользователь запускает исполнителя с `.agent/plans/avalonia-markdown-task3.md` (R1: пуш/merge),
  параллельно создаёт политику NuGet для Ti-Soft.Avalonia.Markdown; затем R2 (тег/мониторинг).