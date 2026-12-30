# Задание 2: доработка Ti-Soft.Avalonia.Markdown (фиксы приёмки + завершение)

Репозиторий / cwd: `W:/Projects/Windows/Ti-Soft.Wpf-Controls`
Ветка: `feature/avalonia-markdown` (уже переключена; не переключай и не создавай новую).
Контекст: фаза 1 выполнена (контрол/рендерер/тема/20 headless-тестов/тестер/sln), приёмка нашла
дефекты и незавершённые шаги. Прочитай `.agent/plans/avalonia-markdown.md` (решения, проверенные
API-факты Avalonia 12, конвенции) и `.agent/plans/avalonia-markdown-task.md` (исходный бриф).

## A. Исправления дефектов (каждое — с регрессионным тестом, где указано)

1. **sln malformed**: три новые записи `Project` (Avalonia.Markdown `{...F04}`, Avalonia.Markdown.Tests
   `{...F05}`, Avalonia.Markdown.TestApp `{...F06}`) вставлены ВНУТРЬ блока Avalonia.DataGridEx.Tests —
   перед его `EndProject`. Каждая запись Project должна закрываться своим `EndProject`.
   Исправь структуру; проверь `dotnet sln Ti-Soft.Wpf-Controls.sln list` (все проекты видны).
2. **MarkdownView: биндинг не перерисовывает**: рендер только в CLR-сеттере, а `{Binding}`/`SetValue`
   идут мимо сеттера. Исправь: override `OnPropertyChanged` → если `change.Property == MarkdownProperty`,
   вызвать `Render()`; CLR-сеттер стандартный (только SetValue); Render() в OnApplyTemplate сохранить.
   Регрессионный тест: смена через `SetValue(MarkdownProperty, ...)` (и/или Binding с меняющимся
   источником) перестраивает контент.
3. **MarkdownRenderer.BuildInlineStack: потеря форматирования в абзацах со ссылками**: в case TextRun
   строка `if (buffer.Length == 0) style.Reset();` сбрасывает накопленный стиль (bold/italic/strike) —
   убери её. Регрессионный тест: абзац со ссылкой и **жирным** текстом → Run «жирным» имеет
   FontWeight=Bold.
4. **CS0067**: `OpenUrlCommand.CanExecuteChanged` — field-like event никогда не вызывается →
   предупреждение CS0067 (требование: 0 предупреждений). Сделай явные аксессоры add/remove (пустые),
   образец — `RelayCommand` в `src/DataGrid.Core/ColumnFilterState.cs`.
5. **Косметика**: цвет ссылки захардкожен `#a00000` с вводящим в заблуждение комментарием («из ресурсов
   темы, запасной — синий») — используй акцент темы (`button.Foreground` через DynamicResource
   `SystemAccentColor`) либо исправь комментарий и цвет. Отступ заголовка:
   `Thickness(0, (level+1)*4, (level+1)*2, 0)` — третий аргумент это RIGHT; задуман нижний —
   перенеси в четвёртый аргумент.
6. **README пакета** (`src/Avalonia.Markdown/README.md`): проверь наличие примера использования
   (подключение темы после FluentTheme + MarkdownView). Задокументируй ограничения v1: абзацы со
   ссылками рендерятся стеком фрагментов (без единого переноса потока); язык code-блока показывается
   первой строкой; картинки — async http(s) с alt-fallback; стилизация пока в коде рендерера, не в ресурсах темы.

## B. Незавершённые шаги фазы 1

7. `.github/workflows/publish-avalonia-markdown.yml` — зеркало `publish-avalonia-datagridex.yml`:
   ubuntu-latest, тег `avaloniamarkdown/v*`, permissions id-token/contents write, checkout fetch-depth 0,
   setup-dotnet global.json, тесты → pack → SBOM (CycloneDX 6.3.1) → NuGet/login@v1 (vars.NUGET_USER) →
   push nupkg+snupkg → release notes из аннотации тега → softprops/action-gh-release@v2.
8. `.github/workflows/ci.yml`: в linux-джоб добавить `tests/Avalonia.Markdown.Tests`.
9. Корневой `README.md`: строка пакета (`src/Avalonia.Markdown` | `Ti-Soft.Avalonia.Markdown` |
   `avaloniamarkdown/vX.Y.Z`) + workflow в списке CI/CD.

## C. Финальные проверки (выполни сам, зафиксируй ФАКТИЧЕСкие числа по проектам)

- `dotnet build Ti-Soft.Wpf-Controls.sln --no-incremental` → 0 ошибок / 0 предупреждений
  (NU1900 offline-restore, если появится, зафиксируй отдельно — это не предупреждение кода).
- `dotnet test Ti-Soft.Wpf-Controls.sln` → ожидаемо **252+**: DataGridEx 60, MaskedEdit 13,
  Markdown.Core 119, UpDown 22, Avalonia.DataGridEx 18, Avalonia.Markdown 20 + новые регрессионные.
  Все зелёные. (В отчёте фазы 1 были ошибочные «255 / DataGridEx 21» — нужны точные числа.)
- `dotnet pack src/Avalonia.Markdown -c Release` → nuspec: README внутри, deps только Avalonia 12.1.2,
  зависимости Ti-Soft.Markdown нет.
- YAML нового workflow валиден.
- `git status`: запрещённые файлы не тронуты (src/Markdown.Core, src/UpDown, src/DataGridEx,
  src/MaskedEdit, src/Avalonia.DataGridEx, src/DataGrid.Core, существующие тесты).

## D. Коммит

После всех зелёных проверок: точечный `git add` своих файлов + коммит на `feature/avalonia-markdown`
(русское сообщение: что изменено и чем проверено). **НЕ пушить, теги не ставить, не публиковать.**

## Запрещено / стоп

- Править опубликованные пакеты и существующие тесты (разрешено только добавлять новые регрессионные
  тесты в Avalonia.Markdown.Tests).
- Пуши/теги/публикация NuGet/глобальная установка инструментов.
- Неожиданный сбой вне твоих файлов, неоднозначное решение → остановись и сообщи, не обходи костылями,
  не отключай тесты.

## Отчёт

Список изменённых файлов; выполненные проверки с фактическими числами (по проектам); хеш коммита;
ограничения. Конвенции: CRLF, русский язык комментариев/доков, без CJK-символов, 0 предупреждений.