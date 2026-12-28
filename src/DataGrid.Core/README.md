# Ti-Soft.DataGrid.Core

Общая UI-agnostic логика колоночных фильтров DataGrid для портов Ti-Soft:

- `FilterKind` — тип фильтра колонки (String/Number/Date/Simple).
- `FilterLogic` — предикаты канала ввода (поиск, диапазоны `a..b` / `a-b`, даты, список значений).
- `ColumnFilterState` / `FilterValueItem` — UI-состояние фильтра (значения, галочки, команды), без логики фильтрации.

Потребители: `Ti-Soft.DataGridEx` (WPF), `Ti-Soft.Avalonia.DataGridEx` (Avalonia).
Пространство имён типов — `DataGridEx` (совместимость с WPF-пакетом).

## Лицензия

MIT — см. LICENSE в корне репозитория.