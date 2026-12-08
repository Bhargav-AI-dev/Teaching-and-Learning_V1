"""Rest and Motion: the student watches two lifts from outside and says which one moves (Level 1), rides a lift and
says whether they were at rest or in motion relative to a reference (Level 2), then falls with it and says what moved
relative to the ground or the lift (Level 3). A wrong answer explains and replays the level. After Level 3 come 3
concept questions. The game is Assets/Game_Assets/Rest_and_Motion.

The plan sets a difficulty tier (1-3) per level, the start level and the concept questions (bank.py)."""

from __future__ import annotations

from collections import Counter

from ...core.module import Module
from . import heuristic, report, rules
from .bank import BY_ID
from .build import build_plan, default_plan
from .demo import DEMO
from .models import (CONCEPTS, LEVEL_CONCEPTS, TIER_TEXT, RestAndMotionDecision, RestAndMotionPlan, variant_answers)
from .prompts import SYSTEM


def play_evidence(recent) -> dict:
    """Per level, from the recent sessions (oldest first): the tier and answers needed in each session that played it,
    the last of those, and the highest tier passed. Logs from before tiers count as tier 1."""
    play: dict = {}
    for s in recent:
        for level in sorted({a.level for a in s.attempts}):
            runs = [a for a in s.attempts if a.level == level]
            tier = int(runs[0].value("tier", 1) or 1)
            first_ok = next((n for n, a in enumerate(runs, 1) if a.success), None)
            p = play.setdefault(level, {"tiers": [], "answers": [], "tierReached": 0})
            p["tiers"].append(tier)
            p["answers"].append(first_ok or len(runs))
            p.update(lastTier=tier, lastAnswers=first_ok or len(runs), lastPassed=first_ok is not None)
            if first_ok is not None:
                p["tierReached"] = max(p["tierReached"], tier)
    return play


class RestAndMotion(Module):
    key = "rest_and_motion"
    title = "Rest and Motion (NCERT Motion: rest and motion depend on the reference point)"
    levels = 3
    concepts = CONCEPTS
    level_concepts = LEVEL_CONCEPTS
    concept_themes = {c: "direction" for c in CONCEPTS}
    plan_model = RestAndMotionPlan
    decision_model = RestAndMotionDecision
    system_prompt = SYSTEM
    option_count = (3, 3)

    def default_plan(self, student_id):
        return default_plan(student_id)

    def build_plan(self, decision, student_id, plan_number):
        return build_plan(decision, student_id, plan_number)

    def plan_errors(self, plan, bank):
        return rules.plan_errors(plan, bank)

    def heuristic(self, metrics, bank):
        return heuristic.decide(metrics, bank, self)

    def question_errors(self, q):
        if q.id not in BY_ID:
            return [f"question {q.id}: not built into the game (bank.py ids: {', '.join(BY_ID)})"]
        _, concept, _, _, _, options, correct, _ = BY_ID[q.id]
        if q.concept != concept or tuple(q.options) != options or q.correct != correct:
            return [f"question {q.id}: differs from the game's copy (concept {concept}, options {list(options)}, "
                    f"correct {correct}); regenerate with bank.py"]
        return []

    def play_scores(self, recent, out):
        """Mastery comes from the levels and the concept questions. Adds the wrong answers by code (most common
        first) and per-level tier evidence (play_evidence)."""
        out["misconceptions"] = dict(Counter(a.reason for s in recent for a in s.attempts
                                             if not a.success and a.reason).most_common())
        out["play"] = play_evidence(recent)
        return {}

    def describe_attempt(self, a):
        options = variant_answers(a.variantId)
        answer = a.value("answer")
        picked = options[int(answer)] if answer is not None and 0 <= int(answer) < len(options) else "none"
        text = f"{a.variantId} (tier {int(a.value('tier', 1) or 1)}): answered {picked}"
        return text if a.success else f"{text}, {a.reason.replace('_', ' ') or 'wrong'}"

    def describe_plan(self, plan):
        return [f"L{lp.level + 1}: tier {lp.tier} - {TIER_TEXT[lp.level].get(lp.tier, '?')}" for lp in plan.levels]

    def previous_summary(self, plan):
        return {"planId": plan.planId, "startLevel": plan.startLevel,
                "tiers": {f"level{lp.level + 1}": lp.tier for lp in plan.levels},
                "questionIds": plan.questionIds, "rationale": plan.rationale}

    def report(self, metrics, name):
        return report.report(metrics, name, metrics.get("misconceptions", {}))

    def demo(self):
        return DEMO


MODULE = RestAndMotion()
