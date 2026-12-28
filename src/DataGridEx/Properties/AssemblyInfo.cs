using System.Runtime.CompilerServices;
using System.Windows;

[assembly: ThemeInfo(
    ResourceDictionaryLocation.None,
    ResourceDictionaryLocation.SourceAssembly)]

// Типы фильтров перенесены в UI-agnostic сборку DataGridEx.Core (пакет Ti-Soft.DataGrid.Core).
// Проброс сохраняет бинарную совместимость потребителей, скомпилированных против старых версий.
[assembly: TypeForwardedTo(typeof(DataGridEx.FilterKind))]
[assembly: TypeForwardedTo(typeof(DataGridEx.FilterLogic))]
[assembly: TypeForwardedTo(typeof(DataGridEx.FilterValueItem))]
[assembly: TypeForwardedTo(typeof(DataGridEx.ColumnFilterState))]