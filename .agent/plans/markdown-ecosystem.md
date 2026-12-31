# План программы: Markdown-экосистема Ti-Soft (канонический индекс)

Авторизация: пользователь (2026-12-31): «WPF контрол сейчас, затем оба пушим и публикуем. Затем
расширение парсера — максимально, но можно по-тихоньку. Проверить готовые решения WinForms/Android
без веб-движка; если нет — план создания». Принцип: **я — архитектор (задания/планы/шаги/приёмка,
команды не запускаю); исполнители — локальные модели (запускает пользователь); контроль — пользователь.**

## Потоки и статусы
| # | Поток | Артефакт | Статус |
|---|---|---|---|
| 1 | Avalonia.Markdown 0.1.0 (контрол+парсер) | `.agent/plans/avalonia-markdown.md`, отчёт task2 | **принято** (ed30e78, 259 тестов) |
| 2 | WPF.Markdown 0.1.0 (контрол, порт рендерера LLMScanHelper) | task5/task5b; отчёты в `.agent/report/` | **ПРИНЯТО** (ea2dbb9: OnApplyTemplate+fallback, H4–H6, тест картинки, README; 279 тестов sln, 0 runtime-зависимостей) |
| 2b | WinUI3/MAUI: исследование + порты пробелов | `.agent/plans/winui3-maui-port.md` | исследование done; WinUI3: Markdown/MaskedEdit/DataGridEx — пробелы; MAUI: только DataGridEx; фазы U1–U3/M1 pending (после релиза) |
| 3 | Релиз ОБЕИХ пакетов (пуш/merge → 2 политики NuGet → теги по одному) | `.agent/plans/avalonia-markdown-task3.md` (ред. 2) | после приёмки потока 2 |
| 4 | Расширение парсера X1→X4 (инкрементально к CommonMark+GFM) | `.agent/plans/markdown-parser-extension.md` | roadmap готов; старт после релиза |
| 5 | WinForms: исследование + план создания | `.agent/plans/markdown-platforms.md` | **ОТЛОЖЕНО** решением пользователя (есть AntdUI); план (б) на полке |
| 6 | Android: исследование | `.agent/plans/markdown-platforms.md` | **закрыт**: Markwon; решением пользователя «пока не лезем» |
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

## Приёмка task5b (2026-12-31, read-only) — ПРИНЯТО
- ea2dbb9: OnApplyTemplate override + очистка fallback; H4/H5/H6=14/13/12 Bold; тест
  Image_NonHttp_Url_Use_Fallback_Alt_No_Image (имя в отчёте немного отличается — тест на месте, осмысленный);
  тест OnApplyTemplate_Moves_Content_From_Fallback_To_Part_Content (production-путь: Window.Show);
  корневой README; все планы закоммичены; дерево чистое; запрещённые файлы не тронуты.
- Проверки исполнителя: build Release 0 ошибок (NU1900 offline отдельно); test sln **279**
  (119+60+22+13+24+21+20); pack: ноль runtime-зависимостей (frameworkReference WPF).
- Мелочь: опечатка «Шблон» в комментарии — не блокер.
- Вердикт: WPF-пакет готов к релизу. **Добро на task3 R1.**

## Критерий приёмки «полноценный самодостаточный контрол» (требование пользователя, для ВСЕХ пакетов)
1. Установка пакета → использование контрола → работает: WPF — zero-config (тема автоматически
   через ThemeInfo/Generic.xaml); Avalonia — один идиоматический StyleInclude после базовой темы
   (стандарт платформы, как у Microsoft DataGrid), никаких других действий.
2. Никаких скрытых пререквизитов: парсер/логика встроены (shared-source), runtime-зависимости
   минимальны и объявлены; веб-движков нет.
3. Свойства биндятся ({Binding}/SetValue), перерисовка по смене; null/empty безопасны.
4. Copy-paste примеры в README РАБОТАЮТ (без литеральных \n в XAML-атрибутах — element-синтаксис
   или Binding); XML-док для IntelliSense; NuGet README; символы.
5. Работает в дизайнере/превьюере; ограничения v1 честно задокументированы.
6. Проверено тестами (структурные + интеграционные), build 0/0.
Аудит 2026-12-31: контролы соответствуют; README обоих пакетов содержали нерабочие примеры
(\n в атрибуте) → фикс task5c (`.agent/plans/avalonia-markdown-task5c-readme.md`) ДО релиза.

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
1. Пользователь запускает исполнителя: **task5c** (README-фиксы, быстро) → затем **task3 R1**
   (пуш/merge) + ДВЕ политики NuGet → подтверждение → **task3 R2** (теги по одному, мониторинг).
2. После релиза: парсер X1 → WinUI3 U1 → U2 → gates U3/M1 (утверждено пользователем).

## Текущий этап: релиз WPF + Avalonia
- Код обоих пакетов готов и принят (ed30e78 + cad2c4d + ea2dbb9 на feature/avalonia-markdown;
  279 тестов sln; build 0/0; pack проверен). Ожидается запуск исполнителя пользователем: task3 R1.
- Незакоммиченные планы (ecosystem/platforms/winui3-maui-port) — закоммитить в R1 шаг 1.