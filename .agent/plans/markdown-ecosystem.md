# План программы: Markdown-экосистема Ti-Soft (канонический индекс)

Авторизация: пользователь (2026-12-31): «WPF контрол сейчас, затем оба пушим и публикуем. Затем
расширение парсера — максимально, но можно по-тихоньку. Проверить готовые решения WinForms/Android
без веб-движка; если нет — план создания». Принцип: **я — архитектор (задания/планы/шаги/приёмка,
команды не запускаю); исполнители — локальные модели (запускает пользователь); контроль — пользователь.**

## Потоки и статусы
| # | Поток | Артефакт | Статус |
|---|---|---|---|
| 1 | Avalonia.Markdown 0.1.0 (контрол+парсер) | `.agent/plans/avalonia-markdown.md`, отчёт task2 | **принято** (ed30e78, 259 тестов) |
| 2 | WPF.Markdown → **в пакете Ti-Soft.Markdown 0.2.0** (multi-target) | задание 6: отчёт `.agent/report/markdown-wpf-merge-task6-report.md`, коммит a40a483 | **ПРИНЯТО** (279/279, pack 3 TFM, тема-фикс LogicalName); следующий запуск — **task3 R3** |
| 3 | Релиз: **R2 = Avalonia.Markdown 0.1.0 — ОПУБЛИКОВАН** (тег/Release проверены; листинг NuGet ожидается); R3 = Ti-Soft.Markdown 0.2.0 (после приёмки задания 6) | `.agent/plans/avalonia-markdown-task3.md` (ред. 4); отчёт `.agent/report/avalonia-markdown-r2-report.md` | R2 принят; **следующий запуск — задание 6** |
| 2b | WinUI3/MAUI: исследование + порты пробелов | `.agent/plans/winui3-maui-port.md` | исследование done; WinUI3: Markdown/MaskedEdit/DataGridEx — пробелы; MAUI: только DataGridEx; фазы U1–U3/M1 pending (после релизов) |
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
1. Пользователь запускает **task3 R3** (`.agent/plans/avalonia-markdown-task3.md`): коммит планов →
   ff-merge feature/markdown-wpf-merge в main → пуш → тег markdown/v0.2.0 по одному → мониторинг
   «Publish Markdown (NuGet)» (windows) → листинг (существующий ID) → Release.
2. Перепроверка листинга Avalonia 0.1.0 (часы/сутки).
3. После обоих релизов: парсер X1 → WinUI3 U1 → U2 → gates U3/M1 (утверждено).

## Приёмка R2 (2026-12-31) — ПРИНЯТО, публикация завершена
- Тег avaloniamarkdown/v0.1.0: аннотированный, на 045a237 — проверено локально И на remote
  (ls-remote: tag-object a8c18da → 045a237). Пуш по одиноке в оба remote ✓.
- Workflow «Publish Avalonia.Markdown (NuGet)» run 52927622442: completed/success (отчёт исполнителя;
  Release-ассеты косвенно подтверждают полный прогон).
- GitHub Release — проверено супервизором LIVE (expanded_assets): nupkg 41.9KB + snupkg 16.2KB +
  bom.json 7.2KB, published 2026-12-31T08:00:35Z ✓.
- **Листинг NuGet: ожидается** (новый ID, фоновая валидация — часы; урок release-prep). Из сессии
  индекс недоступен (fetch failed/CDN timeout). НЕ сбой. Перепроверить через несколько часов:
  api.nuget.org/v3-flatcontainer/ti-soft.avalonia.markdown/index.json → 0.1.0; если через ~24ч пусто
  при зелёном workflow — пользователь смотрит Account → Packages на nuget.org.

## Приёмка задания 6 (2026-12-31) — ПРИНЯТО
- a40a483 на feature/markdown-wpf-merge (от 045a237): git mv 4 файлов в src/Markdown.Core/Wpf/
  (содержимое без изменений), csproj multi-target net10.0;net8.0;net8.0-windows + условный UseWPF +
  условные Compile/Page, PackageId Ti-Soft.Markdown и префикс markdown/v сохранены; src/Wpf.Markdown
  и publish-wpf-markdown.yml удалены; sln 22/22 пар; тесты/тестер перенаправлены; publish-markdown.yml
  windows-latest + оба тест-проекта; README слиты, «курсивый» исправлен (0 «курив»); namespace
  TiSoft.Wpf.Controls сохранён; парсер и другие пакеты не тронуты; CJK-скан чистый.
- **Ключевой фикс исполнителя (проверенная регрессия)**: WPF резолвит default style по ИМЕНИ
  manifest-ресурса — перенос Generic.xaml в Wpf/Themes/ дал ресурс wpf/themes/generic.baml и сломал
  применение темы (Template==null, тест падал 3/3). Фикс: явный LogicalName=themes/generic.baml на
  Page; подтверждено standalone-репро. **Факт в базу знаний для будущих WPF-портов.**
- Проверки исполнителя: build Release 0 ошибок; test sln **279/279** (119+20+60+22+13+24+21);
  pack Ti-Soft.Markdown.0.1.1-alpha.0.7: lib net10.0/net8.0/net8.0-windows7.0, тема только в windows,
  README внутри, зависимостей нет. После тега markdown/v0.2.0 версия станет 0.2.0.
- Инцидент (без последствий): при диагностике исполнитель временно обнулил файл брифа task6
  (нетракированный), восстановил и закоммитил; содержимое проверено.
- Листинг Avalonia 0.1.0: из сессии по-прежнему недоступен (fetch failed) — перепроверить позже
  (часы/сутки; Account → Packages у пользователя).

## Текущий этап: R3 (публикация Ti-Soft.Markdown 0.2.0)
- **Уточнение пользователя (2026-12-31)**: «Новый WPF публикуем обязательно. Просто под старым именем» —
  WPF-контрол входит в Ti-Soft.Markdown 0.2.0 (multi-target net10.0/net8.0/net8.0-windows; парсер
  совместим с 0.1.0; политика NuGet существующая, workflow publish-markdown.yml сохраняется).
  Отдельный Ti-Soft.Wpf.Markdown упраздняется (задание 6).
- 5c принято (045a237); R1 принят (main == origin/main == 045a237). Политика Avalonia создана.
- **Последовательность**: R2 (Avalonia 0.1.0, готов сейчас) → задание 6 (реструктуризация, ветка
  feature/markdown-wpf-merge) → приёмка → R3 (merge + markdown/v0.2.0). Один писатель в репо —
  исполнителей запускать последовательно.