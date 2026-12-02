"""Turns a decision into a full plan: ids, the curated base (scenery), rails and time limits are filled in here. Also
the game's curated challenges (Data/Variants/*.asset), used for the default plan and the rule-based planner."""

from __future__ import annotations

from datetime import datetime, timezone

from .models import (L1, L2, L3, CrossingChallenge, HeadOnChallenge, LevelPlan, RaceChallenge, Variant, VelocityDecision,
                     VelocityPlan)
from .rules import BASES, CROSSING_A, CROSSING_B, CROSSING_HALF, RACE_START, TRAIN_HALF, gaps


def _v(id, level, **kw) -> Variant:
    return Variant(id=id, base=id, level=level, **kw)


# The variants each level definition lists (Data/LevelDefinitions), in its order. Data/Variants also holds
# L1_C_Close and L1_D_Fast, which no level uses.
CURATED = [
    _v("L1_A_Showcase", L1, label="Finish 330 m", difficulty=2, railIndexA=0, railIndexB=1, startDistanceA=-50, startDistanceB=-50,
       timeLimitSeconds=120, checkpointCentre=280, sceneryLayout=0),
    _v("L1_B_Swapped", L1, label="Finish 290 m", difficulty=1, railIndexA=1, railIndexB=0, startDistanceA=-50, startDistanceB=-50,
       timeLimitSeconds=120, checkpointCentre=240, sceneryLayout=1),
    _v("L1_C_Short", L1, label="Finish 250 m", difficulty=2, railIndexA=0, railIndexB=1, startDistanceA=-50, startDistanceB=-50,
       timeLimitSeconds=120, checkpointCentre=200, sceneryLayout=2),
    _v("L1_D_Long", L1, label="Finish 310 m", difficulty=1, railIndexA=1, railIndexB=0, startDistanceA=-50, startDistanceB=-50,
       timeLimitSeconds=120, checkpointCentre=260, sceneryLayout=0),
    _v("L2_A_EqualDistance", L2, label="Equal distance", difficulty=2, startDistanceA=13, startDistanceB=17, sceneryLayout=0),
    _v("L2_B_BCloser", L2, label="Train B closer", difficulty=1, startDistanceA=13, startDistanceB=29, sceneryLayout=1),
    _v("L2_C_ACloser", L2, label="Train A closer", difficulty=2, startDistanceA=25, startDistanceB=13, sceneryLayout=2),
    _v("L3_A_Showcase", L3, label="Equal gaps", difficulty=2, railIndexB=0, startDistanceA=30, startDistanceB=170,
       dangerCentre=100, dangerHalfWidth=10, sceneryLayout=0),
    _v("L3_B_LongGap", L3, label="Long gaps", difficulty=1, railIndexB=0, startDistanceA=20, startDistanceB=180,
       dangerCentre=100, dangerHalfWidth=8, sceneryLayout=1),
    _v("L3_C_ShiftedZone", L3, label="Shifted zone", difficulty=2, railIndexB=0, startDistanceA=35, startDistanceB=168,
       dangerCentre=105, dangerHalfWidth=10, sceneryLayout=2),
]
DEFAULT_QUESTIONS = ["Q1_SameDirection", "Q2_PerpendicularDirections", "Q3_OppositeDirections"]


def curated(level: int) -> list[Variant]:
    return [v.model_copy() for v in CURATED if v.level == level]


def race_difficulty(c: RaceChallenge) -> int:
    """Close preset speeds and a short race make the faster train harder to see."""
    close = c.speedA > 0 and c.speedB > 0 and abs(c.speedA - c.speedB) <= 5
    return min(3, 1 + close + (c.finish <= 220))


def crossing_difficulty(c: CrossingChallenge) -> int:
    """Equal distances to the crossing need clearly different speeds (or timing); one train closer is easier."""
    to_a = CROSSING_A - CROSSING_HALF - (c.startA + TRAIN_HALF)
    to_b = CROSSING_B - CROSSING_HALF - (c.startB + TRAIN_HALF)
    return min(3, 1 + (abs(to_a - to_b) <= 6) + (min(to_a, to_b) <= 12))


def headon_difficulty(v: Variant) -> int:
    """Short gaps and a wide danger zone leave less room to brake."""
    return min(3, 1 + (min(gaps(v)) < 45) + (v.dangerHalfWidth >= 11))


def to_race(v: Variant) -> RaceChallenge:
    return RaceChallenge(finish=int(v.checkpointCentre), speedA=int(v.initialSpeedA), speedB=int(v.initialSpeedB),
                         trainBOnFarTrack=v.railIndexB == 0)


