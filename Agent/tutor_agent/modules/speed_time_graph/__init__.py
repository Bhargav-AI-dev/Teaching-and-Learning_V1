"""Speed-Time Graph: the student draws speed-time graphs that drive a car, a train and a bike (Question 1 graph
shape, Question 2 slope, Question 3 area), then answers a three-question final check. The game is
Assets/Game_Assets/Speed_Time_Graph_Assets/SpeedTimeGraphFree (scene Velocity_Time_Graph.unity)."""

from __future__ import annotations

from collections import Counter

from ...core.module import Module
from . import heuristic, rules
from .build import build_plan, default_plan
from .demo import DEMO
from .models import CONCEPTS, L2, LEVEL_CONCEPTS, QUESTION_LEVEL, QUESTIONS, TAGS, VEHICLES, StgDecision, StgPlan
from .prompts import SYSTEM


class SpeedTimeGraph(Module):
    key = "speed_time_graph"
    title = "Speed-Time Graph (NCERT Motion: height = speed, slope = acceleration, area = distance)"
    levels = 3
    concepts = CONCEPTS
    level_concepts = LEVEL_CONCEPTS
    concept_themes = {"graph_shape": "graphs", "slope": "acceleration", "area": "graphs", "crossing": "graphs"}
    plan_model = StgPlan
    decision_model = StgDecision
    system_prompt = SYSTEM
    option_count = (4, 4)

    def default_plan(self, student_id):
        return default_plan(student_id)

    def build_plan(self, decision, student_id, plan_number):
        return build_plan(decision, student_id, plan_number)

    def plan_errors(self, plan, bank):
        return rules.plan_errors(plan, bank)

    def heuristic(self, metrics, bank):
        return heuristic.decide(metrics, bank, self)

    def question_errors(self, q):
        if q.id not in QUESTIONS:
            return [f"question {q.id}: ids are {', '.join(QUESTIONS)} (the game's final-check items)"]
        concept = QUESTIONS[q.id]
        e = []
        if q.concept != concept or q.level != QUESTION_LEVEL[concept]:
            e.append(f"question {q.id}: concept must be {concept}, level {QUESTION_LEVEL[concept]}")
        if q.correct != 0:
            e.append(f"question {q.id}: correct must be 0 (the game's data lists the right option first)")
        return e

    def play_scores(self, recent, out):
        """Mastery comes from the questions and the final check. Adds per question: runs, runs with a hint showing,
        the variants played (runs and passes), failed runs per vehicle and, for Question 2, how often the farthest
        vehicle was predicted. Adds the final-check misconceptions (wrong options) across recent sessions."""
        play = {}
        for s in recent:
            for a in s.attempts:
                p = play.setdefault(a.level, {"runs": 0, "hintRuns": 0, "variants": {}, "failedVehicle": {}})
                p["runs"] += 1
                p["hintRuns"] += a.hintShown
                v = p["variants"].setdefault(a.variantId, {"runs": 0, "passed": 0})
                v["runs"] += 1
                v["passed"] += a.success
                lane = int(a.value("failedLane", -1))
                if not a.success and 0 <= lane < 3:
                    p["failedVehicle"][VEHICLES[lane]] = p["failedVehicle"].get(VEHICLES[lane], 0) + 1
                if a.level == L2 and a.value("prediction", -1) >= 0:
                    p["predictions"] = p.get("predictions", 0) + 1
                    p["predictedFarthest"] = p.get("predictedFarthest", 0) + (a.value("prediction") == a.value("farthest"))
        out["play"] = play
        wrong = Counter()
        for s in recent:
            for q in s.quizzes:
                for qid, answer in zip(q.questionIds, q.answers):
                    concept = QUESTIONS.get(qid)
                    if concept and 0 < answer < 4:
                        wrong[TAGS[concept][answer]] += 1
        out["misconceptions"] = dict(wrong.most_common())
        return {}

    def describe_attempt(self, a):
        text = f"{a.variantId} run {int(a.value('run', 0))}: "
        if a.success:
            text += "pass"
        else:
            lane = int(a.value("failedLane", -1))
            text += a.reason.replace("_", " ") + (f" ({VEHICLES[lane]})" if 0 <= lane < 3 else "")
        if a.hintShown:
            text += f", hint {int(a.value('hintLevel', 1))} showing"
        return text

    def describe_plan(self, plan):
        lines = [f"Q{lp.level + 1}: {' '.join(lp.variants)} | {lp.runs} runs a variant, hints after {lp.hintAfter}"
                 + (f" | tip {lp.tip}" if lp.tip else "") for lp in plan.levels]
        return lines + [f"start Question {plan.startLevel + 1} | final check: {', '.join(plan.questionIds)}"]

    def previous_summary(self, plan):
        return {"planId": plan.planId, "startLevel": plan.startLevel, "levels": [lp.model_dump() for lp in plan.levels],
                "questionIds": plan.questionIds, "rationale": plan.rationale}

    def demo(self):
        return DEMO


MODULE = SpeedTimeGraph()