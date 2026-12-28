# Ti-Soft.Avalonia.DataGridEx

Avalonia `DataGrid` с расширениями Ti-Soft (кроссплатформенный порт `Ti-Soft.DataGridEx`):

- **Футер** — зафиксированная нижняя лента, синхронная с колонками по горизонтали,
  с объединением столбцов (`ColumnSpan`) и стилизацией.
- **Колоночные фильтры** — поиск, диапазоны (`10..20`, `10-20`, открытые границы),
  список значений с галочками; логика общая с WPF-пакетом (исходники `src/DataGrid.Core`
  компилируются прямо в сборку, пакет самодостаточен).

## Подключение

```xml
<PackageReference Include="Ti-Soft.Avalonia.DataGridEx" Version="..." />
```

Темы подключать в `App.axaml` **после** базовой темы DataGrid (порядок важен):

```xml
<Application.Styles>
  <FluentTheme />
  <StyleInclude Source="avares://Avalonia.Controls.DataGrid/Themes/Fluent.xaml"/>
  <StyleInclude Source="avares://TiSoft.Avalonia.DataGridEx/Themes/Fluent.xaml"/>
</Application.Styles>
```

## Использование

```xml
<ctl:DataGridEx ItemsSource="{Binding Rows}" AutoGenerateColumns="False"
                xmlns:ctl="using:TiSoft.Avalonia.Controls">
  <ctl:DataGridEx.Columns>
    <DataGridTextColumn Header="Наименование" Binding="{Binding Name}"
                        ctl:DataGridFilter.Kind="String"/>
    <DataGridTextColumn Header="Цена" Binding="{Binding Price}"
                        ctl:DataGridFilter.Kind="Number"/>
    <DataGridTextColumn Header="Дата" Binding="{Binding Date}"
                        ctl:DataGridFilter.Kind="Date"/>
  </ctl:DataGridEx.Columns>
  <ctl:DataGridEx.FooterCells>
    <ctl:DataGridFooterCell ColumnIndex="0" ColumnSpan="2" Content="Итого:" FontWeight="Bold"/>
    <ctl:DataGridFooterCell ColumnIndex="2" Content="{Binding TotalSum, StringFormat={}{0:N2}}"/>
  </ctl:DataGridEx.FooterCells>
</ctl:DataGridEx>
```

Фильтры: `Kind` = String (поиск + галочки), Number (диапазоны `10..20`, `10-20`, `..20`),
Date (диапазон дат + пикеры), Simple (строка под заголовком). Делегат `DataGridFilter.InputFilter`
делегирует канал ввода в код. Футер: `ColumnIndex` — колонка-якорь, `ColumnSpan` — объединение,
`IsHighlighted` — выделение, `IsFooterVisible` — видимость, `FooterTemplate` — свободный шаблон.

Примеры — в тестере `tests/Avalonia.DataGridEx.TestApp`.

## Лицензия

MIT — см. LICENSE в корне репозитория. Шаблон DataGrid в `Themes/Fluent.xaml` основан на
исходниках AvaloniaUI/Avalonia.Controls.DataGrid (MIT, .NET Foundation / AvaloniaUI).