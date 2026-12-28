# План: документация, коммиты, пуш, подготовка NuGet

Статус: **complete + publication verified** (все 5 пакетов в индексе NuGet, 2026-12-29). Авторизация: пользователь явно разрешил коммит + пуш + подготовку к публикации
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

## Публикация (2026-12-28, пользователь подтвердил политики NuGet)
- Теги на 6f0d16d: datagridex/v0.7.0, maskededit/v0.1.1, avaloniadatagridex/v0.1.0,
  markdown/v0.1.0, updown/v0.1.0 (аннотированные; MinVer проверен локально: 0.7.0/0.1.0).
- ИНЦИДЕНТ: первый пуш 5 тегов ОДНИМ push не запустил workflow (лимит GitHub: >3 тегов за пуш
  не триггерят). Лечение: delete+re-push каждого тега отдельно — сработало.
- markdown/v0.1.0: workflow завершён 17:06 UTC, GitHub Release создан ботом, 5 ассетов
  (nupkg/snupkg/bom.json). NuGet-индексация нового ID на момент проверки ещё не завершилась (404).
- Остальные 4 тега перепушены по одному; ВСЕ 5 publish-workflow подтверждены зелёными
  (напр. Publish DataGridEx #6, commit 6f0d16d, completed successfully, 2m39s — свежая страница
  workflow с cache-buster). GitHub Releases созданы ботом, ассеты проверены:
  Ti-Soft.DataGridEx.0.7.0.nupkg (39.1KB), Ti-Soft.Markdown.0.1.0.nupkg (28.8KB) + snupkg + bom.json
  (версии корректные, MinVer сработал).
- NUGET СТАТУС: шаг «Push to NuGet» прошёл (workflow зелёный ⇒ push принят, 202 Accepted),
  НО в публичном индексе flatcontainer пакеты не появились за ~40+ мин (все 5 ID проверены
  многократно). Каталог NuGet активен в окне 17:06–17:17 (другие пакеты обрабатываются) ⇒
  не глобальный сбой. Вероятно асинхронная валидация/индексация или hold (3 новых ID + только что
  созданные trusted-publishing политики). Точный статус виден только в аккаунте NuGet пользователя
  (Account → Packages: Validating/Failed validation/Pending) и в письмах NuGet; полные логи
  Actions — после sign-in. Из этой сессии аккаунт NuGet/логи не видны (API GitHub rate-limit).
- УРОК на будущие релизы: пушить теги по одному (или ≤3 за пуш); мониторить через api.nuget.org
  flatcontainer и releases.atom/expanded_assets (живые), HTML Actions кэшируется fetch-инструментом
  (обход — уникальный query).

## ЗАВЕРШЕНИЕ (2026-12-29): публикация подтверждена, проект закрыт
Пользователь: «Все пакеты опубликованы. Можно завершать этот проект».
ПРОВЕРКА АРХИТЕКТОРА (api.nuget.org/v3-flatcontainer, фактически):
- Ti-Soft.DataGridEx: 0.7.0 ✓ (в списке 0.2.1…0.7.0)
- Ti-Soft.Markdown: 0.1.0 ✓
- Ti-Soft.UpDown: 0.1.0 ✓
- Ti-Soft.Avalonia.DataGridEx: 0.1.0 ✓
- Ti-Soft.MaskedEdit: 0.1.1 ✓
Задержка листинга (~часы) была фоновой валидацией/индексацией NuGet, не ошибкой pipeline.
Итог проекта: ревью F1–F9 → исправления S1–S7 (232 теста) → документация/LICENSE →
embed-core (без отдельного core-пакета) → merge main → релиз 5 пакетов. Бэклог (не блокирует):
multi-target net8.0 для Markdown, GFM-краевые случаи, табы в code-блоках, WPF SubscribeState,
Markdown-тесты в CI-linux.

## Архив: пауза 2026-12-28 (снята)
Пользователь: «Пуши в NuGet ушли. По почте пока ничего не приходило… Не придёт до завтра — будем разбираться».
- Дополнение перед закрытием сессии: по запросу пользователя убраны упоминания GitFlic из README
  (корневой + секция dual-push в DataGridEx README); коммит 90ce63b запушен. Git remote НЕ менялся.
- Состояние: main = 90ce63b (GitHub+GitFlic), дерево чистое; теги v0.7.0/v0.1.1/v0.1.0×3 на месте
  (теги на 6f0d16d — README-коммит после тегов, на публикацию не влияет);
  5 publish-workflow зелёные, релизы с ассетами созданы; листинг NuGet НЕ подтверждён
  (flatcontainer без новых версий на момент паузы; писем пользователю нет).
- ТОЧКА ВОЗОБНОВЛЕНИЯ (завтра): 1) проверить индексы
  api.nuget.org/v3-flatcontainer/{ti-soft.datagridex,ti-soft.markdown,ti-soft.updown,ti-soft.avalonia.datagridex,ti-soft.maskededit}/index.json
  (ожидаем 0.7.0 / 0.1.0 / 0.1.0 / 0.1.0 / 0.1.1); 2) спросить пользователя про статус
  Account→Packages на nuget.org и письма; 3) если пакетов нет/Failed validation — открыть лог шага
  «Push to NuGet» соответствующего run (пользователь под sign-in) и разобрать причину;
  при необходимости delete+re-push тега по одному (команды в artifacts/retag*.txt).
- Не делать без подтверждения: повторные пуши тегов, правки workflow, новые коммиты.
