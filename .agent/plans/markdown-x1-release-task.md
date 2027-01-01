# Задание: релиз X1 — markdown/v0.3.0 + avaloniamarkdown/v0.2.0

Репозиторий / cwd: `W:/Projects/Windows/Ti-Soft.Wpf-Controls`
Текущая ветка: `feature/markdown-x1` (HEAD 0e430c6 — коммит восстановления планов;
**изменения X1 в рабочем дереве НЕ закоммичены** — закоммитить в шаге 0).
Публикация разрешена пользователем (релиз фазы X1 по утверждённому порядку). Политики NuGet
для обоих пакетов существуют: Ti-Soft.Markdown → `publish-markdown.yml`;
Ti-Soft.Avalonia.Markdown → `publish-avalonia-markdown.yml`. Контекст:
`.agent/plans/markdown-ecosystem.md` (приёмка X1, уроки релизов), `.agent/plans/release-prep.md`.

## Шаг 0 — коммит X1 + полная верификация (до любых тегов)
1. Закоммитить изменения X1 (src/Markdown.Core/*, src/Avalonia.Markdown/MarkdownRenderer.cs,
   tests/* — точечный git add; русское сообщение: reference-ссылки + инлайн-картинки, ImageInline,
   рендереры, тесты; чем проверено). Планы/отчёты, если незакоммичены, — отдельным коммитом.
2. `dotnet build Ti-Soft.Wpf-Controls.sln --no-incremental` → 0 ошибок / 0 предупреждений кода
   (NU1900 offline — отдельно).
3. `dotnet test Ti-Soft.Wpf-Controls.sln` → ожидается **300** зелёных
   (287 baseline + 9 Markdown.Core + 2 Wpf.Markdown + 2 Avalonia.Markdown; по проектам:
   Markdown.Core 128, Wpf.Markdown 22, Avalonia.Markdown 26, DataGridEx 60, UpDown 30,
   MaskedEdit 13, Avalonia.DataGridEx 21). Расхождение — СТОП и сообщи.
4. `dotnet pack src/Markdown.Core -c Release` и `src/Avalonia.Markdown -c Release` → nuspec:
   Markdown — 3 TFM (net10.0/net8.0/net8.0-windows7.0), зависимостей нет, README внутри;
   Avalonia — только Avalonia 12.1.2, README внутри.
5. Запрещённые файлы не тронуты (DataGridEx, MaskedEdit, UpDown, Avalonia.DataGridEx, LLMScanHelper).

## Шаг 1 — merge + пуш main
- ff-merge feature/markdown-x1 в main (если main занят другим worktree .../Temp/wpf-main —
  ff через update-ref с проверкой main~1 == ожидаемый HEAD; паттерн R3/S4). Пуш origin main (оба remote).
- `git ls-remote origin main` совпадает.

## Шаг 2 — тег markdown/v0.3.0 (ПО ОДИНОКЕ)
1. Аннотированный тег на HEAD main: `git tag -a markdown/v0.3.0 -m "Ti-Soft.Markdown 0.3.0"`.
   Аннотация: reference-ссылки (full/collapsed/shortcut) + инлайн-картинки (ImageInline, аддитивно),
   WPF MarkdownView InlineUIContainer; парсер совместим с 0.2.0; проверено 300 тестов, build 0/0.
2. `git push origin markdown/v0.3.0` (лимит GitHub >3 тегов за пуш).
3. Мониторинг «Publish Markdown (NuGet)» (windows-latest): тесты → pack → SBOM → OIDC → push → Release.
   При сбое — лог шага, СТОП, не перепушивать без подтверждения.
4. Листинг `https://api.nuget.org/v3-flatcontainer/ti-soft.markdown/index.json` → 0.3.0
   (существующий ID; задержки возможны — часы, не сбой). GitHub Release ассеты.

## Шаг 3 — тег avaloniamarkdown/v0.2.0 (ПО ОДИНОКЕ, после шага 2)
1. Аннотированный тег на том же HEAD: `git tag -a avaloniamarkdown/v0.2.0 -m "Ti-Soft.Avalonia.Markdown 0.2.0"`.
   Аннотация: инлайн-картинки + reference-ссылки в MarkdownView (парсер встроен), net8.0/Avalonia 12.1.2;
   проверено 300 тестов sln.
2. `git push origin avaloniamarkdown/v0.2.0`.
3. Мониторинг «Publish Avalonia.Markdown (NuGet)» (ubuntu-latest) → листинг
   `ti-soft.avalonia.markdown` → 0.2.0 → Release ассеты.

## Запрещено / стоп
- Правки кода/workflow (релизный этап — git/мониторинг; исключение — коммит шага 0).
- Force-push, переписывание истории, удаление тегов/веток; теги других пакетов.
- Красные проверки шага 0 или красный workflow → СТОП и сообщи.
- GitHub API rate-limit — ожидание/cache-buster, не паниковать; листинг NuGet может задерживаться.

## Отчёт
`.agent/report/markdown-x1-release-report.md`: хеш коммита X1, проверки с числами по проектам,
nuspec-состав, теги/хеши, статусы обоих workflow, листинги NuGet, ассеты Release.
Русский, без CJK. После приёмки супервизором — следующий этап по roadmap (X2 / U1).