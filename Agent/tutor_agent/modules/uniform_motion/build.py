"""Turns a decision into a full plan: ids, Level 1 answer choices and layout are filled in here. Also the game's
curated challenges (UniformMotionDataFactory.cs), used for the default plan and the rule-based planner."""

from __future__ import annotations

from datetime import datetime, timezone

from .models import L1, L2, L3, L1Challenge, LevelPlan, RailChallenge, UniformMotionDecision, UniformMotionPlan, Variant
from .rules import DEPTHS, TIME_TOLERANCE, correct_time

SLOT_YAWS = (0.0, -3.0, 3.0, 2.0, -2.0, 1.0)

# UniformMotionDataFactory.cs, in the game's order.
CURATED = [
    Variant(id="L1_A", level=L1, distance=6, ballSpeed=3, timeOptions=[2, 18, 0.5, 3], slotYawOffset=0, layoutIndex=0),
    Variant(id="L1_B", level=L1, distance=8, ballSpeed=4, timeOptions=[2, 32, 0.5, 3], slotYawOffset=-3, layoutIndex=1),
    Variant(id="L1_C", level=L1, distance=10.5, ballSpeed=3.5, timeOptions=[3, 14, 0.33, 4], slotYawOffset=3, layoutIndex=2),
    Variant(id="L1_D", level=L1, distance=10, ballSpeed=5, timeOptions=[2, 50, 0.5, 3], slotYawOffset=2, layoutIndex=0),
    Variant(id="L1_E", level=L1, distance=7.5, ballSpeed=2.5, timeOptions=[3, 10, 0.33, 2], slotYawOffset=-2, layoutIndex=1),
    Variant(id="L1_F", level=L1, distance=12, ballSpeed=6, timeOptions=[2, 18, 0.5, 3], slotYawOffset=1, layoutIndex=2),
    Variant(id="L2_A", level=L2, x0=4, velocity=2, observeSeconds=2, horizon=3, layoutIndex=0, railDepthOffset=0),
    Variant(id="L2_B", level=L2, x0=8, velocity=-2, observeSeconds=2, horizon=3, layoutIndex=1, railDepthOffset=0.5),
    Variant(id="L2_C", level=L2, x0=1, velocity=1.5, observeSeconds=2, horizon=4, layoutIndex=2, railDepthOffset=-0.5),
    Variant(id="L2_D", level=L2, x0=9, velocity=-1, observeSeconds=2, horizon=4, layoutIndex=0, railDepthOffset=0.5),
    Variant(id="L2_E", level=L2, x0=2, velocity=2.5, observeSeconds=2, horizon=3, layoutIndex=1, railDepthOffset=-0.5),
    Variant(id="L2_F", level=L2, x0=11, velocity=-3, observeSeconds=2, horizon=3, layoutIndex=2, railDepthOffset=0),
    Variant(id="L3_A", level=L3, x0=2, velocity=2, observeSeconds=0, horizon=3, layoutIndex=0, railDepthOffset=0),
    Variant(id="L3_B", level=L3, x0=1, velocity=3, observeSeconds=0, horizon=2, layoutIndex=1, railDepthOffset=0.5),
    Variant(id="L3_C", level=L3, x0=8, velocity=-2, observeSeconds=0, horizon=3, rulerReversed=True, layoutIndex=2, railDepthOffset=0),
    Variant(id="L3_D", level=L3, x0=3, velocity=1, observeSeconds=0, horizon=4, layoutIndex=0, railDepthOffset=-0.5),
    Variant(id="L3_E", level=L3, x0=10, velocity=-1.5, observeSeconds=0, horizon=4, layoutIndex=1, railDepthOffset=0),
    Variant(id="L3_F", level=L3, x0=0.5, velocity=2.5, observeSeconds=0, horizon=4, rulerReversed=True, layoutIndex=2, railDepthOffset=0.5),
]
DEFAULT_QUESTIONS = ["UM_Quiz_Q1_UniformMotion", "UM_Quiz_Q2_Displacement", "UM_Quiz_Q3_FuturePosition"]


