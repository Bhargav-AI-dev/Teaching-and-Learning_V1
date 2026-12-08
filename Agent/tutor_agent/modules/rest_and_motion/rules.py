"""Hard limits of a Rest and Motion plan. Mirrors RestMotionPlanLoader.Sanitize in RestMotionPlan.cs (the game clamps a
tier, resets a bad startLevel to 0 and drops unknown or repeated question ids, asking no concept questions unless 3
known ones remain), so keep the two in step."""

from __future__ import annotations

from .bank import BY_ID
from .models import L1, L2, L3, TIERS, RestAndMotionPlan


def plan_errors(plan: RestAndMotionPlan, bank) -> list[str]:
    if [lp.level for lp in plan.levels] != [L1, L2, L3]:
        return ["plan must have levels 0, 1, 2 in order"]
    e = [f"Level {lp.level + 1}: tier {lp.tier} must be 1, 2 or 3" for lp in plan.levels if lp.tier not in TIERS]
    if plan.startLevel not in (L1, L2, L3):
        e.append("startLevel must be 0, 1 or 2")
    unknown = [q for q in plan.questionIds if q not in BY_ID]
    if unknown:
        e.append(f"questionIds {unknown} are not built into the game ({', '.join(BY_ID)})")
    return e
