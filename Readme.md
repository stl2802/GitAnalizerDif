# GitAnalyzer

Десктоп-приложение на C# + Avalonia для анализа Git-репозиториев.
Визуализирует активность, статистику авторов, горячие файлы и историю коммитов.
Включает два ML-модуля на Python: детектор выгорания и генератор истории проекта.

## Быстрый старт

```bash
# Клонировать репо
git clone <url>

# Запустить ML-сервис (нужен Python 3.10+)
cd ml_service
pip install -r requirements.txt
uvicorn main:app --port 8765

# Запустить приложение
cd GitAnalyzer
dotnet run
```

## Стек

| Часть | Технология |
|---|---|
| UI | Avalonia + MVVM |
| Git парсинг | LibGit2Sharp |
| Графики | LiveChartsCore |
| ML сервис | Python + FastAPI |
| ML модели | scikit-learn, transformers |

## Структура

```
GitAnalyzerDif/
├── GitAnalyzer/        # C# Avalonia приложение
├── ml_service/         # Python FastAPI ML микросервис
└── md/                 # документация
```
