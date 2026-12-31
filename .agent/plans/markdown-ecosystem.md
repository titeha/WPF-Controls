# План программы: Markdown-экосистема Ti-Soft (канонический индекс)

Авторизация: пользователь (2026-12-31): «WPF контрол сейчас, затем оба пушим и публикуем. Затем
расширение парсера — максимально, но можно по-тихоньку. Проверить готовые решения WinForms/Android
без веб-движка; если нет — план создания». Принцип: **я — архитектор (задания/планы/шаги/приёмка,
команды не запускаю); исполнители — локальные модели (запускает пользователь); контроль — пользователь.**

## Потоки и статусы
| # | Поток | Артефакт | Статус |
|---|---|---|---|
| 1 | Avalonia.Markdown 0.1.0 (контрол+парсер) | `.agent/plans/avalonia-markdown.md`, отчёт task2 | **принято** (ed30e78, 259 тестов) |
| 2 | WPF.Markdown 0.1.0 (контрол, порт рендерера LLMScanHelper) | бриф task5; отчёт `.agent/report/wpf-markdown-task5-report.md`; фиксы — **task5b** | **принято частично** (cad2c4d): фиксы OnApplyTemplate/H4–H6/тест картинки/README — задание `.agent/plans/avalonia-markdown-task5b-wpf-fixes.md`, запуск пользователем |
| 3 | Релиз ОБЕИХ пакетов (пуш/merge → 2 политики NuGet → теги по одному) | `.agent/plans/avalonia-markdown-task3.md` (ред. 2) | после приёмки потока 2 |
| 4 | Расширение парсера X1→X4 (инкрементально к CommonMark+GFM) | `.agent/plans/markdown-parser-extension.md` | roadmap готов; старт после релиза |
| 5 | WinForms: исследование + план создания | `.agent/plans/markdown-platforms.md` | исследование done; **решение пользователя**: AntdUI (готовый, Apache-2.0, GDI) vs свой Ti-Soft.WinForms.Markdown (план готов) |
| 6 | Android: исследование | `.agent/plans/markdown-platforms.md` | **закрыт**: Markwon (Apache-2.0, нативный TextView, без WebView) — готовое решение есть |
| 7 | WSL-проверка Avalonia (опционально до пуша) | `.agent/plans/avalonia-markdown-task4-wsl.md` | опционально; CI проверит на пуш |

## Приёмка WPF (task5, 2026-12-31, read-only инспекция)
- Принято: csproj (net8.0-windows/UseWPF, shared-source embed, ноль runtime-зависимостей, MinVer
  wpfmarkdown/v), workflow (windows-latest, зеркало), sln 23/23 пар, 18 STA-тестов, тестер,
  Hyperlink+RequestNavigate→Process.Start реализован, картинки Image+BitmapImage+ImageFailed→alt.
  OnPropertyChanged→Render (биндинг работает — урок Avalonia учтён). Запрещённые файлы не тронуты.
- Дефекты/пробелы (→ task5b): (1) нет override OnApplyTemplate — контент из fallback может не
  попасть в PART_Content при позднем применении шаблона (реальный баг); (2) H4–H6 без шкалы
  размеров (бриф: H1–H6); (3) нет теста fallback картинки; (4) корневой README не обновлён;
  (5) полный sln-тест (277) не прогнан — только свои 18; (6) неточности отчёта: планы заявлены
  коммиченными, но не закоммичены; «ссылки без навигации» — навигация есть (не вызывается в тестах).
- Вердикт: принято частично; после task5b и приёмки — добро на task3 R1.

## Последовательность
1. Пользователь запускает исполнителя с **task5** (WPF-контрол) → отчёт → приёмка архитектором.
2. Пользователь запускает **task3 R1** (пуш ветки/merge main) → параллельно создаёт ДВЕ политики
   NuGet (Ti-Soft.Avalonia.Markdown → publish-avalonia-markdown.yml; Ti-Soft.Wpf.Markdown →
   publish-wpf-markdown.yml) → подтверждает → **task3 R2** (теги avaloniamarkdown/v0.1.0 и
   wpfmarkdown/v0.1.0 по одному, мониторинг).
3. После релиза: бриф **X1** (reference-ссылки + инлайн-картинки) → фазы X2–X4 по roadmap.
4. WinForms: решение пользователя (AntdUI vs свой); при «свой» — бриф W1 (AST→RTF + RichTextBox).

## Ключевые факты (проверено)
- Парсер общий (shared-source), ноль runtime-зависимостей; веб-движков нет нигде в src (grep подтвердил).
- WPF-рендерер-референс: LLMScanHelper/UI/LlmScanHelper.UI.Windows/Rendering/MarkdownTextRenderer.cs
  (309 строк, TextBlock.Inlines, нативный Hyperlink; картинки — заглушка, улучшить в task5).
- WPF богаче Avalonia для инлайн-ссылок (Hyperlink в потоке, без стека фрагментов).
- Baseline тестов sln: 259 (119+60+21+22+13+24).
- Уроки release-prep: теги пушить по одному; листинг NuGet новых ID может задерживаться на часы;
  GitHub API rate-limit (мониторинг через API/cache-buster).

## Next
Пользователь запускает **task5b** (фиксы WPF) → отчёт → приёмка → task3 R1 (пуш/merge) + 2 политики
NuGet → R2 (теги по одному).