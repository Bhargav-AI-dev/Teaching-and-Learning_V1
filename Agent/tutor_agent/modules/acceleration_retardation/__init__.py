"""Acceleration & Retardation: the student launches a rocket to a target height (Level 1, speeding up steadily:
v = 2 h / t), climbs at a constant speed from a hover (Level 2, speed = distance / time) and brakes to a safe landing
(Level 3, slowing down). Two chances per level; a failed attempt asks a ten-second rescue question. The game is
Assets/Game_Assets/Acceleration_Retardation/AccelerationRetardationVR."""

from __future__ import annotations

from collections import Counter

from ...core.module import Module
from . import heuristic, rules
from .build import build_plan, default_plan
from .demo import DEMO
from .models import CONCEPTS, L1, L2, L3, LEVEL_CONCEPTS, MISSION_TEXT, QUESTION_CONCEPT, ArDecision, ArPlan
from .prompts import SYSTEM

NEAR = 5.0     # m/s: a pick this close to a wrong formula's value counts as that mistake (the dial steps by 10)


def misconception(a) -> str | None:
    """The mistake a wrong Level 1 or 2 pick shows, worked out from the logged numbers."""
    pick, answer, seconds = a.value("pick"), a.value("answer"), a.value("seconds")
    if pick is None or answer is None or not seconds or abs(pick - answer) < 1e-6:
        return None
    if a.level == L1 and a.value("height") is not None and abs(pick - a.value("height") / seconds) < NEAR:
        return "used_final_as_average"
    if a.level == L2 and a.value("target") is not None and abs(pick - a.value("target") / seconds) < NEAR:
        return "used_total_height"
    return None


class AccelerationRetardation(Module):
    key = "acceleration_retardation"
    title = "Acceleration and Retardation (NCERT Motion: speeding up, constant speed, slowing down)"
    levels = 3
    concepts = CONCEPTS
    level_concepts = LEVEL_CONCEPTS
    concept_themes = {"uniform_acceleration": "acceleration", "constant_speed": "speed_calc", "retardation": "acceleration"}
    plan_model = ArPlan
    decision_model = ArDecision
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
        if QUESTION_CONCEPT.get(q.id) != q.concept:
            return [f"question {q.id}: ids are {', '.join(QUESTION_CONCEPT)} (the game generates these rescue questions)"]
        return []

    def play_scores(self, recent, out):
        """Mastery comes from the levels (and the rescue answers, through the quiz). Adds the evidence: missions played
        per level (oldest first), the mistakes the picks show, attempts saved by a rescue answer, Level 2 climbs fixed
        during the alert, and the last landings."""
        missions: dict = {}
        mistakes, rescued = Counter(), Counter()
        fixes, landings = 0, []
        for s in recent:
            for a in s.attempts:
                played = missions.setdefault(a.level, [])
                if a.variantId in played:
                    played.remove(a.variantId)
                if a.variantId:
                    played.append(a.variantId)
                if a.value("rescued"):
                    rescued[a.level] += 1
                m = misconception(a)
                if m:
                    mistakes[m] += 1
                if a.level == L2 and a.success and a.value("fixed"):
                    fixes += 1
                if a.level == L3 and a.value("touched"):
                    landings.append({"mission": a.variantId, "ok": a.success, "touchdown": a.value("touchdown"),
                                     "offset": a.value("offset"), "tilt": a.value("tilt")})
        out["missions"] = missions
        out["misconceptions"] = dict(mistakes.most_common())
        out["rescuedAttempts"] = {lvl: n for lvl, n in sorted(rescued.items())}
        out["climbsFixedInAlert"] = fixes
        out["lastLandings"] = landings[-4:]
        return {}

    def describe_attempt(self, a):
        parts = [f"{a.variantId} ({MISSION_TEXT.get(a.variantId, '?')})"]
        if a.level in (L1, L2) and a.value("pick") is not None:
            parts.append(f"picked {a.value('pick'):g} m/s")
            if a.level == L2 and a.value("fixed"):
                parts.append(f"fixed to {a.value('fixSpeed', 0):g} m/s in the alert")
        if a.level == L3 and a.value("touched"):
            parts.append(f"touchdown {a.value('touchdown', 0):.1f} m/s, {abs(a.value('offset', 0)):.1f} m off, "
                         f"tilt {a.value('tilt', 0):.0f} deg")
        if not a.success:
            parts.append(a.reason.replace("_", " ") or "failed")
            parts.append("saved by the rescue question" if a.value("rescued") else "chance lost")
        m = misconception(a)
        if m:
            parts.append(m)
        if a.hintShown:
            parts.append("tip shown")
        return ", ".join(parts)

    def describe_plan(self, plan):
        lines = [f"L{lp.level + 1}: {', '.join(lp.variants)}" + (f" | tip {lp.tip}" if lp.tip else "") for lp in plan.levels]
        return lines + [f"start Level {plan.startLevel + 1} | rescue questions: {', '.join(plan.questionIds)}"]

    def previous_summary(self, plan):
        return {"planId": plan.planId, "startLevel": plan.startLevel, "levels": [lp.model_dump() for lp in plan.levels],
                "questionIds": plan.questionIds, "rationale": plan.rationale}

    def demo(self):
        return DEMO


MODULE = AccelerationRetardation()
