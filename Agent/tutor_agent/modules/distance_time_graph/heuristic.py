"""A rule-based planner. It is the LLM's suggested baseline, the fallback when the LLM keeps producing invalid
plans, and the whole planner in `--no-llm` mode. Every plan it makes passes rules.plan_errors."""

from __future__ import annotations

from ...core.models import Question
from ...core.questions import pick_questions
from .models import (
    CONCEPTS, Hints, L1Course, L2Course, L3Course, Level1Decision, Level2Decision, Level3Decision, PlanDecision,
    RunRules,
)

# One hint sentence per failure reason (RunProfile.reason in LevelRules.cs).
HINTS = {
    "short": "The last point's distance is where the car stops: put it exactly on the goal's distance.",
    "overshoot": "The last point's distance is where the car stops: put it exactly on the goal's distance.",
    "not_rising": "Add a point higher up the graph: a rising line moves the car away from the start.",
    "no_line": "Add a second point: the car needs a line to follow.",
    "pad_not_reached": "First rise to the sync pad's distance, stay flat there, then rise to the far end.",
    "never_crossed": "After waiting flat on the pad, rise to the far platform's distance.",
    "no_wait": "Keep the graph flat at the pad's distance for the waiting seconds.",
    "early": "Stay flat on the pad until the bridge opens, then rise.",
    "late": "Leave the pad when the bridge opens and rise steeply enough to arrive before it closes.",
    "stopped_on_bridge": "The last point must reach the far platform's distance.",
    "turned_early": "Rise all the way to the beacon's distance before the graph turns down.",
    "no_return": "After the beacon, add a lower point: a falling line brings the car back.",
    "wrong_return": "The final point's distance must equal the return target.",
    "too_fast": "Speed is the slope: spread the change over more seconds.",
    "too_slow": "Finish sooner: move your last point to an earlier time.",
    "too_many_points": "Use fewer points: one straight line can cover a whole move.",
}

# Courses per level and band. Every set is winnable under that band's rules (see tests).
L1 = {
    "struggling": [(30, 0, "Signal gate"), (20, 0, "Lookout tower"), (25, 0, "Supply camp")],
    "developing": [(40, 0, "Signal gate"), (30, 0, "Forest station"), (50, 0, "Wind tower")],
    "strong": [(60, 0, "Parcel station"), (55, 10, "Lookout tower"), (70, 0, "Signal gate")],
}
L2 = {
    "struggling": [(20, 35, 8, 16, 2, "Waterfall bridge"), (30, 45, 8, 15, 2, "Cloud bridge"), (25, 40, 7, 14, 2, "Sunset bridge")],
    "developing": [(40, 60, 8, 12, 2, "Glass bridge"), (30, 50, 7, 11, 2, "Cloud bridge"), (50, 70, 10, 15, 3, "Canyon bridge")],
    "strong": [(50, 70, 10, 13, 3, "Canyon bridge"), (40, 60, 9, 12, 3, "Glacier bridge"), (60, 80, 12, 15, 4, "Rainbow bridge")],
}
L3 = {
    "struggling": [(40, 20, "Charging station"), (30, 10, "Repair garage"), (50, 30, "Solar pad")],
    "developing": [(60, 20, "Charging station"), (70, 30, "Crystal platform"), (50, 10, "Repair garage")],
    "strong": [(80, 20, "Emergency pad"), (70, 10, "Battery depot"), (75, 25, "Rescue pad")],
}
RULES = {
    0: {"strong": RunRules(maxSpeed=5)},
    1: {"strong": RunRules(maxSpeed=10)},
    2: {"strong": RunRules(maxSpeed=12, finishBy=16)},
}


def _band(b: str) -> str:
    return "developing" if b == "new" else b


def _hints(band: str) -> Hints:
    if band == "strong":
        return Hints(previewCar=False, prediction=False, autoReplay=False)
    return Hints()


# Failure reasons that only happen under a rule; their hint is pointless when the new plan drops that rule.
RULE_REASONS = {"too_fast": "maxSpeed", "too_slow": "finishBy", "too_many_points": "maxPoints"}


def _level(level: int, band: str, metrics: dict):
    reasons = metrics["levels"][level]["failReasons"] if metrics else {}
    rules = RULES[level].get(band, RunRules())
    top = next((r for r in reasons if r not in RULE_REASONS or getattr(rules, RULE_REASONS[r])), None)
    hint = HINTS.get(top, "")
    common = dict(rules=rules, hints=_hints(band), hintText=hint, hintAfterFailures=0 if band == "struggling" else 1)
    if level == 0:
        return Level1Decision(courses=[L1Course(goal=g, start=s, place=p) for g, s, p in L1[band]], **common)
    if level == 1:
        return Level2Decision(courses=[L2Course(waitPad=a, bridgeEnd=b, bridgeOpen=o, bridgeClose=c, waitTime=w, place=p)
                                       for a, b, o, c, w, p in L2[band]], **common)
    return Level3Decision(courses=[L3Course(turnaround=t, goal=g, place=p) for t, g, p in L3[band]], **common)


def decide(metrics: dict, bank: list[Question]) -> PlanDecision:
    bands = {lvl: _band(metrics["bands"][c]) for lvl, c in enumerate(("rising", "flat", "falling"))}
    struggling = any(b == "struggling" for b in bands.values())
    strong_all = all(b == "strong" for b in bands.values())
    summary = ", ".join(f"Level {l + 1} {b}" for l, b in bands.items())
    return PlanDecision(
        level1=_level(0, bands[0], metrics),
        level2=_level(1, bands[1], metrics),
        level3=_level(2, bands[2], metrics),
        startLevel=0,
        afterFailure="easier" if struggling else "equal" if strong_all else "easier",
        questionIds=pick_questions(metrics, bank, CONCEPTS),
        rationale=f"Rule-based plan from recent sessions ({summary}). Courses, rules and hints follow each level's band; "
                  f"questions target the weakest concepts.",
        teacherNote=f"{summary}.",
    )
