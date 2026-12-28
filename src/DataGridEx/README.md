# DataGridEx

WPF `DataGrid` с исправлениями и расширениями. Пакет: `Ti-Soft.DataGridEx`.
Основано на исходниках [dotnet/wpf](https://github.com/dotnet/wpf) (MIT, .NET Foundation).

Первая фича — **футер**: зафиксированная нижняя лента, синхронная с колонками
по горизонтали, с объединением столбцов (`ColumnSpan`) и стилизацией.

## Структура

- `src/DataGridEx` — библиотека (net8.0-windows);
- `tests/DataGridEx.Tests` — xUnit-тесты (layout-математика футера, headless STA);
- `tests/DataGridEx.TestApp` — приложение-тестер для визуальной обкатки;
- `upstream/wpf` — эталонные исходники dotnet/wpf (не редактируются, в git не входят);
- `.agent/plans/` — план проекта;
- `artifacts/` — все бины и obj (см. `Directory.Build.props`).

## Восстановление эталонных исходников

```bash
git clone --depth 1 --branch release/8.0 --filter=blob:none --sparse \
    https://github.com/dotnet/wpf.git upstream/wpf
cd upstream/wpf
git sparse-checkout set \
    src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls \
    src/Microsoft.DotNet.Wpf/src/Themes
```

Зафиксированный commit: `b9b4ce829307698223daa43d549dda9479b900ae` (release/8.0).

## Сборка и тесты

```bash
dotnet build
dotnet test
```

Артефакты — в `artifacts/` на уровне решения.

## Репозитории (dual-push)

Один `origin` с двумя `pushurl` (как в LLMScanHelper): `git push origin` шлёт в оба:
- GitFlic: `git@gitflic.ru:titeha/datagridex.git`
- GitHub: `git@github.com:titeha/DataGridEx.git`

Обе площадки и локальный репозиторий — **SHA-1** (GitFlic на JGit не поддерживает SHA-256).
Восстановление настройки:
```bash
git remote add origin git@github.com:titeha/DataGridEx.git
git remote set-url --push --add origin git@gitflic.ru:titeha/datagridex.git
git remote set-url --push --add origin git@github.com:titeha/DataGridEx.git
```

## CI/CD и публикация NuGet

Как в LzmaSharp: MinVer (версия из git-тега), префикс пакета `Ti-Soft.DataGridEx`.
- `.github/workflows/ci.yml` — сборка + тесты + аудит уязвимостей на каждый пуш ветки и PR
  (раннер `windows-latest`, т.к. WPF).
- `.github/workflows/publish.yml` — публикация **только по тегу** `v/X.Y.Z`: тесты → pack →
  SBOM → NuGet trusted publishing (OIDC) → GitHub Release.

Версия: тег `v0.1.0` → пакет `0.1.0`; между тегами — pre-release (`0.1.0-alpha.0.N`).

Одноразовая настройка публикации:
1. На nuget.org создать trusted-publishing политику для `Ti-Soft.DataGridEx` (или `Ti-Soft.*`),
   привязанную к `titeha/DataGridEx` и файлу `publish.yml`.
2. В GitHub repo: Settings → Secrets and variables → Actions → Variables: `NUGET_USER` = имя
   аккаунта nuget.org.

Релиз: `git tag -a v0.1.0 -m "..." && git push origin v0.1.0` (тег уходит в оба репозитория,
GitHub Actions публикует пакет).

## Фильтры

Включение: attached-свойство `dgx:DataGridFilter.Kind` на колонке:
`None` (без фильтра), `String`, `Number`, `Date`, `Simple` (строка ввода под заголовком).

```xml
<DataGridTextColumn Header="Наименование" Binding="{Binding Name}"
                    dgx:DataGridFilter.Kind="String"/>
```

UI: у String/Number/Date — кнопка-дропдаун в заголовке, открывает popup: поле ввода,
список имеющихся значений с галочками (автозаполняется из данных), tri-state «Выбрать все»,
кнопка «Очистить» и подсказка синтаксиса. У Simple — строка ввода под заголовком.

Логика (гибрид, два канала по И):
- **Список**: отмеченные значения; если отмечены все — не ограничивает.
- **Ввод**: по умолчанию строка — `Contains` без учёта регистра; число/дата — равенство или
  диапазон. Диапазоны: `10..20`, `01.01.2026..31.01.2026`; открытые границы `..20`, `10..`;
  для чисел также `10-20`. Нераспознанный ввод не ограничивает выдачу.

Делегирование в код: задайте `dgx:DataGridFilter.InputFilter` (делегат
`(column, input) -> IEnumerable<object?>` допустимых значений). Если задан — канал ввода
считает код вместо встроенного предиката. Фильтрация применяется через `ICollectionView.Filter`
(сортировка/группировка сохраняются), список значений читается из исходной коллекции.

Стилизация элементов фильтра и отдельные панели Number/Date — в плане развития.

## Лицензия

MIT — см. LICENSE в корне репозитория. Основано на исходниках dotnet/wpf (MIT, .NET Foundation).