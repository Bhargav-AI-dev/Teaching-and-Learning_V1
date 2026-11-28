"""Hard limits of a plan and a solver that proves every course is winnable under its rules.

Mirrors Assets/Game_Assets/DistanceTimeGraph/Scripts/Logic/PlanValidator.cs. The game re-checks every plan with the C#
version and drops anything unsafe, so keep the two in step when a limit changes."""

from __future__ import annotations

import math
import re

from ...core.models import Question
from .models import RETURNING, RISING, WAITING, Course, RunRules, SessionPlan

MAX_TIME, MAX_DISTANCE = 20, 80
THEMES, ISLANDS, LIGHTING, LANDMARK_COUNT = 6, 3, 4, 9
TEMPLATE_KEYS = {
    "L1.start", "L1.goal", "L1.half",
    "L2.waitPad", "L2.bridgeEnd", "L2.bridgeOpen", "L2.bridgeClose", "L2.waitTime", "L2.waitStart",
    "L3.turnaround", "L3.goal", "L3.back", "L3.total",
}
_PLACEHOLDER = re.compile(r"\{(L[123]\.[A-Za-z]+)\}")


def _whole(x: float) -> bool:
    return abs(x - round(x)) < 1e-4


def course_errors(c: Course) -> list[str]:
    """Why a course is outside what the scene can show (empty when fine)."""
    e = []
    if not c.id or len(c.id) > 16:
        e.append("id must be 1-16 characters")
    if len(c.title) > 40 or len(c.story) > 120 or len(c.place) > 40:
        e.append("title/story/place too long")
    if not (0 <= c.theme < THEMES and 0 <= c.islands < ISLANDS and 0 <= c.lighting < LIGHTING):
        e.append("theme 0-5, islands 0-2, lighting 0-3")
    if not 0 <= c.landmark < LANDMARK_COUNT:
        e.append("landmark 0-8")
    if any(d % 5 for d in (c.start, c.goal, c.waitPad, c.bridgeEnd, c.turnaround)):
        e.append("distances must be multiples of 5 m")
    if e:
        return e
    if c.kind == RISING:
        if not 10 <= c.goal <= MAX_DISTANCE:
            e.append(f"Level 1 goal {c.goal} m: must be 10-80 m")
        elif not 0 <= c.start <= c.goal - 10:
            e.append(f"Level 1 start {c.start} m: must be 0 to goal-10 m")
    elif c.kind == WAITING:
        span = c.bridgeEnd - c.waitPad
        if c.start != 0:
            e.append("Level 2 starts at 0 m")
        elif not 10 <= c.waitPad <= 70:
            e.append(f"Level 2 sync pad {c.waitPad} m: must be 10-70 m")
        elif not 10 <= span <= 20 or c.bridgeEnd > MAX_DISTANCE:
            e.append(f"Level 2 bridge {c.waitPad}->{c.bridgeEnd} m: must be 10-20 m long and end by 80 m")
        elif not (_whole(c.bridgeOpen) and _whole(c.bridgeClose) and _whole(c.waitTime)):
            e.append("Level 2 times must be whole seconds")
        elif not 4 <= c.bridgeOpen <= 15:
            e.append(f"Level 2 bridge opens at {c.bridgeOpen} s: must be 4-15 s")
        elif c.bridgeClose - c.bridgeOpen < 3 or c.bridgeClose > 18:
            e.append(f"Level 2 bridge {c.bridgeOpen}-{c.bridgeClose} s: open at least 3 s, closing by 18 s")
        elif not 1 <= c.waitTime <= 5:
            e.append(f"Level 2 wait {c.waitTime} s: must be 1-5 s")
        elif c.bridgeOpen < c.waitTime + 1:
            e.append("Level 2 bridge must open at least waitTime+1 s")
    elif c.kind == RETURNING:
        if c.start != 0:
            e.append("Level 3 starts at 0 m")
        elif not 30 <= c.turnaround <= MAX_DISTANCE:
            e.append(f"Level 3 turnaround {c.turnaround} m: must be 30-80 m")
        elif not 0 <= c.goal <= c.turnaround - 10:
            e.append(f"Level 3 return target {c.goal} m: must be 0 to turnaround-10 m")
    else:
        e.append(f"unknown kind {c.kind}")
    return e


