using System.Windows;

// Атрибут ThemeInfo подсказывает WPF, где искать implicit-стили/шаблоны по умолчанию.
// UpDown берёт шаблон из Themes/Generic.xaml в той же сборке, поэтому второй
// аргумент — SourceAssembly. Без этого атрибута стиль из Generic.xaml не подключается
// и up.Template остаётся null (см. TemplateTests).
[assembly: ThemeInfo(
    ResourceDictionaryLocation.None,
    ResourceDictionaryLocation.SourceAssembly)]
