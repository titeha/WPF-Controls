# План: порт в Avalonia (Ti-Soft.Avalonia.DataGridEx)

Авторизация: пользователь подтвердил объём («сделай ещё раз анализ, и сделай компоненты»).
Объём v1: **футер + колоночные фильтры** для DataGrid. Группировка/автоитоги/номера строк,
MaskedEdit, TreeDataGrid — вне объёма (MaskedTextBox в Avalonia встроенный).

## Повторный анализ (факты, источники)
- Avalonia stable = **12.2.2**; пакет Avalonia.Controls.DataGrid отстаёт: latest = **12.1.2**
  (nuspec: dependency Avalonia >= 12.1.0, TFM net8.0/net10.0). Docs требуют совпадения версий
  → фиксируем пару **Avalonia 12.1.2 + DataGrid 12.1.2**.
- DataGrid **deprecated** (только багфиксы); рекомендуют TableView (read-only) / TreeDataGrid (editing).
- Шаблон DataGrid (Themes/Fluent.xaml, репо AvaloniaUI/Avalonia.Controls.DataGrid, commit 1e12211):
  Grid `Auto,*,Auto,Auto` × `Auto,*,Auto`; части PART_TopLeftCornerHeader, PART_ColumnHeadersPresenter,
  PART_RowsPresenter (RowSpan=2/ColumnSpan=3 через стиль), PART_VerticalScrollbar, PART_HorizontalScrollbar,
  PART_FrozenColumnScrollBarSpacer, PART_BottomRightCorner, PART_DisabledVisualElement.
  Скролл внутри DataGridRowsPresenter (не общий ScrollViewer).
- `DataGrid.HorizontalOffset` — **internal**; `PART_HorizontalScrollbar.Value` публичный и синхронизирован
  (сеттер HorizontalOffset + ComputeScrollBarsLayout) → футер биндится к Value скроллбара.
- `DataGridCollectionView.Filter` (`Func<object,bool>`) + `Refresh()` — нативная фильтрация как ICollectionView.
- `DataGridColumn` — AvaloniaObject (attached свойства работают); `ActualWidth`, `IsFrozen`, `DisplayIndex` публичные.
  `DataGridColumnHeader.OwningColumn` — **internal** → UI фильтра встраиваем оборачиванием `column.Header`
  (сортировка заголовка уважает `e.Handled`, кнопка фильтра не триггерит сортировку).
- Раскладка заголовков (зеркало для футера): замороженные от 0, скроллящиеся от −HorizontalOffset,
  клип у замороженной кромки. WPF state machine спанов переносится с viewportStartX = frozenWidth.
- Context7 недоступен (quota exceeded) — анализ по официальным docs + исходникам DataGrid (web).
  Исходники локально: `.agent/tmp/avalonia-src/` (не в git).

## Решения
- База: **Avalonia DataGrid**, не TreeDataGrid: ближе к WPF-версии, нативный Filter, шаблон позволяет футер.
  Риск deprecated принят для v1 (багфиксы выходят; наша добавленная ценность — футер+фильтры).
- Mono-repo, отдельные пакеты: `Ti-Soft.DataGrid.Core` (логика) + `Ti-Soft.Avalonia.DataGridEx` (UI).
- Core: namespace `DataGridEx` сохраняется (типы переезжают без переименования); WPF-сборка получает
  `TypeForwardedTo` (бинарная совместимость потребителей). WPF-пакет тянет core как зависимость.
- Футер: subclass `DataGridEx : Avalonia.Controls.DataGrid` + собственный ControlTheme (копия Fluent-шаблона
  DataGrid + строка футера между строками и горизонтальным скроллом, как в WPF Generic.xaml).
- Фильтры: attached `DataGridFilter.Kind/State/InputFilter` на колонке; UI — `FilterHeader`
  (оборачивает Header: контент + кнопка с Flyout; Simple — TextBox под заголовком);
  фильтрация через `DataGridCollectionView` (оборачиваем ItemsSource, Filter = PassesAll, Refresh).
- Публикация NuGet — внешнее действие, НЕ выполняется без отдельного подтверждения (нужны политики
  trusted publishing от пользователя).

## Шаги
- **A1** Core-проект `src/DataGrid.Core` (FilterKind, FilterLogic, ColumnFilterState+FilterValueItem;
  net8.0, assembly DataGridEx.Core, package Ti-Soft.DataGrid.Core, MinVerTagPrefix datagridcore/v,
  InternalsVisibleTo DataGridEx.Tests). WPF: ProjectReference + TypeForwardedTo в AssemblyInfo.cs.
  Проверка: `dotnet build` sln + `dotnet test` sln = baseline 73.
