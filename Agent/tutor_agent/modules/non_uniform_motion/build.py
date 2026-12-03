"""Turns a decision into a full plan, and the game's own behaviour (the default plan)."""

from __future__ import annotations

from datetime import datetime, timezone

from .models import L1, L2, L3, QUESTION_IDS, SETUPS, LevelPlan, NumDecision, NumPlan


def now_utc() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def default_plan(student_id: str) -> NumPlan:
    """The game's own behaviour: each level's setups in the standard order, no tips."""
    return NumPlan(planId=f"{student_id}-default", studentId=student_id, createdUtc=now_utc(),
                   levels=[LevelPlan(level=lvl, variants=list(SETUPS[lvl])) for lvl in (L1, L2, L3)],
                   questionIds=list(QUESTION_IDS), rationale="No sessions yet: the standard setups, no tips.",
                   teacherNote="First session: the game plays its standard setups so we can see where the student starts.")


def build_plan(d: NumDecision, student_id: str, plan_number: int) -> NumPlan:
    levels = [LevelPlan(level=lvl, variants=list(ld.setups), focusTip=ld.focusTip, distanceTip=ld.distanceTip, timeTip=ld.timeTip)
              for lvl, ld in zip((L1, L2, L3), (d.level1, d.level2, d.level3))]
    # The final check is built by the game from the student's readings: its three ids never change.
    return NumPlan(planId=f"{student_id}-{datetime.now(timezone.utc):%Y%m%dT%H%M%S}", studentId=student_id,
                   createdUtc=now_utc(), levels=levels, startLevel=d.startLevel, questionIds=list(QUESTION_IDS),
                   rationale=d.rationale.strip(), teacherNote=d.teacherNote.strip())