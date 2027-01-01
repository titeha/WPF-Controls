# Статус 2027-01-01: приёмка UpDown S1–S4 + инцидент со stash + порядок восстановления

## Инцидент (без потерь)
Исполнитель UpDown S1–S4 перед своей работой стэшил незакоммиченные правки архитектора:
`stash@{0}: On feature/markdown-wpf-merge: updown-0.2.0: stash unrelated architect plan edits`.
В stash (проверено `git stash show --include-untracked --name-only`):
- tracked-правки: `.agent/plans/markdown-ecosystem.md` (приёмка R3, строка 8, Next),
  `.agent/plans/markdown-parser-extension.md` (версии X1: markdown/v0.3.0 + avaloniamarkdown/v0.2.0);
- untracked: `.agent/plans/markdown-x1-task.md` (бриф X1), `.agent/plans/updown-0.2.0-findings.md`
  (находки аудитора), `.agent/plans/updown-0.2.0-task.md` (бриф UpDown).
Код не пострадал (всё закоммичено). **Урок**: исполнителям запрещено стэшить/откатывать планы
архитектора; незакоммиченные планы — коммитить отдельным коммитом в начале работы.

## Runbook восстановления (ШАГ 0 следующего исполнителя в Ti-Soft.Wpf-Controls, до X1)
1. `git stash pop` (ожидаются 5 файлов выше; при конфликте — стоп и сообщи, не разрешать молча).
2. Проверить наличие всех 5 файлов; CJK-скан планов.
3. Влить статусы из этого файла в `markdown-ecosystem.md` (строка 8 UpDown: ПРИНЯТО+ОПУБЛИКОВАНО;
   строка 9 C2: бриф готов; приёмка R3 уже в stash-версии) — без дублирования.
4. Закоммитить ВСЕ планы `.agent/plans/*.md` отдельным коммитом «Планы: восстановление после stash +
   статусы UpDown 0.2.0 / C2 / X1» на текущей ветке (или main, если работа на main).
5. Далее — X1 по восстановленному брифу `.agent/plans/markdown-x1-task.md` (ветка feature/markdown-x1
   от main; baseline после UpDown: **287** тестов, не 279 — обновить ожидание в брифе).
6. Этот файл-заметку сохранить как запись инцидента (не удалять).

## Приёмка UpDown S1–S4 (2027-01-01, супервизор, read-only) — ПРИНЯТО, публикация ПОДТВЕРЖДЕНА
- main == origin/main == **30aca95** (ff от 03c03fd через update-ref; worktree .../Temp/wpf-main не тронут);
  тег **updown/v0.2.0** аннотированный → 30aca95, запушен в оба remote по одиноке — проверено.
- Код проверен: StringFormat DP + OnStringFormatChanged→SyncText; FormatValue: null/пусто→как было,
  иначе ToString(format, CurrentCulture) + try/catch FormatException→fallback; Maximum default
  **decimal.MaxValue**; Minimum 0 не менялся. README: StringFormat + Ограничения (F3–F5, Minimum) +
  Изменения 0.2.0. Scope: ровно 3 файла (UpDown.cs, README, UpDownTests.cs), другие пакеты не тронуты.
- Проверки исполнителя: build 0 ошибок (NU1900 offline отдельно); test sln **287** (279+8;
  UpDown.Tests 30, фиксация ru-RU WithCulture); pack без зависимостей, README внутри;
  контрольные сценарии аудитора покрыты STA-тестами («3,00»/«0,80», 500/1e9 не клампятся, Minimum="2").
- **NuGet — проверено супервизором LIVE**: индекс ti-soft.updown [0.1.0, 0.2.0];
  GitHub Release updown/v0.2.0 — ассеты nupkg 12.4KB + snupkg 11.6KB + bom.json (2027-01-01T12:20:26Z).
- Workflow run 53137464936 success (отчёт исполнителя). **C2 разблокирован.**

## Приёмка R3 (дубль ключевых фактов; полная версия в stash-правках ecosystem)
- Ti-Soft.Markdown 0.2.0 опубликован: тег markdown/v0.2.0 → 03c03fd, main запушен;
  NuGet индекс [0.1.0, 0.2.0] + CDN 200 (исполнитель), Release проверен супервизором LIVE
  (nupkg 88.7KB + snupkg + bom.json). Avalonia 0.1.0 листинг подтверждён супервизором [0.1.0].
- Оба Markdown-релиза ЗАКРЫТЫ.

## C2 (LLMScanHelper) — бриф готов
`.agent/plans/c2-updown-migration-task.md` (cwd LLMScanHelper; канонический план миграции там:
`.agent/plans/ti-soft-controls-migration.md`, секция C2). Запускает пользователь; можно параллельно
с X1 (разные репо). После C2 — приёмка супервизором по отчёту LLMScanHelper.