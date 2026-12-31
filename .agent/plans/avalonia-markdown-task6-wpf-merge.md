# Задание 6: WPF-контрол MarkdownView в пакет Ti-Soft.Markdown (multi-target, старое имя)

Решение пользователя (2026-12-31): «Новый WPF публикуем обязательно. Просто под старым именем» —
WPF-контрол MarkdownView входит в существующий пакет **Ti-Soft.Markdown** (следующая версия 0.2.0),
отдельный пакет Ti-Soft.Wpf.Markdown НЕ создаётся. Парсерная часть остаётся совместимой как было.

Репозиторий / cwd: `W:/Projects/Windows/Ti-Soft.Wpf-Controls`
Ветка: создать `feature/markdown-wpf-merge` от main (045a237) и работать на ней (не переключать обратно).
Контекст: `.agent/plans/markdown-ecosystem.md`, `.agent/plans/embed-core.md` (shared-source паттерн).

## Архитектура (решено архитектором)
- `src/Markdown.Core/Markdown.Core.csproj`: **TargetFrameworks `net10.0;net8.0;net8.0-windows`**:
  - net10.0 + net8.0 — парсер как был (platform-neutral, ноль зависимостей; net8 добавлен для
    кроссплатформенных потребителей — бэклог release-prep);
  - net8.0-windows — парсер + WPF-контрол: `UseWPF` только для этого TFM (Condition).
- Исходники WPF-контрола ПЕРЕНЕСТИ в `src/Markdown.Core/Wpf/` (MarkdownView.cs, MarkdownRenderer.cs,
  Themes/Generic.xaml, AssemblyInfo с ThemeInfo): компилируются ТОЛЬКО для net8.0-windows
  (условные Compile/Page ItemGroup; для neutral TFM файлы исключить из Compile и None).
  Namespace контрола СОХРАНИТЬ `TiSoft.Wpf.Controls` (API не меняется).
- PackageId `Ti-Soft.Markdown`, MinVerTagPrefix `markdown/v` — БЕЗ изменений (старое имя!).
- InternalsVisibleTo `Wpf.Markdown.Tests` — перенести в Markdown.Core.csproj (условно для windows TFM).
- Проект `src/Wpf.Markdown` УПРАЗДНИТЬ: файлы перенесены, проект удалить из sln и с диска (диреторию
  src/Wpf.Markdown удалить после переноса; git rm). `publish-wpf-markdown.yml` УДАЛИТЬ.
- `tests/Wpf.Markdown.Tests` и `tests/Wpf.Markdown.TestApp`: ProjectReference перенаправить на
  `src/Markdown.Core` (net8.0-windows TFM подхватится автоматически). Имена проектов сохранить.
- README: `src/Markdown.Core/README.md` — теперь парсер + WPF MarkdownView (multi-target, примеры
  WPF из бывшего Wpf.Markdown README, zero-config тема); исправить опечатку «куривой»→«курсивый».
  Корневой README: строка Ti-Soft.Markdown = парсер + WPF-контроль; строку Ti-Soft.Wpf.Markdown убрать;
  список workflow: publish-wpf-markdown.yml убрать.
- `publish-markdown.yml`: раннер ubuntu → **windows-latest** (UseWPF требует Windows); добавить прогон
  `tests/Wpf.Markdown.Tests` (Release) рядом с Markdown.Core.Tests; pack src/Markdown.Core; остальное
  зеркало существующего (SBOM/OIDC/push/Release). Тег-трикгер `markdown/v*` НЕ менять — существующая
  политика NuGet для Ti-Soft.Markdown привязана к этому файлу и продолжит работать.

## Шаг 0 — baseline
`dotnet build sln --no-incremental` 0/0; `dotnet test sln` → 279 зелёных. Не совпало — стоп.

## Запрещено
- Менять API парсера и существующие parser-тесты (119) — совместимость Ti-Soft.Markdown 0.1.0.
- Править другие опубликованные пакеты (DataGridEx, MaskedEdit, UpDown, Avalonia.*), LLMScanHelper.
- Пуши/теги/публикация (релиз — отдельное задание после приёмки).

