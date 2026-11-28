"""Distance Time Graph: the student drives a car along a 0-80 m road by plotting a distance-time graph.
Three levels (rising, flat, falling line). The game is Assets/Game_Assets/DistanceTimeGraph."""

from __future__ import annotations

from ...core.module import Module
from . import heuristic, rules
from .build import build_plan, default_plan
from .demo import DEMO
from .models import CONCEPTS, LEVEL_CONCEPT, DtgSession, PlanDecision, SessionPlan
from .prompts import SYSTEM


class DistanceTimeGraph(Module):
    key = "distance_time_graph"
    title = "Distance Time Graph (NCERT Motion in a Straight Line)"
    levels = 3
    concepts = CONCEPTS
    level_concepts = LEVEL_CONCEPT
    concept_themes = {"rising": "graphs", "flat": "graphs", "falling": "graphs", "speed": "speed_calc", "reading": "graphs"}
    session_model = DtgSession
    plan_model = SessionPlan
    decision_model = PlanDecision
    system_prompt = SYSTEM
    option_count = (3, 3)
    legacy_layout = True      # the game reads StudentData/students/<id>/plan.json (StudentStore.cs)

    def default_plan(self, student_id):
        return default_plan(student_id)

    def build_plan(self, decision, student_id, plan_number):
        return build_plan(decision, student_id, plan_number)

    def plan_errors(self, plan, bank):
        return rules.plan_errors(plan, bank)

    def heuristic(self, metrics, bank):
        return heuristic.decide(metrics, bank)

    def question_errors(self, q):
        return rules.question_errors(q)

    def play_scores(self, recent, out):
        for level, stats in out["levels"].items():
            ruled = [a for s in recent for a in s.attempts if a.level == level and a.rules
                     and (a.rules.maxSpeed or a.rules.finishBy or a.rules.maxPoints)]
            stats["runsWithRules"] = len(ruled)
            stats["rulesPassed"] = sum(a.success for a in ruled)
        # Speed shows in play when a speed limit was passed (or broken).
        limited = [a for s in recent for a in s.attempts if a.rules and a.rules.maxSpeed]
        out["speedLimitBreaks"] = sum(a.reason == "too_fast" for a in limited)
        return {"speed": sum(a.success for a in limited) / len(limited) if limited else None}

    def describe_attempt(self, a):
        c = a.course
        if c is None:
            return a.variantId
        if c.kind == 0:
            text = f"{c.start}->{c.goal} m"
        elif c.kind == 1:
            text = f"pad {c.waitPad} m wait {c.waitTime:g} s, bridge {c.bridgeOpen:g}-{c.bridgeClose:g} s to {c.bridgeEnd} m"
        else:
            text = f"out {c.turnaround} m back to {c.goal} m"
        if a.rules and a.rules.maxSpeed:
            text += f", limit {a.rules.maxSpeed:g} m/s"
        if a.rules and a.rules.finishBy:
            text += f", finish by {a.rules.finishBy:g} s"
        return text

    def describe_plan(self, plan):
        lines = []
        for lp in plan.levels:
            cs = ", ".join(_course(c) for c in lp.courses)
            rules_on = {k: v for k, v in lp.rules.model_dump().items() if v}
            off = [k for k, v in lp.hints.model_dump().items() if not v]
            lines.append(f"L{lp.level + 1}: {cs}" + (f" | rules {rules_on}" if rules_on else "")
                         + (f" | hints off {off}" if off else "") + (f" | hint: {lp.hintText!r}" if lp.hintText else ""))
        lines.append(f"after failure {plan.afterFailure}")
        return lines

    def previous_summary(self, plan):
        keep = {"start", "goal", "waitPad", "bridgeEnd", "bridgeOpen", "bridgeClose", "waitTime", "turnaround"}
        return {
            "planId": plan.planId,
            "levels": [{"level": lp.level + 1,
                        "firstCourse": lp.courses[0].model_dump(include=keep) if lp.courses else None,
                        "rules": lp.rules.model_dump(), "hints": lp.hints.model_dump(), "hintText": lp.hintText}
                       for lp in plan.levels],
            "startLevel": plan.startLevel,
            "questionIds": plan.questionIds,
            "rationale": plan.rationale,
        }

    def demo(self):
        return DEMO


def _course(c) -> str:
    if c.kind == 0:
        return f"{c.id} {c.start}->{c.goal}m"
    if c.kind == 1:
        return f"{c.id} pad{c.waitPad}->{c.bridgeEnd}m wait{c.waitTime:g}s open{c.bridgeOpen:g}-{c.bridgeClose:g}s"
    return f"{c.id} out{c.turnaround}->back{c.goal}m"


MODULE = DistanceTimeGraph()