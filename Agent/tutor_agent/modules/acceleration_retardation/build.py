"""Turns a decision into a full plan, and the game's own behaviour (the default plan)."""

from __future__ import annotations

from datetime import datetime, timezone

from .models import L1, L2, L3, QUESTION_IDS, VARIANTS, ArDecision, ArPlan, LevelPlan


def now_utc() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def default_plan(student_id: str) -> ArPlan:
    """The game's own behaviour: every mission of each level in catalog order, no tips, Level 1 first."""
    return ArPlan(planId=f"{student_id}-default", studentId=student_id, createdUtc=now_utc(),
                  levels=[LevelPlan(level=lvl, variants=list(VARIANTS[lvl])) for lvl in (L1, L2, L3)],
                  questionIds=list(QUESTION_IDS), rationale="No sessions yet: the standard missions, no tips.",
                  teacherNote="First session: the game plays its standard missions so we can see where the student starts.")


def build_plan(d: ArDecision, student_id: str, plan_number: int) -> ArPlan:
    levels = [LevelPlan(level=lvl, variants=list(ld.missions), tip=ld.tip.strip())
              for lvl, ld in zip((L1, L2, L3), (d.level1, d.level2, d.level3))]
    return ArPlan(planId=f"{student_id}-{datetime.now(timezone.utc):%Y%m%dT%H%M%S}", studentId=student_id,
                  createdUtc=now_utc(), levels=levels, startLevel=d.startLevel, questionIds=list(d.questionIds),
                  rationale=d.rationale.strip(), teacherNote=d.teacherNote.strip())
