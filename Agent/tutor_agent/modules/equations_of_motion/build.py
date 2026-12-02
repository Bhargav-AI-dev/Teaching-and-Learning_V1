"""Turns a decision into a full plan (ids, families, difficulty are filled in here), plus the game's own problems
(EomDefaultContent.cs / Config/EomGameConfig.asset), used for the default plan and the rule-based planner."""

from __future__ import annotations

from datetime import datetime, timezone

from .models import (FV, GD, GN, GV, SHORT, UAS, UAT, UP, ZA, Cruising, EomDecision, EomPlan, EscapeDecision,
                     GalleryDecision, Moving, Problem, Upward)
from .rules import GRAVITY, answer


def _p(id, family, who="", u=0.0, a=0.0, t=0.0, s=0.0) -> Problem:
    p = Problem(id=id, family=family, who=who, u=u, a=a, t=t, s=s)
    p.difficulty = difficulty(p)
    return p


def difficulty(p: Problem) -> int:
    """1 small whole numbers, 2 larger numbers (or the ball exactly at its highest point), 3 halves in the data."""
    if any(abs(x - round(x)) > 1e-9 for x in (p.u, p.a, p.t, p.s)):
        return 3
    if p.family == UP:
        return 2 if abs(answer(p)) < 1e-9 else 1
    big = abs(answer(p)) > 40 or max(abs(p.u), abs(p.a), abs(p.t)) > 10
    return 2 if big else 1


# The game's problems in its order (the first of each family is the first attempt).
CURATED_ESCAPE = [
    _p("E-FV-1", FV, "A car", u=0, a=2, t=5), _p("E-FV-2", FV, "A cyclist", u=3, a=2, t=4), _p("E-FV-3", FV, "A cart", u=2, a=3, t=4),
    _p("E-ZA-1", ZA, "A train", u=15, t=4), _p("E-ZA-2", ZA, "A bus", u=12, t=5), _p("E-ZA-3", ZA, "A boat", u=8, t=6),
    _p("E-UP-1", UP, u=20, a=GRAVITY, t=2), _p("E-UP-2", UP, u=30, a=GRAVITY, t=2), _p("E-UP-3", UP, u=15, a=GRAVITY, t=1),
]
CURATED_GALLERY = [
    _p("G-V-1", GV, u=10, a=3, t=5), _p("G-V-2", GV, u=2, a=4, t=3), _p("G-V-3", GV, u=5, a=2, t=6),
    _p("G-D-1", GD, u=4, a=2, t=3), _p("G-D-2", GD, u=0, a=4, t=5), _p("G-D-3", GD, u=2, a=2, t=4),
    _p("G-N-1", GN, u=6, a=2, s=16), _p("G-N-2", GN, u=4, a=3, s=8), _p("G-N-3", GN, u=0, a=2, s=25),
]
DEFAULT_QUESTIONS = ["Q-V-1", "Q-D-1", "Q-N-1"]


def curated(family: str) -> list[Problem]:
    return [p.model_copy() for p in CURATED_ESCAPE + CURATED_GALLERY if p.family == family]


def now_utc() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def default_plan(student_id: str) -> EomPlan:
    """The game's own behaviour: its problems, no symbol card at first."""
    return EomPlan(planId=f"{student_id}-default", studentId=student_id, createdUtc=now_utc(),
                   escape=[p.model_copy() for p in CURATED_ESCAPE], gallery=[p.model_copy() for p in CURATED_GALLERY],
                   questionIds=list(DEFAULT_QUESTIONS), rationale="No sessions yet: the standard problems.",
                   teacherNote="First session: the game uses its standard problems so we can see where the student starts.")


# ---- decision <-> problems

def to_moving(p: Problem) -> Moving:
    return Moving(who=p.who, u=p.u, a=p.a, t=p.t)


def to_cruising(p: Problem) -> Cruising:
    return Cruising(who=p.who, u=p.u, t=p.t)


def to_upward(p: Problem) -> Upward:
    return Upward(u=p.u, t=p.t)


def to_uat(p: Problem) -> UAT:
    return UAT(u=p.u, a=p.a, t=p.t)


def to_uas(p: Problem) -> UAS:
    return UAS(u=p.u, a=p.a, s=p.s)


def escape_of(problems: list[Problem]) -> EscapeDecision:
    return EscapeDecision(finalVelocity=[to_moving(p) for p in problems if p.family == FV],
                          zeroAcceleration=[to_cruising(p) for p in problems if p.family == ZA],
                          upward=[to_upward(p) for p in problems if p.family == UP])


def gallery_of(problems: list[Problem]) -> GalleryDecision:
    return GalleryDecision(velocity=[to_uat(p) for p in problems if p.family == GV],
                           displacement=[to_uat(p) for p in problems if p.family == GD],
                           noTime=[to_uas(p) for p in problems if p.family == GN])


def _ids(tag: str, family: str, items) -> list[tuple[str, object]]:
    return [(f"p{tag}_{SHORT[family]}{i + 1}", c) for i, c in enumerate(items[:4])]


def build_plan(d: EomDecision, student_id: str, plan_number: int) -> EomPlan:
    tag = str(plan_number)
    esc = ([_p(i, FV, c.who, u=c.u, a=c.a, t=c.t) for i, c in _ids(tag, FV, d.escape.finalVelocity)]
           + [_p(i, ZA, c.who, u=c.u, t=c.t) for i, c in _ids(tag, ZA, d.escape.zeroAcceleration)]
           + [_p(i, UP, u=c.u, a=GRAVITY, t=c.t) for i, c in _ids(tag, UP, d.escape.upward)])
    gal = ([_p(i, GV, u=c.u, a=c.a, t=c.t) for i, c in _ids(tag, GV, d.gallery.velocity)]
           + [_p(i, GD, u=c.u, a=c.a, t=c.t) for i, c in _ids(tag, GD, d.gallery.displacement)]
           + [_p(i, GN, u=c.u, a=c.a, s=c.s) for i, c in _ids(tag, GN, d.gallery.noTime)])
    return EomPlan(planId=f"{student_id}-{datetime.now(timezone.utc):%Y%m%dT%H%M%S}", studentId=student_id,
                   createdUtc=now_utc(), showSymbolCard=d.showSymbolCard, escape=esc, gallery=gal,
                   startLevel=d.startLevel, questionIds=list(d.questionIds), rationale=d.rationale.strip(),
                   teacherNote=d.teacherNote.strip())