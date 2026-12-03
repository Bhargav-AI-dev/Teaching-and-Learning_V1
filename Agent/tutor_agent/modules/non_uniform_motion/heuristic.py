"""The rule-based Non-Uniform Motion planner: the LLM's baseline and the fallback. Every plan it makes passes
rules.plan_errors (see tests)."""

from __future__ import annotations

from .models import CONCEPTS, DISTANCE_CHOICES, L1, L2, L3, MISCONCEPTION_TEXT, QUESTION_IDS, SETUPS, TIME_CHOICES, LevelDecision, NumDecision


def order_setups(level: int, rides: dict) -> list[str]:
    """Setups the student has not ridden first (standard order), then the ridden ones, longest ago first."""
    seen = rides.get(level, {}).get("setups", [])
    last = {v: i for i, v in enumerate(seen)}
    return sorted(SETUPS[level], key=lambda v: (v in last, last.get(v, -1), SETUPS[level].index(v)))


def level_decision(level: int, band: str, rides: dict) -> LevelDecision:
    """Struggling or developing: show what to watch. Struggling, or rides that gave too few gaps: suggest the smallest
    gates and markers, which give the most readings. Strong or new: no scaffolds."""
    few = rides.get(level, {}).get("fewGaps", 0) > 0
    fine = band == "struggling" or few
    return LevelDecision(setups=order_setups(level, rides), focusTip=band in ("struggling", "developing"),
                         distanceTip=DISTANCE_CHOICES[0] if fine else 0, timeTip=TIME_CHOICES[0] if fine else 0)


def decide(metrics: dict, bank) -> NumDecision:
    bands = {lvl: metrics["bands"][c] for lvl, c in enumerate(CONCEPTS)}
    rides = metrics.get("rides", {})
    levels = [level_decision(lvl, bands[lvl], rides) for lvl in (L1, L2, L3)]
    mistakes = [f"{MISCONCEPTION_TEXT.get(k, k)} ({n}x)" for k, n in metrics.get("misconceptions", {}).items()]
    summary = ", ".join(f"Level {lvl + 1} {b}" for lvl, b in bands.items())
    return NumDecision(
        level1=levels[0], level2=levels[1], level3=levels[2], startLevel=0, questionIds=list(QUESTION_IDS),
        rationale=f"Rule-based plan from recent sessions ({summary}). A struggling or developing level shows what to "
                  "watch; a struggling one, or one whose rides gave too few gaps, suggests the smallest gates and markers "
                  "(the most readings). Setups the student has not ridden come first.",
        teacherNote=f"{summary}." + (f" Final-check mistakes: {'; '.join(mistakes)}." if mistakes else ""),
    )