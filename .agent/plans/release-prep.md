# План: документация, коммиты, пуш, подготовка NuGet

Статус: complete. Авторизация: пользователь явно разрешил коммит + пуш + подготовку к публикации
(«Да, коммитим, потом надо пушить… готовить к публикации… документацию в порядок»).
Сама публикация (теги/политики NuGet) — НЕ выполняется: подготовка + инструкция пользователю.
Ветка: feature/markdown-updown (база main 02c173a). Origin: push в GitHub + GitFlic (dual).
Предыдущая задача: `.agent/plans/fix-review-findings.md` (complete, 232 теста).

## Goal
Привести документацию в порядок (LICENSE, README), создать publish-workflow для Markdown/UpDown,
закоммитить WIP+фиксы логичными коммитами, запушить ветку, проверить pack всех пакетов,
выдать инструкцию релиза NuGet.

## Constraints
- Не публиковать (теги не пушить), политики NuGet заводит пользователь.
- Чужая WIP теперь коммитится целиком (пользователь разрешил); артефакты/логи не коммитить.
- Исполнитель: текущая сессия (прямое поручение пользователя); диспетчеризация не нужна.

## Plan
- R1. Документация: LICENSE (MIT, Artemy Sobolev/Ti-Soft), корневой README (актуализировать
  примечание о workflow после R2), README пакетов (Markdown.Core, UpDown, DataGrid.Core,
  Avalonia.DataGridEx, DataGridEx, MaskedEdit) — выверить точность. Проверка: диф только docs.
- R2. publish-markdown.yml (ubuntu, net10 тесты) + publish-updown.yml (windows, WPF тесты)
  по образцу publish-datagridcore.yml; теги markdown/v*, updown/v*. Проверка: YAML-валидность,
  соответствие csproj (PackageId/MinVerTagPrefix).
- R3. Полный build+test sln (ожидаем 232) + dotnet pack всех 6 пакетов Release, проверка состава.
  Проверка: 0/0, 232, nupkg-состав (README внутри, зависимости).
- R4. Коммиты на feature/markdown-updown: C1 порт+core (src/DataGrid.Core, src/Avalonia.*,
  tests/Avalonia.*, src/DataGridEx, publish-datagridcore/avalonia, ci.yml, avalonia-port.md);
  C2 Markdown+UpDown (src+tests+планы); C3 sln+docs+LICENSE+новые workflow+планы ревью.
  Проверка: git status чистый (кроме ignored), git log.
- R5. Пуш ветки (dual GitHub/GitFlic). Проверка: git push вывод, ls-remote.
- R6. Инструкция релиза: политики trusted publishing (4 новых пакета), NUGET_USER, порядок
  тегов (datagridcore первым), команды тегов. Итоговый отчёт.

## Definition of Done
- LICENSE/README корректны; workflow созданы; build 0/0, 232 зелёных; pack чистый.
- Коммиты запушены в оба репозитория; рабочее дерево чистое.
- Пользователю выдана точная инструкция публикации (без выполнения публикации).

## Executor Recommendation
Текущая сессия Cline (прямое поручение). Ревью:自检 диф + проверки; независимый критик не требуется
для docs/инфра-шагов при наличии build/test/pack-проверок. Каталог local/cloud не задействован.

## Статус
- R1: **done** — LICENSE (MIT) создан; корневой README (заголовок, состав, CI/CD-список workflow,
  лицензия); README всех 6 пакетов выверены (Markdown: ссылка на LICENSE этого репо вместо старого;
  лицензионные секции добавлены; UpDown: документированы инверсия диапазона и защита от переполнения).
- R2: **done** — publish-markdown.yml (ubuntu, markdown/v*) и publish-updown.yml (windows, updown/v*)
  по образцу publish-datagridcore.yml; YAML проверен python+yaml: OK.
- R3: **done** — build sln --no-incremental 0/0; test sln **232 зелёных** (artifacts/release-test.txt);
  pack 6 пакетов в artifacts/package/release; nuspec проверен: Markdown net10 без зависимостей,
  UpDown net8.0-windows без зависимостей, Avalonia → core+Avalonia 12.1.2+DataGrid 12.1.2,
  WPF DataGridEx → core; README внутри всех. Версии pre-release (тегов ещё нет — ожидаемо).
- R4: **done** — 3 коммита на feature/markdown-updown: 350ab87 (Avalonia-порт+core+фиксы F2/F3/F5+CI),
  87f8483 (Markdown+UpDown+фиксы F1/F4/F6), cf8ef62 (LICENSE/README/workflow markdown+updown/sln/планы;
  amend: MaskedEdit README). Дерево чистое (git status пуст, ignored-артефакты вне git).
- R5: **done** — `git push -u origin feature/markdown-updown`: оба push-URL (GitHub+GitFlic)
  «Everything up-to-date», ls-remote = cf8ef62 (artifacts/push.txt). CI запустится на пуш ветки.
- R6: **done** — инструкция релиза выдана в чате (политики NuGet, порядок тегов). Публикация НЕ выполнялась.

Статус: **complete**. Merge выполнен по запросу пользователя: main = 9adb4a3 (fast-forward
02c173a..9adb4a3, +коммит 9adb4a3 «план complete»), запушен в GitHub и GitFlic
(artifacts/push-main.txt), дерево чистое, текущая ветка main. CI запущен на main.
Next (решение пользователя): политики trusted publishing; теги datagridex/v0.7.0,
avaloniadatagridex/v0.1.0, markdown/v0.1.0, updown/v0.1.0 (порядок не важен).
ИЗМЕНЕНИЕ АРХИТЕКТУРЫ (embed-core.md): DataGrid.Core вкомпилирован в оба UI-пакета (shared-source),
отдельный пакет Ti-Soft.DataGrid.Core НЕ публикуется; publish-datagridcore.yml удалён;
политика и тег datagridcore больше не нужны; TypeForwardedTo удалён (совместимость с 0.6.x).
