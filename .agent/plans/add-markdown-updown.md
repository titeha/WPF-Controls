# План: перенос Markdown + новый контрол UpDown (WPF)

Статус: in_progress. Ветка: `feature/markdown-updown` (от `main`).

## Контекст

- `Ti-Soft.Markdown` (лёгкий Markdown-парсер) сейчас в отдельном репо `W:\Projects\Windows\Markdown`
  (push в github+gitflic как `titeha/Markdown`). Решение: **перенести в этот монорепо** `WPF-Controls`,
  чтобы все Ti-Soft-компоненты собирались и публиковались из одного места.
- Новый контрол **UpDown** (WPF) в духе WinForms `NumericUpDown`: текстовое поле + кнопка справа,
  разделённая пополам (стрелка вверх / стрелка вниз). Avalonia остаётся на встроенном `NumericUpDown`
  (свой велосипед не пишем). WinUI3 — позже.
- Вечером: merge ветки + NuGet-публикация `Ti-Soft.Markdown` и `Ti-Soft.UpDown`.

## ВАЖНО: чужая WIP-работа в репо (не трогать!)

В рабочем дереве есть незакоммиченные изменения, сделанные НЕ в этой задаче:
перенос `Filtering/*.cs` в `DataGrid.Core` (staged), правки `.sln`/`README.md`/`ci.yml`/
`avalonia-port.md`/`DataGridEx.csproj`/`AssemblyInfo.cs`, новый `publish-avalonia-datagridex.yml`.
Эту работу НЕ коммитим и НЕ откатываем. Свой код коммитим точечно (явные пути), `.sln` — осторожно
(он общий с WIP). Вечером пользователь решает, как собрать всё вместе.

## Решения (выверены из конвенций WPF-Controls)

- **TFM:** `Markdown.Core` + тесты — `net10.0` (как в оригинале; код проверен, LLMScanHelper = net10.0).
  `UpDown` + тесты — `net8.0-windows` + `UseWPF` (конвенция WPF-контролов).
- WPF-Controls НЕ задаёт `TargetFramework`/`Nullable`/`ImplicitUsings` в `Directory.Build.props`
  → прописать их явно в каждом csproj (Markdown-код рассчитывает на `ImplicitUsings`/`Nullable`).
- **MinVer:** монорепо многопакетное → у каждого пакета свой префикс тега.
  `Markdown.Core`: `MinVerTagPrefix=markdown/v`; `UpDown`: `MinVerTagPrefix=updown/v`.
  `MinVerMinimumMajorMinor=0.1` (старт 0.1.0).
- **URL пакета:** `PackageProjectUrl`/`RepositoryUrl` → `https://github.com/titeha/WPF-Controls`.
- **packages.lock.json:** в WPF-Controls не используются → при переносе НЕ копировать.
- **memo-фикстура:** `MarkdownParserMemoTests.FindMemoPath()` ищет корень по `Markdown.sln`
  → заменить на `Ti-Soft.Wpf-Controls.sln`.
- Окончания строк: CRLF (конвенция WPF-Controls, `core.autocrlf=true`); правленые файлы нормализовать.

## Шаги

- [x] P0. Ветка `feature/markdown-updown` создана; WIP не тронута.
- [ ] P1. Скопировать `src/Markdown.Core` + `tests/Markdown.Core.Tests` в WPF-Controls;
      адаптировать csproj (TFM/Nullable/ImplicitUsings/LangVersion/MinVerTagPrefix/URL);
      удалить `packages.lock.json`; поправить `FindMemoPath`.
      Проверка: файлы на месте, CRLF, без CJK.
- [ ] P2. `dotnet sln add` обоих проектов; `dotnet build -c Release` (0 предупреждений/0 ошибок);
      `dotnet test` (116 зелёных).
- [ ] P3. Создать `src/UpDown` (WPF-контрол `NumericUpDown`-стиль): csproj + класс контрола + README;
      вписать в `.sln`. Проверка: build 0/0.
- [ ] P4. `tests/UpDown.Tests` (+ при необходимости `UpDown.TestApp`) по образцу MaskedEdit;
      build 0/0; тесты зелёные.
- [ ] P5. (Вечером) коммиты своей работы точечно; merge; NuGet trusted publishing для двух пакетов;
      теги `markdown/v0.1.0`, `updown/v0.1.0`.

## Definition of done

- `Markdown.Core` и `UpDown` собираются в WPF-Controls (0/0), тесты зелёные (116 + новые).
- Пакеты готовы к публикации (`dotnet pack` чистый) с правильными PackageId/URL/MinVer.
- Чужая WIP-работа не тронута; свой код закоммичен точечно на ветке.

## Рекомендации по исполнению

- Исполнитель: текущая модель (механический перенос + написание контрола).
- Ревью: перед вечеромним merge — просмотр diff своей работы (`git diff main...HEAD` по своим путям).
