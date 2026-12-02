"""Velocity: the student drives two trains in the same direction (a race), in different directions (a crossing) and
in opposite directions (head-on). The game is Assets/Game_Assets/Velocity/TrainVelocityVR."""

from __future__ import annotations

from ...core.module import Module
from . import heuristic, rules
from .build import build_plan, default_plan
from .demo import DEMO
from .models import CONCEPTS, L1, L2, LEVEL_CONCEPT, VelocityDecision, VelocityPlan
from .prompts import SYSTEM


class Velocity(Module):
    key = "velocity"
    title = "Velocity (NCERT Motion: speed with a direction, relative motion of two trains)"
    levels = 3
    concepts = CONCEPTS
    level_concepts = LEVEL_CONCEPT
    concept_themes = {c: "direction" for c in CONCEPTS}
    plan_model = VelocityPlan
    decision_model = VelocityDecision
    system_prompt = SYSTEM
    option_count = (3, 3)

    def default_plan(self, student_id):
        return default_plan(student_id)

    def build_plan(self, decision, student_id, plan_number):
        return build_plan(decision, student_id, plan_number)

    def plan_errors(self, plan, bank):
        return rules.plan_errors(plan, bank)

    def heuristic(self, metrics, bank):
        return heuristic.decide(metrics, bank)

    def describe_attempt(self, a):
        parts = [a.variantId]
        sa, sb = a.value("speedA"), a.value("speedB")
        if sa is not None and sb is not None:
            parts.append(f"A {sa:g} / B {sb:g} m/s")
        if a.value("answer") is not None:
            parts.append(f"answered {'AB'[int(a.value('answer'))]} (faster: {'AB'[int(a.value('correctAnswer', 0))]})")
        if a.value("closingSpeed") is not None:
            parts.append(f"closing {a.value('closingSpeed'):g} m/s")
        return ", ".join(parts)

    def describe_plan(self, plan):
        lines = [f"L{lp.level + 1}: " + ", ".join(_variant(v) for v in lp.variants) + f" | {lp.successesRequired} successes"
                 for lp in plan.levels]
        return lines

    def previous_summary(self, plan):
        return {
            "planId": plan.planId,
            "levels": [{"level": lp.level + 1, "challenges": [_variant(v) for v in lp.variants],
                        "successesRequired": lp.successesRequired} for lp in plan.levels],
            "startLevel": plan.startLevel, "questionIds": plan.questionIds, "rationale": plan.rationale,
        }

    def demo(self):
        return DEMO


def _variant(v) -> str:
    speeds = f" preset A {v.initialSpeedA:g} / B {v.initialSpeedB:g}" if v.initialSpeedA or v.initialSpeedB else ""
    if v.level == L1:
        return f"{v.id} finish {v.checkpointCentre:g} m{' B far' if v.railIndexB == 0 else ''}{speeds}"
    if v.level == L2:
        return f"{v.id} A at {v.startDistanceA:g} m, B at {v.startDistanceB:g} m{speeds}"
    ga, gb = rules.gaps(v)
    return f"{v.id} gaps {ga:.0f}/{gb:.0f} m, zone {v.dangerCentre:g}+-{v.dangerHalfWidth:g}{speeds}"


MODULE = Velocity()