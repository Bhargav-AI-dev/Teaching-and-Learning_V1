"""The rule-based Velocity planner: the LLM's baseline and the fallback. Every plan it makes passes rules.plan_errors
(see tests)."""

from __future__ import annotations

from ...core.questions import pick_questions
from .build import curated, to_crossing, to_headon, to_race
from .models import (CONCEPTS, L1, L2, L3, CrossingChallenge, CrossingDecision, HeadOnChallenge, HeadOnDecision, RaceChallenge,
                     RaceDecision, VelocityDecision)


def _band(b: str) -> str:
    return "developing" if b == "new" else b


def _ordered(level: int, band: str):
    """Struggling: easiest curated challenges first. Strong: hardest first. Developing: the game's order."""
    pool = curated(level)
    if band == "struggling":
        pool = sorted(pool, key=lambda v: v.difficulty)
    elif band == "strong":
        pool = sorted(pool, key=lambda v: -v.difficulty)
    return pool


def _required(band: str) -> int:
    return 2 if band == "struggling" else 1


def _race(band: str) -> RaceDecision:
    cs = [to_race(v) for v in _ordered(L1, band)]
    if band == "struggling":
        # Speeds already set and far apart: the faster train is easy to see; then the student sets them.
        cs = [RaceChallenge(finish=250, speedA=40, speedB=20), RaceChallenge(finish=230, speedA=15, speedB=35, trainBOnFarTrack=True)] + cs[:3]
    elif band == "strong":
        cs = [RaceChallenge(finish=200, speedA=35, speedB=30), RaceChallenge(finish=185, speedA=20, speedB=25, trainBOnFarTrack=True)] + cs[:2]
    return RaceDecision(challenges=cs[:6], successesRequired=_required(band))


def _crossing(band: str) -> CrossingDecision:
    cs = [to_crossing(v) for v in _ordered(L2, band)]
    if band == "struggling":
        cs = [CrossingChallenge(startA=13, startB=40)] + cs          # B much closer: it clears first at any similar speed
    elif band == "strong":
        cs = [CrossingChallenge(startA=30, startB=34)] + cs          # nearly equal distances
    return CrossingDecision(challenges=cs[:6], successesRequired=_required(band))


def _headon(band: str) -> HeadOnDecision:
    cs = [to_headon(v) for v in _ordered(L3, band)]
    if band == "struggling":
        cs = [HeadOnChallenge(startA=15, startB=185, dangerCentre=100, dangerHalfWidth=6)] + cs   # long gaps, small zone
    elif band == "strong":
        cs = [HeadOnChallenge(startA=40, startB=162, dangerCentre=100, dangerHalfWidth=12)] + cs  # short gaps, wide zone
    return HeadOnDecision(challenges=cs[:6], successesRequired=_required(band))


def decide(metrics: dict, bank) -> VelocityDecision:
    bands = {lvl: _band(metrics["bands"][c]) for lvl, c in enumerate(CONCEPTS)}
    summary = ", ".join(f"Level {lvl + 1} {b}" for lvl, b in bands.items())
    return VelocityDecision(
        level1=_race(bands[L1]), level2=_crossing(bands[L2]), level3=_headon(bands[L3]), startLevel=0,
        questionIds=pick_questions(metrics, bank, CONCEPTS),
        rationale=f"Rule-based plan from recent sessions ({summary}). A struggling level starts with an easier, clearer "
                  f"challenge and needs 2 successes; a strong level starts with a harder one.",
        teacherNote=f"{summary}.",
    )