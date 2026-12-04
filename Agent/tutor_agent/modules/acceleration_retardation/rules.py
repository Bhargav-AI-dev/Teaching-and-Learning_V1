"""Hard limits of an Acceleration & Retardation plan. Mirrors ArPlanLoader.Sanitize in ArPlan.cs: the game drops
unknown missions and tips and plays a level with fewer than 2 missions as standard, so keep the two in step."""

from __future__ import annotations

from .models import L1, L2, L3, MIN_VARIANTS, QUESTION_IDS, TIPS, VARIANTS, ArPlan, LevelPlan


def level_errors(lp: LevelPlan) -> list[str]:
    name = f"Level {lp.level + 1}"
    known = VARIANTS.get(lp.level, ())
    e = []
    if not MIN_VARIANTS <= len(lp.variants) <= len(known):
        e.append(f"{name}: give {MIN_VARIANTS}-{len(known)} missions (a failed attempt brings a new one)")
    if len(set(lp.variants)) != len(lp.variants):
        e.append(f"{name}: a mission is listed twice")
    unknown = [v for v in lp.variants if v not in known]
    if unknown:
        e.append(f"{name}: unknown missions {unknown}; use {', '.join(known)}")
    if lp.tip and lp.tip not in TIPS.get(lp.level, ()):
        e.append(f"{name}: tip {lp.tip!r} must be empty or one of {', '.join(TIPS.get(lp.level, ()))}")
    return e


def plan_errors(plan: ArPlan, bank) -> list[str]:
    if [lp.level for lp in plan.levels] != [L1, L2, L3]:
        return ["plan must have levels 0, 1, 2 in order"]
    e = []
    for lp in plan.levels:
        e += level_errors(lp)
    if sorted(plan.questionIds) != sorted(QUESTION_IDS):
        e.append("questionIds must be rescue_speed, rescue_average and rescue_distance in some order (the rescue-question kinds)")
    return e
