# Задание 5b: фиксы приёмки Wpf.Markdown (небольшой раунд)

Репозиторий / cwd: `W:/Projects/Windows/Ti-Soft.Wpf-Controls`
Ветка: `feature/avalonia-markdown` (поверх cad2c4d; не переключай).
Контекст: `.agent/plans/markdown-ecosystem.md`, `.agent/plans/avalonia-markdown-task5-wpf.md` (исходный бриф).
Приёмка нашла 4 дефекта/пробела — исправить точечно, ничего лишнего не рефакторить.

## Исправления (каждое с регрессионным тестом, где указано)

1. **MarkdownView: нет override OnApplyTemplate** (потенциальный реальный баг): если Markdown задан
   до применения шаблона (обычный XAML-сценарий), контент рендерится в fallback-контейнер; когда
   шаблон применится позже системой layout, контент НЕ переносится в PART_Content и не отображается.
   Исправь: `protected override void OnApplyTemplate()` → base.OnApplyTemplate();
   `_content = GetTemplateChild("PART_Content") as StackPanel`; перерендерить текущий Markdown
   (Render()). Регрессионный тест (STA, headless): задать Markdown (контент в fallback), затем
   загрузить Style/Template из Themes/Generic.xaml (ResourceDictionary по pack-URI сборки) и
   присвоить контролу → контент появляется в PART_Content, fallback пуст.
2. **Заголовки H4–H6 без шкалы размеров** (сейчас `_ => BaseFontSize`): добавь уровни 4/5/6
   (например 14/13/12, Bold) — паритет с Avalonia-рендерером (все H1–H6 различимы).
   Тесты: размеры h4 > h5 > h6, все Bold.
3. **Нет теста fallback картинки** (требование исходного брифа): добавь структурный тест —
   блочная картинка с НЕ-http URL → контейнер с alt-текстом, Image не создаётся (сеть не трогать).
4. **Корневой README.md не обновлён** (требование брифа): добавь строку пакета
   (`src/Wpf.Markdown` | `Ti-Soft.Wpf.Markdown` | `wpfmarkdown/vX.Y.Z`) и workflow
   `publish-wpf-markdown.yml` в список CI/CD.

## Коммит
- Закоммить ВСЕ незакоммиченные планы `.agent/plans/*.md` (ecosystem, parser-extension, platforms,
  task3/4/5 и обновления) + свои фиксы: точечный git add, русское сообщение (что исправлено, чем проверено).
  НЕ пушить.

## Обязательные проверки (фактические числа по проектам в отчёт)
1. `dotnet build Ti-Soft.Wpf-Controls.sln --no-incremental` → 0 ошибок / 0 предупреждений кода
   (NU1900 offline — отдельно).
2. `dotnet test Ti-Soft.Wpf-Controls.sln` → **277 + новые регрессионные**, все зелёные
   (baseline: Markdown.Core 119, DataGridEx 60, Avalonia.DataGridEx 21, UpDown 22, MaskedEdit 13,
   Avalonia.Markdown 24, Wpf.Markdown 18). ПОЛНЫЙ sln, не только свой проект.
3. `dotnet pack src/Wpf.Markdown -c Release` → nuspec: README внутри, runtime-зависимостей НОЛЬ.
4. `git status`: запрещённые файлы не тронуты (опубликованные пакеты, существующие тесты, LLMScanHelper).

## Запрещено / стоп
Пуши/теги/публикация; правки опубликованных пакетов и существующих тестов; неожиданный сбой вне
своих файлов → стоп и сообщи. Конвенции: CRLF, русский, без CJK-символов, 0 предупреждений.

## Отчёт
`.agent/report/wpf-markdown-task5b-report.md`: файлы, проверки с числами по проектам, хеш коммита.