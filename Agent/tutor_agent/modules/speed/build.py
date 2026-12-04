"""Turns a decision into a full plan, and the game's own behaviour (the default plan)."""

from __future__ import annotations

from datetime import datetime, timezone

from .models import DEFAULT_GOAL, DEFAULT_LIVES, L1, L2, L3, SpeedDecision, SpeedPlan, LevelPlan

STANDARD_QUESTIONS = ["w1", "w4", "w3"]


def now_utc() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def default_plan(student_id: str) -> SpeedPlan:
    """The game's own behaviour: goals 5 / 8 / 12, 5 lives, no tips, Level 1 first. (Without a plan the game draws
    3 random word problems; the default plan names three of them.)"""
    return SpeedPlan(planId=f"{student_id}-default", studentId=student_id, createdUtc=now_utc(),
                     levels=[LevelPlan(level=lvl, goal=DEFAULT_GOAL[lvl], lives=DEFAULT_LIVES) for lvl in (L1, L2, L3)],
                     questionIds=list(STANDARD_QUESTIONS), rationale="No sessions yet: the standard goals and lives, no tips.",
                     teacherNote="First session: the game plays its standard levels so we can see where the student starts.")


def build_plan(d: SpeedDecision, student_id: str, plan_number: int) -> SpeedPlan:
    levels = [LevelPlan(level=lvl, goal=ld.goal, lives=ld.lives, tip=ld.tip.strip())
              for lvl, ld in zip((L1, L2, L3), (d.level1, d.level2, d.level3))]
    return SpeedPlan(planId=f"{student_id}-{datetime.now(timezone.utc):%Y%m%dT%H%M%S}", studentId=student_id,
                     createdUtc=now_utc(), levels=levels, startLevel=d.startLevel, questionIds=list(d.questionIds),
                     rationale=d.rationale.strip(), teacherNote=d.teacherNote.strip())