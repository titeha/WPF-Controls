# Ti-Soft.Wpf-Controls

Mono-repo UI-компонентов Ti-Soft: WPF-контролы, Avalonia-порт и кроссплатформенные библиотеки.
Одно решение — несколько **независимых NuGet-пакетов**
(потребитель тянет только нужное, без связанного версионирования).

Репозитории: [GitHub](https://github.com/titeha/WPF-Controls) · [GitFlic](https://gitflic.ru/titeha/wpf-controls).
`git push origin` шлёт в оба (dual-push).

## Состав
| Проект | Пакет | Тег публикации |
|---|---|---|
| `src/DataGridEx` | `Ti-Soft.DataGridEx` (WPF) | `datagridex/vX.Y.Z` |
| `src/MaskedEdit` | `Ti-Soft.MaskedEdit` (WPF) | `maskededit/vX.Y.Z` |
| `src/DataGrid.Core` | `Ti-Soft.DataGrid.Core` (общая логика фильтров) | `datagridcore/vX.Y.Z` |
| `src/Avalonia.DataGridEx` | `Ti-Soft.Avalonia.DataGridEx` (Avalonia) | `avaloniadatagridex/vX.Y.Z` |
| `src/Markdown.Core` | `Ti-Soft.Markdown` | `markdown/vX.Y.Z` |
| `src/UpDown` | `Ti-Soft.UpDown` | `updown/vX.Y.Z` |

Тесты и тестеры: `tests/DataGridEx.*`, `tests/MaskedEdit.*`, `tests/Avalonia.DataGridEx.*`,
`tests/Markdown.Core.Tests`, `tests/UpDown.*`.

Avalonia-порт: футер + колоночные фильтры (MaskedTextBox в Avalonia встроенный — MaskedEdit не портируется).
`Ti-Soft.Markdown` — кроссплатформенный парсер (net10.0), `Ti-Soft.UpDown` — WPF-контрол.
Эталонные исходники dotnet/wpf: `upstream/wpf` (sparse clone, в git не входит).

## CI/CD
- `ci.yml` — сборка + тесты всех контролов (windows-latest) и кроссплатформенной части
  core+Avalonia (ubuntu-latest) на пуш/PR.
- `publish-datagridex.yml` / `publish-maskededit.yml` / `publish-datagridcore.yml` /
  `publish-avalonia-datagridex.yml` / `publish-markdown.yml` / `publish-updown.yml` —
  публикация **по тегу** своего пакета:
  тесты → pack → SBOM → NuGet trusted publishing (OIDC) → GitHub Release.
- Версия из тега (MinVer, per-package префикс). Между тегами — pre-release.
- Порядок релиза: сначала `datagridcore/v*` (от core зависят WPF- и Avalonia-пакеты),
  затем `datagridex/v*` / `avaloniadatagridex/v*` на том же коммите.

Одноразовая настройка NuGet: trusted-publishing политика на каждый пакет, привязанная к
`titeha/WPF-Controls` и соответствующему workflow-файлу; repo-переменная `NUGET_USER`.

## Принципы
- Одно решение, много пакетов; новые контролы — отдельные проекты/пакеты.
- Чистая логика отделена от UI (`Ti-Soft.DataGrid.Core`) и переиспользуется портами
  (Avalonia → Linux/macOS; MAUI/WinUI 3 — позже).
- WPF-пакеты не тащат кроссплатформенные зависимости; Avalonia-пакеты — отдельные.

## Сборка
```bash
dotnet build
dotnet test
```
Артефакты всех проектов — в общем `artifacts/` (см. `Directory.Build.props`).

## Лицензия

MIT — см. [LICENSE](LICENSE). Copyright (c) 2026 Artemy Sobolev (Ti-Soft).