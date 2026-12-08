"""Turns a decision into a full plan, and the game's own behaviour (the default plan)."""

from __future__ import annotations

from datetime import datetime, timezone

from .bank import STANDARD
from .models import DEFAULT_TIER, L1, L2, L3, LevelPlan, RestAndMotionDecision, RestAndMotionPlan


def now_utc() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def default_plan(student_id: str) -> RestAndMotionPlan:
    """The game's own scenarios (tier 1 everywhere) from Level 1, plus the three standard concept questions (one easy
    question per level). Without any plan the game plays the same levels and asks no concept questions."""
    return RestAndMotionPlan(planId=f"{student_id}-default", studentId=student_id, createdUtc=now_utc(),
                             levels=[LevelPlan(level=lvl, tier=DEFAULT_TIER) for lvl in (L1, L2, L3)],
                             questionIds=list(STANDARD), rationale="No sessions yet: the standard levels (tier 1).",
                             teacherNote="First session: the game plays its standard levels so we can see where the student starts.")


def build_plan(d: RestAndMotionDecision, student_id: str, plan_number: int) -> RestAndMotionPlan:
    levels = [LevelPlan(level=lvl, tier=ld.tier) for lvl, ld in zip((L1, L2, L3), (d.level1, d.level2, d.level3))]
    return RestAndMotionPlan(planId=f"{student_id}-{datetime.now(timezone.utc):%Y%m%dT%H%M%S}", studentId=student_id,
                             createdUtc=now_utc(), levels=levels, startLevel=d.startLevel, questionIds=list(d.questionIds),
                             rationale=d.rationale.strip(), teacherNote=d.teacherNote.strip())
