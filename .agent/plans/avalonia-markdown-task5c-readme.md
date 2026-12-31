# Задание 5c: самодостаточность — фиксы README обоих Markdown-пакетов (docs-only)

Репозиторий / cwd: `W:/Projects/Windows/Ti-Soft.Wpf-Controls`
Ветка: `feature/avalonia-markdown` (поверх ea2dbb9; не переключай).
Требование пользователя: «полноценные самодостаточные контролы, которые можно использовать
без плясок и шаманства». Аудит нашёл вводящие в заблуждение примеры — потребитель, скопировав
их, получает сломанный рендеринг. Исправить ТОЛЬКО документацию (код не трогать).

## Исправления

### src/Avalonia.Markdown/README.md
1. Пример использования: `Markdown="# Заголовок\n\nТекст..."` в XAML-атрибуте — НЕВЕРНО
   (`\n` в атрибуте = литералы backslash+n, парсер не получит переносы). Заменить на рабочий
   copy-paste пример: либо element-синтаксис с реальными переносами
   (`<ctl:MarkdownView.Markdown><x:String xml:space="preserve">…</x:String></ctl:MarkdownView.Markdown>`,
   образец — tests/Avalonia.Markdown.TestApp/MainWindow.axaml), либо Binding на свойство VM
   (`Markdown="{Binding MarkdownText}"`). Оставить оба варианта кратко.
2. «TopLevel.Launcher.UriAsync» → `LaunchUriAsync` (проверенный API; UriAsync не существует).
3. Убрать XML-док теги `<see cref="…"/>` из README (на nuget.org рендерятся литералами) —
   заменить на backticks.
4. Примечание про картинки («покажите контрол в окне, тогда загрузка запустится») уточнить:
   загрузка стартует при рендеринге (fire-and-forget), видимость не требуется; при неудаче — alt.

### src/Wpf.Markdown/README.md
1. Та же проблема `\n` в XAML-атрибуте примера — заменить на рабочий пример: element-синтаксис
   с реальными переносами (WPF: `<md:MarkdownView.Markdown><sys:String xml:space="preserve">…`
   с xmlns:sys="clr-namespace:System;assembly=mscorlib") ИЛИ Binding (основной MVVM-путь).
2. Опечатка «куривый» → «курсивый» (везде).
3. Подтвердить в тексте: тема подключается АВТОМАТИЧЕСКИ (ThemeInfo + Generic.xaml), никаких
   ручных действий не нужно — это ключевое «без плясок» для WPF.

### Корневой README.md
- Проверить (при необходимости добавить) короткую строку: оба Markdown-пакета самодостаточны
  (парсер встроен; WPF — zero-config, Avalonia — один StyleInclude после FluentTheme).

## Проверки
- `dotnet build Ti-Soft.Wpf-Controls.sln --no-incremental` → 0/0 (docs не ломают сборку;
  NU1900 offline — отдельно). Тесты не требуются (код не менялся), но если задеты csproj/xaml —
  прогнать `dotnet test` sln (279).
- Примеры из README мысленно/фактически сверить с тестером (MainWindow обоих тестеров).
- `git status`: изменены только README (и ничего больше).

## Коммит
Точечный git add README + незакоммиченные планы `.agent/plans/*.md` (ecosystem/platforms/
winui3-maui-port/task5c), русское сообщение («README: рабочие примеры, самодостаточность»).
НЕ пушить.

## Отчёт
`.agent/report/wpf-markdown-task5c-report.md`: что исправлено, проверки, хеш коммита.
Конвенции: CRLF, русский, без CJK-символов. Стоп при неожиданном — сообщить.