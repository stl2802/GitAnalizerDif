# GitAnalyzer

Десктоп-приложение на C# + Avalonia для анализа Git-репозиториев.
Визуализирует активность, статистику авторов, горячие файлы и историю коммитов.
Включает два ML-модуля на Python: детектор выгорания и генератор истории проекта.

## Быстрый старт

Нужны Git и .NET 10 SDK. Запусти приложение в PowerShell из корня репозитория.

```powershell
dotnet run --project .\GitAnalyzer\GitAnalyzer.csproj
```

Нажми **Open** и выбери папку локального Git-репозитория. Dashboard, Commits, Heatmap, Authors и Hotspots работают без Python.

### Burnout и Code Story

Для этих вкладок нужен Python 3.10–3.13. Открой второй PowerShell в корне репозитория.

```powershell
cd .\ml_service
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
.\.venv\Scripts\python.exe -m uvicorn main:app --host 127.0.0.1 --port 8765
```

Когда сервис запущен, открой вкладку **Burnout**, выбери автора и нажми **Analyze Burnout**. На вкладке **Code Story** нажми **Generate Story**.

### Тесты

```powershell
dotnet test .\GitAnalyzer.Tests\GitAnalyzer.Tests.csproj
```

## Стек

| Часть | Технология |
|---|---|
| UI | Avalonia + MVVM |
| Git парсинг | LibGit2Sharp |
| Графики | LiveChartsCore |
| ML сервис | Python + FastAPI |
| Burnout | scikit-learn (Isolation Forest) |
| Code Story | Группировка коммитов по месяцам и шаблонный текст |

## Структура

```
GitAnalyzerDif/
├── GitAnalyzer/        # C# Avalonia приложение
├── ml_service/         # Python FastAPI ML микросервис
└── GitAnalyzer.Tests/  # тесты xUnit
```
