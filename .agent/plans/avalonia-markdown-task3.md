# Задание 3 (ред. 4): публикация Avalonia.Markdown 0.1.0 (R2) + Ti-Soft.Markdown 0.2.0 (R3)

Решение пользователя (2026-12-31, уточнение): «Новый WPF публикуем обязательно. Просто под старым
имени» — WPF-контрол MarkdownView публикуется в составе существующего пакета **Ti-Soft.Markdown**
(multi-target, версия 0.2.0, реструктуризация — задание 6). Отдельный Ti-Soft.Wpf.Markdown не создаётся.
Avalonia — с префиксом: **Ti-Soft.Avalonia.Markdown** 0.1.0 (политика Trusted Publishing создана).
Пуш/теги/публикация разрешены пользователем явно.

Репозиторий / cwd: `W:/Projects/Windows/Ti-Soft.Wpf-Controls`
Ветка: `main` (HEAD **045a237**, проверен: main == feature/avalonia-markdown == origin/main).
R1 выполнен и принят (пуш ветки, ff-merge, пуш main в оба remote). Контекст:
`.agent/plans/markdown-ecosystem.md`, `.agent/plans/release-prep.md` (уроки релиза).

## R2 — шаги (исполнитель)

1. Убедиться: текущая ветка main, HEAD 045a237, дерево чистое, `git ls-remote origin main` совпадает.
2. Аннотированный тег на HEAD main:
   `git tag -a avaloniamarkdown/v0.1.0 -m "Ti-Soft.Avalonia.Markdown 0.1.0"`
   Тело аннотации (release notes): первый релиз Avalonia-контрола MarkdownView — рендеринг Markdown
   встроенным парсером (заголовки h1–h6, списки/задачи, код, цитаты, таблицы, картинки async+alt,
   ссылки); net8.0, Avalonia 12.1.2; самодостаточен (парсер shared-source, зависимость только Avalonia);
   проверено: 279 тестов sln, build 0/0, pack/nuspec.
3. **Пуш тега ПО ОДИНОКЕ**: `git push origin avaloniamarkdown/v0.1.0`
   (лимит GitHub: >3 тегов за пуш не триггерят workflow; урок release-prep).
4. Мониторинг workflow «Publish Avalonia.Markdown (NuGet)» (ubuntu): тесты → pack → SBOM →
   NuGet OIDC → push → GitHub Release. Статус через GitHub API (HTML кэшируется — cache-buster);
   при rate-limit — подождать/повторить, не паниковать. При сбое: снять лог шага, сообщить,
   НЕ перепушивать тег без подтверждения.
5. Листинг NuGet: `https://api.nuget.org/v3-flatcontainer/ti-soft.avalonia.markdown/index.json`
   → ожидается 0.1.0. Индексация нового ID может занимать часы (фоновая валидация) — если workflow
   зелёный (push принят), а листинга нет: зафиксировать, сообщить пользователю (Account → Packages
   на nuget.org), не считать сбоем pipeline.
6. GitHub Release: создан ботом, ассеты nupkg/snupkg/bom.json, версия 0.1.0.
7. Отчёт: `.agent/report/avalonia-markdown-r2-report.md` — тег/хеш, статус workflow, статус листинга,
   ассеты Release. Русский, без CJK.

## Запрещено / стоп
- Теги/публикация других пакетов (wpfmarkdown НЕ существует; прочие пакеты не трогать).
- Force-push, переписывание истории, удаление тегов/веток; правки кода/workflow (этап — git/мониторинг).
- Неожиданный сбой (красный workflow, отказ пуша) → остановиться и сообщить.

## R3 — публикация Ti-Soft.Markdown 0.2.0 (ПОСЛЕ приёмки задания 6 супервизором)

Предусловие: задание 6 ПРИНЯТО супервизором (2026-12-31, a40a483).
0. Закоммить незакоммиченные обновления планов `.agent/plans/*.md` (если есть) отдельным коммитом
   на feature/markdown-wpf-merge; затем checkout main → merge --ff-only feature/markdown-wpf-merge →
   push origin main (оба remote). При конфликте — стоп и сообщить.
Политика NuGet для Ti-Soft.Markdown уже существует (привязана к publish-markdown.yml — файл сохранён,
раннер сменился на windows, политика от раннера не зависит). Новых политик не требуется.

1. Аннотированный тег на HEAD main: `git tag -a markdown/v0.2.0 -m "Ti-Soft.Markdown 0.2.0"`.
   Аннотация: WPF-контрол MarkdownView в составе пакета (multi-target net10.0/net8.0/net8.0-windows;
   парсер совместим с 0.1.0; WPF zero-config тема; проверено 279 тестов, build 0/0).
2. Пуш тега ПО ОДИНОКЕ: `git push origin markdown/v0.2.0`.
3. Мониторинг workflow «Publish Markdown (NuGet)» (windows-latest): тесты → pack → SBOM → OIDC →
   push → Release. При сбое — лог шага, сообщить, не перепушивать без подтверждения.
4. Листинг: `https://api.nuget.org/v3-flatcontainer/ti-soft.markdown/index.json` → 0.2.0
   (существующий ID — индексация быстрее, но задержки возможны).
5. GitHub Release с ассетами; отчёт дополнить в `.agent/report/avalonia-markdown-r2-report.md`
   (секция R3) или отдельный `.agent/report/markdown-0.2.0-r3-report.md`.

## Примечание (бэклог, не входит в задание)
Опечатка «куривой»×2 в README Wpf.Markdown — исправляется в задании 6 при слиянии README.