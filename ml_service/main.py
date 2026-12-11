"""
FastAPI ML-микросервис для GitAnalyzer.

Эндпоинты:
- GET /health — проверка доступности
- POST /burnout — анализ выгорания по коммитам автора
- POST /codestory — генерация истории проекта
"""

import sys
import os
from fastapi import FastAPI, HTTPException
from pydantic import BaseModel
from typing import Optional

# Добавляем путь к проекту для импортов
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from burnout.features import extract_author_weekly_features
from burnout.model import analyze_burnout
from codestory.generator import generate_story


app = FastAPI(title="GitAnalyzer ML Service", version="1.0.0")


# --- Pydantic модели ---

class CommitDTO(BaseModel):
    sha: str
    author: str
    email: Optional[str] = ""
    date: str  # ISO format
    message: str
    added_lines: int = 0
    deleted_lines: int = 0
    files_changed: int = 0


class BurnoutRequest(BaseModel):
    commits: list[CommitDTO]


class BurnoutResponse(BaseModel):
    author: str
    overall_score: float
    weekly_stress: list[float]
    week_labels: list[str]
    summary: str


class CodeStoryRequest(BaseModel):
    commits: list[CommitDTO]
    project_name: str | None = None


class CodeStoryResponse(BaseModel):
    title: str
    chapters: list[str]
    full_text: str


# --- Эндпоинты ---

@app.get("/health")
def health():
    return {"status": "ok"}


@app.post("/burnout", response_model=BurnoutResponse)
def burnout(req: BurnoutRequest):
    if not req.commits:
        raise HTTPException(status_code=400, detail="Список коммитов пуст")
    
    # Берём первого автора (если несколько — по первому)
    author = req.commits[0].author
    if not author:
        raise HTTPException(status_code=400, detail="Не указан автор")
    
    # Преобразуем в dict
    commits_dict = [c.model_dump() for c in req.commits]
    
    # Извлекаем фичи
    weekly = extract_author_weekly_features(commits_dict, author)
    
    # Анализируем
    result = analyze_burnout(weekly, author)
    
    return result


@app.post("/codestory", response_model=CodeStoryResponse)
def codestory(req: CodeStoryRequest):
    if not req.commits:
        raise HTTPException(status_code=400, detail="Список коммитов пуст")
    
    commits_dict = [c.model_dump() for c in req.commits]
    
    # Генерируем историю (без LLM если модель не загрузится)
    result = generate_story(commits_dict, use_llm=False, project_name=req.project_name)
    
    return result


if __name__ == "__main__":
    import uvicorn
    uvicorn.run(app, host="127.0.0.1", port=8765)
