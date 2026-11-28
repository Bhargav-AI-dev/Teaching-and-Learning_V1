"""Turns a PlanDecision (what the LLM or the heuristic chose) into a full SessionPlan for the game: course ids,
titles, stories, landmarks and decoration are filled in here so every course looks different from the last."""

from __future__ import annotations

from datetime import datetime, timezone

from .models import (
    LANDMARKS, RETURNING, RISING, WAITING, Course, GeneratorRanges, Hints, LevelPlan, PlanDecision, RunRules,
    SessionPlan,
)
from .models import L1Course, L2Course, L3Course  # noqa: F401  (re-exported for callers)

# The built-in courses (Logic/VariantSpec.cs VariantCatalog.Defaults), used when a student has no history.
DEFAULT_COURSES = [
    Course(id="1A", kind=RISING, goal=40, title="REACH THE 40 m GATE", story="Reach the 40 m gate.", place="Blue island gate", landmark=0, theme=0, islands=0, lighting=0),
    Course(id="1B", kind=RISING, goal=30, title="REACH THE 30 m STATION", story="Reach the 30 m observation station.", place="Forest observation station", landmark=1, theme=1, islands=1, lighting=1),
    Course(id="1C", kind=RISING, goal=50, title="POWER THE 50 m TOWER", story="Deliver power to the 50 m tower.", place="Wind-energy tower", landmark=2, theme=2, islands=2, lighting=2),
    Course(id="1D", kind=RISING, goal=60, title="REACH THE 60 m PARCEL STATION", story="Reach the parcel station at 60 m.", place="Floating parcel station", landmark=3, theme=3, islands=0, lighting=3),
    Course(id="2A", kind=WAITING, waitPad=40, bridgeEnd=60, goal=60, bridgeOpen=8, bridgeClose=12, waitTime=2, title="CROSS THE TIMED BRIDGE", story="Cross the green glass bridge.", place="Green glass bridge", landmark=8, theme=0, islands=0, lighting=0),
    Course(id="2B", kind=WAITING, waitPad=30, bridgeEnd=50, goal=50, bridgeOpen=7, bridgeClose=11, waitTime=2, title="CROSS THE TIMED BRIDGE", story="Cross the cloud-energy bridge.", place="Cloud-energy bridge", landmark=8, theme=4, islands=1, lighting=1),
    Course(id="2C", kind=WAITING, waitPad=50, bridgeEnd=70, goal=70, bridgeOpen=10, bridgeClose=15, waitTime=3, title="CROSS THE TIMED BRIDGE", story="Cross the wind canyon bridge.", place="Wind canyon bridge", landmark=8, theme=2, islands=2, lighting=2),
    Course(id="2D", kind=WAITING, waitPad=20, bridgeEnd=40, goal=40, bridgeOpen=6, bridgeClose=10, waitTime=2, title="CROSS THE TIMED BRIDGE", story="Cross the waterfall bridge.", place="Waterfall bridge", landmark=8, theme=5, islands=1, lighting=3),
    Course(id="3A", kind=RETURNING, turnaround=60, goal=20, title="RETURN TO CHARGE", story="Return to the charging station.", place="Charging station", landmark=4, theme=0, islands=0, lighting=0),
    Course(id="3B", kind=RETURNING, turnaround=70, goal=30, title="COLLECT THE CRYSTAL", story="Bring the car back to the crystal collection platform.", place="Crystal collection platform", landmark=5, theme=4, islands=1, lighting=1),
    Course(id="3C", kind=RETURNING, turnaround=50, goal=10, title="BACK TO THE GARAGE", story="Reverse into the repair garage.", place="Repair garage", landmark=6, theme=2, islands=2, lighting=2),
    Course(id="3D", kind=RETURNING, turnaround=80, goal=40, title="EMERGENCY RECHARGE", story="Return to the emergency energy pad.", place="Emergency energy pad", landmark=7, theme=3, islands=0, lighting=3),
]
DEFAULT_QUESTIONS = ["rise-steeper", "flat-wait", "fall-return"]

_L1_LANDMARKS = [LANDMARKS[n] for n in ("BlueGate", "ForestStation", "WindTower", "ParcelStation")]
_L3_LANDMARKS = [LANDMARKS[n] for n in ("ChargingStation", "CrystalPlatform", "RepairGarage", "EmergencyPad")]


def now_utc() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def default_plan(student_id: str) -> SessionPlan:
    """The game's own behaviour: built-in courses, no extra rules, every hint on, the built-in questions."""
    levels = [LevelPlan(level=i, courses=[c.model_copy() for c in DEFAULT_COURSES if c.kind == i]) for i in range(3)]
    return SessionPlan(planId=f"{student_id}-default", studentId=student_id, createdUtc=now_utc(), levels=levels,
                       questionIds=list(DEFAULT_QUESTIONS), rationale="No sessions yet: the standard courses and questions.",
                       teacherNote="First session: the game uses its standard courses so we can see where the student starts.")


