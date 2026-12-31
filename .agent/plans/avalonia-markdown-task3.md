# Задание 3 (ред. 2): релиз ДВУХ пакетов — Ti-Soft.Avalonia.Markdown + Ti-Soft.Wpf.Markdown

Репозиторий / cwd: `W:/Projects/Windows/Ti-Soft.Wpf-Controls`
Ветка: `feature/avalonia-markdown` (Avalonia-пакет ed30e78 принят; WPF-пакет — задание 5,
коммит поверх; запускать это задание ПОСЛЕ приёмки задания 5 супервизором).
Контекст: `.agent/plans/avalonia-markdown.md`, `.agent/plans/markdown-ecosystem.md`,
`.agent/plans/release-prep.md` (уроки: теги пушить ПО ОДИНОКЕ; листинг NuGet может задерживаться на часы).

## R1 — пуш ветки и merge (выполнять сразу)

1. Если есть незакоммиченные изменения планов (`.agent/plans/avalonia-markdown*.md`) — закоммить их
   отдельным коммитом «План avalonia-markdown: приёмка и релизный этап» (только планы, ничего больше).
2. `git push -u origin feature/avalonia-markdown` (dual-push: GitHub + GitFlic настроены в remote).
3. Merge в main: `git checkout main && git merge --ff-only feature/avalonia-markdown`.
   Если ff невозможен — остановись и сообщи (не делать merge-коммит без подтверждения).
4. `git push origin main`.
5. Проверить: `git ls-remote origin main` = локальный main; CI запустился на пуш (linux-джоб теперь
   тестирует и Avalonia.Markdown).
6. **СТОП-ТОЧКА.** Отчёт: хеши, вывод пушей, статус CI. Дальше (R2) — только после подтверждения
   пользователя, что политика NuGet создана. НЕ ставить тег до подтверждения.

## Действие пользователя (между R1 и R2, вне задания исполнителя)

На nuget.org → Trusted Publishing: ДВЕ политики:
1. пакет **Ti-Soft.Avalonia.Markdown**, репо `titeha/WPF-Controls`, workflow `publish-avalonia-markdown.yml`;
2. пакет **Ti-Soft.Wpf.Markdown**, репо `titeha/WPF-Controls`, workflow `publish-wpf-markdown.yml`.
Repo-переменная `NUGET_USER` уже задана.

## R2 — теги и публикация (только после подтверждения пользователя о ДВУХ политиках)

1. Убедиться: main содержит коммиты обоих пакетов, дерево чистое.
2. Аннотированные теги на HEAD main:
   - `avaloniamarkdown/v0.1.0` — «Ti-Soft.Avalonia.Markdown 0.1.0»: первый релиз Avalonia-контрола
     MarkdownView (рендеринг Markdown встроенным парсером; net8.0, Avalonia 12.1.2);
   - `wpfmarkdown/v0.1.0` — «Ti-Soft.Wpf.Markdown 0.1.0»: первый релиз WPF-контрола MarkdownView
     (нативные Hyperlink-инлайны, картинки, task-items; net8.0-windows, без зависимостей).
   Тело аннотации: возможности + чем проверено (build 0/0, тесты sln с числами).
3. **Пуш тегов ПО ОДИНОКЕ**: сначала `git push origin avaloniamarkdown/v0.1.0`, дождаться зелёного
   workflow «Publish Avalonia.Markdown (NuGet)», затем `git push origin wpfmarkdown/v0.1.0`
   (лимит GitHub: >3 тегов за пуш не триггерят workflow; урок release-prep).
4. Мониторинг обоих publish-workflow через GitHub API (HTML кэшируется — cache-buster/API).
   При сбое — снять лог шага, сообщить, НЕ перепушивать тег без подтверждения.
5. Листинг NuGet (оба):
   - `https://api.nuget.org/v3-flatcontainer/ti-soft.avalonia.markdown/index.json` → 0.1.0;
   - `https://api.nuget.org/v3-flatcontainer/ti-soft.wpf.markdown/index.json` → 0.1.0.
   Индексация новых ID может занимать часы — если push принят (workflow зелёный), а листинга нет:
   зафиксировать, сообщить пользователю (Account → Packages на nuget.org), не считать сбоем pipeline.
6. GitHub Releases: оба созданы ботом с ассетами (nupkg/snupkg/bom.json).
7. Отчёт: теги/хеши, статусы workflow, статусы листинга, ассеты.

## Запрещено / стоп

- Force-push, переписывание истории, удаление тегов/веток без подтверждения.
- Публикация других пакетов (кроме двух указанных), правки кода/workflow (релизный этап — только git/мониторинг).
- Неожиданный сбой (конфликт merge, отказ пуша, красный workflow) → остановиться и сообщить.

## Конвенции

Русские сообщения коммитов/тегов/отчётов; без CJK-символов; отчёт сохранить в
`.agent/report/avalonia-markdown-task3-report.md`.