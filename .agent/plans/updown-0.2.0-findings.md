# План: UpDown 0.2.0 — правки по находкам потребителя (LLMScanHelper)

Статус: бриф для архитектора `Ti-Soft.Wpf-Controls`. База: `03c03fd` (ветка `feature/markdown-wpf-merge`).
Источник находок — подготовка миграции LLMScanHelper на `Ti-Soft.UpDown` 0.1.0
(`W:\Projects\Windows\LLMScanHelper\.agent\plans\ti-soft-controls-migration.md`, батч C2:
39 × `mah:NumericUpDown` → `ud:UpDown`). После правок и публикации `updown/v0.2.0` миграция
в LLMScanHelper разблокируется.

## Контекст: как потребитель использует UpDown

LLMScanHelper (WPF `net10.0-windows`) меняет 39 полей MahApps `NumericUpDown` на `Ti-Soft.UpDown`:

- **14 полей с `StringFormat`**: `0.00` — `ReserveComputeGiB`, `ReserveDesktopGiB`, `ReserveGiB`,
  `DraftP`, `Temp`, `TopP`, `MinP`, `RepeatPenalty`, `PresencePenalty`, `FrequencyPenalty`;
  `0.##` — `YarnExtFactor`, `YarnAttnFactor`, `YarnBetaSlow`, `YarnBetaFast`.
- **2 поля без `Maximum`** (в MahApps это ок): `MoeCacheMiB`, `NCpuMoe`.
- **1 поле с `Minimum="{x:Static m:AppDefaults.MinDesktopReserveGiB}"`** (const double):
  `ReserveDesktopGiB`.
- Привязки `Value`: `int`, `double`, `int?` (`MoeCacheMiB`, `NCpuMoe`), `double?` (`Yarn*`,
  в VM всегда -1, не null). Двусторонние (`Value` — TwoWay by default у UpDown).
- Атрибуты на контролах: `Minimum`, `Maximum`, `Interval`, `StringFormat`, `Value`,
  `IsEnabled`, `ToolTip`, ширина/выравнивание.

Всё ниже проверено на **`Ti-Soft.UpDown 0.1.0`** из nuget.org: probe-приложение
`net8.0-windows`, STA, биндинги через `BindingOperations.SetBinding`.

## Находки

### F1 (блокирует миграцию). Нет `StringFormat` — теряется формат чисел

Факт (probe, текст из `PART_TextBox` после `Window.Show()`):

| Value | текст в поле |
|---|---|
| 0.8 | `0,8` |
| 3 | `3` |
| 0.05 | `0,05` |

`FormatValue() => Value.ToString(CultureInfo.CurrentCulture)`; свойства `StringFormat` у
контрола нет. Потребителю нужно сохранить вид 14 полей (`3.00` → «3,00», `0.80` → «0,80»).

**Что сделать:**

- `public string? StringFormat` (DP, default `null` = текущее поведение).
- `FormatValue()`: `null`/пусто → как сейчас; иначе
  `Value.ToString(StringFormat, CultureInfo.CurrentCulture)` — культура та же, что у
  `decimal.TryParse` в `CommitText`, чтобы ввод и вывод были согласованы.
- При смене `StringFormat` — переформатировать текст (`SyncText`), в т.ч. если шаблон ещё
  не применён (переформатировать в `OnApplyTemplate`/`SyncText`, как `Value`).
- XML-док + README (таблица свойств; пример `StringFormat="0.00"`).
- Тесты (STA, как существующие): `StringFormat="0.00"` → «0,80» и «3,00»; `"0.##"` → «0,8»;
  `null` → «3»; смена `StringFormat` на лету меняет текст. Для детерминированности зафиксировать
  `CultureInfo.CurrentCulture` (ru-RU) в тесте и вернуть обратно.

### F2. `Maximum` по умолчанию 100 — молчаливый кламп

Факт (probe): `new UpDown()` → `Minimum=0`, `Maximum=100`. Привязка `Value` к VM со значением
`500`: `control.Value=100`, в VM остаётся `500` (coercion обратно в источник не пишет). Но
первое же действие пользователя записывает в источник клампленое значение: `StepDown` →
`control=99`, `VM=99`; для `int`-поля 4096 `StepUp` → `control=100`, `VM=100` — 500/4096 молча
теряются. `Minimum=0` по умолчанию так же клампит отрицательные, если его не задали.

