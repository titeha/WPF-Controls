# Задание: UpDown 0.2.0 — S1–S4 по находкам внешнего аудитора

Репозиторий / cwd: `W:/Projects/Windows/Ti-Soft.Wpf-Controls`
Ветка: создать `feature/updown-0.2.0` от main (03c03fd): `git checkout -b feature/updown-0.2.0 main`
(если main занят другим worktree — не трогать чужой worktree; ветку создать от коммита main).
Источник находок (прочитать целиком): **`.agent/plans/updown-0.2.0-findings.md`** — верифицировано
probe-приложением на опубликованном 0.1.0. Контекст: `.agent/plans/markdown-ecosystem.md`
(критерий самодостаточности, конвенции). Публикация S4 разрешена пользователем явно.

## Шаг 0 — baseline
`dotnet build sln --no-incremental` → 0/0; `dotnet test sln` → **279** (UpDown.Tests 22).
Не совпало — стоп и сообщи.

## S1. StringFormat (F1, блокирует миграцию LLMScanHelper)
В `src/UpDown/UpDown.cs`:
- `public string? StringFormat` — DP (`typeof(string)`, default null = текущее поведение),
  metadata с callback → `SyncText()` (по образцу OnRangeChanged, строка ~132).
- `FormatValue()` (~162): null/пусто → как сейчас (`Value.ToString(CultureInfo.CurrentCulture)`);
  иначе `Value.ToString(StringFormat, CultureInfo.CurrentCulture)` — культура ТА ЖЕ, что у
  `decimal.TryParse` в `CommitText` (ввод/вывод согласованы). Невалидный формат → try/catch
  FormatException → fallback без формата (не ронять приложение из-за опечатки в XAML).
- Смена StringFormat до применения шаблона: текст форматируется в `OnApplyTemplate` (~203,
  уже вызывает FormatValue — проверить, что покрыто).
- XML-док на свойство; README: таблица свойств + пример `StringFormat="0.00"`.
- Тесты (STA, паттерн существующих; зафиксировать CultureInfo.CurrentCulture=ru-RU и вернуть):
  «0.00»: 0.8→«0,80», 3→«3,00»; «0.##»: 0.8→«0,8», 3→«3»; null→«3»; смена формата на лету
  меняет текст; формат до шаблона применяется после OnApplyTemplate.

## S2. Дефолт Maximum (F2, молчаливый кламп) — решение архитектора
- `Maximum` default: **decimal.MaxValue** (вместо 100m; Step уже защищён try/catch от переполнения).
- `Minimum` default 0m НЕ менять (вне scope S2) — задокументировать ловушку в S3.
- Тесты: без явного Maximum значения 500 и 1e9 не клампятся; StepUp от 500 → 501 (источник не теряется).
- XML-док Maximum/Minimum обновить; README: «изменения 0.2.0» (дефолт Maximum был 100).

## S3. Документация (F3–F5 + ловушки)
README (`src/UpDown/README.md`, раздел «Ограничения»/«Поведение») + XML-док:
- F3: числовые свойства — decimal; литералы работают; `x:Static` на double-константу — нет
  (XamlParseException); нужен литерал или decimal-константа.
- F4: привязка к nullable: null отображается как 0; источник меняется только после правки.
- F5: ввод применяется по Enter или потере фокуса; стрелки сначала коммитят введённый текст.
- Minimum по умолчанию 0: отрицательные клампятся, если Minimum не задан явно.
- Примеры copy-paste рабочие (критерий самодостаточности).

## Проверки перед релизом (обязательны, фактические числа в отчёт)
1. `dotnet build sln --no-incremental` → 0/0.
2. `dotnet test sln` → 279 + новые, все зелёные (числа по проектам; UpDown.Tests 22+новые).
3. `dotnet pack src/UpDown -c Release` → nuspec: README внутри, lib net8.0-windows7.0,
   зависимостей нет (как 0.1.0).
4. Контрольные сценарии аудитора (как STA-тесты или probe): StringFormat="0.00" → «3,00»/«0,80»;
   без Maximum 500 не клампится; Minimum="2" литерал работает.
5. git status: другие пакеты не тронуты.

## S4. Публикация (только после всех зелёных проверок; разрешена пользователем)
1. Коммит S1–S3 на feature/updown-0.2.0 (русское сообщение, что изменено/чем проверено).
2. ff-merge в main + пуш в оба remote (если checkout main занят worktree — ff через update-ref,
   проверив main~1 == ожидаемый; паттерн R3). Пуш origin main.
3. Аннотированный тег `updown/v0.2.0` на HEAD main (аннотация: StringFormat, дефолт Maximum
   decimal.MaxValue, документация ограничений; проверено N тестов).
4. Пуш тега **ПО ОДИНОКЕ** (`git push origin updown/v0.2.0`; лимит GitHub >3 тегов).
5. Мониторинг «Publish UpDown (NuGet)» (windows-latest, publish-updown.yml): тесты → pack →
   SBOM → OIDC → push → Release. Политика существующая (0.1.0 публиковался). При сбое — лог шага,
   сообщить, НЕ перепушивать без подтверждения.
6. Листинг: `https://api.nuget.org/v3-flatcontainer/ti-soft.updown/index.json` → 0.2.0
   (существующий ID — быстро); GitHub Release ассеты (nupkg/snupkg/bom.json).
   Rate-limit GitHub API — мониторинг через cache-buster/ожидание, не паниковать.

## Запрещено / стоп
- Править другие пакеты (Markdown.*, DataGridEx, MaskedEdit, Avalonia.*), LLMScanHelper;
  начинать X1 (отдельная ветка/задание).
- Force-push, переписывание истории, удаление тегов/веток; релиз при красных проверках.
- Неожиданный сбой → стоп и сообщи. Конвенции: CRLF, русский, без CJK, 0 предупреждений.

## Отчёт
`.agent/report/updown-0.2.0-report.md`: файлы, проверки с числами по проектам, результаты
контрольных сценариев, тег/хеш, статус workflow, листинг NuGet, ассеты Release.
После приёмки супервизором — батч C2 в LLMScanHelper (отдельный репо, отдельное задание).