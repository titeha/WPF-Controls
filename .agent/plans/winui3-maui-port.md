# План: порты контролов Ti-Soft на WinUI3 и MAUI (исследование + создание где нет готовых)

Авторизация: пользователь (2026-12-31): «WinForms и Kotlin — пока не лезем (есть готовые);
WinUI3 и MAUI надо проверить, и если нет — тоже все сделанные контролы реализовать».
Роль сессии: архитектор (исследование/задания/приёмка, команды не запускаю); исполнители —
локальные модели, запуск/контроль — пользователь.

## Наши контролы (что портируем)
Markdown (парсер + viewer), MaskedEdit, UpDown, DataGridEx (футер + колоночные фильтры).

## Матрица исследования (web, 2026-12-31; перед стартом каждой фазы перепроверять ландшафт)
| Контрол | WinUI3 | MAUI |
|---|---|---|
| Markdown | **ПРОБЕЛ**: MarkdownTextBlock есть только в UWP-тулките 7.x (CommunityToolkit.WinUI.UI.Controls.Markdown 7.1.2, 2021); в WinUI3-тулките v8 НЕ портирован (discussion #269); новая версия на Markdig — «in the works» в Labs (MS Learn, 01.2026). UWP-контрол в WinUI3 desktop не используется. | **есть**: Indiko.Maui.Controls.Markdown (нативные MAUI-вьюхи, без WebView, NuGet) и Shiny.NET Markdown (MarkdownView/Editor, нативно, без WebView) |
| UpDown | **есть**: встроенный NumberBox (WinUI3) | **есть**: CommunityToolkit.Maui NumericUpDown |
| MaskedEdit | **ПРОБЕЛ** (стабильного нет): в WinUI3/тулките v8 маскированного ввода нет; есть экспериментальный masked input в microsoft-ui-reactor (preview, не стабилен) | **есть**: CommunityToolkit.Maui MaskedBehavior |
| DataGridEx (футер+фильтры) | **ПРОБЕЛ по нашей ценности**: CommunityToolkit.WinUI.Controls.DataGrid существует, но БЕЗ футера и колоночных фильтров | **ПРОБЕЛ**: встроенного DataGrid нет; Maui.DataGrid (open-source) — базовый, без футера/фильтров; Syncfusion/DevExpress — платные (исключены) |

Источники: nuget.org/packages/CommunityToolkit.WinUI.UI.Controls.Markdown;
learn.microsoft.com/dotnet/communitytoolkit/archive/windows/markdowntextblock (Labs/Markdig);
github.com/CommunityToolkit/Windows/discussions/269; github.com/0xc3u/Indiko.Maui.Controls.Markdown;
shinylib.net/controls/markdown; github.com/microsoft/microsoft-ui-reactor (CHANGELOG).

## Вывод (по правилу пользователя «если нет — делаем»)
- **WinUI3**: делаем Markdown (U1), MaskedEdit (U2), DataGridEx-футер+фильтры (U3, большой — decision gate).
- **MAUI**: делаем только DataGridEx-футер+фильтры (M1, большой — decision gate);
  Markdown/UpDown/MaskedEdit покрыты готовыми нативными решениями → не делаем (как WinForms/Kotlin).
- Веб-движки не используем нигде (принцип семейства).

## Фазы (roadmap; бриф каждой фазы готовит архитектор перед стартом)
- **U1: Ti-Soft.WinUI.Markdown** (первый — продолжение Markdown-семейства):
  net8.0-windows10.0.19041.0 + WindowsAppSDK; парсер shared-source (../Markdown.Core/*.cs);
  рендерер по образцу WPF (TextBlock.Inlines + нативный Hyperlink есть в WinUI);
  пакет/тег winuimarkdown/v, publish-workflow windows-latest.
  **Риск/спайк первым шагом**: WinUI3-тестирование сложно (нужен WindowsAppSDK-runtime,
  headless-аналогов Avalonia.Headless нет) — спайк тест-инфраструктуры (MSTest + WinUI3 test app
  или вынос рендерера в тестируемую фабрика-логику); если UI-тесты нереальны — структурные
  тесты логики + тестер-приложение, зафиксировать ограничение.
- **U2: Ti-Soft.WinUI.MaskedEdit**: порт WPF MaskedEdit (MaskParser — чистая логика, shared-source;
  поведение ввода/курсора/вставки — по образцу src/MaskedEdit); тег winuimaskededit/v.
- **U3: WinUI3 DataGridEx** (decision gate: объём большой): футер+фильтры поверх
  CommunityToolkit.WinUI.Controls.DataGrid (attached-поведение/наследник) либо свой грид;
  переиспользовать FilterLogic/ColumnFilterState (shared-source из DataGrid.Core).
- **M1: MAUI DataGridEx** (decision gate: самый большой): CollectionView/кастомный layout;
  футер+фильтры, FilterLogic shared-source; кросс-таргеты (android/ios/maccatalyst/windows);
  тестирование MAUI UI — спайк (эмулятор/устройство или логические тесты).
- Очередность (рекомендация архитектора): релиз текущих пакетов (task3) → парсер X1 (быстрая
  польза для всех платформ) → U1 → U2 → decision gates U3/M1. Решение пользователя.

## Правила
- Каждая фаза — отдельный бриф локальной модели; приёмка супервизором (отчёт + read-only).
- Не ломать опубликованное; новые пакеты — отдельные проекты/теги в mono-repo (механизм тот же).
- Перед стартом фазы — перепроверка ландшафта (готовые решения могли появиться).

## Статус
- Исследование: done. U1–U3/M1: pending (старт после релиза task3 + решения об очередности).
- Next: приёмка task5b done → пользователь запускает task3 R1; архитектор готовит бриф U1 по команде.