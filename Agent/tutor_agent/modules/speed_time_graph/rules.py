"""Hard limits of a Speed-Time Graph plan. Mirrors StgPlanRules.Sanitize in StgPlan.cs: the game drops unknown or
repeated variants (and plays its own order when fewer than 2 remain), clamps runs and hintAfter, drops unknown tips,
and asks wording A for a final-check slot without a valid id, so keep the two in step."""

from __future__ import annotations

from .models import HINT_AFTER_RANGE, L1, L2, L3, QUESTIONS, QUIZ_CONCEPTS, RUNS_RANGE, TIPS, VARIANTS, LevelPlan, StgPlan


def level_errors(lp: LevelPlan) -> list[str]:
    name = f"Question {lp.level + 1}"
    e = []
    known = VARIANTS[lp.level]
    bad = [v for v in lp.variants if v not in known]
    if bad:
        e.append(f"{name}: variants {bad} are not {', '.join(known)}")
    if len(set(lp.variants)) != len(lp.variants) or len(set(lp.variants) & set(known)) < 2:
        e.append(f"{name}: variants must be 2-4 distinct ids from {', '.join(known)}")
    if not RUNS_RANGE[0] <= lp.runs <= RUNS_RANGE[1]:
        e.append(f"{name}: runs {lp.runs} must be {RUNS_RANGE[0]}-{RUNS_RANGE[1]}")
    if not HINT_AFTER_RANGE[0] <= lp.hintAfter <= HINT_AFTER_RANGE[1]:
        e.append(f"{name}: hintAfter {lp.hintAfter} must be {HINT_AFTER_RANGE[0]}-{HINT_AFTER_RANGE[1]}")
    if lp.tip and lp.tip not in TIPS[lp.level]:
        e.append(f"{name}: tip {lp.tip!r} must be empty or one of {', '.join(TIPS[lp.level])}")
    return e


def plan_errors(plan: StgPlan, bank) -> list[str]:
    if [lp.level for lp in plan.levels] != [L1, L2, L3]:
        return ["plan must have levels 0, 1, 2 in order"]
    e = []
    for lp in plan.levels:
        e += level_errors(lp)
    if [QUESTIONS.get(q) for q in plan.questionIds] != list(QUIZ_CONCEPTS):
        e.append(f"questionIds must be one final-check id per concept in the order slope, area, crossing, each in "
                 f"wording a or b (e.g. slope_a, area_b, crossing_a); got {plan.questionIds}")
    return e