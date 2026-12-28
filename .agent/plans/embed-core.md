# План: встроить DataGrid.Core в оба UI-пакета (без отдельного пакета)

Статус: complete. Авторизация: запрос пользователя «чтобы ядро было вкомпилено… отдельного пакета не формировать».
Решение архитектора: shared-source (Compile Include Link), НЕ ILMerge и НЕ общий DLL в двух пакетах.
Ветка main (9adb4a3). Типы не публиковались в отдельном пакете (тегов нет) — откат дешёвый.

## Goal
Типы фильтра компилируются в DataGridEx.dll и TiSoft.Avalonia.DataGridEx.dll;
пакет Ti-Soft.DataGrid.Core не публикуется; TypeForwardedTo удалён (бинарная совместимость
с опубликованными 0.6.x восстанавливается — типы снова в DataGridEx.dll).

## Plan
- E1. DataGridEx.csproj: ProjectReference → Compile Include ../DataGrid.Core/*.cs (Link);
  AssemblyInfo.cs: убрать TypeForwardedTo (ThemeInfo оставить). Проверка: build+test WPF.
- E2. Avalonia.DataGridEx.csproj: то же. Проверка: build+test Avalonia.
- E3. DataGrid.Core.csproj: IsPackable=false (проект остаётся в sln как контейнер исходников);
  удалить publish-datagridcore.yml. Проверка: sln build.
- E4. Документация: корневой README (состав/CI/порядок релиза), DataGrid.Core README,
  Avalonia README. Проверка: диф только docs.
- E5. Полные build+test (232), pack WPF+Avalonia: nuspec без core-зависимости, типы внутри сборок.
- E6. Коммит + пуш main (в рамках одобренного потока). Обновить release-prep (инструкция релиза).

## Definition of Done
232 теста; пакеты самодостаточны; отдельного core-пакета нет; документация согласована; запушено.

## Executor Recommendation
Текущая сессия (прямой запрос пользователя); ревью — собственные проверки build/test/pack/nuspec.

## Статус
- E1–E4: **done** — csproj WPF/Avalonia: Compile Include Link вместо ProjectReference;
  TypeForwardedTo удалён (ThemeInfo сохранён); core IsPackable=false; publish-datagridcore.yml удалён;
  README корневой/core/Avalonia согласованы (включая примечание про extern alias).
- E5: **done** — build sln --no-incremental 0/0; test sln **232 зелёных** (artifacts/embed-test.txt);
  pack: Ti-Soft.DataGridEx deps=пусто, Ti-Soft.Avalonia.DataGridEx deps=Avalonia 12.1.2+DataGrid 12.1.2
  (core отсутствует); ColumnFilterState присутствует в обеих dll; строк TypeForwardedTo/DataGridEx.Core
  в DataGridEx.dll нет (findstr exit=1).
- E6: **done** — коммит 3347913 на main, запушен в GitHub и GitFlic (9adb4a3..3347913,
  artifacts/push-embed.txt), дерево чистое. release-prep.md обновлён (core-политика/тег не нужны).

Статус: **complete**.
