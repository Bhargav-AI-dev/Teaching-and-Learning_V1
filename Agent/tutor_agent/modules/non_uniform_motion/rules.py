"""Hard limits of a Non-Uniform Motion plan. Mirrors NumPlanLoader.Sanitize in NumPlan.cs: the game drops unknown
setups and resets an unknown tip, so keep the two in step when a limit changes."""

from __future__ import annotations

from .models import DISTANCE_CHOICES, L1, L2, L3, QUESTION_IDS, SETUPS, TIME_CHOICES, LevelPlan, NumPlan


def level_errors(lp: LevelPlan) -> list[str]:
    name = f"Level {lp.level + 1}"
    known = SETUPS.get(lp.level, ())
    e = []
    if not 1 <= len(lp.variants) <= len(known):
        e.append(f"{name}: give 1-{len(known)} setups")
    if len(set(lp.variants)) != len(lp.variants):
        e.append(f"{name}: a setup is listed twice")
    unknown = [v for v in lp.variants if v not in known]
    if unknown:
        e.append(f"{name}: unknown setups {unknown}; use {', '.join(known)}")
    if lp.distanceTip not in (0,) + DISTANCE_CHOICES:
        e.append(f"{name}: distanceTip {lp.distanceTip:g} must be 0, 5, 10 or 20")
    if lp.timeTip not in (0,) + TIME_CHOICES:
        e.append(f"{name}: timeTip {lp.timeTip:g} must be 0, 1, 2 or 3")
    return e


def plan_errors(plan: NumPlan, bank) -> list[str]:
    if [lp.level for lp in plan.levels] != [L1, L2, L3]:
        return ["plan must have levels 0, 1, 2 in order"]
    e = []
    for lp in plan.levels:
        e += level_errors(lp)
    if plan.startLevel != 0:
        e.append("startLevel must be 0: the final check asks about the readings of every level")
    if list(plan.questionIds) != list(QUESTION_IDS):
        e.append("questionIds must be final_L1, final_L2, final_L3 (the game builds them from the student's readings)")
    return e