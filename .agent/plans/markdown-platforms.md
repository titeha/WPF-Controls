# План: Markdown для WinForms и Android (исследование + создание при необходимости)

Авторизация: пользователь («проверить, есть ли готовое решение для WinForms без веб-движка,
и параллельно для Android; если нет — подготовить план создания»). Исследование выполнено
архитектором (web, 2026-12-31). Исполнение — локальные модели по заданиям, запуск/контроль — пользователь.

## Исследование: WinForms (без веб-движка)
- **AntdUI** (github.com/antdui/AntdUI, Apache-2.0, ~1.2k звёзд) — WinForms-библиотека на **чистом GDI**
  («pure GDI graphics», без WebView), в списке контролов есть **Markdown**. Готовое нативное решение
  СУЩЕСТВУЕТ, но «в комплекте» с большой UI-библиотекой (Ant Design-стиль, свой парсер, покрытие
  спеки не верифицировано; TFM net8/net10/netfx4.x).
- Отдельного зрелого свободного WinForms Markdown-контрола нет: Markdig/MarkdownSharp — только парсеры;
  Syncfusion Markdown Viewer — коммерческий (исключён принципом «без платных пакетов»);
  Community Toolkit MarkdownTextBlock — UWP/WinUI, не WinForms; прочие решения — WebView2 (веб-движок).
- **Decision gate (пользователь)**: (а) использовать AntdUI.Markdown (быстро, но чужая библиотека/стиль/парсер)
  или (б) создать свой `Ti-Soft.WinForms.Markdown` (наш парсер, семейство Ti-Soft, ноль зависимостей).
  План ниже — для варианта (б).

## План создания Ti-Soft.WinForms.Markdown (вариант б)
- Пакет: net8.0-windows + UseWindowsForms; парсер shared-source (../Markdown.Core/*.cs);
  PackageId Ti-Soft.WinForms.Markdown, MinVerTagPrefix winformsmarkdown/v; publish-workflow windows-latest.
- **Ключевое дизайн-решение**: рендерер = чистая функция `AST → RTF-строка` (тестируется без UI!)
  + тонкий хост `MarkdownView : UserControl` с ReadOnly RichTextBox (DetectUrls=false).
  RichTextBox — обёртка Win32 RichEdit, НЕ веб-движок.
- Фазы:
  - **W1**: блоки+инлайн → RTF (заголовки размерами, bold/italic/code/strike, списки отступами,
    код-блоки моноширинным фоном, цитаты отступом, разделители). Тесты: RTF-строки (чистые assert'ы)
    + STA-smoke хоста. Тестер WinForms.
  - **W2**: таблицы (RTF \trowd — сложно, заложить время), картинки (\pict: HttpClient → байты → RTF),
    task-items (символы ☐/☑ или RTF-объекты).
  - **W3**: кликабельные ссылки (RTF HYPERLINK \field; ограничения RichTextBox — спайк в начале фазы;
    fallback: выделение ссылок цветом + обработка клика по координатам).
  - Альтернатива при тупике RTF: GDI owner-draw (как AntdUI) — сложнее (свой layout), решать по W1-спайку.
- Проверки: build/test sln (baseline растёт), RTF-тесты, pack nuspec (ноль runtime-зависимостей),
  STA-smoke; релиз winformsmarkdown/v0.1.0 после W1+W2 (W3 — 0.2.0).
- Риски: таблицы/ссылки в RTF трудоёмки; RichTextBox капризен к RTF-полям; закладывать спайки.

## Исследование: Android (без веб-движка)
- **Markwon** (github.com/noties/Markwon, Apache-2.0) — зрелое нативное решение: рендеринг Markdown
  в TextView/любые Spanned-виджеты БЕЗ WebView; парсер commonmark-java; плагины: таблицы, картинки,
  task-lists, strikethrough, подсветка синтаксиса (Prism4j). Jetpack Compose — через AndroidView-обёртку
  (нативной Compose-поддержки нет).
- Вывод: готовое решение ЕСТЬ → по условию пользователя план создания НЕ требуется.
- Если позже нужен ИМЕННО наш парсер на Android: вариант — .NET MAUI-контрол (C#, shared-source парсер,
  нативный рендеринг MAUI) — отдельное решение пользователя, большой проект; в текущий объём не входит.

## Статус
- Исследование: done. **Решение пользователя (2026-12-31): WinForms и Kotlin/Android — ПОКА НЕ ЛЕЗЕМ**
  (есть готовые: AntdUI / Markwon). План WinForms (б) остаётся на полке (отложен).
- Android: закрыт (Markwon); MAUI-вариант нашего парсера — отдельное решение (теперь часть
  программы WinUI3/MAUI, см. ниже).
- **Новое направление: WinUI3 и MAUI** — исследование выполнено, план создания пробелов:
  **`.agent/plans/winui3-maui-port.md`** (WinUI3: Markdown/MaskedEdit/DataGridEx; MAUI: только DataGridEx;
  Markdown/UpDown/MaskedEdit в MAUI покрыты готовыми нативными решениями).
- Next: релиз текущих пакетов (task3), затем фазы U1/U2/U3/M1 по решению пользователя.