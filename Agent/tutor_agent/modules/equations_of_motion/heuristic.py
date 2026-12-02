"""The rule-based Equations of Motion planner: the LLM's baseline and the fallback. Every plan it makes passes
rules.plan_errors (see tests)."""

from __future__ import annotations

from .build import _p, curated, escape_of, gallery_of
from .models import CONCEPTS, FV, GD, GN, GV, L1, L2, L3, UP, ZA, EomDecision, Problem
from .rules import GRAVITY, question_equation

FAMILY_STRUGGLE = 2       # wrong answers on one family in recent sessions that make it "struggling" on its own

# A clear first problem for a struggling student (small whole numbers) and a stretch one for a strong student.
EASY = {FV: _p("easy", FV, "A car", u=0, a=2, t=3), ZA: _p("easy", ZA, "A bus", u=5, t=2), UP: _p("easy", UP, u=20, a=GRAVITY, t=1),
        GV: _p("easy", GV, u=0, a=2, t=4), GD: _p("easy", GD, u=0, a=2, t=2), GN: _p("easy", GN, u=0, a=2, s=4)}
HARD = {FV: _p("hard", FV, "A scooter", u=4.5, a=1.5, t=3), ZA: _p("hard", ZA, "A tram", u=12.5, t=4),
        UP: _p("hard", UP, u=25, a=GRAVITY, t=2.5),
        GV: _p("hard", GV, u=12, a=2.5, t=4), GD: _p("hard", GD, u=3, a=1.5, t=4), GN: _p("hard", GN, u=1, a=1.5, s=8)}


def _band(b: str) -> str:
    return "developing" if b == "new" else b


def _problems(family: str, band: str) -> list[Problem]:
    pool = curated(family)
    if band == "struggling":
        return [EASY[family]] + sorted(pool, key=lambda p: p.difficulty)[:3]
    if band == "strong":
        return [HARD[family]] + sorted(pool, key=lambda p: -p.difficulty)[:3]
    return pool


def _family_band(family: str, band: str, metrics: dict) -> str:
    fails = metrics.get("families", {}).get(family, {}).get("wrong", 0)
    return "struggling" if fails >= FAMILY_STRUGGLE and band != "struggling" else band


def pick_questions(metrics: dict, bank) -> list[str]:
    """One question per equation; easier ones for a weaker concept, avoiding the last final check's questions."""
    mastery = metrics.get("mastery", {}) if metrics else {}
    last = set(metrics.get("lastQuestionIds", [])) if metrics else set()
    chosen = []
    for prefix, concept in (("Q-V", "apply_equations"), ("Q-D", "apply_equations"), ("Q-N", "choose_equation")):
        m = mastery.get(concept)
        target = 1 if m is None or m < 0.4 else 2 if m < 0.75 else 3
        pool = [q for q in bank if question_equation(q.id) and q.id.startswith(prefix + "-")]
        if not pool:
            continue
        pool.sort(key=lambda q: (q.id in last, abs(q.difficulty - target), q.id))
        chosen.append(pool[0].id)
    return chosen


def decide(metrics: dict, bank) -> EomDecision:
    bands = {lvl: _band(metrics["bands"][c]) for lvl, c in enumerate(CONCEPTS)}
    esc = [p for f in (FV, ZA, UP) for p in _problems(f, _family_band(f, bands[L2], metrics))]
    gal = [p for f in (GV, GD, GN) for p in _problems(f, _family_band(f, bands[L3], metrics))]
    weak = [f for f in (FV, ZA, UP, GV, GD, GN) if metrics.get("families", {}).get(f, {}).get("wrong", 0) >= FAMILY_STRUGGLE]
    summary = ", ".join(f"Level {lvl + 1} {b}" for lvl, b in bands.items())
    return EomDecision(
        showSymbolCard=bands[L1] == "struggling", escape=escape_of(esc), gallery=gallery_of(gal), startLevel=0,
        questionIds=pick_questions(metrics, bank),
        rationale=f"Rule-based plan from recent sessions ({summary}"
                  + (f"; repeated mistakes on {', '.join(weak)}" if weak else "")
                  + "). A struggling level or problem type starts with small whole numbers; a strong one starts with a "
                    "harder problem using halves.",
        teacherNote=f"{summary}." + (f" Needs practice on: {', '.join(weak)}." if weak else ""),
    )