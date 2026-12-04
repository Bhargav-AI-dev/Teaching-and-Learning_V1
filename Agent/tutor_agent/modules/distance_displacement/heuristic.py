"""The rule-based Distance and Displacement planner: the LLM's baseline and the fallback. Every plan it makes passes
the module's limits and the skip check (see tests).

  tier     per level, from the latest run of that level: every question right first try -> one tier up (max 3);
           at least half right -> the same tier; fewer -> one tier down (min 1). Not played yet -> tier 1.
  question per level, one concept question from the level's pool: first one whose wrong options name a misconception
           the student showed in that level; a difficulty jump of 2 is avoided before a repeat; then not asked in the
           last session; then difficulty closest to the concept's mastery (easy under 0.4, hard from 0.75; the
           level's tier when the concept was never tested); then the weakest concept.
  start    the first level that is not mastered at the hardest tier (strong, and the last run was tier 3 all right
           first try), lowered until the core skip check allows it.
"""

from __future__ import annotations

from ...core.metrics import skip_errors
from .models import (CONCEPT_QUESTIONS, LEVEL_CONCEPTS, LEVEL_NAMES, LEVELS, MISCONCEPTIONS, QUESTION_CODES,
                     QUESTION_META, TIER_NAMES, DDDecision, LevelDecision)


def next_tier(p: dict | None) -> int:
    if not p or not p.get("runs") or not p.get("lastTier"):
        return 1
    tier, asked, right = p["lastTier"], p.get("lastQuestions", 0), p.get("lastFirstTry", 0)
    if asked and right == asked:
        return min(3, tier + 1)
    if asked and 2 * right >= asked:
        return tier
    return max(1, tier - 1)


def mastered(level: int, metrics: dict) -> bool:
    p = metrics.get("play", {}).get(level) or {}
    return (metrics["bands"][LEVEL_CONCEPTS[level]] == "strong" and p.get("lastTier") == 3
            and p.get("lastQuestions", 0) > 0 and p.get("lastFirstTry") == p.get("lastQuestions"))


def start_level(metrics: dict, module) -> int:
    start = next((lvl for lvl in LEVELS if not mastered(lvl, metrics)), LEVELS[-1])
    while start > 0 and skip_errors(start, metrics, module):
        start -= 1
    return start


def _target(mastery: float | None, tier: int) -> int:
    if mastery is None:
        return tier
    return 1 if mastery < 0.4 else 2 if mastery < 0.75 else 3


def concept_question(level: int, tier: int, metrics: dict) -> str:
    mastery = metrics.get("mastery", {})
    shown = metrics.get("misconceptionsByLevel", {}).get(level, {})
    last = set(metrics.get("lastSessionQuestionIds", []))

    def key(qid):
        concept, _, _, difficulty = QUESTION_META[qid]
        hits = sum(shown.get(c, 0) for c in QUESTION_CODES[qid])
        gap = abs(difficulty - _target(mastery.get(concept), tier))
        m = mastery.get(concept)
        return (hits == 0, gap > 1, qid in last, gap, -hits, 0.5 if m is None else m, qid)

    return min(CONCEPT_QUESTIONS[level], key=key)


def decide(metrics: dict, bank, module) -> DDDecision:
    play = metrics.get("play", {})
    tiers = {lvl: next_tier(play.get(lvl)) for lvl in LEVELS}
    questions = [concept_question(lvl, tiers[lvl], metrics) for lvl in LEVELS]
    start = start_level(metrics, module)
    bands = {lvl: metrics["bands"][LEVEL_CONCEPTS[lvl]] for lvl in LEVELS}

    lines = []
    for lvl in LEVELS:
        p = play.get(lvl) or {}
        name = f"Level {lvl + 1} ({LEVEL_NAMES[lvl]})"
        if not p.get("runs"):
            lines.append(f"{name}: not played yet, so the easy walk.")
            continue
        was, now = p["lastTier"], tiers[lvl]
        move = "up to" if now > was else "down to" if now < was else "stays at"
        lines.append(f"{name}: {p['lastFirstTry']}/{p['lastQuestions']} right first try on the "
                     f"{TIER_NAMES[was]} walk, {move} the {TIER_NAMES[now]} walk.")
    mistakes = list(metrics.get("misconceptions", {}))
    note = " ".join(lines)
    if mistakes:
        note += f" Most common mistake: {MISCONCEPTIONS.get(mistakes[0], mistakes[0])}."
    if metrics.get("quitEarly"):
        note += f" Left {metrics['quitEarly']} recent session(s) before the end."
    summary = ", ".join(f"Level {lvl + 1} {b}" for lvl, b in bands.items())
    return DDDecision(
        level1=LevelDecision(tier=tiers[0]), level2=LevelDecision(tier=tiers[1]), level3=LevelDecision(tier=tiers[2]),
        startLevel=start, questionIds=questions,
        rationale=(f"Rule-based plan from recent sessions ({summary}). Each level's walk moves one tier up after a run "
                   "answered all right first try, stays after at least half right, and moves down otherwise. The concept "
                   "question at the end of each level targets the misconception the student showed there, else a "
                   "question not asked last time at a difficulty that follows mastery"
                   + (f"; the session starts at Level {start + 1}, as the earlier levels are mastered at the hardest walk."
                      if start else ".")),
        teacherNote=note,
    )
