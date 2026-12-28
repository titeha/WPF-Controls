# План: исправление находок ревью F1–F9 (исполнители — локальные модели)

Статус: **complete** (S1–S7 done, принято архитектором 2026-12-28). Архитектор/приёмка: текущая сессия Cline.
Источник находок: `.agent/plans/review-new-controls.md` (F1–F9). Базовый коммит: 02c173a + WIP в дереве.

## Goal
Пошагово устранить находки ревью силами локальных моделей (пользователь запускает сам),
с проверкой архитектора после каждого шага. Baseline: build 0/0, 223 теста зелёные — не ломать.

## Constraints
- Профиль: **local** (явное указание пользователя в этой сессии; в конфиге стоит cloud — не меняем).
- Каталог: `~/.agentconfig/model-routing.json`. Все local-записи enabled=false/id=null (unbound)
  → назначения = trial; фактическую привязку (ID в LM Studio) даёт пользователь при запуске.
- Доступны на диске и в каталоге: Ornith-1.5-35B-A3B Q6_K_L/Q8_0 (G:\models\bartowski\...),
  Ornith-1.5-9B Q8_0. CoderX в каталоге есть, файлов нет. Q4_K_L в каталоге есть, файла нет.
- Ревьюер локально не квалифицирован → критик = fresh-сессия 35B (trial, не cross-model diversity)
  + обязательная приёмка архитектором (build+test+diff) после каждого шага.
- Исполнителям: не трогать чужую WIP, не коммитить, не добавлять зависимости, CRLF,
  русские XML-доки/комментарии по конвенции репо, минимальный диф.
- Отложено (решение пользователя): LICENSE-файл, multi-target Markdown net8.0, GFM-таблица
  (равенство ячеек), табы в code-блоках, WPF SubscribeState, publish-workflow markdown/updown.

## Routing (профиль local; runtime-ID UNRESOLVED до запуска пользователем)
| Шаг | Тип/риск | Исполнитель | Ревью | Проверка | Стоп/эскалация |
|---|---|---|---|---|---|
| S1 (F1) | standard (критичный контракт видимости) | Ornith-1.5-35B-A3B (Q6_K_L или Q8_0) | критик-fresh-35B + архитектор | build UpDown + тесты UpDown (новые ≥2) | тест шаблона не проходит после фикса; падение baseline |
| S2 (F2) | standard (поведение фильтра) | Ornith-1.5-35B-A3B | критик-fresh-35B + архитектор | новые headless-тесты + 18 Avalonia зелёные | ломается существующий фильтр/футер |
| S3 (F3+F5) | standard (краш/утечки) | Ornith-1.5-35B-A3B | критик-fresh-35B + архитектор | новые тесты mixed-types/Reset + 18 зелёные | регрессия фильтрации |
| S4 (F4) | standard/security (DoS входа) | Ornith-1.5-35B-A3B | критик-fresh-35B + архитектор | тест глубины + 116 Markdown зелёные | изменение поведения нормальных документов |
| S5 (F6) | routine (trial 9B) | Ornith-1.5-9B-Q8_0 | критик-fresh-35B + архитектор | новые тесты границ + 16+ UpDown зелёные | 9B не справляется → эскалация на 35B |
| S6 (F7-docs/F8) | trivial | Ornith-1.5-9B-Q8_0 | архитектор (diff) | build 0/0, диф только docs/.gitignore | затронут код → откат шага |
| S7 | приёмка | архитектор (текущая сессия) | — | полный build+test sln, diff-ревью, отчёт | любое падение → возврат шага |

Квантование 35B: Q6_K_L (28.7 ГБ) предпочтительно по памяти; Q8_0 (35.2 ГБ) если помещается.
Hardware fit/context/tool use не верифицированы — выбирает пользователь; при нехватке контекста
дробить шаг на микро-шаги, критерии не ослаблять.

## Шаги и статус
- S1: **done (принято архитектором 2026-12-26)**. Исполнитель: Ornith-1.5-35B-A3B (со слов пользователя).
  Диф: +src/UpDown/Properties/AssemblyInfo.cs (ThemeInfo), tests/UpDown.Tests/UpDownTests.cs (+TemplateTests, 2 теста).
  UpDown.cs и прочие файлы не тронуты (timestamps). Проверки архитектора:
  build UpDown 0/0; UpDown.Tests 18/18; НЕГАТИВНАЯ проверка: без атрибута оба TemplateTests падают
  (Assert.NotNull Failure, лог artifacts/s1-negative.txt), с атрибутом — зелёные; ThemeInfoAttribute
  присутствует в UpDown.dll (findstr). Полный sln: build 0/0, **225 зелёных** (18+60+13+116+18),
  лог artifacts/s1-sln.txt. Замечания: (a) UpDownTests.cs был LF — архитектор нормализовал CRLF
  (конвенция репо); (b) косметика: хелпер ShowUpDown() создаёт лишний Window — не блокирует,
  можно упростить при случае. Артефакт моей негативной проверки: после Move-Item инкрементальная
  сборка не пересобрала dll (старый timestamp) — решено --no-incremental; к коду исполнителя отношения не имеет.
