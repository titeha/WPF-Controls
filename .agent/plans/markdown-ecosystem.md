# План программы: Markdown-экосистема Ti-Soft (канонический индекс)

Авторизация: пользователь (2026-12-31): «WPF контрол сейчас, затем оба пушим и публикуем. Затем
расширение парсера — максимально, но можно по-тихоньку. Проверить готовые решения WinForms/Android
без веб-движка; если нет — план создания». Принцип: **я — архитектор (задания/планы/шаги/приёмка,
команды не запускаю); исполнители — локальные модели (запускает пользователь); контроль — пользователь.**

## Потоки и статусы
| # | Поток | Артефакт | Статус |
|---|---|---|---|
| 1 | Avalonia.Markdown 0.1.0 (контрол+парсер) | `.agent/plans/avalonia-markdown.md`, отчёт task2 | **принято** (ed30e78, 259 тестов) |
| 2 | WPF.Markdown → **в пакете Ti-Soft.Markdown 0.2.0** (multi-target) | задание 6: отчёт `.agent/report/markdown-wpf-merge-task6-report.md`, коммит a40a483 | **ПРИНЯТО + ОПУБЛИКОВАНО** (279/279, pack 3 TFM, тема-фикс LogicalName; R3 закрыт) |
| 3 | Релиз: **R2 Avalonia 0.1.0 + R3 Ti-Soft.Markdown 0.2.0 — ОПУБЛИКОВАНЫ, листинги подтверждены** | отчёты `.agent/report/avalonia-markdown-r2-report.md`, `markdown-0.2.0-r3-report.md` | **ЗАКРЫТО** (теги/Release/индексы NuGet проверены) |
| 2b | WinUI3/MAUI: исследование + порты пробелов | `.agent/plans/winui3-maui-port.md` | исследование done; WinUI3: Markdown/MaskedEdit/DataGridEx — пробелы; MAUI: только DataGridEx; фазы U1–U3/M1 pending (после релизов) |
| 4 | Расширение парсера X1→X4 | roadmap `.agent/plans/markdown-parser-extension.md`; бриф X1 `.agent/plans/markdown-x1-task.md`; отчёт `.agent/report/markdown-parser-x1-report.md` | **X1 ПРИНЯТ** (reference-ссылки + ImageInline, 176 markdown-тестов; работа не закоммичена → шаг 0 релиза); **релизный бриф готов: `.agent/plans/markdown-x1-release-task.md`** (markdown/v0.3.0 + avaloniamarkdown/v0.2.0) |
| 5 | WinForms: исследование + план создания | `.agent/plans/markdown-platforms.md` | **ОТЛОЖЕНО** решением пользователя (есть AntdUI); план (б) на полке |
| 6 | Android: исследование | `.agent/plans/markdown-platforms.md` | **закрыт**: Markwon; решением пользователя «пока не лезем» |
| 7 | WSL-проверка Avalonia (опционально до пуша) | `.agent/plans/avalonia-markdown-task4-wsl.md` | опционально; CI проверит на пуш |
| 8 | UpDown 0.2.0 (находки потребителя LLMScanHelper: StringFormat, дефолт Maximum, доки) | находки `.agent/plans/updown-0.2.0-findings.md`; бриф `.agent/plans/updown-0.2.0-task.md` | **ПРИНЯТО + ОПУБЛИКОВАНО** (супервизор LIVE 2027-01-01: индекс ti-soft.updown [0.1.0, 0.2.0]; GitHub Release updown/v0.2.0 — nupkg/snupkg/bom.json); запуск пользователем; после приёмки → батч C2 в LLMScanHelper |
| 9 | C2 (LLMScanHelper): миграция `mah:NumericUpDown` → `Ti-Soft.UpDown` 0.2.0 (39 контролов) | бриф `.agent/plans/c2-updown-migration-task.md`; отчёт LLMScanHelper `.agent/report/updown-c2-report.md` | **ПРИНЯТО** (1590c92 проверен: 39 ud:UpDown, 0 mah:NumericUpDown, пакет 0.2.0, гард NCpuMoe>0 + тест, 998 тестов, build 0/0); smoke GUI — вручную у пользователя; ветка не пушена (решение пользователя) |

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
1. Пользователь запускает **релиз X1** (`.agent/plans/markdown-x1-release-task.md`): шаг 0 — коммит X1 +
   полный sln build/test (ожидается **300**) + pack; затем ff-merge main, теги markdown/v0.3.0 и
   avaloniamarkdown/v0.2.0 ПО ОДИНОКЕ, мониторинг обоих workflow/листингов/Release.
2. C2: smoke GUI вручную у пользователя; пуш ветки feat/updown-migration-c2 — решение пользователя;
   C1/C3 (Markdown-миграция LLMScanHelper) — следующие батчи по их плану (решение пользователя).