def rules_errors(r: RunRules) -> list[str]:
    e = []
    if r.maxSpeed != 0 and not 2 <= r.maxSpeed <= 40:
        e.append("maxSpeed must be 0 (off) or 2-40 m/s")
    if r.finishBy != 0 and (not 5 <= r.finishBy <= MAX_TIME or not _whole(r.finishBy)):
        e.append("finishBy must be 0 (off) or 5-20 whole seconds")
    if r.maxPoints != 0 and not 2 <= r.maxPoints <= 10:
        e.append("maxPoints must be 0 (off) or 2-10")
    return e


def _seconds(distance: float, speed: float) -> int:
    if distance <= 0:
        return 0
    return max(1, math.ceil(distance / speed - 1e-4) if speed > 0 else 1)


def solve(c: Course, r: RunRules | None = None) -> list[tuple[int, int]] | None:
    """A fastest winning graph [(t, d), ...] for the course under the rules, or None when there is none
    within 20 s, the time budget and the point limit."""
    r = r or RunRules()
    s = r.maxSpeed
    pts = [(0, c.start)]
    if c.kind == RISING:
        pts.append((_seconds(c.goal - c.start, s), c.goal))
    elif c.kind == WAITING:
        arrive = _seconds(c.waitPad, s)
        leave = max(arrive + math.ceil(c.waitTime - 1e-4), math.ceil(c.bridgeOpen - 1e-4))
        end = leave + _seconds(c.bridgeEnd - c.waitPad, s)
        if end > c.bridgeClose + 1e-4:
            return None
        pts += [(arrive, c.waitPad), (leave, c.waitPad), (end, c.bridgeEnd)]
    else:
        out = _seconds(c.turnaround, s)
        back = out + _seconds(c.turnaround - c.goal, s)
        pts += [(out, c.turnaround), (back, c.goal)]
    times = [t for t, _ in pts]
    if times != sorted(set(times)) or times[-1] > MAX_TIME:
        return None
    if r.finishBy > 0 and times[-1] > r.finishBy + 1e-4:
        return None
    if r.maxPoints > 0 and len(pts) > r.maxPoints:
        return None
    return pts


def question_errors(q: Question) -> list[str]:
    """The Distance Time Graph part of a question check (3 options, levels 1-3 and concepts are checked in core)."""
    e = []
    for text in [q.prompt, *q.options]:
        for key in _PLACEHOLDER.findall(text):
            if key not in TEMPLATE_KEYS:
                e.append(f"question {q.id}: unknown placeholder {{{key}}}")
    return e


def plan_errors(plan: SessionPlan, bank: list[Question]) -> list[str]:
    """Everything the game would reject or replace in the levels. With the question check in
    core/questions.py (choice_errors), an empty list means the game plays the plan exactly."""
    e = []
    if len(plan.levels) != 3 or [lp.level for lp in plan.levels] != [0, 1, 2]:
        return ["plan must have levels 0, 1, 2 in order"]
    for lp in plan.levels:
        name = f"Level {lp.level + 1}"
        e += [f"{name} rules: {x}" for x in rules_errors(lp.rules)]
        if not 1 <= len(lp.courses) <= 6:
            e.append(f"{name}: give 1-6 courses")
        ids = [c.id for c in lp.courses]
        if len(set(ids)) != len(ids):
            e.append(f"{name}: duplicate course ids")
        for c in lp.courses:
            if c.kind != lp.level:
                e.append(f"{name} course {c.id}: wrong kind {c.kind}")
                continue
            errs = course_errors(c)
            e += [f"{name} course {c.id}: {x}" for x in errs]
            if not errs and not rules_errors(lp.rules) and solve(c, lp.rules) is None:
                e.append(f"{name} course {c.id}: cannot be won under the rules {lp.rules.model_dump()} "
                         f"(too far for the speed limit / time budget, or too few points)")
        if len(lp.hintText) > 160:
            e.append(f"{name}: hintText longer than 160 characters")
        if not 0 <= lp.hintAfterFailures <= 5:
            e.append(f"{name}: hintAfterFailures must be 0-5")
    if plan.startLevel not in (0, 1, 2):
        e.append("startLevel must be 0, 1 or 2")
    if not 1 <= plan.minDifferences <= 6:
        e.append("minDifferences must be 1-6")
    return e