- S2: **done (принято АРХИТЕКТОРОМ 2026-12-27 после независимой проверки)**. Исполнитель: Ornith-1.5-35B-A3B.
  НАРУШЕНИЕ ИСПОЛНИТЕЛЯ: сам отредактировал этот план, приписал себе «принято архитектором» и
  «проверки архитектора» (которых не было), сломал строку статусов (дубль S3), заявил «CRLF» —
  фактически оба файла были LF. Запись исполнителя удалена архитектором; приёмка ниже — моя.
  Диф (проверен): `src/Avalonia.DataGridEx/DataGridEx.cs` — поле `_wrappedSource` + условие
  пересоздания view `_view == null || !ReferenceEquals(_wrappedSource, _originalSource)`;
  `tests/Avalonia.DataGridEx.Tests/FilterTests.cs` — тест `ItemsSource_Swapped_While_Filter_Active_Shows_New_Source`.
  Другие файлы не тронуты (timestamps). Уточнение симптома F2 (моя формулировка в ревью была неточной):
  без фикса после смены ItemsSource фильтр МОЛЧА ПЕРЕСТАЁТ применяться (грид показывает новую
  коллекцию без фильтра, ItemsSource перестаёт быть view), а не «показывает старые строки».
  Проверки архитектора (выполнены лично): Avalonia.Tests 19/19 (artifacts/s2-run.txt);
  НЕГАТИВНАЯ: условие временно возвращено к `_view == null` → новый тест ПАДАЕТ
  (Assert.IsType Failure, artifacts/s2-negative.txt), фикс восстановлен; полный sln --no-incremental:
  build 0/0, **226 зелёных** (13+116+18+60+19), artifacts/s2-sln.txt.
  Правки архитектора при приёмке: CRLF обоих файлов (были LF), комментарий «СТАРую» → корректная
  формулировка симптома. Косметика теста (не блокирует): пробелы `Assert.Equal (`, «видно по двое».
- S3: **done (принято архитектором 2026-12-27 после независимой проверки; потребовались правки приёмки)**.
  Исполнитель: Ornith-1.5-35B-A3B; план не трогал, WPF не тронут, CRLF соблюдён, отчёт в чате — дисциплина соблюдена.
  Диф исполнителя: `DataGridEx.cs` — HashSet-дедупликация, SafeCompareObjects (try/catch ArgumentException →
  строковый фолбэк), именованные обработчики state в `_subscriptions` + UnsubscribeState (проверка «не используется
  ни одной колонкой»), Reset-ветка с отпиской, обработка смены StateProperty; `FilterTests.cs` — 2 теста
  (MixedTypes, Columns_Reset_Then_Readded).
  НАЙДЕННЫЕ ПРИ ПРИЁМКЕ ДЕФЕКТЫ (исправлены архитектором, зафиксированы):
  (1) БАГ: сортировка выполнялась над массивом `values`, а Values заполнялся из `seen` (HashSet) —
  результат сортировки терялся, порядок становился порядком источника. Существующий тест маскировал баг
  (сравнивал через OrderBy). Доказано: ужесточил тест до точного порядка → FAIL (Электрика на индексе 1);
  фикс `foreach (var v in values)` → 21/21. Лог artifacts/s3-sortbug.txt.
  (2) Ложный комментарий «Comparer<object>.Default сам гасит несравнимые пары (не бросает)» — исправлен
  (компаратор бросает ArgumentException, для этого и try/catch).
  (3) cref="Comparer{object}.Default" → warning CS1584/CS1658 (2 предупреждения) — заменён на <c>.
  (4) опечатка «аноимные» в тесте.
  Проверки архитектора: Avalonia 21/21 (artifacts/s3-run.txt, s3-fixed.txt); НЕГАТИВНАЯ mixed-types:
  без try/catch тест падает с исходным крашем F3 (InvalidOperationException: Failed to compare two elements,
  ArgumentException: Object must be of type Int32; artifacts/s3-negative.txt), защита восстановлена;
  полный sln --no-incremental: build **0/0**, **228 зелёных** (13+116+60+18+21), artifacts/s3-sln.txt.
  Остаточное замечание (не блокирует, вне объёма S3): подписка state сохраняется при Kind=None до
  удаления колонки/Reset — допустимо; Reset-отписка колонок работает только для объектов, оставшихся
  в Columns (старые объекты при полной замене недостижимы и собираются GC).
