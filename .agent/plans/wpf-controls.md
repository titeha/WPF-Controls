# План: Ti-Soft.Wpf-Controls (объединяющее решение)

## Цель
Одно WPF-решение с несколькими независимыми пакетами; сейчас DataGridEx + MaskedEdit.
Мультиплатформа (Avalonia/MAUI/WinUI3) — позже, отдельными портами, не грузить WPF-пакеты.

## Сделано
- Mono-repo: проекты ПЕРЕНЕСЕНЫ внутрь (src/DataGridEx, src/MaskedEdit, tests/*), общий
  Directory.Build.props (один artifacts/), global.json, .gitignore, upstream/wpf.
- Решение Ti-Soft.Wpf-Controls.sln: 6 проектов (2 библиотеки + 2 теста + 2 тестера).
- csproj: MinVerTagPrefix per-package (datagridex/v, maskededit/v), локальные README пакетов,
  RepositoryUrl → github.com/titeha/WPF-Controls.
- CI: ci.yml (все тесты) + publish-datagridex.yml / publish-maskededit.yml (по тегу, OIDC, SBOM).
- Dual-push: origin fetch GitHub WPF-Controls, pushurl GitFlic wpf-controls + GitHub.
- Сборка 0 ошибок; тесты 45 + 13 = 58 зелёные.

## Решение пользователя (стратегия)
- Сейчас только WPF; Avalonia отдельно позже (Linux подтянется); MAUI/WinUI3 — когда WPF отлажен.
- Новые контролы накидывать в это решение отдельными пакетами.

## Дальше
- Добавлять новые контролы как отдельные проекты/пакеты.
- При необходимости полный mono-repo (перенос проектов) — отдельным решением, не сейчас.
- Порт Avalonia: общий core (MaskParser/FilterLogic) + Avalonia-head.