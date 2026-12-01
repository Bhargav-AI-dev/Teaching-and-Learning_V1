"""Uniform Motion: the student predicts travel time (Level 1) and the future position of a target moving at constant
velocity (Levels 2 and 3), then launches a guided ball. The game is Assets/Game_Assets/Uniform_Motion/UniformMotionVR."""

from __future__ import annotations

from ...core.module import Module
from . import heuristic, rules
from .build import build_plan, default_plan
from .demo import DEMO
from .models import CONCEPTS, L1, LEVEL_CONCEPT, UniformMotionDecision, UniformMotionPlan
from .prompts import SYSTEM


class UniformMotion(Module):
    key = "uniform_motion"
    title = "Uniform Motion (NCERT Motion: uniform motion, d = v t)"
    levels = 3
    concepts = CONCEPTS
    level_concepts = LEVEL_CONCEPT
    concept_themes = {"travel_time": "speed_calc", "constant_velocity": "changing_speed", "future_position": "speed_calc"}
    plan_model = UniformMotionPlan
    decision_model = UniformMotionDecision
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
        hints = a.value("hints", 0)
        extra = f", predicted {a.value('predicted'):g} (correct {a.value('correct'):g})" if a.value("predicted") is not None else ""
        return f"{a.variantId}{extra}" + (f", {hints:g} hints" if hints else "")

    def describe_plan(self, plan):
        lines = []
        for lp in plan.levels:
            cs = ", ".join(_variant(v) for v in lp.variants)
            lines.append(f"L{lp.level + 1}: {cs} | {lp.successesRequired} successes, max {lp.maxHints} hints")
        lines.append(f"generous tolerance {'on' if plan.generousTolerance else 'off'}")
        return lines

    def previous_summary(self, plan):
        return {
            "planId": plan.planId,
            "levels": [{"level": lp.level + 1, "challenges": [_variant(v) for v in lp.variants],
                        "successesRequired": lp.successesRequired, "maxHints": lp.maxHints} for lp in plan.levels],
            "generousTolerance": plan.generousTolerance, "startLevel": plan.startLevel,
            "questionIds": plan.questionIds, "rationale": plan.rationale,
        }

    def demo(self):
        return DEMO


def _variant(v) -> str:
    if v.level == L1:
        return f"{v.id} d={v.distance:g} m v={v.ballSpeed:g} m/s"
    return f"{v.id} x0={v.x0:g} v={v.velocity:+g} T={v.horizon:g}" + (" reversed" if v.rulerReversed else "")


MODULE = UniformMotion()