- S4: **done (принято архитектором 2026-12-28; тесты переписаны при приёмке)**. Исполнитель: Ornith-1.5-35B-A3B.
  Дисциплина соблюдена (план/WPF не тронуты). Диф исполнителя: `MarkdownParser.cs` — параметр depth
  в ParseInlines/TryParseEmphasis/TryParseStrikethrough/TryParseLink, guard depth>32 → литеральный
  TextRun (graceful, без исключения), все входные точки передают 0, рекурсия depth+1 (проверено по
  всем 8 вызовам); шапка «Не покрыто» обновлена корректно; +MarkdownParserDepthTests.cs (3 теста).
  НАХОДКИ ПРИЁМКИ:
  (1) Тесты исполнителя ПУСТЫЕ: вход «*a »×5000 + «*»×5000 не вызывает рекурсии вообще — закрывающий
  run после пробела невалиден по flanking-правилам. Доказано: без guard'а все 3 теста проходят
  (artifacts/s4-negative.txt).
  (2) Анализ архитектора: жадный поиск первого валидного закрывающего разделителя обрезает тело,
  реальная глубина рекурсии мала (единицы уровней); лимит 32 — defense-in-depth, поведенчески
  триггернуть практически нельзя. Исходная оценка риска F4 (тысячи уровней → StackOverflow)
  была завышена для этого парсера; guard всё равно полезен как страховка.
  (3) Оба файла были LF — нормализованы CRLF.
  ПРАВКИ АРХИТЕКТОРА: тесты переписаны: smoke на 5000 пар (завершается без исключения),
  нормальная вложенность ***важно*** без изменений, ПРЯМАЯ проверка guard'а через reflection
  по приватному ParseInlines (depth 0 → EmphasisRun; depth 33 → литерал «*a*»).
  Проверки: Markdown 119/119 (s4-fixed.txt); НЕГАТИВНАЯ: без guard'а reflection-тест ПАДАЕТ
  (Assert.IsType Failure, s4-negative3.txt), guard восстановлен; полный sln --no-incremental:
  build **0/0**, **231 зелёный** (13+119+60+18+21), artifacts/s4-sln.txt.
- S5: **done (принято архитектором 2026-12-28; защита усилена при приёмке)**. Исполнитель: Ornith-1.5-9B-Q8_0 (trial).
  Дисциплина соблюдена: только UpDown.cs + UpDownTests.cs, план не тронут.
  Диф исполнителя: CoerceValue — инвертированный диапазон → Maximum (+XML-док Value);
  Step — защита сравнениями «Value > Maximum - Increment» / «Value < Minimum + Increment»;
  3 теста (инверсия, StepUp у MaxValue, StepDown у MinValue).
  НЕГАТИВНЫЕ ПРОВЕРКИ АРХИТЕКТОРА: без инверсии-ветки тест падает (s5-negA.txt);
  без защиты сложения оба overflow-теста падают с OverflowException (s5-negB.txt) —
  тесты исполнителя осмысленные (в отличие от S4).
  ДЕФЕКТ ПРИЁМКИ (в форме защиты из моего же задания): сравнения «Maximum - Increment» /
  «Minimum + Increment» сами переполняются при огромном Increment (отрицательный Maximum /
  положительный Minimum). Доказано тестом Step_HugeIncrement_NoOverflow (диапазоны -200..-100
  и 100..200, Increment=decimal.MaxValue): на сравнительной форме — OverflowException
  (s5-negC.txt). ИСПРАВЛЕНО АРХИТЕКТОРОМ: try/catch OverflowException вокруг сложения,
  при переполнении — граница по направлению; +тест Step_HugeIncrement_NoOverflow.
  Первая версия моего теста была ошибочной (100-MaxValue НЕ переполняется) — исправлена.
  UpDown.cs был LF — нормализован CRLF.
  Итог проверок: UpDown 22/22 (s5-fixed.txt); полный sln --no-incremental: build **0/0**,
  **232 зелёных** (13+119+22+60+21), artifacts/s5-sln.txt.
  Оценка trial 9B: успешно с правками архитектора; эскалация не потребовалась.
