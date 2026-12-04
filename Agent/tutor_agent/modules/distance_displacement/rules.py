"""Hard limits of a Distance and Displacement plan. Mirrors NSPlanLoader.Sanitize in NSPlan.cs: the game clamps a tier
outside 1-3, goes by the tier when walks/questions disagree with it, and asks the level's original concept question
when questionIds[i] is not one of Level i+1's concept questions; keep the two in step."""

from __future__ import annotations

from .models import (CONCEPT_QUESTIONS, LEVEL_WALKS, LEVELS, QUESTION_META, TIERS, DDPlan, LevelPlan,
                     measurement_questions)


def level_errors(lp: LevelPlan, bank_ids: set[str]) -> list[str]:
    name = f"Level {lp.level + 1}"
    if lp.tier not in TIERS:
        return [f"{name}: tier {lp.tier} must be 1, 2 or 3"]
    e = []
    walks = list(LEVEL_WALKS[lp.level][lp.tier])
    if lp.walks and lp.walks != walks:
        e.append(f"{name}: walks {lp.walks} do not match tier {lp.tier} ({walks})")
    expected = measurement_questions(lp.level, lp.tier)
    if lp.questions and lp.questions != expected:
        e.append(f"{name}: measurement questions {lp.questions} do not match tier {lp.tier}'s walk ({expected})")
    missing = [q for q in expected if q not in bank_ids]
    if missing:
        e.append(f"{name}: the bank lacks tier {lp.tier}'s measurement questions {missing}")
    return e


def plan_errors(plan: DDPlan, bank) -> list[str]:
    if [lp.level for lp in plan.levels] != list(LEVELS):
        return ["plan must have levels 0, 1, 2 in order"]
    bank_ids = {q.id for q in bank}
    e = []
    for lp in plan.levels:
        e += level_errors(lp, bank_ids)
    for i, qid in enumerate(plan.questionIds[:3]):
        if qid not in CONCEPT_QUESTIONS[i]:
            kind = "a measurement question" if QUESTION_META.get(qid, ("", 0, ""))[2] else (
                f"a Level {QUESTION_META[qid][1]} question" if qid in QUESTION_META else "not a game question")
            e.append(f"questionIds[{i}] {qid!r} is {kind}; Level {i + 1}'s concept questions are "
                     f"{', '.join(CONCEPT_QUESTIONS[i])}")
    return e
