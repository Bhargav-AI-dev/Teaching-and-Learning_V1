"""The rule-based Speed-Time Graph planner: the LLM's baseline and the fallback. Every plan it makes passes the
module's limits and the skip check (see tests)."""

from __future__ import annotations

from ...core.metrics import skip_errors
from .models import (DEFAULT_HINT_AFTER, DEFAULT_RUNS, GATE_ZONE, L1, L2, L3, LEVEL_CONCEPTS, QUIZ_CONCEPTS, VARIANTS,
                     LevelDecision, StgDecision)


def cause_tip(level: int, reasons: dict) -> str:
    """The tip for the most common failure. Question 1: end_at_zero when graphs end moving, else height_is_speed.
    Question 2: brake_slope when the braking slope was wrong, else slope_formula. Question 3: gate_and_zone for the
    bike's gate or zone, speed_limit for a broken limit, else area_shapes."""
    top = next(iter(reasons), "")
    if level == L1:
        return "end_at_zero" if top == "ends_moving" else "height_is_speed"
    if level == L2:
        return "brake_slope" if top == "brake_slope" else "slope_formula"
    if top in GATE_ZONE:
        return "gate_and_zone"
    return "speed_limit" if top == "speed_limit" else "area_shapes"


def variant_order(level: int, play: dict) -> list[str]:
    """All four variants, the ones played least in recent sessions first (new numbers each time)."""
    seen = play.get("variants", {})
    return sorted(VARIANTS[level], key=lambda v: (seen.get(v, {}).get("runs", 0), v))


def level_decision(level: int, band: str, reasons: dict, play: dict) -> LevelDecision:
    """Struggling: 5 runs a variant, hints from the start and the tip for the main mistake. Developing: 4 runs, hints
    after one failed run, the same kind of tip. Strong: 3 runs, hints only when asked, no tip. New: standard."""
    order = variant_order(level, play)
    if band == "struggling":
        return LevelDecision(variants=order, runs=5, hintAfter=0, tip=cause_tip(level, reasons))
    if band == "developing":
        return LevelDecision(variants=order, runs=4, hintAfter=1, tip=cause_tip(level, reasons))
    if band == "strong":
        return LevelDecision(variants=order, runs=DEFAULT_RUNS, hintAfter=3)
    return LevelDecision(variants=order, runs=DEFAULT_RUNS, hintAfter=DEFAULT_HINT_AFTER)


def start_level(metrics: dict, module) -> int:
    """The first question that is not strong, lowered until the skip check allows it."""
    bands = metrics["bands"]
    start = next((lvl for lvl in (L1, L2, L3) if bands[LEVEL_CONCEPTS[lvl]] != "strong"), L3)
    while start > 0 and skip_errors(start, metrics, module):
        start -= 1
    return start


def question_order(metrics: dict) -> list[str]:
    """One final-check question per concept (slope, area, crossing), in the wording not used last time."""
    last = set(metrics.get("lastQuestionIds", []))
    return [f"{c}_b" if f"{c}_a" in last else f"{c}_a" for c in QUIZ_CONCEPTS]


def decide(metrics: dict, bank, module) -> StgDecision:
    bands = {lvl: metrics["bands"][LEVEL_CONCEPTS[lvl]] for lvl in (L1, L2, L3)}
    play = metrics.get("play", {})
    levels = [level_decision(lvl, bands[lvl], metrics["levels"][lvl]["failReasons"], play.get(lvl, {})) for lvl in (L1, L2, L3)]
    start = start_level(metrics, module)
    summary = ", ".join(f"Question {lvl + 1} {b}" for lvl, b in bands.items())
    note = f"{summary}."
    for lvl in (L1, L2, L3):
        reasons = metrics["levels"][lvl]["failReasons"]
        if reasons:
            note += f" Question {lvl + 1} failed runs: " + ", ".join(f"{r.replace('_', ' ')} x{n}" for r, n in reasons.items()) + "."
    wrong = metrics.get("misconceptions", {})
    if wrong:
        note += " Final check mistakes: " + ", ".join(f"{t} x{n}" for t, n in wrong.items()) + "."
    return StgDecision(
        level1=levels[0], level2=levels[1], level3=levels[2], startLevel=start, questionIds=question_order(metrics),
        rationale=f"Rule-based plan from recent sessions ({summary}). Questions the student is still learning get more runs "
                  "per variant, earlier hints and the tip for their most common mistake; strong questions keep the standard "
                  "runs and show hints only when asked. Variants played least come first, and the final check uses the "
                  "other wording from last time"
                  + (f"; the session starts at Question {start + 1}, as the earlier questions are mastered." if start else "."),
        teacherNote=note,
    )