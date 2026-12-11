"""
Извлечение фич из коммитов для анализа выгорания.

Из каждого коммита берём:
- время (час дня)
- день недели
- длину сообщения
- размер изменений (добавлено + удалено строк)

Для автора считаем агрегированные фичи по неделям:
- средний час коммита (ночные → выше стресс)
- доля ночных коммитов (22:00-06:00)
- средняя длина сообщения (деградация → выше стресс)
- средний размер коммита
- количество коммитов в неделю
- вариативность размера коммитов
"""

from datetime import datetime
import pandas as pd
import numpy as np


def extract_author_weekly_features(commits: list[dict], author: str) -> pd.DataFrame:
    """
    Принимает список коммитов, фильтрует по автору,
    возвращает DataFrame с фичами по неделям.
    
    commits: список dict с полями:
        sha, author, email, date (ISO string), message,
        added_lines, deleted_lines, files_changed
    author: имя автора
    """
    rows = []
    for c in commits:
        if c.get("author") != author:
            continue
        dt = datetime.fromisoformat(c["date"])
        week = dt.isocalendar().week
        year = dt.isocalendar().year
        hour = dt.hour
        msg_len = len(c.get("message", ""))
        total_lines = c.get("added_lines", 0) + c.get("deleted_lines", 0)
        
        rows.append({
            "year": year,
            "week": week,
            "hour": hour,
            "is_night": 1 if hour < 6 or hour >= 22 else 0,
            "msg_len": msg_len,
            "total_lines": total_lines,
        })
    
    if not rows:
        return pd.DataFrame()
    
    df = pd.DataFrame(rows)
    
    # Агрегация по неделям
    weekly = df.groupby(["year", "week"]).agg(
        avg_hour=("hour", "mean"),
        night_ratio=("is_night", "mean"),
        avg_msg_len=("msg_len", "mean"),
        avg_size=("total_lines", "mean"),
        commit_count=("hour", "count"),
        size_std=("total_lines", "std"),
    ).reset_index()
    
    # Замена NaN на 0
    weekly = weekly.fillna(0)
    
    return weekly


def extract_all_features(commits: list[dict]) -> dict:
    """
    Возвращает фичи по каждому автору.
    """
    authors = set(c.get("author", "") for c in commits)
    result = {}
    for author in sorted(authors):
        if not author:
            continue
        df = extract_author_weekly_features(commits, author)
        if not df.empty:
            result[author] = df
    return result