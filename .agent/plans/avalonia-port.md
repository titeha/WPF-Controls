# План: порт в Avalonia (Ti-Soft.Avalonia.Controls)

## Проверка наличия (документация Avalonia, Context7)
- MaskedTextBox: В Avalonia ЕСТЬ встроенный (Avalonia.Controls.MaskedTextBox: Mask/PromptChar/AsciiOnly).
  → НЕ портируем наш MaskedEdit (он закрывает дыру только в WPF).
- DataGrid: есть (Avalonia.Controls.DataGrid, отдельный пакет), но БЕЗ футера и БЕЗ колоночных
  фильтров; помечен deprecated (рекомендуют TreeDataGrid/TableView). → везём футер+фильтры.

## Объём порта
- Только футер + фильтры для DataGrid (добавленная ценность).
- Общий core без UI: вынести FilterLogic (и при необходимости MaskParser) в net8-проект без WPF,
  переиспользовать в WPF и Avalonia.
- Avalonia-проекты — отдельные пакеты (Ti-Soft.Avalonia.*), не грузят WPF-потребителей.

## Открытые решения
- База: Avalonia DataGrid (deprecated, но близок к WPF) vs TreeDataGrid (modern). Выбрать.
- Отдельный репо/решение для Avalonia или проекты внутри mono-repo (отдельные пакеты).

## Инкременты (после подтверждения)
- A1: core-проект (FilterLogic) + ссылка из WPF.
- A2: Avalonia-решение/проекты + тестер (Avalonia.Desktop).
- A3: футер для Avalonia DataGrid.
- A4: фильтры (переиспользуют core).
- A5: CI (linux+windows) + публикация per-package.

## Статус
- Исследование выполнено; ждём подтверждения объёма и выбора базы.