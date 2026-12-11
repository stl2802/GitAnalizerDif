"""
Генератор истории проекта.

Группирует коммиты по месяцам, выявляет темы (по ключевым словам),
формирует промпт и генерирует текст (через transformers или шаблонно).
"""

import re
from datetime import datetime
from typing import Optional


# Ключевые слова для определения тем
TOPIC_KEYWORDS = {
    "auth": ["auth", "login", "register", "token", "session", "password"],
    "database": ["db", "sql", "migration", "schema", "model", "entity"],
    "api": ["api", "endpoint", "route", "rest", "graphql"],
    "frontend": ["ui", "frontend", "react", "vue", "angular", "css", "html", "component"],
    "refactor": ["refactor", "clean", "lint", "style", "rename", "move", "extract"],
    "fix": ["fix", "bug", "patch", "hotfix", "issue"],
    "test": ["test", "spec", "unit", "integration", "coverage"],
    "docs": ["doc", "readme", "comment", "documentation"],
    "deploy": ["deploy", "docker", "ci", "cd", "pipeline", "config"],
    "feature": ["feature", "add", "implement", "new"],
}

TOPIC_NAMES = {
    "auth": "авторизация",
    "database": "база данных",
    "api": "API",
    "frontend": "интерфейс",
    "refactor": "рефакторинг",
    "fix": "исправление ошибок",
    "test": "тестирование",
    "docs": "документация",
    "deploy": "развёртывание",
    "feature": "новые функции",
}


def _classify_message(msg: str) -> str:
    """Определяет тему коммита по ключевым словам в сообщении."""
    msg_lower = msg.lower()
    for topic, keywords in TOPIC_KEYWORDS.items():
        for kw in keywords:
            if kw in msg_lower:
                return topic
    return "other"


def _group_commits_by_month(commits: list[dict]) -> list[dict]:
    """Группирует коммиты по месяцам и считает статистику."""
    months = {}
    for c in commits:
        dt = datetime.fromisoformat(c["date"])
        key = dt.strftime("%Y-%m")
        if key not in months:
            months[key] = {"commits": [], "count": 0}
        months[key]["commits"].append(c)
        months[key]["count"] += 1
    
    result = []
    for key in sorted(months.keys()):
        group = months[key]
        messages = [c.get("message", "") for c in group["commits"]]
        topics = [_classify_message(m) for m in messages]
        
        # Топ тем за месяц
        topic_counts = {}
        for t in topics:
            topic_counts[t] = topic_counts.get(t, 0) + 1
        top_topics = sorted(topic_counts.items(), key=lambda x: -x[1])[:3]
        
        total_lines = sum(
            c.get("added_lines", 0) + c.get("deleted_lines", 0) for c in group["commits"]
        )
        
        result.append({
            "month": key,
            "commit_count": group["count"],
            "top_topics": [TOPIC_NAMES[t] for t, _ in top_topics if t != "other"],
            "total_lines": total_lines,
            "messages_sample": messages[:5],
        })
    
    return result


def _build_prompt(grouped: list[dict], project_name: str = "Проект") -> str:
    """Формирует промпт для генерации текста."""
    lines = [f"Напиши краткую историю развития проекта на русском языке."]
    lines.append(f"")
    
    for g in grouped:
        month = g["month"]
        count = g["commit_count"]
        topics = ", ".join(g["top_topics"])
        lines.append(f"- {month}: {count} коммитов")
        if topics:
            lines.append(f"  Темы: {topics}")
    
    lines.append(f"")
    lines.append(f"История (на русском, 3-4 предложения):")
    
    return "\n".join(lines)


def _prepare_generator(model_name: str = "distilgpt2"):
    """Загружает модель и токенизатор для генерации текста."""
    tokenizer = AutoTokenizer.from_pretrained(model_name)
    model = AutoModelForCausalLM.from_pretrained(model_name)
    generator = pipeline("text-generation", model=model, tokenizer=tokenizer)
    # DistilGPT2 не имеет pad_token
    if tokenizer.pad_token is None:
        tokenizer.pad_token = tokenizer.eos_token
    return generator


def generate_story(
    commits: list[dict],
    model_name: str = "distilgpt2",
    use_llm: bool = True,
    project_name: str | None = None,
) -> dict:
    """
    Генерирует историю проекта на основе коммитов.
    
    Возвращает:
    {
        "title": str,
        "chapters": [str, ...],
        "full_text": str,
    }
    """
    if not commits:
        return {
            "title": "",
            "chapters": [],
            "full_text": "Нет данных о коммитах",
        }
    
    # Группируем по месяцам
    grouped = _group_commits_by_month(commits)
    
    title = (project_name or "").strip() or "История проекта"
    
    chapters = []
    for g in grouped:
        chapter = f"{g['month']} · Коммитов: {g['commit_count']}"
        if g["top_topics"]:
            chapter += f" · {', '.join(g['top_topics'])}"
        chapters.append(chapter)
    
    # Пробуем сгенерировать текст
    full_text = ""
    if use_llm:
        try:
            prompt = _build_prompt(grouped)
            generator = _prepare_generator(model_name)
            result = generator(
                prompt,
                max_new_tokens=100,
                temperature=0.7,
                do_sample=True,
                pad_token_id=generator.tokenizer.pad_token_id,
                eos_token_id=generator.tokenizer.eos_token_id,
            )
            generated = result[0]["generated_text"]
            # Отрезаем промпт, оставляем только сгенерированную часть
            if prompt in generated:
                full_text = generated[len(prompt):].strip()
            else:
                full_text = generated.strip()
        except Exception as e:
            full_text = f"Ошибка генерации текста: {e}"
    
    if not full_text:
        # Fallback: шаблонный текст
        parts = []
        for g in grouped:
            text = f"Число коммитов за {g['month']} — {g['commit_count']}."
            if g["top_topics"]:
                text += f" Основные темы — {', '.join(g['top_topics'])}."
            parts.append(text)
        full_text = " ".join(parts)
    
    return {
        "title": title,
        "chapters": chapters,
        "full_text": full_text,
    }
