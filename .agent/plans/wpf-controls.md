# План: Ti-Soft.Wpf-Controls (объединяющее решение)

## Цель
Одно WPF-решение с несколькими независимыми пакетами; сейчас DataGridEx + MaskedEdit.
Мультиплатформа (Avalonia/MAUI/WinUI3) — позже, отдельными портами, не грузить WPF-пакеты.

## Сделано
- Mono-repo: проекты ПЕРЕНЕСЕНЫ внутрь (src/DataGridEx, src/MaskedEdit, tests/*), общий
  Directory.Build.props (один artifacts/), global.json, .gitignore, upstream/wpf.
- Решение Ti-Soft.Wpf-Controls.sln: 6 проектов (2 библиотеки + 2 теста + 2 тестера).
- csproj: MinVerTagPrefix per-package (datagridex/v, maskededit/v), локальные README пакетов,
  RepositoryUrl → github.com/titeha/WPF-Controls.
- CI: ci.yml (все тесты) + publish-datagridex.yml / publish-maskededit.yml (по тегу, OIDC, SBOM).
- Dual-push: origin fetch GitHub WPF-Controls, pushurl GitFlic wpf-controls + GitHub.
- Сборка 0 ошибок; тесты 45 + 13 = 58 зелёные.

## Решение пользователя (стратегия)
- Сейчас только WPF; Avalonia отдельно позже (Linux подтянется); MAUI/WinUI3 — когда WPF отлажен.
- Новые контролы накидывать в это решение отдельными пакетами.

## Дальше
- Добавлять новые контролы как отдельные проекты/пакеты.
- Порт Avalonia: общий core (MaskParser/FilterLogic) + Avalonia-head; затем MAUI/WinUI3.

## Публикация из mono-repo (done)
- Пользователь поправил политику DataGridEx (repo→WPF-Controls, workflow→publish-datagridex.yml)
  и создал политику MaskedEdit; переменная NUGET_USER на новом репо.
- Теги datagridex/v0.2.2 + maskededit/v0.1.0 запушены в оба; оба publish-прогона success.
- Пакеты Ti-Soft.DataGridEx 0.2.2 и Ti-Soft.MaskedEdit 0.1.0 приняты NuGet (индекс догоняет).
- Старые репо (DataGridEx/MaskedEdit) — архивировать после проверки, не удалять сразу.

## S14: номера строк + автоитоги + группировка
- Номера строк (done): ShowRowNumbers, LoadingRow → Header=index+1.
- Автоитоги (done): attached DataGridSummary.Operand (Sum/Count/Average/Min/Max), авто-ячейки в
  футере через CompositeCollection (FooterCells+AutoSummaryCells), пересчёт по отфильтрованным строкам;
  SummaryLogic + тесты. Свободный FooterTemplate (DataContext=грид, без цикла в логическом дереве).
  Левый угол футера = RowHeaderWidth. Идеи из ExtendedDataGrid (зеркальный грид для итогов) noted.
- Группировка (done): G1 панель+чипы+GroupDescriptions; G2 drag; фикс схлопывания — штатный GroupItem
  не имеет переключателя, задан ContainerStyle с Expander (+/-); плашки лесенкой (IndexToIndentConverter);
  промежуточные итоги по столбцам в строке группы (ShowGroupSubtotals + DataGridSummary.Operand,
  GroupSubtotalsText сам находит грид на Loaded). Операция per-column: Sum/Count/Average/Min/Max.
- Релизы: 0.3.0 (группировка база), 0.4.0 (схлопывание+лесенка+итоги). publish success.