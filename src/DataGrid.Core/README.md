# DataGrid.Core (общие исходники, не пакет)

Общая UI-agnostic логика колоночных фильтров DataGrid для портов Ti-Soft.
**Отдельным NuGet-пакетом не публикуется**: файлы компилируются прямо в сборки
`Ti-Soft.DataGridEx` (WPF) и `Ti-Soft.Avalonia.DataGridEx` (Avalonia) через
`<Compile Include="..\DataGrid.Core\*.cs" Link="Core\..." />` (shared-source).
Типы доступны потребителям в пространстве имён `DataGridEx` внутри каждого UI-пакета.

Состав:

- `FilterKind` — тип фильтра колонки (String/Number/Date/Simple).
- `FilterLogic` — предикаты канала ввода (поиск, диапазоны `a..b` / `a-b`, даты, список значений).
- `ColumnFilterState` / `FilterValueItem` — UI-состояние фильтра (значения, галочки, команды), без логики фильтрации.

Потребители: `Ti-Soft.DataGridEx` (WPF), `Ti-Soft.Avalonia.DataGridEx` (Avalonia).
Пространство имён типов — `DataGridEx`. В WPF-сборке типы живут внутри `DataGridEx.dll`,
как в опубликованных версиях 0.6.x (бинарная совместимость сохранена).

Примечание: при одновременной установке обоих UI-пакетов в одно приложение (экзотика:
WPF+Avalonia в одном процессе) типы `DataGridEx.*` окажутся в двух сборках —
разрешайте неоднозначность через `extern alias`.

## Лицензия

MIT — см. LICENSE в корне репозитория.