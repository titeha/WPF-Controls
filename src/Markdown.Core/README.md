# Ti-Soft.Markdown

Лёгкий Markdown-парсер для .NET без внешних зависимостей + WPF-контрол `MarkdownView`.

Извлечён из проекта [LLM Scan Helper](https://github.com/titeha/LLMScanHelper)
(там использовался для отображения памяток в приложениях на WPF и Avalonia) и теперь доступен как
самостоятельный пакет. Парсер — platform-neutral (multi-target `net10.0` / `net8.0`), WPF-контрол
`MarkdownView` компилируется в ту же сборку только для `net8.0-windows` и подключается
автоматически (zero-config тема).

## Возможности парсера

- **Блоки**: заголовки (`#`…`######` и setext `===`/`---`), абзацы, списки
  (маркированные, нумерованные, задачи `- [ ]`/`- [x]`), цитаты (`>`), код
  (fenced ``` / ~~~ и с отступом в 4 пробела), GFM-таблицы, блочные картинки
  `![alt](url)`, тематические разделители.
- **Инлайн**: **полужирный**, *курсив*, `код`, [ссылки](url) с title,
  ~~зачёркивание~~, автолинки `<https://…>` и `<user@host>`, backslash-эскейпы,
  жёсткие переносы (два пробела или `\` в конце строки).
- **Stateless и предсказуем**: статический парсер, ограничение глубины вложенности
  (32), табы раскрываются в 4 пробела.
- **Ноль зависимостей**: net10.0 / net8.0, только стандартная библиотека.

## Установка

```text
dotnet add package Ti-Soft.Markdown
```

## Парсер (все платформы)

```csharp
using Markdown.Core;

MarkdownDocument doc = MarkdownParser.Parse("# Заголовок\n\nТекст **жирный**.");

foreach (MarkdownBlock block in doc.Blocks)
{
    // Отображайте блоки средствами своего UI-фреймворка.
}
```

Результат — дерево неизменяемых records (`MarkdownDocument` → блоки → инлайн-раны),
которое потребитель отображает на элементы UI. Парсер не зависит от какого-либо
UI-фреймворка и пригоден для повторного использования в других проектах.

## WPF-контрол `MarkdownView` (net8.0-windows)

WPF-контрол рендерит Markdown в визуальное дерево поверх встроенного парсера. Зависимостей нет —
парсер вшит в сборку (shared-source). Свойство `Markdown` (string?), при изменении (в т.ч. через
`{Binding}` или `SetValue`) дерево перестраивается автоматически.

### Вариант 1 — синтаксис элементов (Markdown с реальными переносами строк)

```xml
<Window xmlns:md="clr-namespace:TiSoft.Wpf.Controls;assembly=Markdown.Core"
        xmlns:sys="clr-namespace:System;assembly=System.Runtime">
    <md:MarkdownView>
        <md:MarkdownView.Markdown>
            <sys:String xml:space="preserve"># Привет

Это **жирный**, *курсив* и [ссылка](https://example.com).
        </sys:String>
    </md:MarkdownView.Markdown>
</md:MarkdownView>
</Window>
```

Элемент `sys:String xml:space="preserve"` сохраняет переносы строк. Передавать Markdown как
атрибут (`Markdown="# Привет\n\n..."`) — НЕВЕРНО: в XAML-атрибуте `\n` не является переносом
строки, парсер получит буквальные `\n` и рендеринг будет сломан.

### Вариант 2 — привязка к свойству VM (MVVM, основной путь)

```xml
<Window xmlns:md="clr-namespace:TiSoft.Wpf.Controls;assembly=Markdown.Core">
    <md:MarkdownView Markdown="{Binding MarkdownText}" />
</Window>
```

Или из кода:

```csharp
var view = new TiSoft.Wpf.Controls.MarkdownView();
view.Markdown = markdownText;
```

Свойство `Markdown` (string?) — исходный текст. `Refresh()` — принудительная перерисовка (например,
после асинхронной загрузки картинки).

> Тема оформления подключается АВТОМАТИЧЕСКИ: `ThemeInfo` регистрирует встроенную тему из
> `Wpf/Themes/Generic.xaml`; дополнительные действия не нужны — контрол корректно выглядит «из
> коробки».

## Поддерживается (WPF)

Заголовки H1–H6, абзацы, маркерные/нумерованные (от StartNumber)/задачные списки с вложенностью,
инлайн-форматирование (**жирный**, *курсив*, ~~зачёркнутый~~, `код`), ссылки (нативный WPF
`Hyperlink` — открывается в браузере), блоки кода, цитаты, разделители, GFM-таблицы (с выравниванием),
блочные картинки (async-загрузка http(s) с fallback на alt-текст), жёсткие переносы строк.

## Ограничения v1

- Парсер — лёгкий, **не CommonMark-сертифицированный** (ATX/setext заголовки, списки, цитаты,
  fenced/indented код, GFM-таблицы, инлайн-форматирование, ссылки с title, strikethrough, автолинки;
  не покрыты: сноски, HTML, reference-ссылки, инлайновые картинки).
- Картинки: только http(s) по URL. Загрузка асинхронная, при неудаче — alt-текст.
- Task-items (чек-боксы) — визуальное отображение состояния, без интерактива.
- Нет подсветки синтаксиса; язык code-блока выводится первой строкой.
- WPF: контрол и парсер доступны только на `net8.0-windows`; парсер (отдельно) — на `net10.0`/`net8.0`.

## Лицензия

MIT — см. LICENSE в корне репозитория [WPF-Controls](https://github.com/titeha/WPF-Controls).
