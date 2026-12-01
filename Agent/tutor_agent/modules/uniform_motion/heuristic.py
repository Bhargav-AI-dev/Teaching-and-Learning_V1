"""The rule-based Uniform Motion planner: the LLM's baseline and the fallback. Every plan it makes passes
rules.plan_errors (see tests)."""

from __future__ import annotations

from ...core.questions import pick_questions
from .build import curated, difficulty
from .models import CONCEPTS, L1, L1Challenge, Level1Decision, RailChallenge, RailDecision, UniformMotionDecision


def _band(b: str) -> str:
    return "developing" if b == "new" else b


def _choose(level: int, band: str):
    """Struggling: the 4 easiest curated challenges, easiest first. Strong: hardest first. Developing: game order."""
    pool = curated(level)
    if band == "struggling":
        pool = sorted(pool, key=difficulty)[:4]
    elif band == "strong":
        pool = sorted(pool, key=difficulty, reverse=True)
    return pool


def _settings(band: str) -> dict:
    if band == "strong":
        return dict(successesRequired=2, maxHints=1)
    return dict(successesRequired=3, maxHints=3)


def decide(metrics: dict, bank) -> UniformMotionDecision:
    bands = {lvl: _band(metrics["bands"][c]) for lvl, c in enumerate(CONCEPTS)}
    l1 = Level1Decision(challenges=[L1Challenge(distance=v.distance, ballSpeed=v.ballSpeed) for v in _choose(L1, bands[0])],
                        **_settings(bands[0]))
    rails = [RailDecision(challenges=[RailChallenge(x0=v.x0, velocity=v.velocity, horizon=int(v.horizon), rulerReversed=v.rulerReversed)
                                      for v in _choose(lvl, bands[lvl])], **_settings(bands[lvl])) for lvl in (1, 2)]
    summary = ", ".join(f"Level {lvl + 1} {b}" for lvl, b in bands.items())
    return UniformMotionDecision(
        level1=l1, level2=rails[0], level3=rails[1], startLevel=0,
        generousTolerance=any(b == "struggling" for b in bands.values()),
        questionIds=pick_questions(metrics, bank, CONCEPTS),
        rationale=f"Rule-based plan from recent sessions ({summary}). Easier challenges first and every hint for a "
                  f"struggling level; harder challenges, fewer hints and 2 successes for a strong one.",
        teacherNote=f"{summary}.",
    )