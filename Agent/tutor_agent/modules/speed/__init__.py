"""Speed (Parcel Sort): the student picks a conveyor belt speed and grabs the boxes into bins (Level 1 one belt,
Level 2 two belts sorted by belt, Level 3 mixed colours), then answers three speed = distance / time word problems.
The game is Assets/Game_Assets/Speed."""

from __future__ import annotations

from ...core.module import Module
from . import heuristic, rules
from .build import build_plan, default_plan
from .demo import DEMO
from .models import CONCEPTS, LEVEL_CONCEPTS, OPTIONS, QUESTIONS, SpeedDecision, SpeedPlan
from .prompts import SYSTEM


def right_option(qid: str) -> int:
    d, t, _, _ = QUESTIONS[qid]
    return min(range(len(OPTIONS)), key=lambda i: abs(0.2 * (i + 1) - d / t))


class Speed(Module):
    key = "speed"
    title = "Speed (NCERT Motion: speed = distance / time on a conveyor belt)"
    levels = 3
    concepts = CONCEPTS
    level_concepts = LEVEL_CONCEPTS
    concept_themes = {c: "speed_calc" for c in CONCEPTS}
    plan_model = SpeedPlan
    decision_model = SpeedDecision
    system_prompt = SYSTEM
    option_count = (5, 5)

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
            return [f"question {q.id}: ids are {', '.join(QUESTIONS)} (the game's built-in word problems)"]
        e = []
        if q.concept != QUESTIONS[q.id][2]:
            e.append(f"question {q.id}: concept must be {QUESTIONS[q.id][2]}")
        if tuple(q.options) != OPTIONS or q.correct != right_option(q.id):
            e.append(f"question {q.id}: options must be {', '.join(OPTIONS)} with correct {right_option(q.id)}")
        return e

    def play_scores(self, recent, out):
        """Mastery comes from the levels and the final questions. Adds per level: runs, the belt speeds picked
        (oldest first) and their average, boxes lost (missed + dropped) and wrong bins."""
        play = {}
        for s in recent:
            for a in s.attempts:
                p = play.setdefault(a.level, {"runs": 0, "speeds": [], "missed": 0, "dropped": 0, "livesLost": 0,
                                              "wrongBins": 0, "fastestPassed": None})
                p["runs"] += 1
                v = a.value("speed")
                if v is not None:
                    p["speeds"].append(round(v, 2))
                    if a.success and (p["fastestPassed"] is None or v > p["fastestPassed"]):
                        p["fastestPassed"] = round(v, 2)
                p["missed"] += int(a.value("missed", 0))
                p["dropped"] += int(a.value("dropped", 0))
                p["wrongBins"] += int(a.value("wrongBin", 0))
        for p in play.values():
            p["livesLost"] = p["missed"] + p["dropped"]
            p["avgSpeed"] = round(sum(p["speeds"]) / len(p["speeds"]), 2) if p["speeds"] else None
            p["speeds"] = p["speeds"][-8:]
        out["play"] = play
        return {}

    def describe_attempt(self, a):
        parts = [f"{a.value('speed', 0):g} m/s"]
        parts.append(f"{int(a.value('collected', 0))}/{int(a.value('goal', 0))} boxes")
        lost = int(a.value("missed", 0)) + int(a.value("dropped", 0))
        parts.append(f"{lost} lost of {int(a.value('lives', 0))} lives ({int(a.value('missed', 0))} missed, "
                     f"{int(a.value('dropped', 0))} dropped)")
        if a.value("wrongBin"):
            parts.append(f"{int(a.value('wrongBin'))} wrong bin")
        if not a.success:
            parts.append(a.reason.replace("_", " ") or "failed")
        if a.hintShown:
            parts.append("tip shown")
        return ", ".join(parts)

    def describe_plan(self, plan):
        lines = [f"L{lp.level + 1}: goal {lp.goal}, {lp.lives} lives" + (f" | tip {lp.tip}" if lp.tip else "")
                 for lp in plan.levels]
        return lines + [f"start Level {plan.startLevel + 1} | final questions: {', '.join(plan.questionIds)}"]

    def previous_summary(self, plan):
        return {"planId": plan.planId, "startLevel": plan.startLevel, "levels": [lp.model_dump() for lp in plan.levels],
                "questionIds": plan.questionIds, "rationale": plan.rationale}

    def demo(self):
        return DEMO


MODULE = Speed()