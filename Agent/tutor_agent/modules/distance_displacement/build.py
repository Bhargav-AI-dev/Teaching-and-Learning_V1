"""Turns a decision into a full plan, and the game's own behaviour (the default plan)."""

from __future__ import annotations

from datetime import datetime, timezone

from .models import DEFAULT_CONCEPT, LEVEL_WALKS, LEVELS, DDDecision, DDPlan, LevelPlan, measurement_questions


def now_utc() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def level_plan(level: int, tier: int) -> LevelPlan:
    ok = tier in LEVEL_WALKS[level]
    return LevelPlan(level=level, tier=tier, walks=list(LEVEL_WALKS[level][tier]) if ok else [],
                     questions=measurement_questions(level, tier) if ok else [])


def default_plan(student_id: str) -> DDPlan:
    """The game's own behaviour: the original lesson (tier 1 walks, the original concept questions), Level 1 first."""
    return DDPlan(planId=f"{student_id}-default", studentId=student_id, createdUtc=now_utc(),
                  levels=[level_plan(lvl, 1) for lvl in LEVELS], questionIds=[DEFAULT_CONCEPT[lvl] for lvl in LEVELS],
                  rationale="No sessions yet: the standard lesson (the easy walk in every level).",
                  teacherNote="First session: the game plays its standard levels so we can see where the student starts.")


def build_plan(d: DDDecision, student_id: str, plan_number: int) -> DDPlan:
    levels = [level_plan(lvl, ld.tier) for lvl, ld in zip(LEVELS, (d.level1, d.level2, d.level3))]
    return DDPlan(planId=f"{student_id}-{datetime.now(timezone.utc):%Y%m%dT%H%M%S}", studentId=student_id,
                  createdUtc=now_utc(), levels=levels, startLevel=d.startLevel, questionIds=list(d.questionIds),
                  rationale=d.rationale.strip(), teacherNote=d.teacherNote.strip())
