"""The rule-based Speed planner: the LLM's baseline and the fallback. Every plan it makes passes the module's limits
and the skip check (see tests)."""

from __future__ import annotations

from ...core.metrics import skip_errors
from .models import (BONUS_SPEED, DEFAULT_GOAL, DEFAULT_LIVES, EASY_GOAL, HARD_GOAL, L1, L2, L3, LEVEL_CONCEPTS,
                     QUESTIONS, QUIZ_CONCEPTS, SpeedDecision, LevelDecision)


def cause_tip(level: int, play: dict) -> str:
    """colours when wrong bins cost more boxes than lost lives (Levels 2 and 3), else slow_down."""
    if level != L1 and play.get("wrongBins", 0) > play.get("livesLost", 0):
        return "colours"
    return "slow_down"


def level_decision(level: int, band: str, play: dict) -> LevelDecision:
    """New: standard. Struggling: a small goal, 7 lives and the tip for what went wrong. Developing: the standard
    goal, 6 lives and that tip. Strong: a bigger goal, 4 lives, and speed_up when the student kept to slow belts."""
    if band == "struggling":
        return LevelDecision(goal=EASY_GOAL[level], lives=7, tip=cause_tip(level, play))
    if band == "developing":
        return LevelDecision(goal=DEFAULT_GOAL[level], lives=6, tip=cause_tip(level, play))
    if band == "strong":
        slow = play.get("avgSpeed") is not None and play["avgSpeed"] < BONUS_SPEED - 1e-6
        return LevelDecision(goal=HARD_GOAL[level], lives=4, tip="speed_up" if slow else "")
    return LevelDecision(goal=DEFAULT_GOAL[level], lives=DEFAULT_LIVES)


def start_level(metrics: dict, module) -> int:
    """The first level that is not strong, lowered until the skip check allows it."""
    bands = metrics["bands"]
    start = next((lvl for lvl in (L1, L2, L3) if bands[LEVEL_CONCEPTS[lvl]] != "strong"), L3)
    while start > 0 and skip_errors(start, metrics, module):
        start -= 1
    return start


def question_order(metrics: dict) -> list[str]:
    """Two word problems of the weaker quiz concept and one of the other, weaker first. Difficulty follows mastery
    (easy under 0.4, hard from 0.75); the last final check's problems go last."""
    mastery = metrics.get("mastery", {})
    last = set(metrics.get("lastQuestionIds", []))

    def m(c):
        return 0.5 if mastery.get(c) is None else mastery[c]

    weak, other = sorted(QUIZ_CONCEPTS, key=lambda c: (m(c), QUIZ_CONCEPTS.index(c)))

    def pick(concept, n):
        target = 1 if m(concept) < 0.4 else 3 if m(concept) >= 0.75 else 2
        pool = [q for q, (_, _, c, _) in QUESTIONS.items() if c == concept]
        pool.sort(key=lambda q: (q in last, abs(QUESTIONS[q][3] - target), q))
        return sorted(pool[:n], key=lambda q: (QUESTIONS[q][3], q))      # easier one first

    return pick(weak, 2) + pick(other, 1)


def decide(metrics: dict, bank, module) -> SpeedDecision:
    bands = {lvl: metrics["bands"][LEVEL_CONCEPTS[lvl]] for lvl in (L1, L2, L3)}
    play = metrics.get("play", {})
    levels = [level_decision(lvl, bands[lvl], play.get(lvl, {})) for lvl in (L1, L2, L3)]
    start = start_level(metrics, module)
    summary = ", ".join(f"Level {lvl + 1} {b}" for lvl, b in bands.items())
    note = f"{summary}."
    for lvl in (L1, L2, L3):
        p = play.get(lvl)
        if p and p.get("runs"):
            note += (f" Level {lvl + 1}: {p['runs']} run(s) at {p['avgSpeed']:g} m/s on average, "
                     f"{p['livesLost']} box(es) lost, {p['wrongBins']} wrong bin(s).")
    quiz = ", ".join(f"{c} {metrics['mastery'].get(c)}" for c in QUIZ_CONCEPTS if metrics["mastery"].get(c) is not None)
    if quiz:
        note += f" Final questions: {quiz}."
    return SpeedDecision(
        level1=levels[0], level2=levels[1], level3=levels[2], startLevel=start, questionIds=question_order(metrics),
        rationale=f"Rule-based plan from recent sessions ({summary}). Struggling levels get a small goal and more lives, "
                  "developing levels the standard goal with one extra life, strong levels a bigger goal with fewer lives; "
                  "the tip names what cost the student boxes (lost boxes: slow down; wrong bins: colours), and strong "
                  "students who kept to slow belts are asked to speed up. The final questions start with the weaker of "
                  "whole-number and decimal speed problems"
                  + (f"; the session starts at Level {start + 1}, as the earlier levels are mastered." if start else "."),
        teacherNote=note,
    )