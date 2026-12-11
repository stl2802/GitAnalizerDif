"""
Модель детектора выгорания.

Использует IsolationForest для поиска аномальных недель
по фичам: ночные коммиты, длина сообщений, размер коммита, частота.

IsolationForest обучается на данных автора и помечает аномалии.
Чем больше аномалий подряд — тем выше уровень стресса.
"""

import numpy as np
import pandas as pd
from sklearn.ensemble import IsolationForest


def analyze_burnout(weekly_features: pd.DataFrame, author: str) -> dict:
    """
    Принимает DataFrame с недельными фичами автора.
    Возвращает словарь с результатами анализа.
    
    Возвращает:
    {
        "author": str,
        "overall_score": float (0-1, чем выше тем больше стресс),
        "weekly_stress": [float, ...] — уровень стресса по неделям,
        "week_labels": [str, ...] — подписи недель,
        "summary": str — текстовое описание
    }
    """
    if weekly_features.empty or len(weekly_features) < 2:
        return {
            "author": author,
            "overall_score": 0.0,
            "weekly_stress": [],
            "week_labels": [],
            "summary": "Недостаточно данных для анализа (минимум 2 недели)",
        }
    
    # Признаки для модели
    feature_cols = ["avg_hour", "night_ratio", "avg_msg_len", "avg_size", "commit_count", "size_std"]
    X = weekly_features[feature_cols].copy()
    
    # Нормализация
    X = (X - X.mean()) / (X.std() + 1e-8)
    X = X.fillna(0)
    
    # IsolationForest
    model = IsolationForest(
        n_estimators=100,
        contamination=0.3,  # ожидаем ~30% аномальных недель пик
        random_state=42,
    )
    model.fit(X)
    
    # Аномалии: -1 = аномалия, 1 = норма
    anomaly_labels = model.predict(X)
    
    # Преобразуем в score: -1 → 1 (стресс), 1 → 0 (норма)
    # Сглаживаем скользящим средним (3 недели)
    raw_scores = np.where(anomaly_labels == -1, 1.0, 0.0)
    if len(raw_scores) >= 3:
        smoothed = np.convolve(raw_scores, np.ones(3)/3, mode='same')
    else:
        smoothed = raw_scores
    
    # Нормализуем в 0-1
    weekly_stress = smoothed.tolist()
    if max(weekly_stress) > 0:
        weekly_stress = [round(s / max(weekly_stress), 4) for s in weekly_stress]
    
    week_labels = [
        f"{int(row['year'])}-W{int(row['week']):02d}"
        for _, row in weekly_features.iterrows()
    ]
    
    overall_score = round(float(np.mean(weekly_stress)), 4)
    
    # Генерация текстового summary
    summary = _generate_summary(author, overall_score, weekly_stress, weekly_features)
    
    return {
        "author": author,
        "overall_score": overall_score,
        "weekly_stress": weekly_stress,
        "week_labels": week_labels,
        "summary": summary,
    }


def _generate_summary(author: str, score: float, stress: list, features: pd.DataFrame) -> str:
    """Генерирует текстовое описание результатов анализа."""
    total_weeks = len(stress)
    high_stress_weeks = sum(1 for s in stress if s > 0.6)
    night_ratio = features["night_ratio"].mean()
    avg_msg = features["avg_msg_len"].mean()
    
    lines = []
    lines.append(f"Анализ выгорания для {author}:")
    lines.append(f"- Всего недель: {total_weeks}")
    lines.append(f"- Недель с высоким стрессом: {high_stress_weeks}")
    lines.append(f"- Общий показатель стресса: {score:.2f}")
    lines.append(f"- Доля ночных коммитов: {night_ratio:.0%}")
    lines.append(f"- Средняя длина сообщений: {avg_msg:.0f} символов")
    
    if score > 0.6:
        lines.append("\nВывод: высокий уровень стресса. Рекомендуется обратить внимание")
        lines.append("на режим работы и распределение нагрузки.")
    elif score > 0.3:
        lines.append("\nВывод: умеренный уровень стресса. Наблюдаются отдельные")
        lines.append("периоды интенсивной работы.")
    else:
        lines.append("\nВывод: низкий уровень стресса. Равномерная нагрузка.")
    
    if night_ratio > 0.3:
        lines.append("⚠️ Много ночных коммитов — возможное выгорание.")
    
    return "\n".join(lines)