# Ti-Soft.Avalonia.Markdown

Avalonia-контрол `MarkdownView` — рендеринг Markdown в визуальное дерево. Парсер встроен внутрь
сборки (shared-source), поэтому пакет самодостаточен и не тянет отдельных зависимостей, кроме
Avalonia 12.1.2.

Покрыто: заголовки h1–h6, абзацы (жирный, курсив, зачёркивание, код, жёсткие переносы),
маркированные и нумерованные списки с вложенностью и task-пунктами (`- [ ]` / `- [x]`), блоки кода
с языком, цитаты, тематические разделители, картинки (`![alt](url)`, async-загрузка http(s) с фолбэком
на alt-текст), GFM-таблицы с выравниванием колонок и ссылки `[текст](url "title")`.

## Подключение

```xml
<PackageReference Include="Ti-Soft.Avalonia.Markdown" Version="..." />
```

Тема контрола подключается в `App.axaml` после `FluentTheme`:

```xml
<Application.Styles>
  <FluentTheme />
  <StyleInclude Source="avares://TiSoft.Avalonia.Markdown/Themes/Fluent.xaml"/>
</Application.Styles>
```

## Использование

### Вариант 1 — синтаксис элементов (Markdown с реальными переносами строк)

```xml
<Window xmlns:ctl="using:TiSoft.Avalonia.Controls" ...>
  <ctl:MarkdownView Name="Markdown">
    <ctl:MarkdownView.Markdown>
      <x:String xml:space="preserve"># Заголовок

Текст с **жирным** и [ссылкой](https://example.com).
      </x:String>
    </ctl:MarkdownView.Markdown>
  </ctl:MarkdownView>
</Window>
```

Элемент `x:String xml:space="preserve"` сохраняет переносы строк. Передавать Markdown как
атрибут (`Markdown="# Заголовок\n\n..."`) — НЕВЕРНО: в XAML-атрибуте `\n` не является переносом
строки, парсер получит буквальные `\n` и рендеринг будет сломан.

### Вариант 2 — привязка к свойству VM (MVVM, основной путь)

```xml
<Window xmlns:ctl="using:TiSoft.Avalonia.Controls" ...>
  <ctl:MarkdownView Markdown="{Binding MarkdownText}" />
</Window>
```

Или из кода:

```csharp
markdown.Markdown = File.ReadAllText("readme.md");
```

Изменение свойства `Markdown` перестраивает визуальное дерево. Загрузка картинок запускается
сразу при рендеринге (fire-and-forget) и не требует видимости контрола в дереве — достаточно,
чтобы он был создан (например, размещён в окне). При неудачной загрузке показывается alt-текст.

## Ограничения v1

- Абзацы со ссылками рендерятся стеком фрагментов: каждый фрагмент/ссылка — отдельная строка, без
  единого переноса потока (word-wrap применяется внутри фрагмента, но не через ссылки). Абзацы без
  ссылок рендерятся общим `TextBlock` с нормальным переносом.
- Язык блока кода показывается его первой строкой внутри блока (как у GitHub).
- Картинки загружаются асинхронно по `http`/`https`; при неудаче показывается alt-текст
  (graceful fallback). Локальные картинки без схемы не загружаются.
- Стилизация (цвета, отступы) пока реализована в коде рендерера, а не в ресурсах темы — изменить
  внешний вид можно правкой `MarkdownRenderer` (см. `LinkColorHex`, отступы заголовков).

## Особенности реализации

- Ссылки — кликабельные `HyperlinkButton` (акцентный цвет + подчёркивание); открывают URL через
  `TopLevel.Launcher.LaunchUriAsync`. В Avalonia нет hyperlink-инлайна для `TextBlock.Inlines`, поэтому
  ссылки рендерятся отдельными контролами; обычный текст/форматирование — единым `TextBlock`
  (корректные переносы строк).
- Task-пункты отображаются как `CheckBox` по состоянию (`IsChecked`); интерактив переключения — в v1
  отключён.
- Картинки: при неудачной загрузке показывается alt-текст (graceful fallback).

## Лицензия

MIT — см. LICENSE в корне репозитория. Copyright (c) 2026 Artemy Sobolev (Ti-Soft).