## Обязательные проверки (фактические числа в отчёт)
1. `dotnet build sln --no-incremental` → 0/0 (multi-target!).
2. `dotnet test sln` → 279 зелёных (Markdown.Core.Tests 119 net10 + Wpf.Markdown.Tests 20 против
   Markdown.Core windows-TFM + остальные без изменений).
3. `dotnet pack src/Markdown.Core -c Release` → nuspec: ТРИ группы зависимостей —
   net10.0 (пусто), net8.0 (пусто), net8.0-windows7.0 (frameworkReference WPF); README внутри;
   lib/net10.0 + lib/net8.0 + lib/net8.0-windows7.0 (Markdown.Core.dll с контролом только в windows).
4. publish-markdown.yml: YAML валиден, windows-latest, оба тест-проекта.
5. git status: src/Wpf.Markdown удалён, запрещённые файлы не тронуты.

## Ход: исправление WPF-регрессии (шаг 7)
Упал `OnApplyTemplate_Moves_Content_From_Fallback_To_Part_Content` (Wpf.Markdown.Tests). Причины
исключены по одной: baml-тема ВСТРАИВАЕТСЯ (`wpf/themes/generic.baml` есть в Markdown.Core.g.resources);
Generic.xaml валиден; статический конструктор / ThemeInfo / `local:`-namespace в порядке.
Корневая причина (подтверждена экспериментом): WPF резолвит default-style по ИМЕНИ manifest-ресурса
XAML-темы. У main путь `src/Wpf.Markdown/Themes/` → ресурс `themes/generic.baml`; у нас nesting
`Wpf/Themes/` → `wpf/themes/generic.baml`, и префикс `wpf/` ломает theme-key → тема не мерджится →
`view.Template == null`. Лечится `LogicalName=themes/generic.baml` на `<Page>` (чистая пересборка
обязательна — инкремент кэлит имя). Схема `Wpf/Themes/` сохранена (по плану), файлы не перемещены.
Диагностика: `/tmp/wpd` (net8.0-windows, ProjectReference→Markdown.Core, reflection-дамп по private
полям `_fallbackContent/_content`).

## Итог задачи 6 — всё готово
- Сборка sln Release: 0 ошибок (предупреждения NU1900 — только офлайн-NUGet, не ошибки).
- Тесты sln Release: **279/279** (Markdown.Core.Tests 119 net10; Wpf.Markdown.Tests **20/20** — упавший
  прошёл; DataGridEx 60, UpDown 22, MaskedEdit 13; Avalonia 24+21 без изменений).
- `dotnet pack src/Markdown.Core` → `Ti-Soft.Markdown.0.1.1-alpha.0.7.nupkg` (pre-release, т.к. HEAD
  без тега MinVer). Nuspec: id=Ti-Soft.Markdown, authors=Artemy Sobolev, README в корне пакета.
  lib: net10.0 + net8.0 + net8.0-windows7.0 (Markdown.Core.dll + .xml в каждой; контрол MarkdownView
  только в windows-TFM). Baml-тема `themes/generic.baml` встроена в windows-сборку.
- git: src/Wpf.Markdown удалён (git rm), workflow publish-wpf-markdown.yml удалён, запрещённые
  пакеты/файлы не тронуты.
- Файл правок: Markdown.Core.csproj (+LogicalName), Markdown.Core/Wpf/Themes/Generic.xaml (перенос),
  ProjectReferences тестов, README (корневой + src), publish-markdown.yml. См. отчёт.

## Стоп / отчёт
Неожиданный сбой, неоднованное решение → стоп и сообщи. Отчёт:
`.agent/report/markdown-wpf-merge-task6-report.md` — файлы, проверки с числами, nuspec-группы, хеш.
Конвенции: CRLF, русский, без CJK-символов, 0 предупреждений.
