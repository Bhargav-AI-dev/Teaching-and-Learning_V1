"""Distance Time Graph data shared with the Unity game (field names match the C# classes in
Assets/Game_Assets/DistanceTimeGraph/Scripts/Logic/SessionPlan.cs and SessionLog.cs, which Unity reads with JsonUtility),
plus the smaller `PlanDecision` the LLM fills in. The fields every module has live in tutor_agent/core/models.py."""

from __future__ import annotations

from typing import Literal

from pydantic import BaseModel, Field

from ...core.models import AttemptLog, DecisionBase, Loose, PlanBase, SessionLog

# ---------------------------------------------------------------- game enums (Logic/VariantSpec.cs)

RISING, WAITING, RETURNING = 0, 1, 2
LANDMARKS = {
    "BlueGate": 0, "ForestStation": 1, "WindTower": 2, "ParcelStation": 3, "ChargingStation": 4,
    "CrystalPlatform": 5, "RepairGarage": 6, "EmergencyPad": 7, "BridgePlatform": 8,
}
CONCEPTS = ("rising", "flat", "falling", "speed", "reading")
LEVEL_CONCEPT = {0: "rising", 1: "flat", 2: "falling"}


# ---------------------------------------------------------------- plan (agent -> game)

class Course(Loose):
    """One course of a level (C# VariantSpec)."""
    id: str
    kind: int
    title: str = ""
    story: str = ""
    place: str = ""
    landmark: int = 0
    start: int = 0
    goal: int = 40
    waitPad: int = 40
    bridgeEnd: int = 60
    bridgeOpen: float = 8
    bridgeClose: float = 12
    waitTime: float = 2
    turnaround: int = 60
    theme: int = 0
    islands: int = 0
    lighting: int = 0
    generated: bool = False


class RunRules(Loose):
    maxSpeed: float = Field(0, description="Speed limit in m/s (steepest allowed segment, up or down). 0 = off, else 2-40.")
    finishBy: float = Field(0, description="The graph must end by this many seconds. 0 = off, else 5-20 whole seconds.")
    maxPoints: int = Field(0, description="The most graph points allowed, including the fixed start point (a restriction, not a minimum). 0 = off, else 2-10. A Level 2 graph needs 4 points and Level 3 needs 3, so a lower limit makes the level impossible.")


class Hints(Loose):
    previewCar: bool = Field(True, description="Transparent car showing where the selected point puts the car.")
    segmentColours: bool = Field(True, description="Rising cyan / flat yellow / falling orange segment colours and legend.")
    bridgeBand: bool = Field(True, description="Level 2: bridge-open window drawn on the graph.")
    returnCallout: bool = Field(True, description="Level 3: 'LOWER POINT = RETURN' callout while dragging down.")
    prediction: bool = Field(True, description="Predicted arrival and SAFE / NOT SAFE bridge preview while editing.")
    autoReplay: bool = Field(True, description="Automatically replay a failed run with the cause highlighted.")


class GeneratorRanges(Loose):
    enabled: bool = False
    minGoal: int = 20
    maxGoal: int = 80
    minWindow: int = 4
    minWait: int = 2
    maxWait: int = 3


class LevelPlan(Loose):
    level: int
    courses: list[Course] = []
    rules: RunRules = RunRules()
    hints: Hints = Hints()
    hintText: str = ""
    hintAfterFailures: int = 1
    ranges: GeneratorRanges = GeneratorRanges()


class SessionPlan(PlanBase):
    levels: list[LevelPlan]
    afterFailure: Literal["easier", "equal", "harder"] = "easier"
    minDifferences: int = 3


# ---------------------------------------------------------------- session log (game -> agent)

class GraphPoint(Loose):
    t: int
    d: int


class DtgAttempt(AttemptLog):
    course: Course | None = None
    rules: RunRules | None = None
    points: list[GraphPoint] = []


class DtgSession(SessionLog):
    attempts: list[DtgAttempt] = []


# ---------------------------------------------------------------- the LLM's decision (smaller than a plan)

class L1Course(BaseModel):
    """Level 1 (rising line): drive from `start` to `goal`."""
    goal: int = Field(description="Target distance in m, multiple of 5, 10-80.")
    start: int = Field(0, description="Starting distance in m, multiple of 5, 0 to goal-10. Usually 0.")
    place: str = Field(description="Short destination name shown to the student, e.g. 'Signal gate' (max 30 chars).")


class L2Course(BaseModel):
    """Level 2 (flat line): drive to the sync pad, wait, cross the timed bridge."""
    waitPad: int = Field(description="Sync pad distance in m, multiple of 5, 10-70.")
    bridgeEnd: int = Field(description="Far end of the bridge in m, multiple of 5, 10-20 m beyond waitPad, at most 80.")
    bridgeOpen: int = Field(description="Second the bridge opens, 4-15, at least waitTime+1.")
    bridgeClose: int = Field(description="Second the bridge closes, at least bridgeOpen+3, at most 18.")
    waitTime: int = Field(description="Seconds the car must wait on the pad, 1-5.")
    place: str = Field(description="Short bridge name, e.g. 'Crystal bridge' (max 30 chars).")


class L3Course(BaseModel):
    """Level 3 (falling line): out to the turnaround beacon, then back to the return target."""
    turnaround: int = Field(description="Turnaround beacon in m, multiple of 5, 30-80.")
    goal: int = Field(description="Return target in m, multiple of 5, 0 to turnaround-10.")
    place: str = Field(description="Short name of the return target, e.g. 'Charging station' (max 30 chars).")


class _LevelDecision(BaseModel):
    rules: RunRules = Field(description="Extra restrictions. Every course must still be winnable under them.")
    hints: Hints
    hintText: str = Field("", description="One short hint sentence (max 120 chars) aimed at the student's typical mistake, or empty.")
    hintAfterFailures: int = Field(1, description="Show hintText after this many failures on the level in a session (0 = from the start).")


class Level1Decision(_LevelDecision):
    courses: list[L1Course] = Field(description="2-4 courses: the first is played first, the others after failures.")


class Level2Decision(_LevelDecision):
    courses: list[L2Course] = Field(description="2-4 courses: the first is played first, the others after failures.")


class Level3Decision(_LevelDecision):
    courses: list[L3Course] = Field(description="2-4 courses: the first is played first, the others after failures.")


class PlanDecision(DecisionBase):
    """The personalisation choices for one student's next Distance Time Graph session."""
    level1: Level1Decision
    level2: Level2Decision
    level3: Level3Decision
    afterFailure: Literal["easier", "equal", "harder"] = Field(description="Which alternate course to prefer after a failure.")