- **A2** Avalonia-скелет: `src/Avalonia.DataGridEx` (net8.0, Avalonia 12.1.2 + DataGrid 12.1.2 + core ref,
  namespace TiSoft.Avalonia.Controls) + тестер `tests/Avalonia.DataGridEx.TestApp` (Avalonia.Desktop,
  FluentTheme + DataGrid Fluent.xaml). Добавить в sln. Проверка: build sln.
- **A3** Футер: DataGridFooterCell (ColumnIndex/ColumnSpan/IsHighlighted/SeparatorBrush),
  DataGridFooterPresenter (HorizontalOffset ← PART_HorizontalScrollbar.Value), DataGridFooterPanel
  (спан/заморозка), Themes/Fluent.xaml (ControlTheme DataGridEx с футером).
  Проверка: headless-тесты раскладки (Avalonia.Headless.XUnit) либо build + тестер.
- **A4** Фильтры: DataGridFilter (attached), FilterHeader (Flyout: поиск, галочки, даты, «Выбрать все»,
  «Очистить»; подсказки как в WPF), DataGridEx: оборачивание ItemsSource в DataGridCollectionView,
  автозаполнение Values, PassesAll через core FilterLogic. Проверка: headless-тесты фильтрации + build.
- **A5** CI: linux-джоб (core + Avalonia тесты) в ci.yml; windows-джоб собирает всё.
  Публикация per-package — отложена (внешнее действие, политики NuGet заводит пользователь).

## Baseline (до изменений)
- SDK 11.0.101 (global.json rollForward latestMajor). `dotnet build` sln: 0 ошибок.
- `dotnet test` sln: **73 зелёных** (DataGridEx.Tests 60 + MaskedEdit.Tests 13).

## Рекомендации моделей (каталог cloud, trial; все qualified=false — не готовы для критичных работ без проверки)
| Шаг | Тип/риск | Исполнитель | Ревью | Причина | Проверка | Стоп/эскалация |
|---|---|---|---|---|---|---|
| A1 | standard (бинарная совместимость) | qwen3.8-max (trial) | qwen3.8-max fresh session | перенос типов + forwarding | build+test 73 | падение тестов WPF |
| A2 | routine | qwen3.8-flash (trial) | diff-инспекция | скелет проектов | build | restore/version conflict |
| A3 | standard (layout-математика) | qwen3.8-max (trial) | qwen3.8-max fresh session | зеркалит upstream | headless layout tests | расходимость с шапкой |
| A4 | standard | qwen3.8-max (trial) | qwen3.8-max fresh session | UI+логика фильтра | headless filter tests | фильтрация ломает сорт/группы |
| A5 | routine | qwen3.8-flash (trial) | diff-инспекция | CI-конфиг | CI run | — |
Профиль: cloud. Текущая сессия выполняет работу сама; рекомендации — только запись, не диспетчеризация.

## Статус
- A1: **done** — core создан, типы перенесены (git mv, содержимое без изменений), WPF ProjectReference +
  TypeForwardedTo; `dotnet build` sln 0 ошибок, `dotnet test` sln 73 зелёных (60+13) — baseline сохранён.
- A2: **done** — src/Avalonia.DataGridEx (Avalonia 12.1.2 + DataGrid 12.1.2), тестер, headless-тесты
  (Avalonia.Headless.XUnit 12.1.2 = xunit v3 3.2.2 + runner.visualstudio 3.1.5 + Test.Sdk 18.13.0;
  атрибут AvaloniaTestApplication теперь в Avalonia.Headless; StyleInclude требует явный Source).
  Smoke-тест: тема резолвится, шаблон применяется, 5 строк генерируются. sln: 10 проектов,
  build 0 ошибок, test 74 зелёных (60+13+1). Прим.: `dotnet sln add` багует с папками решения —
  записи добавлены вручную.
- A3: **done** — DataGridFooterCell/Panel/Presenter + тема (шаблон DataGrid + строка футера между
  строками и h-scroll; фон футера непрозрачный, т.к. RowsPresenter RowSpan=2 заходит под футер).
  Offset ← PART_HorizontalScrollbar.Value; DisplayIndex — CLR-свойство → подписка на
  ColumnDisplayIndexChanged/ColumnReordered; DataTemplate в Avalonia 12 переехал в
  Avalonia.Markup.Xaml.Templates; ContentPresenter с Content=грид требует пустой шаблон
  через TargetNullValue. 8 headless-тестов: выравнивание, спаны, reorder, скролл, заморозка,
  пустой футер, видимость, smoke. Тестер: демо футера (Итого/Сумма/Позиций).
  sln build 0 ошибок, test **81** зелёный (60+13+8).
