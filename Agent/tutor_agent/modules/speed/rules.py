"""Hard limits of a Speed plan. Mirrors SpeedPlanLoader.Sanitize in SpeedPlan.cs: the game clamps a goal or lives
outside the range, drops unknown tips and question ids, so keep the two in step."""

from __future__ import annotations

from .models import GOAL_RANGE, L1, L2, L3, LIVES_RANGE, QUESTIONS, TIPS, SpeedPlan, LevelPlan


def level_errors(lp: LevelPlan) -> list[str]:
    name = f"Level {lp.level + 1}"
    lo, hi = GOAL_RANGE[lp.level]
    e = []
    if not lo <= lp.goal <= hi:
        e.append(f"{name}: goal {lp.goal} must be {lo}-{hi} boxes")
    if not LIVES_RANGE[0] <= lp.lives <= LIVES_RANGE[1]:
        e.append(f"{name}: lives {lp.lives} must be {LIVES_RANGE[0]}-{LIVES_RANGE[1]}")
    if lp.tip and lp.tip not in TIPS[lp.level]:
        e.append(f"{name}: tip {lp.tip!r} must be empty or one of {', '.join(TIPS[lp.level])}")
    return e


def plan_errors(plan: SpeedPlan, bank) -> list[str]:
    if [lp.level for lp in plan.levels] != [L1, L2, L3]:
        return ["plan must have levels 0, 1, 2 in order"]
    e = []
    for lp in plan.levels:
        e += level_errors(lp)
    unknown = [q for q in plan.questionIds if q not in QUESTIONS]
    if unknown:
        e.append(f"questionIds {unknown} are not the game's word problems ({', '.join(QUESTIONS)})")
    return e