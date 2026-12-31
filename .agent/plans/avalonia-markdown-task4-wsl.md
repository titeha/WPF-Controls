# Задание 4 (опционально, до R1): проверка кроссплатформенности в WSL (Linux)

Репозиторий: `W:/Projects/Windows/Ti-Soft.Wpf-Controls`, ветка `feature/avalonia-markdown` (ed30e78).
Цель: локальная репетиция CI linux-джоба до пуша — сборка и headless-тесты Avalonia-части в WSL.
Это ПРОВЕРКА, не разработка: код репозитория не менять.

## Шаг 0 — окружение
1. `wsl -l -v` — есть ли дистрибутив; `wsl dotnet --version` — SDK внутри WSL
   (global.json: 10.0.101 rollForward latestMajor → нужен SDK ≥ 10).
2. Если SDK нет — СТОП и сообщи; установка только после подтверждения пользователя.

## Шаг 1 — рабочая копия
- Клонировать в файловую систему WSL (НЕ собирать в /mnt/w — obj/artifacts конфликтуют
  с Windows-деревом): `git clone /mnt/w/Projects/Windows/Ti-Soft.Wpf-Controls ~/Ti-Soft.Wpf-Controls`
  (ветка feature/avalonia-markdown; клонируется закоммиченное состояние).
- NuGet-кеш в WSL свой (~/.nuget/packages), Windows-кеш не используется. Restore требует сети.
  Если офлайн — СТОП и сообщи (альтернатива: проверка CI на пуш). Кеш из Windows не копировать
  без подтверждения.

## Шаг 2 — проверки (зеркало CI linux-джоба)
- `dotnet build tests/Avalonia.DataGridEx.TestApp -c Release`
- `dotnet build tests/Avalonia.Markdown.TestApp -c Release`
- `dotnet test tests/Avalonia.DataGridEx.Tests -c Release` → ожидается 21 зелёный
- `dotnet test tests/Avalonia.Markdown.Tests -c Release` → ожидается 24 зелёных
- WPF-проекты на Linux не собираются — весь sln НЕ трогать.

## Шаг 3 — отчёт
`.agent/report/avalonia-markdown-wsl-report.md` (в Windows-репо): дистрибутив/версия SDK,
фактические числа тестов, Linux-специфичные проблемы (шрифты/headless/пути) с точными ошибками.
Сбои не чинить кодом — зафиксировать и сообщить (решение за супервизором/пользователем).

## Запрещено
Правки кода репозитория; пуши/теги; установка SDK/пакетов без подтверждения; сборка всего sln в WSL.
Конвенции: русский отчёт, без CJK-символов.