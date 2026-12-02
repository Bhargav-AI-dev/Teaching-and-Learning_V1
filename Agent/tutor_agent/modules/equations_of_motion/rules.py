"""Hard limits of an Equations of Motion plan. Mirrors EomPlanValidator in
Assets/Game_Assets/Equations_of_Motion/EquationsOfMotionVR/Runtime/Data/EomPlan.cs; the game re-checks every planned
problem and drops any that fail, so keep the two in step when a limit changes."""

from __future__ import annotations

import math

from .models import (ESCAPE_FAMILIES, FV, GALLERY_FAMILIES, GD, GN, GV, QUESTION_EQUATION, UP, ZA, EomPlan, Problem)

STEP = 0.5
U_RANGE = (0.0, 30.0)
A_RANGE = (0.5, 10.0)
T_RANGE = (0.5, 12.0)
UP_U_RANGE = (5.0, 40.0)
UP_T_RANGE = (0.5, 4.0)
S_RANGE = (0.5, 200.0)
GRAVITY = -10.0
MAX_ANSWER = 500.0            # the keypad holds 9 characters; keep answers short
PER_FAMILY = (2, 4)
MOVING = ("A car", "A cyclist", "A cart", "A scooter", "A runner", "A skateboarder")
CRUISING = ("A train", "A bus", "A boat", "A truck", "A tram")


def _step(x: float) -> bool:
    return abs(x / STEP - round(x / STEP)) < 1e-6


def _in(x: float, r: tuple[float, float]) -> bool:
    return r[0] - 1e-9 <= x <= r[1] + 1e-9


def answer(p: Problem) -> float:
    """The expected answer (what the game's EomKinematicsMath.Solve gives)."""
    if p.family in (FV, GV):
        return p.u + p.a * p.t
    if p.family == UP:
        return p.u + GRAVITY * p.t
    if p.family in (ZA, GD):
        a = 0.0 if p.family == ZA else p.a
        return p.u * p.t + 0.5 * a * p.t * p.t
    return math.sqrt(max(0.0, p.u * p.u + 2 * p.a * p.s))


def problem_errors(p: Problem) -> list[str]:
    w = f"[{p.id}] "
    e = []
    if not p.id or len(p.id) > 24:
        e.append(w + "id must be 1-24 characters")
    if p.family not in ESCAPE_FAMILIES + GALLERY_FAMILIES:
        return [w + f"unknown family {p.family!r}"]
    for name in ("u", "a", "t", "s"):
        x = getattr(p, name)
        if not math.isfinite(x) or not _step(x):
            e.append(w + f"{name} = {x:g} must be a multiple of {STEP:g}")
    if e:
        return e

    if p.family == UP:
        if not _in(p.u, UP_U_RANGE):
            e.append(w + f"u {p.u:g} m/s must be {UP_U_RANGE[0]:g}-{UP_U_RANGE[1]:g}")
        if not _in(p.t, UP_T_RANGE):
            e.append(w + f"t {p.t:g} s must be {UP_T_RANGE[0]:g}-{UP_T_RANGE[1]:g}")
        if p.a != GRAVITY:
            e.append(w + "a must be -10 (gravity, upward positive)")
        if not e and p.u + GRAVITY * p.t < 0:
            e.append(w + f"after {p.t:g} s the ball is falling (v = {p.u + GRAVITY * p.t:g}); keep u - 10t >= 0")
    else:
        lo = 0.5 if p.family == ZA else U_RANGE[0]
        if not _in(p.u, (lo, U_RANGE[1])):
            e.append(w + f"u {p.u:g} m/s must be {lo:g}-{U_RANGE[1]:g}")
        if p.family == ZA:
            if p.a != 0:
                e.append(w + "a must be 0 (zero acceleration)")
        elif not _in(p.a, A_RANGE):
            e.append(w + f"a {p.a:g} m/s^2 must be {A_RANGE[0]:g}-{A_RANGE[1]:g}")
        if p.family == GN:
            if not _in(p.s, S_RANGE):
                e.append(w + f"s {p.s:g} m must be {S_RANGE[0]:g}-{S_RANGE[1]:g}")
            elif not e:
                v = math.sqrt(p.u * p.u + 2 * p.a * p.s)
                if abs(v - round(v)) > 1e-6:
                    e.append(w + f"u^2 + 2as = {p.u * p.u + 2 * p.a * p.s:g} is not a perfect square (v would be {v:.2f})")
        elif not _in(p.t, T_RANGE):
            e.append(w + f"t {p.t:g} s must be {T_RANGE[0]:g}-{T_RANGE[1]:g}")
    if p.family == FV and p.who not in MOVING:
        e.append(w + f"who must be one of {', '.join(MOVING)}")
    if p.family == ZA and p.who not in CRUISING:
        e.append(w + f"who must be one of {', '.join(CRUISING)}")
    if not e and abs(answer(p)) > MAX_ANSWER:
        e.append(w + f"the answer {answer(p):g} is too large (keep it within {MAX_ANSWER:g})")
    return e


def _key(p: Problem) -> tuple:
    return (p.family, p.u, p.a, p.t, p.s)


def list_errors(name: str, problems: list[Problem], families: tuple[str, ...]) -> list[str]:
    e = []
    ids = [p.id for p in problems]
    if len(set(ids)) != len(ids):
        e.append(f"{name}: duplicate problem ids")
    for p in problems:
        if p.family not in families:
            e.append(f"{name}: problem {p.id} has family {p.family}, expected one of {', '.join(families)}")
        else:
            e += [f"{name} {x}" for x in problem_errors(p)]
    for fam in families:
        group = [p for p in problems if p.family == fam]
        if not PER_FAMILY[0] <= len(group) <= PER_FAMILY[1]:
            e.append(f"{name}: give {PER_FAMILY[0]}-{PER_FAMILY[1]} {fam} problems (has {len(group)})")
        if len({_key(p) for p in group}) != len(group):
            e.append(f"{name}: two {fam} problems have the same numbers (a wrong answer must bring new numbers)")
    return e


def question_equation(qid: str) -> str | None:
    return QUESTION_EQUATION.get(qid.rsplit("-", 1)[0])


def plan_errors(plan: EomPlan, bank) -> list[str]:
    e = list_errors("Level 2", plan.escape, ESCAPE_FAMILIES) + list_errors("Level 3", plan.gallery, GALLERY_FAMILIES)
    if plan.startLevel not in (0, 1, 2):
        e.append("startLevel must be 0, 1 or 2")
    equations = [question_equation(q) for q in plan.questionIds]
    if len(plan.questionIds) == 3 and sorted(filter(None, equations)) != sorted(set(QUESTION_EQUATION.values())):
        e.append("questionIds: choose one Q-V, one Q-D and one Q-N question (one per equation)")
    return e