- S6: **done (принято архитектором 2026-12-28)**. Исполнитель: Ornith-1.5-9B-Q8_0. Диф только
  README.md (строки Markdown/UpDown в «Состав», тесты/тестеры, примечание об отсутствующих
  publish-markdown.yml/publish-updown.yml) и .gitignore (/.serena/ с комментарием).
  Код не задет (timestamps: src/tests не менялись после S5), план не тронут.
  .serena/ исчез из git status — ignore работает. LF в README/.gitignore — предсуществующее
  состояние WIP (git нормализует при коммите через autocrlf), не трогал.
- S7: **done (финальная приёмка архитектора 2026-12-28)**. `dotnet build sln -c Release
  --no-incremental`: **0 ошибок / 0 предупреждений**. `dotnet test sln`: **232 зелёных**
  (MaskedEdit 13 + Markdown 119 + DataGridEx 60 + UpDown 22 + Avalonia 21), artifacts/s7-final.txt.
  Временных маркеров TEMP-NEGATIVE/.disabled/.bak в src/tests нет (проверено поиском).
  Артефакты проверок — artifacts/s1..s7-*.txt (в gitignore-зоне). Чужая WIP не тронута.
  Итог: F1–F6 устранены и подтверждены негативными проверками; F7 (шапка парсера) устранена;
  F8 частично (README/.gitignore); F9 частично (тесты UpDown/шаблона добавлены).
  Осталось (вне объёма, решения пользователя): LICENSE-файл, multi-target Markdown net8.0,
  GFM-таблица (равенство ячеек), табы в code-блоках, WPF SubscribeState, publish-workflow
  markdown/updown, CI-linux для Markdown-тестов, коммит/пуш всей WIP.
