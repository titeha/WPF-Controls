# Задание C2: миграция LLMScanHelper на Ti-Soft.UpDown 0.2.0 (39 полей)

Репозиторий / cwd: **`W:/Projects/Windows/LLMScanHelper`** (ДРУГОЙ репо, не Ti-Soft.Wpf-Controls!)
Канонический план миграции (прочитать целиком):
`W:\Projects\Windows\LLMScanHelper\.agent\plans\ti-soft-controls-migration.md` — секция **C2**
(шаги 1–7, приёмка), решения §3. База плана: 29eaf21 (ветка feat/llama-server-processes-tab).
Объём: ТОЛЬКО C2 (C1 Markdown и C3 зачистка — не трогать).

## Предусловие ВЫПОЛНЕНО (подтверждено архитектором 2027-01-01)
`Ti-Soft.UpDown 0.2.0` ОПУБЛИКОВАН: NuGet индекс [0.1.0, 0.2.0], CDN 200, Release с ассетами.
- `StringFormat` поддерживается (F1 закрыт) → атрибуты StringFormat в XAML остаются как есть (§3.1 «а»).
- Дефолт `Maximum` теперь **decimal.MaxValue** (F2 закрыт) — явный Maximum для MoeCacheMiB/NCpuMoe
  всё равно задать по плану (шаг 3, Maximum="1000000").
- `x:Static` double-константа для Minimum НЕ работает (F3) → литерал `Minimum="2"` (шаг 5).

## Ветка и дерево
1. Проверить текущую ветку/состояние LLMScanHelper (`git status`, `git log -1`). Если есть
   незакоммиченная чужая WIP — СТОП и сообщи (не коммитить и не откатывать чужое).
2. Создать ветку `feat/updown-migration-c2` от актуального HEAD базовой ветки плана
   (feat/llama-server-processes-tab или main — сверить с планом/состоянием; если база недоступна — стоп).

## Шаги (по плану C2, кратко)
1. `UI/LlmScanHelper.UI.Windows/LlmScanHelper.UI.Windows.csproj`: PackageReference
   `Ti-Soft.UpDown` **0.2.0**. **MahApps.Metro НЕ удалять** (MetroWindow/WindowCommands остаются).
2. `xmlns:ud="clr-namespace:UpDown;assembly=UpDown"` в PanelTabView.xaml (37) и SettingsTabView.xaml (2);
   `<mah:NumericUpDown …/>` → `<ud:UpDown …/>`; `Interval` → `Increment`; прочие атрибуты как были.
3. `MoeCacheMiB`, `NCpuMoe`: добавить `Maximum="1000000"`.
4. `StringFormat` (14 полей: «0.00» ×10, «0.##» ×4 Yarn*) — оставить как в MahApps.
5. `ReserveDesktopGiB`: `Minimum="{x:Static m:AppDefaults.MinDesktopReserveGiB}"` → `Minimum="2"`.
6. §3.2: гард `NCpuMoe > 0` в `LlamaServerCommandBuilder`/`CommandValidation` (0 не должен эмитить
   `--n-cpu-moe 0`) + тест BuildCommand.
7. Убрать неиспользуемый `xmlns:mah` из SettingsTabView.xaml, если там больше нет `mah:`.

## NuGet restore в офлайн-среде
api.nuget.org может быть недоступен (NU1900 в среде исполнителя). Пакет 0.2.0 есть локально:
`W:\Projects\Windows\Ti-Soft.Wpf-Controls\artifacts\package\release\Ti-Soft.UpDown.0.2.0.nupkg`
(проверить наличие; если нет — скачать ассет GitHub Release
https://github.com/titeha/WPF-Controls/releases/tag/updown/v0.2.0).
Restore с дополнительным локальным источником (временный NuGet.config рядом или
`dotnet restore --source <локальная папка> --source https://api.nuget.org/v3/index.json`);
постоянные изменения конфигурации репо не коммитить без необходимости (если добавлен NuGet.config —
обосновать в отчёте). Ti-Soft.Markdown/Avalonia.Markdown для C2 не нужны (это C1).

## Приёмка (по плану C2)
- `dotnet build -c Debug` → 0 ошибок / 0 предупреждений (закрыть запущенное приложение из
  artifacts, если MSB3027 — см. §4 плана).
- `dotnet test` → все зелёные (baseline LLMScanHelper; +новый тест гарда NCpuMoe).
- `grep -rn "mah:NumericUpDown" UI` → пусто.
- Smoke WPF (если возможен запуск): значения отображаются с форматом («3,00»/«0,80»), стрелки/ввод
  обновляют VM, IsEnabled работает, диапазоны держатся, MoeCacheMiB >100 не обрезается;
  собранная команда не изменилась (baseline-тесты).
- git status: изменения только в scope C2 (csproj UI.Windows, 2 XAML, билдер/валидация + тест).

## Коммит / отчёт
Локальный коммит на feat/updown-migration-c2 (русское сообщение: что мигрировано, чем проверено).
НЕ пушить. Отчёт: `W:\Projects\Windows\LLMScanHelper\.agent\report\updown-c2-report.md`
(если каталога report нет — создать): файлы, проверки с числами, smoke-результаты, хеш.
Конвенции репо LLMScanHelper (прочитать их AGENTS.md при наличии); CRLF; без CJK-символов.

## Запрещено / стоп
- C1/C3 (Markdown-миграция, зачистка), удаление MahApps.Metro, откат Avalonia, правки других репо.
- Пуши/теги/публикация; коммит чужой WIP; неожиданный сбой → стоп и сообщи.