def _clip(text: str, n: int) -> str:
    text = " ".join((text or "").split())
    return text if len(text) <= n else text[: n - 1].rstrip() + "…"


def _round5(x: int) -> int:
    return int(5 * round(x / 5))


def _decorate(c: Course, i: int, seed: int) -> Course:
    # Consecutive courses differ in theme, islands and lighting, so each one clearly looks like a new route.
    c.theme = (seed + i) % 6
    c.islands = (seed + i) % 3
    c.lighting = (seed + i) % 4
    return c


def _l1(i: int, x: L1Course, tag: str, seed: int) -> Course:
    goal, start = _round5(x.goal), _round5(x.start)
    place = _clip(x.place, 30) or "Goal gate"
    story = f"Reach the {place.lower()} at {goal} m." if start == 0 else f"Start at {start} m and reach the {place.lower()} at {goal} m."
    return _decorate(Course(id=f"1{'abcdef'[i]}{tag}", kind=RISING, start=start, goal=goal, place=place, story=story,
                            title=_clip(f"REACH {goal} m", 40), landmark=_L1_LANDMARKS[i % 4]), i, seed)


def _l2(i: int, x: L2Course, tag: str, seed: int) -> Course:
    pad, end = _round5(x.waitPad), _round5(x.bridgeEnd)
    place = _clip(x.place, 30) or "Timed bridge"
    return _decorate(Course(id=f"2{'abcdef'[i]}{tag}", kind=WAITING, waitPad=pad, bridgeEnd=end, goal=end,
                            bridgeOpen=float(round(x.bridgeOpen)), bridgeClose=float(round(x.bridgeClose)), waitTime=float(round(x.waitTime)),
                            place=place, story=f"Cross the {place.lower()}.", title="CROSS THE TIMED BRIDGE",
                            landmark=LANDMARKS["BridgePlatform"]), i, seed)


def _l3(i: int, x: L3Course, tag: str, seed: int) -> Course:
    turn, goal = _round5(x.turnaround), _round5(x.goal)
    place = _clip(x.place, 30) or "Return pad"
    return _decorate(Course(id=f"3{'abcdef'[i]}{tag}", kind=RETURNING, turnaround=turn, goal=goal, place=place,
                            story=f"Return to the {place.lower()}.", title=_clip(f"RETURN TO {goal} m", 40),
                            landmark=_L3_LANDMARKS[i % 4]), i, seed)


def _ranges(level: int, courses: list[Course]) -> GeneratorRanges:
    """Generated courses (after the planned ones run out) stay near the planned distances."""
    main = [c.goal if level == RISING else c.bridgeEnd if level == WAITING else c.turnaround for c in courses]
    lo_floor = 10 if level == RISING else 30
    r = GeneratorRanges(enabled=True, minGoal=max(lo_floor, min(main) - 10), maxGoal=min(80, max(main) + 10))
    if level == WAITING:
        r.minWindow = max(3, min(int(c.bridgeClose - c.bridgeOpen) for c in courses))
        waits = [int(c.waitTime) for c in courses]
        r.minWait, r.maxWait = max(1, min(waits)), min(5, max(waits))
    return r


def build_plan(decision: PlanDecision, student_id: str, plan_number: int) -> SessionPlan:
    tag = str(plan_number)
    seed = plan_number
    levels = []
    for level, d, make in ((RISING, decision.level1, _l1), (WAITING, decision.level2, _l2), (RETURNING, decision.level3, _l3)):
        courses = [make(i, x, tag, seed) for i, x in enumerate(d.courses[:6])]
        levels.append(LevelPlan(
            level=level,
            courses=courses,
            rules=RunRules.model_validate(d.rules.model_dump()),
            hints=Hints.model_validate(d.hints.model_dump()),
            hintText=_clip(d.hintText, 160),
            hintAfterFailures=d.hintAfterFailures,
            ranges=_ranges(level, courses) if courses else GeneratorRanges(),
        ))
    return SessionPlan(
        planId=f"{student_id}-{datetime.now(timezone.utc):%Y%m%dT%H%M%S}",
        studentId=student_id,
        createdUtc=now_utc(),
        levels=levels,
        startLevel=decision.startLevel,
        afterFailure=decision.afterFailure,
        questionIds=list(decision.questionIds),
        rationale=decision.rationale.strip(),
        teacherNote=decision.teacherNote.strip(),
    )