def curated(level: int) -> list[Variant]:
    return [v.model_copy() for v in CURATED if v.level == level]


def difficulty(v: Variant) -> int:
    """0 = easiest. Fractions, long distances, negative velocity, a reversed ruler and long horizons add difficulty."""
    if v.level == L1:
        return (v.ballSpeed % 1 != 0) + (v.distance % 1 != 0) + (correct_time(v) % 1 != 0) + (v.distance >= 10)
    return (v.velocity < 0) + v.rulerReversed + (abs(v.velocity) % 1 != 0) + (v.horizon >= 4)


def now_utc() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def default_plan(student_id: str) -> UniformMotionPlan:
    """The game's own behaviour: the curated challenges, 3 successes per level, all hints."""
    levels = [LevelPlan(level=i, variants=curated(i)) for i in (L1, L2, L3)]
    return UniformMotionPlan(planId=f"{student_id}-default", studentId=student_id, createdUtc=now_utc(), levels=levels,
                             questionIds=list(DEFAULT_QUESTIONS), rationale="No sessions yet: the standard challenges.",
                             teacherNote="First session: the game uses its standard challenges so we can see where the student starts.")


def _r(x: float) -> float:
    return round(x, 2)


def time_options(distance: float, speed: float) -> list[float]:
    """The right time plus three misconception answers (d x v, v / d, t + 1, ...), each easy to tell apart."""
    t = distance / speed
    chosen = [_r(t)]
    for x in (distance * speed, speed / distance, t + 1, t * 2, t + 2, t - 1, t / 2):
        x = _r(x)
        if x > 0 and all(abs(x - c) > 2 * TIME_TOLERANCE + 0.01 for c in chosen):
            chosen.append(x)
        if len(chosen) == 4:
            break
    return chosen


def observe_seconds(level: int, horizon: float) -> float:
    """Level 2 shows a demonstration run shorter than T: 2 s as in the curated set, 1 s when T is 2 s."""
    return 0 if level != L2 else 2 if horizon >= 3 else 1


def _l1(i: int, c: L1Challenge, tag: str) -> Variant:
    return Variant(id=f"p{tag}_L1{'abcdef'[i]}", level=L1, distance=c.distance, ballSpeed=c.ballSpeed,
                   timeOptions=time_options(c.distance, c.ballSpeed), slotYawOffset=SLOT_YAWS[i % 6], layoutIndex=i % 3)


def _rail(level: int, i: int, c: RailChallenge, tag: str) -> Variant:
    return Variant(id=f"p{tag}_L{level + 1}{'abcdef'[i]}", level=level, x0=c.x0, velocity=c.velocity,
                   observeSeconds=observe_seconds(level, c.horizon), horizon=c.horizon, rulerReversed=c.rulerReversed,
                   layoutIndex=i % 3, railDepthOffset=DEPTHS[i % 3])


def build_plan(d: UniformMotionDecision, student_id: str, plan_number: int) -> UniformMotionPlan:
    tag = str(plan_number)
    levels = [
        LevelPlan(level=L1, variants=[_l1(i, c, tag) for i, c in enumerate(d.level1.challenges[:6])],
                  successesRequired=d.level1.successesRequired, maxHints=d.level1.maxHints),
        LevelPlan(level=L2, variants=[_rail(L2, i, c, tag) for i, c in enumerate(d.level2.challenges[:6])],
                  successesRequired=d.level2.successesRequired, maxHints=d.level2.maxHints),
        LevelPlan(level=L3, variants=[_rail(L3, i, c, tag) for i, c in enumerate(d.level3.challenges[:6])],
                  successesRequired=d.level3.successesRequired, maxHints=d.level3.maxHints),
    ]
    return UniformMotionPlan(planId=f"{student_id}-{datetime.now(timezone.utc):%Y%m%dT%H%M%S}", studentId=student_id,
                             createdUtc=now_utc(), levels=levels, startLevel=d.startLevel, generousTolerance=d.generousTolerance,
                             questionIds=list(d.questionIds), rationale=d.rationale.strip(), teacherNote=d.teacherNote.strip())