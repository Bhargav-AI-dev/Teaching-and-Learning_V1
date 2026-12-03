"""Non-Uniform Motion: the student rides three roller-coaster courses with equal-distance gates (sub-level A) and
equal-time markers (sub-level B), reads the unequal gaps, and answers a final check built from those readings. The
game is Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR."""

from __future__ import annotations

from collections import Counter

from ...core.module import Module
from . import heuristic, rules
from .build import build_plan, default_plan
from .demo import DEMO
from .models import (CONCEPTS, FEW_GAPS, L3, MISCONCEPTION, QUESTION_CONCEPT, TIME, WRONG_FASTEST, NumDecision, NumPlan)
from .prompts import SYSTEM


class NonUniformMotion(Module):
    key = "non_uniform_motion"
    title = "Non-Uniform Motion (NCERT Motion: uniform and non-uniform motion)"
    levels = 3
    concepts = CONCEPTS
    level_concepts = {}      # the rides are not graded: mastery comes from the final check
    concept_themes = {c: "changing_speed" for c in CONCEPTS}
    plan_model = NumPlan
    decision_model = NumDecision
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

    def question_errors(self, q):
        if QUESTION_CONCEPT.get(q.id) != q.concept:
            return [f"question {q.id}: ids are final_L1-3 with concepts {', '.join(CONCEPTS)} (the game builds these questions)"]
        return []

    def play_scores(self, recent, out):
        """No play scores (the rides are not graded). Adds the evidence: per level the rides, stopped rides, setups
        ridden, spacings chosen and rides with too few gaps; and the misconceptions behind wrong final answers."""
        rides: dict = {}
        for s in recent:
            for a in s.attempts:
                r = rides.setdefault(a.level, {"rides": 0, "stopped": 0, "setups": [], "spacingA": [], "spacingB": [],
                                               "fewGaps": 0, "focusTipShown": 0})
                r["rides"] += 1
                r["focusTipShown"] += a.hintShown
                if a.variantId and a.variantId in r["setups"]:
                    r["setups"].remove(a.variantId)
                if a.variantId:
                    r["setups"].append(a.variantId)
                if not a.success:
                    r["stopped"] += 1
                    continue
                if a.value("spacing") is not None:
                    r["spacingB" if a.value("mode") == TIME else "spacingA"].append(a.value("spacing"))
                steady = a.value("steadyRows")
                if a.value("rows", 0) < FEW_GAPS or (a.level == L3 and steady is not None and steady < 2):
                    r["fewGaps"] += 1
        out["rides"] = rides
        mistakes = Counter()
        for s in recent:
            for q in s.quizzes:
                for qid, answer, ok in zip(q.questionIds, q.answers, q.correct):
                    if ok or answer < 0:
                        continue
                    key = WRONG_FASTEST if qid == "final_L2" else MISCONCEPTION.get(qid, {}).get(answer)
                    if key:
                        mistakes[key] += 1
        out["misconceptions"] = dict(mistakes.most_common())
        return {}

    def describe_attempt(self, a):
        sub = "B" if a.value("mode") == TIME else "A"
        spacing = a.value("spacing", 0)
        what = f"a marker every {spacing:g} s" if sub == "B" else f"{spacing:g} m gates"
        parts = [f"{a.variantId} {sub}: {what}"]
        if not a.success:
            parts.append("ride stopped")
        elif a.value("rows") is not None:
            unit, fmt = ("m", "{:.1f}") if sub == "B" else ("s", "{:.2f}")
            parts.append(f"{a.value('rows'):g} gaps, " + fmt.format(a.value("gapMin", 0)) + "-" + fmt.format(a.value("gapMax", 0)) + f" {unit} each")
        if a.value("steadyRows") is not None:
            parts.append(f"{a.value('steadyRows'):g} in the steady run")
        if a.value("suggested"):
            parts.append("chose the suggested spacing")
        if a.hintShown:
            parts.append("focus tip shown")
        return ", ".join(parts)

    def describe_plan(self, plan):
        return [f"L{lp.level + 1}: {', '.join(lp.variants)} | focus tip {'on' if lp.focusTip else 'off'}"
                + (f" | suggest {lp.distanceTip:g} m gates" if lp.distanceTip else "")
                + (f" | suggest a marker every {lp.timeTip:g} s" if lp.timeTip else "") for lp in plan.levels]

    def previous_summary(self, plan):
        return {"planId": plan.planId, "levels": [lp.model_dump() for lp in plan.levels], "rationale": plan.rationale}

    def demo(self):
        return DEMO


MODULE = NonUniformMotion()