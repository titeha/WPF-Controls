# Ti-Soft.Wpf-Controls

Mono-repo WPF-контролов Ti-Soft. Одно решение — несколько **независимых NuGet-пакетов**
(потребитель тянет только нужное, без связанного версионирования).

Репозитории: [GitHub](https://github.com/titeha/WPF-Controls) · [GitFlic](https://gitflic.ru/titeha/wpf-controls).
`git push origin` шлёт в оба (dual-push).

## Состав
| Проект | Пакет | Тег публикации |
|---|---|---|
| `src/DataGridEx` | `Ti-Soft.DataGridEx` | `datagridex/vX.Y.Z` |
| `src/MaskedEdit` | `Ti-Soft.MaskedEdit` | `maskededit/vX.Y.Z` |

Тесты и тестеры: `tests/DataGridEx.*`, `tests/MaskedEdit.*`.
Эталонные исходники dotnet/wpf: `upstream/wpf` (sparse clone, в git не входит).

## CI/CD
- `ci.yml` — сборка + тесты всех контролов (windows-latest) на пуш/PR.
- `publish-datagridex.yml` / `publish-maskededit.yml` — публикация **по тегу** своего пакета:
  тесты → pack → SBOM → NuGet trusted publishing (OIDC) → GitHub Release.
- Версия из тега (MinVer, per-package префикс). Между тегами — pre-release.

Одноразовая настройка NuGet: trusted-publishing политика на каждый пакет, привязанная к
`titeha/WPF-Controls` и соответствующему workflow-файлу; repo-переменная `NUGET_USER`.

## Принципы
- Одно решение, много пакетов; новые контролы — отдельные проекты/пакеты.
- Чистая логика отделена от UI — задел под порты (Avalonia → Linux/macOS, затем MAUI/WinUI 3).
- WPF-пакеты не тащат кроссплатформенные зависимости.

## Сборка
```bash
dotnet build
dotnet test
```
Артефакты всех проектов — в общем `artifacts/` (см. `Directory.Build.props`).