def to_crossing(v: Variant) -> CrossingChallenge:
    return CrossingChallenge(startA=int(v.startDistanceA), startB=int(v.startDistanceB), speedA=int(v.initialSpeedA), speedB=int(v.initialSpeedB))


def to_headon(v: Variant) -> HeadOnChallenge:
    return HeadOnChallenge(startA=int(v.startDistanceA), startB=int(v.startDistanceB), dangerCentre=int(v.dangerCentre),
                           dangerHalfWidth=int(v.dangerHalfWidth), speedA=int(v.initialSpeedA), speedB=int(v.initialSpeedB))


def now_utc() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def default_plan(student_id: str) -> VelocityPlan:
    """The game's own behaviour: the curated challenges, one success per level."""
    levels = [LevelPlan(level=i, variants=curated(i)) for i in (L1, L2, L3)]
    return VelocityPlan(planId=f"{student_id}-default", studentId=student_id, createdUtc=now_utc(), levels=levels,
                        questionIds=list(DEFAULT_QUESTIONS), rationale="No sessions yet: the standard challenges.",
                        teacherNote="First session: the game uses its standard challenges so we can see where the student starts.")


def _base(level: int, i: int) -> str:
    return BASES[level][i % len(BASES[level])]


def _race(i: int, c: RaceChallenge, tag: str) -> Variant:
    a_far = not c.trainBOnFarTrack
    preset = c.speedA > 0 and c.speedB > 0
    label = f"A {c.speedA} / B {c.speedB}" if preset else f"Finish {c.finish - RACE_START:g} m"
    return Variant(id=f"p{tag}_L1{'abcdef'[i]}", level=L1, base=_base(L1, i), label=label, difficulty=race_difficulty(c),
                   railIndexA=0 if a_far else 1, railIndexB=1 if a_far else 0, startDistanceA=RACE_START, startDistanceB=RACE_START,
                   initialSpeedA=c.speedA, initialSpeedB=c.speedB, timeLimitSeconds=60 if preset else 120,
                   checkpointCentre=c.finish, sceneryLayout=i % 3)


def _crossing(i: int, c: CrossingChallenge, tag: str) -> Variant:
    return Variant(id=f"p{tag}_L2{'abcdef'[i]}", level=L2, base=_base(L2, i), label=f"A at {c.startA} m / B at {c.startB} m",
                   difficulty=crossing_difficulty(c), railIndexA=0, railIndexB=1, startDistanceA=c.startA, startDistanceB=c.startB,
                   initialSpeedA=c.speedA, initialSpeedB=c.speedB, timeLimitSeconds=90, sceneryLayout=i % 3)


def _headon(i: int, c: HeadOnChallenge, tag: str) -> Variant:
    v = Variant(id=f"p{tag}_L3{'abcdef'[i]}", level=L3, base=_base(L3, i), railIndexA=0, railIndexB=0,
                startDistanceA=c.startA, startDistanceB=c.startB, initialSpeedA=c.speedA, initialSpeedB=c.speedB,
                timeLimitSeconds=90, dangerCentre=c.dangerCentre, dangerHalfWidth=c.dangerHalfWidth, sceneryLayout=i % 3)
    ga, gb = gaps(v)
    v.label = f"Gaps {ga:.0f} m / {gb:.0f} m"
    v.difficulty = headon_difficulty(v)
    return v


def build_plan(d: VelocityDecision, student_id: str, plan_number: int) -> VelocityPlan:
    tag = str(plan_number)
    levels = [
        LevelPlan(level=L1, variants=[_race(i, c, tag) for i, c in enumerate(d.level1.challenges[:6])],
                  successesRequired=d.level1.successesRequired),
        LevelPlan(level=L2, variants=[_crossing(i, c, tag) for i, c in enumerate(d.level2.challenges[:6])],
                  successesRequired=d.level2.successesRequired),
        LevelPlan(level=L3, variants=[_headon(i, c, tag) for i, c in enumerate(d.level3.challenges[:6])],
                  successesRequired=d.level3.successesRequired),
    ]
    return VelocityPlan(planId=f"{student_id}-{datetime.now(timezone.utc):%Y%m%dT%H%M%S}", studentId=student_id,
                        createdUtc=now_utc(), levels=levels, startLevel=d.startLevel, questionIds=list(d.questionIds),
                        rationale=d.rationale.strip(), teacherNote=d.teacherNote.strip())