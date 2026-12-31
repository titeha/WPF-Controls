using System.Windows;

[assembly: ThemeInfo(
    ResourceDictionaryLocation.None,
    ResourceDictionaryLocation.SourceAssembly)]

// Типы парсера Markdown (MarkdownDocument/блоки/инлайны) компилируются прямо в эту сборку
// из общих исходников src/Markdown.Core (shared-source). Зависимости от Ti-Soft.Markdown нет.
