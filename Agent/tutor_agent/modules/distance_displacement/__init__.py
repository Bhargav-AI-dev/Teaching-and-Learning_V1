"""Distance and Displacement ("Number Smash VR"): the student walks round a 20 m square track and punches numbered
glass windows (labelled with their position in metres from START). Level 1 teaches distance (the odometer), Level 2
displacement (the blue arrow from START, with direction), Level 3 the difference. The game is
Assets/DistanceDisplacement/NumberSmash.

Adaptive between sessions, like the other modules: each level has three walks (tier 1 easy = the original lesson,
2 medium, 3 hard). The plan (students/<id>/distance_displacement/plan.json) picks each level's tier, the concept
question asked at the end of each level (from a pool of three per level, difficulty 1-3) and the start level. The game
reads it at session start; no plan, a guest or a bad plan plays the original lesson."""

from __future__ import annotations

from collections import Counter

from ...core.module import Module
from . import heuristic, report, rules
from .build import build_plan, default_plan
from .demo import DEMO
from .models import (CONCEPTS, LEVEL_CONCEPTS, LEVELS, QUESTION_META, TIER_NAMES, VALUE_NAMES, WRONG_OPTIONS, DDDecision,
                     DDPlan, tier_of)
from .prompts import SYSTEM


class DistanceDisplacement(Module):
    key = "distance_displacement"
    title = "Distance and Displacement (NCERT Motion: path length versus the straight arrow from start to finish)"
    levels = 3
    concepts = CONCEPTS
    level_concepts = LEVEL_CONCEPTS
    concept_themes = {c: "direction" for c in CONCEPTS}
    plan_model = DDPlan
    decision_model = DDDecision
    system_prompt = SYSTEM
    option_count = (3, 4)

    def default_plan(self, student_id):
        return default_plan(student_id)

    def build_plan(self, decision, student_id, plan_number):
        return build_plan(decision, student_id, plan_number)

    def plan_errors(self, plan, bank):
        return rules.plan_errors(plan, bank)

    def heuristic(self, metrics, bank):
        return heuristic.decide(metrics, bank, self)

    def question_errors(self, q):
        meta = QUESTION_META.get(q.id)
        if meta is None:
            return [f"question {q.id}: unknown id; the game knows {', '.join(QUESTION_META)}"]
        concept, level, _, difficulty = meta
        if q.concept != concept or q.level != level or q.difficulty != difficulty:
            return [f"question {q.id}: concept must be {concept}, level {level}, difficulty {difficulty}"]
        return []

    def play_scores(self, recent, out):
        """Mastery comes from the level runs and the questions. Adds, per level, the mistakes the game counted, the
        latest run's tier and first-try score; the misconceptions shown by wrong FIRST answers (most common first,
        and per level); and every question asked in the last session (not repeated when an equivalent exists)."""
        play = {}
        for s in recent:
            for a in s.attempts:
                p = play.setdefault(a.level, {"runs": 0, **{n: 0 for n in VALUE_NAMES}, "lastQuestions": 0,
                                              "lastFirstTry": 0, "lastTier": None, "tiers": []})
                p["runs"] += 1
                for n in VALUE_NAMES:
                    p[n] += int(a.value(n, 0) or 0)
                p["lastQuestions"] = int(a.value("questions", 0) or 0)
                p["lastFirstTry"] = int(a.value("firstTryRight", 0) or 0)
                tier = tier_of(a.variantId) or int(a.value("tier", 1) or 1)
                p["lastTier"] = tier
                p["tiers"].append(tier)
        out["play"] = play
        wrong, by_level = Counter(), {}
        for s in recent:
            for q in s.quizzes:
                for qid, answer, ok in zip(q.questionIds, q.answers, q.correct):
                    code = WRONG_OPTIONS.get((qid, answer))
                    if not ok and code:
                        wrong[code] += 1
                        lvl = QUESTION_META[qid][1] - 1
                        by_level.setdefault(lvl, Counter())[code] += 1
        out["misconceptions"] = dict(wrong.most_common())
        out["misconceptionsByLevel"] = {lvl: dict(c.most_common()) for lvl, c in sorted(by_level.items())}
        last = recent[-1] if recent else None
        out["lastSessionQuestionIds"] = [qid for q in last.quizzes for qid in q.questionIds] if last else []
        return {}

    def describe_attempt(self, a):
        q = int(a.value("questions", 0) or 0)
        tier = tier_of(a.variantId)
        walk = f"{a.variantId} (tier {tier})" if tier else a.variantId
        text = f"{walk}: {int(a.value('firstTryRight', 0) or 0)}/{q} questions right first try"
        for name, label in (("wrongWindows", "wrong window(s)"), ("softPunches", "punch(es) too soft")):
            n = int(a.value(name, 0) or 0)
            if n:
                text += f", {n} {label}"
        return text if a.success else f"{text}, {a.reason.replace('_', ' ') or 'mistakes'}"

    def describe_plan(self, plan):
        lines = [f"L{lp.level + 1}: tier {lp.tier} ({TIER_NAMES.get(lp.tier, '?')}) {'+'.join(lp.walks)}, "
                 f"measurement {', '.join(lp.questions)}, concept {plan.questionIds[lp.level] if lp.level < len(plan.questionIds) else '?'}"
                 for lp in plan.levels]
        return lines + [f"start Level {plan.startLevel + 1}"]

    def previous_summary(self, plan):
        return {"planId": plan.planId, "startLevel": plan.startLevel,
                "tiers": {f"level{lp.level + 1}": lp.tier for lp in plan.levels},
                "questionIds": plan.questionIds, "rationale": plan.rationale}

    def report(self, metrics, name):
        return report.report(metrics, name, metrics.get("misconceptions", {}))

    def demo(self):
        return DEMO


MODULE = DistanceDisplacement()
