"""Question bank checks and question choice, shared by every module."""

from __future__ import annotations

from .models import Question


def question_errors(q: Question, module) -> list[str]:
    lo, hi = module.option_count
    e = []
    if not lo <= len(q.options) <= hi or not 0 <= q.correct < len(q.options):
        e.append(f"question {q.id}: needs {lo}-{hi} options and a correct index among them" if lo != hi
                 else f"question {q.id}: needs {lo} options and correct 0-{lo - 1}")
    if not 1 <= q.level <= module.levels:
        e.append(f"question {q.id}: level must be 1-{module.levels} (the level whose idea it checks)")
    if q.concept not in module.concepts:
        e.append(f"question {q.id}: unknown concept {q.concept!r}")
    if not 1 <= q.difficulty <= 3:
        e.append(f"question {q.id}: difficulty must be 1-3")
    return e + module.question_errors(q)


def choice_errors(question_ids: list[str], bank: list[Question]) -> list[str]:
    e = []
    if len(question_ids) != 3 or len(set(question_ids)) != 3:
        e.append("questionIds must be exactly 3 distinct ids")
    known = {q.id for q in bank}
    missing = [x for x in question_ids if x not in known]
    if missing:
        e.append(f"unknown question ids {missing}; choose from the bank")
    return e


def pick_questions(metrics: dict, bank: list[Question], concepts) -> list[str]:
    """Three questions: the weakest concepts first; difficulty follows mastery, and questions from the last
    final check are avoided when possible."""
    mastery = metrics.get("mastery", {}) if metrics else {}
    known = [v for v in mastery.values() if v is not None]
    overall = sum(known) / len(known) if known else None   # difficulty for concepts not tested yet
    order = sorted(concepts, key=lambda c: (mastery.get(c) if mastery.get(c) is not None else 0.5))
    last = set(metrics.get("lastQuestionIds", [])) if metrics else set()
    chosen: list[str] = []
    for concept in order:
        if len(chosen) == 3:
            break
        m = mastery.get(concept) if mastery.get(concept) is not None else overall
        target = 1 if m is None or m < 0.4 else 2 if m < 0.75 else 3
        pool = [q for q in bank if q.concept == concept and q.id not in chosen]
        if not pool:
            continue
        pool.sort(key=lambda q: (q.id in last, abs(q.difficulty - target)))
        chosen.append(pool[0].id)
    for q in bank:   # a tiny bank: fill up with anything unused
        if len(chosen) == 3:
            break
        if q.id not in chosen:
            chosen.append(q.id)
    return chosen[:3]