3. Далее по утверждённому порядку: X2 → WinUI3 U1 → U2 → gates U3/M1.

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

## Приёмка R3 (2027-01-01) — ПРИНЯТО, оба релиза ЗАКРЫТЫ
- main == origin/main == 03c03fd (ff поверх a40a483; исполнитель сделал ff через update-ref, т.к. main
  был занят другим worktree .../Temp/wpf-main — worktree оставлен, не трогать без подтверждения).
- Тег markdown/v0.2.0 аннотированный, на 03c03fd, запушен в оба remote по одиноке — проверено.
- NuGet ti-soft.markdown: индекс [0.1.0, 0.2.0], CDN 200 (проверено исполнителем напрямую);
  GitHub Release markdown/v0.2.0 — проверено супервизором LIVE: nupkg 88.7KB + snupkg 42.4KB +
  bom.json (2027-01-01T04:48:46Z). Размер CDN (103891) > ассета — нормализация/подпись NuGet, не расхождение.
- **Avalonia 0.1.0 листинг ПОДТВЕРЖДЁН супервизором**: индекс [0.1.0].
- Итог: Ti-Soft.Avalonia.Markdown 0.1.0 + Ti-Soft.Markdown 0.2.0 (парсер + WPF MarkdownView) —
  опубликованы и доступны. Workflow-статусы через API не взяты (rate-limit), листинг+Release —
  достаточные доказательства полного прогона.

## Приёмка X1 + C2 (2027-01-01, супервизор, read-only)
**X1 — ПРИНЯТО с записями:**
- Фичи реализованы: reference-ссылки (full/collapsed/shortcut, двухходный разбор, нормализация меток,
  unresolved → литерал) + ImageInline (аддитивный AST); рендереры WPF (InlineUIContainer/Image) и
  Avalonia (Image+alt, фрагмент-стек). Новые тесты: 9 parser (MarkdownParserReferenceTests.cs) + 2 WPF + 2 Avalonia.
- **Изменение контракта (обоснованное)**: Parse_ImageAfterText_StaysInParagraph — старый тест фиксировал
  ограничение («парсер не знает про !»), X1 реализует инлайн-картинки по CommonMark → ожидание заменено
  на ImageInline (assert'ы сильнее: Url/AltText/Title). DepthTests — адаптация к internal-сигнатуре
  ParseInternal (+references), существующие assert'ы не тронуты. Удалённых тестов НЕТ (проверено diff).
- **Неточность отчёта**: заявлено «12 новых parser-тестов», фактически 9 [Fact] (128 = 119+9 ✓).
- Отклонения (записать для X3): двухходный парсинг (первый проход отбрасывается — перф-цена);
  определения собираются и из вложенных блоков (шире CommonMark — там только top-level).
- **Незавершено исполнителем**: работа X1 НЕ закоммичена (бриф требовал); полный sln-тест не прогнан
  (только markdown-подмножество 176). → шаг 0 релизного брифа: коммит + полный sln (ожидается 300).
- Runbook восстановления выполнен: stash pop, 5 файлов восстановлены, планы закоммичены (0e430c6).
- CJK-скан изменённых файлов: чисто.
**C2 — ПРИНЯТО:** 1590c92 на feat/updown-migration-c2 (LLMScanHelper): 39 ud:UpDown (37+2),
0 mah:NumericUpDown, Interval→Increment, Maximum="1000000"×2, Minimum="2" литерал, StringFormat сохранён,
PackageReference 0.2.0, гард NCpuMoe>0 + тест NCpuMoe_Zero_EmitsNothing; build 0/0, 998 тестов (997+1);
MahApps сохранён, C1/C3 не тронуты, NuGet.config не создавался. Smoke GUI не выполнялся (headless-среда) —
вручную у пользователя. Ветка не пушена — решение пользователя.

## Текущий этап: релиз X1 (markdown/v0.3.0 + avaloniamarkdown/v0.2.0)
- **Уточнение пользователя (2026-12-31)**: «Новый WPF публикуем обязательно. Просто под старым именем» —
  WPF-контрол входит в Ti-Soft.Markdown 0.2.0 (multi-target net10.0/net8.0/net8.0-windows; парсер
  совместим с 0.1.0; политика NuGet существующая, workflow publish-markdown.yml сохраняется).
  Отдельный Ti-Soft.Wpf.Markdown упраздняется (задание 6).
- 5c принято (045a237); R1 принят (main == origin/main == 045a237). Политика Avalonia создана.
- **Последовательность**: R2 (Avalonia 0.1.0, готов сейчас) → задание 6 (реструктуризация, ветка
  feature/markdown-wpf-merge) → приёмка → R3 (merge + markdown/v0.2.0). Один писатель в репо —
  исполнителей запускать последовательно.