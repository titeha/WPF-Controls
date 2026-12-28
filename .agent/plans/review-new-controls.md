# План: ревью новых компонентов (DataGrid.Core, Avalonia.DataGridEx, Markdown.Core, UpDown)

Исправление находок F1–F9: см. `.agent/plans/fix-review-findings.md` (шаги S1–S7, локальные исполнители).

Статус: in_progress. Тип: анализ/ревью — файлы реализации НЕ меняются (единственная запись — этот план).

## Goal
Оценить качество незакоммиченных компонентов в рабочем дереве: наш Avalonia-порт
(`.agent/plans/avalonia-port.md`, A1–A5 done) и работу другой модели
(`.agent/plans/add-markdown-updown.md`: Markdown.Core + UpDown). Найти слабые места, проверить сборку/тесты, выдать отчёт.

## Constraints
- В дереве две чужие WIP-линии; ничего не коммитить, не откатывать, не править.
- Проверки: `dotnet build` sln, `dotnet test` sln (ожидаемый baseline из планов: 91 + 116 Markdown + новые UpDown).
- Публикация/пуш — вне объёма.

## Plan
- R1. Прочитать исходники UpDown (контрол + Generic.xaml + тесты). Проверка: список находок с файлами/строками.
- R2. Прочитать Markdown.Core (парсер, документ) и тесты. Проверка: находки (безопасность, границы, перенос из другого репо).
- R3. Прочитать Avalonia.DataGridEx (DataGridEx, DataGridFilter, FilterHeader, Footer*, Fluent.xaml) + DataGrid.Core + тесты. Проверка: находки (утечки подписок, layout, фильтрация).
- R4. Проверить csproj/sln/CI/README-согласованность (TFM, MinVer-префиксы, TypeForwardedTo, версии Avalonia). Проверка: расхождения зафиксированы.
- R5. `dotnet build` sln + `dotnet test` sln. Проверка: фактические числа против baseline планов.
- R6. Отчёт пользователю: находки по серьёзности, что проверено, что нет.

## Definition of Done
- Все новые исходники просмотрены; сборка и тесты реально запущены, результаты в отчёте.
- Слабые места перечислены с путями; ложных «проверено» нет.

## Executor Recommendation
Ревью выполняет текущая сессия (чтение + запуск проверок). Каталог из `avalonia-port.md`:
cloud trial qwen3.8-max / qwen3.8-flash, все qualified=false — для независимого ревью критичных мест
(layout/фильтрация) рекомендовать fresh-сессию сильной модели после отчёта; диспетчеризация не выполняется.

## Статус
- R1–R4: **done** — прочитаны UpDown (cs/xaml/csproj/тесты/README/TestApp), Markdown.Core (парсер целиком,
  модель, csproj, memo-тесты), Avalonia.DataGridEx (все 6 cs + Fluent.xaml + FilterTests), DataGrid.Core,
  sln (15 проектов, все новые включены), ci.yml, README, AssemblyInfo WPF (TypeForwardedTo на месте).
- R5: **done** — `dotnet build sln -c Release`: 0 ошибок / 0 предупреждений.
  `dotnet test sln -c Release --no-build`: **223 зелёных** (DataGridEx 60 + MaskedEdit 13 +
  Avalonia 18 + Markdown 116 + UpDown 16), 0 падений.
  ThemeInfo проверен бинарно: findstr ThemeInfoAttribute — есть только в DataGridEx.dll,
  в UpDown.dll и MaskedEdit.dll отсутствует (MaskedEdit без своего шаблона — ок; UpDown — баг).
- R6: **done** — отчёт в чате.

## Находки (итог ревью)
### Критично
- F1. **UpDown: нет `[assembly: ThemeInfo(...)]`** → WPF не найдёт Themes/Generic.xaml,
  контрол рендерится пустым (и в TestApp, и у потребителя NuGet). Тесты только логические — баг не ловят.
  Подтверждено: атрибут отсутствует в собранной UpDown.dll и в генерируемом AssemblyInfo.
### Существенно
- F2. **Avalonia DataGridEx.ApplyFilterView**: `_view` создаётся только при null; при смене
  ItemsSource с активным фильтром грид продолжает показывать строки СТАРОЙ коллекции
  (WPF-версия пересоздаёт view каждый вызов — регрессия порта). Теста на этот сценарий нет.
- F3. **Avalonia RefreshFilterValues**: `Comparer<object>.Default` бросает при смешанных/несравнимых
  типах колонки (краш в Dispatcher.Post); `seen.Contains` — O(n²); рефлексия ReadPath на каждую строку.
- F4. **MarkdownParser.ParseInlines**: рекурсия без лимита глубины (лимит 32 — только блоки);
  патологический вход (тысячи вложенных `*`) → StackOverflow/квадратичное время.
### Умеренно/мелко
- F5. Avalonia: подписки на state — анонимные лямбды, никогда не отписываются; `_subscribedStates`
  растёт; Reset в Columns.CollectionChanged подписывает колонки повторно без отписки (утечки/дубли).
  В WPF тот же паттерн SubscribeState — общая слабость.
- F6. UpDown: Minimum>Maximum не валидируется; `Value+Increment` может переполнить decimal;
  нет IsReadOnly/StringFormat/колеса мыши; фиксированный Height=24 в стиле.
- F7. MarkdownParser: устаревшая шапка «Не покрыто: картинки, setext, esc, hard break…» — всё покрыто;
  табы expanding в 4 пробела меняют содержимое code-блоков; «a|b\n---» ложно становится таблицей
  (GFM требует равного числа ячеек).
- F8. Инфра: корневой README не упоминает Markdown/UpDown; publish-workflow для них нет (P5 плана);
  LICENSE в корне отсутствует (README UpDown ссылается); `.serena/` не в .gitignore;
  Markdown.Core = net10.0 (потребители net8 не смогут; решение плана, но стоит multi-target).
- F9. Тесты UpDown не покрывают шаблон/commit текста/ValueChanged; CI-linux не гоняет Markdown-тесты.