- A4: **done** — DataGridFilter (attached Kind/State/InputFilter; owner-класс не static —
  RegisterAttached не принимает static), FilterHeader (обёртка Header, Flyout с поиском/галочками/
  датами/подсказками; DataContext=State наследуется в Flyout — проверено UI-тестом;
  UpdateSourceTrigger=PropertyChanged есть в Avalonia 12; Watermark→PlaceholderText,
  GetTemplateChildren→GetTemplateDescendants; HeaderTemplate — IDataTemplate).
  Фильтрация через DataGridCollectionView.Filter (сеттер сам обновляет view), автозаполнение Values,
  PassesAll через core FilterLogic. Тестер: Kind на колонках (String/Number/Date/Simple).
  10 новых headless-тестов (каналы, диапазоны, галочки, делегат, wrap/unwrap, Flyout UI).
  sln clean build 0 ошибок/0 предупреждений, test **91** зелёный (60+13+18).
- A5: **done** — ci.yml: добавлен jobs.build-test-linux (ubuntu-latest): Release-сборка тестера +
  Release-тесты core/Avalonia; windows-джоб собирает весь sln (включая Avalonia).
  Проверено локально: YAML валиден, `dotnet build tests/Avalonia.DataGridEx.TestApp -c Release`
  0 ошибок, `dotnet test tests/Avalonia.DataGridEx.Tests -c Release` 18 зелёных.
  Фактический прогон CI на linux — при пуше (действие пользователя).
  Публикация NuGet отложена: нужны политики trusted publishing для новых пакетов
  (Ti-Soft.DataGrid.Core, Ti-Soft.Avalonia.DataGridEx) + publish-workflow по тегам — внешнее действие.

## Итоговая верификация
- `dotnet build` sln --no-incremental: 0 ошибок / 0 предупреждений.
- `dotnet test` sln: **91 зелёный** (DataGridEx.Tests 60 + MaskedEdit.Tests 13 + Avalonia.DataGridEx.Tests 18).
  Baseline WPF (73) сохранён без изменений; WPF-исходники контрола не правились (только csproj + TypeForwardedTo).
- `dotnet pack` (Release, локально, без публикации): Ti-Soft.DataGrid.Core, Ti-Soft.Avalonia.DataGridEx,
  Ti-Soft.DataGridEx — состав проверен: README внутри, зависимости корректны
  (Avalonia-пакет: core + Avalonia 12.1.2 + DataGrid 12.1.2, без WPF; WPF-пакет: core).
- Diff: только целевые изменения (перенос 3 файлов в core без правок содержимого, csproj/sln/AssemblyInfo,
  новые проекты, ci.yml, README). Артефакты pack — в gitignore-зоне artifacts/.

## Ограничения / риски
- База Avalonia DataGrid deprecated (багфиксы); альтернатива TreeDataGrid — возможный будущий порт.
- Группировка/автоитоги/номера строк WPF-версии в Avalonia v1 не портированы (объём плана).
- FooterCellStyle WPF не портирован (в Avalonia стилизация через ControlTheme/Styles).
- Версии Avalonia/DataGrid зафиксированы 12.1.2 (DataGrid отстаёт от Avalonia 12.2.2).

## Статус
- A1–A5: **done**. Next: коммит/пуш (решение пользователя); публикация — после настройки
  политик NuGet и publish-workflow для новых пакетов.

## A6: публикация (подготовка done, исполнение — после подтверждения пользователя)
- Готовы workflow (зеркало WPF-публикации): `.github/workflows/publish-datagridcore.yml`
  (windows, тесты DataGridEx.Tests = прямые тесты core, тег `datagridcore/v*`) и
  `.github/workflows/publish-avalonia-datagridex.yml` (ubuntu, headless-тесты, тег `avaloniadatagridex/v*`).
  YAML валиден; README обновлён. Локальные пакеты (не опубликованы): artifacts/package/release/
  Ti-Soft.DataGrid.Core 0.1.0-alpha.0.18, Ti-Soft.Avalonia.DataGridEx 0.1.0-alpha.0.18.
- Шаги релиза (порядок важен — core первый, зависимость WPF/Avalonia-пакетов):
  1. Пользователь: на nuget.org trusted-publishing политики для Ti-Soft.DataGrid.Core
     (workflow publish-datagridcore.yml) и Ti-Soft.Avalonia.DataGridEx (publish-avalonia-datagridex.yml),
     репо titeha/WPF-Controls; NUGET_USER уже задан.
  2. Коммит всех изменений (подтверждение пользователя).
  3. Тег `datagridcore/v0.1.0` + пуш (dual-push GitHub/GitFlic) → publish core.
  4. После приёма core: теги `avaloniadatagridex/v0.1.0` и `datagridex/v0.7.0` на том же коммите + пуш
     (MinVer вложит зависимость core 0.1.0 в оба пакета).
- Статус: ожидает подтверждения пользователя на коммит/пуш и создания политик NuGet.