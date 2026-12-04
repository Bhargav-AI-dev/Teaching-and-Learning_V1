"""The rule-based Acceleration & Retardation planner: the LLM's baseline and the fallback. Every plan it makes
passes the module's limits and the skip check (see tests)."""

from __future__ import annotations

from ...core.metrics import skip_errors
from .models import (EASY_ORDER, L1, L2, L3, LANDING_TIP_FOR, LEVEL_CONCEPTS, MISCONCEPTION_TEXT, QUESTION_CONCEPT,
                     QUESTION_IDS, VARIANTS, ArDecision, LevelDecision)


def order_missions(level: int, band: str, played: list[str]) -> list[str]:
    """New: the standard order. Struggling: easiest first, as they are. Developing: easiest first and strong: hardest
    first, with the missions played recently at the back (longest ago first), so the student meets new numbers."""
    if band == "new":
        return list(VARIANTS[level])
    if band == "struggling":
        return list(EASY_ORDER[level])
    base = list(reversed(EASY_ORDER[level])) if band == "strong" else list(EASY_ORDER[level])
    last = {v: i for i, v in enumerate(played)}
    return sorted(base, key=lambda v: (v in last, last.get(v, -1), base.index(v)))


def level_tip(level: int, band: str, metrics: dict) -> str:
    """Level 1 and 2: the tip when the level is weak or the student made its typical mistake. Level 3: the tip for
    the most common landing failure (brake early / ease off / align)."""
    mis = metrics.get("misconceptions", {})
    weak = band in ("struggling", "developing")
    if level == L1:
        return "half" if weak or mis.get("used_final_as_average") else ""
    if level == L2:
        return "climb" if weak or mis.get("used_total_height") else ""
    for reason in metrics["levels"][L3]["failReasons"]:      # most common first
        if reason in LANDING_TIP_FOR:
            return LANDING_TIP_FOR[reason]
    return "brake_early" if weak else ""


def start_level(metrics: dict, module) -> int:
    """The first level that is not strong, lowered until the skip check allows it."""
    bands = metrics["bands"]
    start = next((lvl for lvl in (L1, L2, L3) if bands[LEVEL_CONCEPTS[lvl]] != "strong"), L3)
    while start > 0 and skip_errors(start, metrics, module):
        start -= 1
    return start


def question_order(metrics: dict) -> list[str]:
    """Rescue-question kinds for the weakest concept first (an unknown concept counts as 0.5)."""
    def score(qid):
        m = metrics["mastery"].get(QUESTION_CONCEPT[qid])
        return 0.5 if m is None else m
    return sorted(QUESTION_IDS, key=lambda q: (score(q), QUESTION_IDS.index(q)))


def decide(metrics: dict, bank, module) -> ArDecision:
    bands = {lvl: metrics["bands"][LEVEL_CONCEPTS[lvl]] for lvl in (L1, L2, L3)}
    played = metrics.get("missions", {})
    levels = [LevelDecision(missions=order_missions(lvl, bands[lvl], played.get(lvl, [])), tip=level_tip(lvl, bands[lvl], metrics))
              for lvl in (L1, L2, L3)]
    start = start_level(metrics, module)
    summary = ", ".join(f"Level {lvl + 1} {b}" for lvl, b in bands.items())
    mistakes = [f"{MISCONCEPTION_TEXT[k]} ({n}x)" for k, n in metrics.get("misconceptions", {}).items() if k in MISCONCEPTION_TEXT]
    landing = metrics["levels"][L3]["failReasons"]
    note = f"{summary}."
    if mistakes:
        note += f" Mistakes: {'; '.join(mistakes)}."
    if landing:
        note += " Landing failures: " + ", ".join(f"{k.replace('_', ' ')} ({n}x)" for k, n in landing.items()) + "."
    return ArDecision(
        level1=levels[0], level2=levels[1], level3=levels[2], startLevel=start, questionIds=question_order(metrics),
        rationale=f"Rule-based plan from recent sessions ({summary}). Struggling or developing levels play the easiest "
                  "missions first with the level's tip (developing: unplayed ones first); strong levels play the hardest "
                  "unplayed missions first without tips. Level 3's tip "
                  "follows the most common landing failure. Rescue questions start with the weakest concept"
                  + (f"; the session starts at Level {start + 1}, as the earlier levels are mastered." if start else "."),
        teacherNote=note,
    )
