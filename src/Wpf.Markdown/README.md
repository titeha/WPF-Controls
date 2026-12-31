# Ti-Soft.Wpf.Markdown

WPF-контрол `MarkdownView` — рендеринг Markdown в визуальное дерево поверх встроенного лёгкого
парсера `Ti-Soft.Markdown`. Зависимостей нет (парсер вшит в сборку, shared-source). TFM: `net8.0-windows`.

## Установка

```xml
<ItemGroup>
  <PackageReference Include="Ti-Soft.Wpf.Markdown" Version="0.1.0" />
</ItemGroup>
```

## Применение

### Вариант 1 — синтаксис элементов (Markdown с реальными переносами строк)

```xml
<Window xmlns:md="clr-namespace:TiSoft.Wpf.Controls;assembly=TiSoft.Wpf.Markdown"
        xmlns:sys="clr-namespace:System;assembly=mscorlib">
    <md:MarkdownView>
        <md:MarkdownView.Markdown>
            <sys:String xml:space="preserve"># Привет

Это **жирный**, *куривой* и [ссылка](https://example.com).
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
<Window xmlns:md="clr-namespace:TiSoft.Wpf.Controls;assembly=TiSoft.Wpf.Markdown">
    <md:MarkdownView Markdown="{Binding MarkdownText}" />
</Window>
```

Или из кода:

```csharp
var view = new TiSoft.Wpf.Controls.MarkdownView();
view.Markdown = markdownText;
```

Свойство `Markdown` (string?) — исходный текст. При изменении (в т.ч. через `{Binding}` или
`SetValue`) визуальное дерево перестраивается автоматически. `Refresh()` — принудительная
перерисовка (например, после асинхронной загрузки картинки).

> Тема оформления подключается АВТОМАТИЧЕСКИ: `ThemeInfo` в `AssemblyInfo` пакета регистрирует
> встроенную тему из `Themes/Generic.xaml`; дополнительные действия не нужны — контрол корректно
> выглядит «из коробки».

## Поддерживается

Заголовки H1–H6, абзацы, маркерные/нумерованные (от StartNumber)/задачные списки с вложенностью,
инлайн-форматирование (**жирный**, *куривой*, ~~зачёркнутый~~, `код`), ссылки (нативный WPF
`Hyperlink` — открывается в браузере), блоки кода, цитаты, разделители, GFM-таблицы (с выравниванием),
блочные картинки (async-загрузка http(s) с fallback на alt-текст), жёсткие переносы строк.

## Ограничения v1

- Парсер — лёгкий, **не CommonMark-сертифицированный** (ATX/setext заголовки, списки, цитаты,
  fenced/indented код, GFM-таблицы, инлайн-форматирование, ссылки с title, strikethrough, автолинки;
  не покрыты: сноски, HTML, reference-ссылки, инлайновые картинки).
- Картинки: только http(s) по URL. Загрузка асинхронная, при неудаче — alt-текст.
- Task-items (чек-боксы) — визуальное отображение состояния, без интерактива.
- Нет подсветки синтаксиса; язык code-блока выводится первой строкой.
- Ссылки стилизованы в коде рендерера (синий цвет), а не в ресурсах темы.

## Лицензия

MIT. Автор: Artemy Sobolev (Ti-Soft).