В LLMScanHelper потребитель допишет `Maximum` двум полям без него, но дефолт — ловушка для
любого нового потребителя (WPF-привязка «просто Value» молча обрезает данные).

**Что сделать (решение архитектора):** предпочтительно `Maximum` по умолчанию —
`decimal.MaxValue` (или большое конечное). `Step()` уже защищён try/catch от переполнения
(`result = Maximum`), так что роста рисков нет. Тест: без явного `Maximum` значение `500` и
`1e9` не клампятся. Если решите оставить 100 (WinForms-совместимость) — крупно в README и в
XML-доке: «`Maximum` по умолчанию 100; задавайте явно, иначе значения > 100 клампятся».

### F3. decimal-DP не принимает `x:Static` double-константу

Факт (probe): `Minimum="{x:Static p:Consts.Dbl}"`, где `public const double Dbl = 2.0`, —
`XamlParseException: «Задание свойства UpDown.UpDown.Minimum вызвало исключение»`, inner
`ArgumentException: «"2" не является допустимым значением для свойства "Minimum"»`.
Литерал `Minimum="2"` работает.

**Что сделать:** код не обязателен — задокументировать в README («Ограничения»): свойства
числовые — `decimal`; литералы работают, `x:Static` на `double`-константу — нет (нужен литерал
или `decimal`-константа). Потребитель заменяет `x:Static` на литерал `Minimum="2"` (значение
равно `AppDefaults.MinDesktopReserveGiB`).

### F4 (документация). nullable-источник отображается как 0

Факт (probe): `int? = null` → `control.Value=0`, источник остаётся `null`; после правки
(`Value=7`) в источник пишется `7`. Поведение разумное, но неочевидное.

**Что сделать:** строка в README: «Привязка к nullable: `null` отображается как 0; источник
меняется только после правки». Потребитель добавит гард `NCpuMoe > 0` в билдер (0 не должен
эмитить `--n-cpu-moe 0`) — на его стороне.

### F5 (документация). Текст применяется по Enter / потере фокуса

Факт: `CommitText()` вызывается по `Key.Enter`, `LostFocus` и в `Step()`; на каждое нажатие
клавиши `Value` не меняется (MahApps-привычка «обновляется по мере ввода» здесь не работает).

**Что сделать:** строка в README («ввод применяется по Enter или при потере фокуса; стрелки
сначала коммитят введённый текст»). Менять поведение не обязательно.

### Мелочь (на будущее, не блокер)

Тема контрола хардкодит цвета (`#FFFFFFFF` фон, `#FFABADB3` рамка, `#FF000000` текст,
`Height=24`) — в светлой MahApps Light.Steel (её использует LLMScanHelper) совпадает, но
тёмные темы не подхватятся. Отдельной задачей, не сейчас.

## Шаги

- **S1. F1** — `StringFormat` в `src/UpDown/UpDown.cs` + тесты в `tests/UpDown.Tests/UpDownTests.cs`
  + README/XML-док.
- **S2. F2** — дефолт `Maximum` (по решению архитектора) + тест.
- **S3. F3–F5** — README/XML-док («Ограничения»).
- **S4. Публикация** — тег `updown/v0.2.0` → `publish-updown.yml`; проверить, что
  `Ti-Soft.UpDown 0.2.0` есть на nuget.org (lib `net8.0-windows7.0`).
- **S5 (не здесь)** — после публикации: батч C2 в LLMScanHelper на версии 0.2.0
  (`W:\Projects\Windows\LLMScanHelper\.agent\plans\ti-soft-controls-migration.md`).

## Приёмка

- `dotnet build` → 0 ошибок / 0 предупреждений; `dotnet test` (UpDown.Tests) — зелёные,
  плюс новые на `StringFormat` и `Maximum`.
- Пакет `Ti-Soft.UpDown 0.2.0` опубликован; README обновлён.
- Контрольный прогон потребителя (probe или TestApp): `StringFormat="0.00"` → «3,00»/«0,80»;
  без `Maximum` значение 500 не клампится; `Minimum="2"` работает.