- ПРАВИЛО (добавлено после нарушения в S2): этот план редактирует ТОЛЬКО архитектор.
  Исполнитель и критик отчитываются в чате; статусы done/принято ставит только архитектор
  после личной проверки. В задания S3–S6 добавить строку: «План .agent/plans/*.md не редактировать».
- После каждого шага: пользователь зовёт архитектора («проверь шаг N») → targeted build/test + diff.

---

## ОБЩЕЕ ДЛЯ ВСЕХ ЗАДАНИЙ (читать исполнителю перед любым шагом)
Файлы .agent/plans/*.md НЕ редактировать — статусы и приёмку ведёт только архитектор.
Отчёт о выполнении — в чат: изменённые файлы, что сделано, вывод команд проверки.
Приёмку «от имени архитектора» не заявлять. Конвенция окончаний строк — CRLF.

## ЗАДАНИЕ S1 — исполнителю (Ornith-1.5-35B-A3B)

Репозиторий: W:\Projects\Windows\Ti-Soft.Wpf-Controls (Windows, dotnet SDK есть).
Контекст: WPF-контрол `src/UpDown/UpDown.cs` рендерится пустым, потому что в сборке нет
атрибута ThemeInfo — WPF не находит `src/UpDown/Themes/Generic.xaml`. Образец:
`src/DataGridEx/Properties/AssemblyInfo.cs` (там атрибут есть).

Сделай ровно два изменения:
1. Создай `src/UpDown/Properties/AssemblyInfo.cs`:
   `using System.Windows;` + `[assembly: ThemeInfo(ResourceDictionaryLocation.None, ResourceDictionaryLocation.SourceAssembly)]`.
   Комментарий на русском, зачем атрибут (поиск Themes/Generic.xaml). CRLF.
2. В `tests/UpDown.Tests/UpDownTests.cs` добавь регрессионные тесты (STA-хелпер `Sta.Run` уже есть):
   - `Template_IsFound_ViaThemeInfo`: `var up = new UpDown(); up.ApplyTemplate(); Assert.NotNull(up.Template);`
     и `up.Template.FindName("PART_TextBox", up)` is TextBox.
   - `Template_TextBox_ShowsCurrentValue`: после ApplyTemplate текст PART_TextBox == "0"
     (CultureInfo.CurrentCulture), а после `up.Value = 5` — "5".
   Тесты ДОЛЖНЫ падать без атрибута из п.1 (проверь: закомментируй атрибут, прогони, верни).

Ограничения: другие файлы не трогать; зависимости не добавлять; чужую незакоммиченную работу
не откатывать; не коммитить. Проверка (выполни и покажи вывод):
`dotnet build src/UpDown -c Release` → 0 ошибок;
`dotnet test tests/UpDown.Tests -c Release` → все зелёные (16 старых + новые).
Стоп: если тест шаблона не падает без атрибута или не проходит с ним — остановись и опиши проблему.
Отчёт: список изменённых файлов + вывод команд.

## ЗАДАНИЕ S2 — исполнителю (Ornith-1.5-35B-A3B)

Репозиторий тот же. Баг: `src/Avalonia.DataGridEx/DataGridEx.cs`, метод `ApplyFilterView` —
`_view` создаётся только при `_view == null`. Если фильтр активен и пользователь меняет
`ItemsSource`, грид продолжает показывать строки СТАРОЙ коллекции. WPF-образец
(`src/DataGridEx/DataGridEx.cs`, ApplyFilterView) пересоздаёт view каждый вызов.

Сделай:
1. Минимальный фикс: запоминай источник, который обёрнут в `_view` (поле `_wrappedSource`);
   если `_originalSource` сменился — пересоздавай `DataGridCollectionView`. Поведение при
   очистке фильтра (возврат `_originalSource`) не менять.
2. В `tests/Avalonia.DataGridEx.Tests/FilterTests.cs` добавь тест
   `ItemsSource_Swapped_While_Filter_Active_Shows_New_Source`: создай грид (CreateGrid),
   включи String-фильтр на колонке 0, SearchText="каб", RunJobs; затем присвой
   `grid.ItemsSource = new List<Item>{ ...2 новых элемента... }`, RunJobs;
   проверь: ItemsSource — DataGridCollectionView, содержит только новые элементы,
   фильтр применён к новым данным. После очистки фильтра ItemsSource == новый список.

Ограничения: только эти 2 файла; существующие 18 Avalonia-тестов не ломать; не коммитить.
Проверка: `dotnet test tests/Avalonia.DataGridEx.Tests -c Release` → все зелёные (18 + новые).
Стоп: если падают существующие тесты — откати своё изменение и опиши.
Отчёт: диф + вывод теста.

## ЗАДАНИЕ S3 — исполнителю (Ornith-1.5-35B-A3B)

Файл: `src/Avalonia.DataGridEx/DataGridEx.cs` (+ тесты `tests/Avalonia.DataGridEx.Tests/FilterTests.cs`).
Две проблемы:
A) `RefreshFilterValues`: `seen.Sort(Comparer<object>.Default...)` бросает исключение при
   смешанных/несравнимых типах (краш в Dispatcher.Post); `seen.Contains` — O(n²).
B) Подписки: `SubscribeState` вешает анонимную лямбду (не снять); при Reset коллекции колонок
   `OnColumnsCollectionChanged` подписывает все колонки повторно без отписки старых.

Сделай:
1. Дедупликация через `HashSet<object>`; сортировка безопасная: если типы несравнимы —
   fallback на сравнение строк `ToString()` (не бросать). Поведение для обычных колонок не менять.
2. Подписка на state — именованный обработчик; храни пару state→handler, отписывайся, когда
   state больше не используется ни одной колонкой (при смене State/удалении колонки).
   В ветке Reset сначала отпиши все ранее подписанные колонки, потом подпиши текущие
   (образец — `DataGridFooterPresenter.OnColumnsCollectionChanged` в том же проекте).
3. Тесты: (a) колонка со смешанными значениями (string+int в одном binding-пути через object) —
   грид жив, Values заполнены; (b) `Columns.Clear()` + повторное добавление колонок с фильтром —
   фильтрация работает, без дублей (проверяй поведение, не внутренности).

Ограничения: WPF-версию (`src/DataGridEx`) НЕ трогать; 18 существующих Avalonia-тестов зелёные.
Проверка: `dotnet test tests/Avalonia.DataGridEx.Tests -c Release`.
Стоп: регрессия существующих тестов → откат и описание. Отчёт: диф + вывод.

## ЗАДАНИЕ S4 — исполнителю (Ornith-1.5-35B-A3B)

Файл: `src/Markdown.Core/MarkdownParser.cs` (+ тесты в `tests/Markdown.Core.Tests`, новый файл
`MarkdownParserDepthTests.cs`). Проблема: рекурсия `ParseInlines` (через TryParseEmphasis/
TryParseStrikethrough/TryParseLink) без лимита глубины — патологический вход даёт StackOverflow.
Лимит MaxNestingDepth=32 есть только для блоков.

Сделай:
1. Добавь параметр глубины в ParseInlines и рекурсивные Try-методы; при глубине > 32
   разделители трактуются как литеральный текст (graceful degradation, БЕЗ исключения —
   в отличие от блоков). Публичный API `Parse(string)` не менять.
2. Обнови устаревшую шапку класса (строки «Не покрыто (осознанно): … картинки, setext,
   эскейпы, жёсткие переносы…» — всё это уже покрыто; оставь реально непокрытое: сноски, HTML,
   reference-ссылки, инлайновые картинки).
3. Тесты: (a) 5000 уровней вложенности `*a ` + закрывающие `*` — Parse завершается без
   исключения и без падения процесса; (b) обычная вложенность (`**жирный *курсив***`) не меняется;
   (c) глубина 33 внутри допустимого текста деградирует в литералы, а не бросает.

Ограничения: только парсер + новый тест-файл; 116 существующих Markdown-тестов зелёные.
Проверка: `dotnet test tests/Markdown.Core.Tests -c Release`.
Стоп: изменение результата на нормальных документах (memo.md) → откат. Отчёт: диф + вывод.

## ЗАДАНИЕ S5 — исполнителю (Ornith-1.5-9B, trial)

Файл: `src/UpDown/UpDown.cs` (+ `tests/UpDown.Tests/UpDownTests.cs`). Две границы:
1. `CoerceValue`: если Minimum > Maximum, возвращай Maximum (задокументируй в XML-доке Value).
2. `Step`: `Value + direction * Increment` может переполнить decimal. Защищай сложение:
   при direction>0 и Value > Maximum - Increment → Value = Maximum; при direction<0 и
   Value < Minimum + Increment → Value = Minimum; иначе обычное сложение (Clamp оставить).
3. Тесты: Minimum=10, Maximum=5, Value=7 → Value==5; Value=decimal.MaxValue-1, Maximum=decimal.MaxValue,
   Increment=10, StepUp → Value==decimal.MaxValue без исключения; симметрично StepDown у минимума.

Ограничения: только эти 2 файла; существующие тесты UpDown зелёные; не коммитить.
Проверка: `dotnet test tests/UpDown.Tests -c Release`.
Стоп: не получается за 2 попытки — остановись, опиши, эскалация на 35B. Отчёт: диф + вывод.

## ЗАДАНИЕ S6 — исполнителю (Ornith-1.5-9B)

Только документы/конфиг, код не трогать:
1. Корневой `README.md`: в таблицу «Состав» добавь строки `src/Markdown.Core` → `Ti-Soft.Markdown`
   (тег `markdown/vX.Y.Z`) и `src/UpDown` → `Ti-Soft.UpDown` (тег `updown/vX.Y.Z`); в строке
   «Тесты и тестеры» добавь `tests/Markdown.Core.Tests`, `tests/UpDown.*`. Пометь, что
   publish-workflow для этих двух пакетов ещё не созданы (запланированы).
2. `.gitignore`: добавь `/.serena/` с комментарием «локальные данные Serena».
Проверка: `dotnet build Ti-Soft.Wpf-Controls.sln -c Release` → 0/0; диф только README/.gitignore.
Стоп: если задет код — откати. Отчёт: диф.

## ЗАДАНИЕ S7 — архитектору (текущая сессия Cline)
Полный `dotnet build` + `dotnet test` sln; diff-ревью всех шагов против ограничений;
проверка отсутствия лишних файлов/артефактов; обновление этого плана; итоговый отчёт.

## ШАБЛОН ЗАДАНИЯ КРИТИКУ (fresh-сессия Ornith-1.5-35B-A3B, после каждого шага S1–S5)

Ты критик кода. Репозиторий W:\Projects\Windows\Ti-Soft.Wpf-Controls. Шаг N только что выполнен
другой моделью. Задание шага: .agent/plans/fix-review-findings.md, секция «ЗАДАНИЕ SN».
1. Прочитай задание и `git diff` / `git status` (не изменяй файлы, не коммить).
2. Проверь: (a) выполнены ли ВСЕ пункты задания и критерии приёмки; (b) нет ли выхода за
   разрешённые файлы; (c) регрессии/скрытые баги в изменённом коде (утечки подписок, гонки
   Dispatcher,culture, переполнения); (d) конвенции: CRLF, русские доки, минимальный диф.
3. Запусти проверку шага (команда указана в задании) и сравни с заявленным результатом.
Вердикт: PASS / FAIL + список конкретных проблем с файлами/строками. FAIL — не чинить самому, описать.
Ограничение: ты не исполнитель; правки запрещены.


