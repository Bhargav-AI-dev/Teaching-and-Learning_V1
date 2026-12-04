"""Turns a decision into a full plan, and the game's own behaviour (the default plan)."""

from __future__ import annotations

from datetime import datetime, timezone

from .models import DEFAULT_HINT_AFTER, DEFAULT_RUNS, L1, L2, L3, VARIANTS, LevelPlan, StgDecision, StgPlan

STANDARD_QUESTIONS = ["slope_a", "area_a", "crossing_a"]


def now_utc() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def default_plan(student_id: str) -> StgPlan:
    """The game's own behaviour: variants A-D in order, 3 runs a variant, hints after 2 failed runs, no tips, the
    demo first, the final check in wording A."""
    return StgPlan(planId=f"{student_id}-default", studentId=student_id, createdUtc=now_utc(),
                   levels=[LevelPlan(level=lvl, variants=list(VARIANTS[lvl]), runs=DEFAULT_RUNS, hintAfter=DEFAULT_HINT_AFTER)
                           for lvl in (L1, L2, L3)],
                   questionIds=list(STANDARD_QUESTIONS), rationale="No sessions yet: the standard lesson, no tips.",
                   teacherNote="First session: the game plays its standard questions so we can see where the student starts.")


def build_plan(d: StgDecision, student_id: str, plan_number: int) -> StgPlan:
    levels = [LevelPlan(level=lvl, variants=list(ld.variants), runs=ld.runs, hintAfter=ld.hintAfter, tip=ld.tip.strip())
              for lvl, ld in zip((L1, L2, L3), (d.level1, d.level2, d.level3))]
    return StgPlan(planId=f"{student_id}-{datetime.now(timezone.utc):%Y%m%dT%H%M%S}", studentId=student_id,
                   createdUtc=now_utc(), levels=levels, startLevel=d.startLevel, questionIds=list(d.questionIds),
                   rationale=d.rationale.strip(), teacherNote=d.teacherNote.strip())