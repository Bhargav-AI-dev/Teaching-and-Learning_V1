"""Acceleration & Retardation data shared with the Unity game (field names match ArPlan.cs in
Assets/Game_Assets/Acceleration_Retardation/AccelerationRetardationVR/Scripts/Data, which Unity reads with JsonUtility),
plus the LLM's smaller decision.

The missions are validated by the game's editor simulation (ArAccelerationRetardationValidator), so a plan never
invents one: it orders each level's validated missions, can switch on one tip per level, and orders the kinds of
rescue question. There is no final check: the rescue questions after a failed attempt are the quiz."""

from __future__ import annotations

from pydantic import BaseModel, Field

from ...core.models import DecisionBase, Loose, PlanBase

L1, L2, L3 = 0, 1, 2
CONCEPTS = ("uniform_acceleration", "constant_speed", "retardation")
LEVEL_CONCEPTS = {L1: "uniform_acceleration", L2: "constant_speed", L3: "retardation"}

# ArMission_Level*.asset, in catalog order (the game's standard order).
VARIANTS = {L1: ("1A", "1B", "1C", "1D", "1E", "1F"), L2: ("2A", "2B", "2C", "2D"), L3: ("3A", "3B", "3C", "3D")}
# Easiest first: round numbers and a short burn first; Level 2 by the division; Level 3 by the starting offset and wind.
EASY_ORDER = {L1: ("1D", "1A", "1B", "1C", "1E", "1F"), L2: ("2A", "2C", "2D", "2B"), L3: ("3A", "3B", "3D", "3C")}
MISSION_TEXT = {
    "1A": "200 m in 8 s (v = 50)", "1B": "300 m in 10 s (v = 60)", "1C": "400 m in 10 s (v = 80)",
    "1D": "100 m in 5 s (v = 40)", "1E": "450 m in 10 s (v = 90)", "1F": "350 m in 7 s (v = 100)",
    "2A": "240 -> 640 m in 10 s (40 m/s)", "2B": "240 -> 640 m in 8 s (50 m/s)", "2C": "240 -> 840 m in 10 s (60 m/s)",
    "2D": "240 -> 940 m in 10 s (70 m/s)",
    "3A": "40 -> 5 m/s in 7 s, centred pad", "3B": "35 -> 5 m/s in 6 s, pad 3 m off", "3C": "45 -> 5 m/s in 8 s, pad 5.5 m off",
    "3D": "30 -> 5 m/s in 5 s, crosswind",
}
MIN_VARIANTS = 2      # a failed attempt brings a new mission

# One tip per level, worded by the game (ArPlanLoader.TipText). Empty = none.
TIPS = {L1: ("half",), L2: ("climb",), L3: ("brake_early", "ease_off", "align")}
TIP_TEXT = {
    "half": "the speed starts at 0, so the average speed is only half of v: v = 2 x height / time",
    "climb": "the climb starts at the hover height: distance = target - hover",
    "brake_early": "pull the brake early and hold it so the speed falls steadily before the pad",
    "ease_off": "ease the brake near the pad so the rocket keeps moving down slowly",
    "align": "use the alignment stick (Left/Right) to stay over the pad centre",
}

# Rescue questions (ArRescueQuestionBank kinds); a plan orders them, the first failed attempt gets the first.
QUESTION_IDS = ("rescue_speed", "rescue_average", "rescue_distance")
QUESTION_CONCEPT = {"rescue_speed": "constant_speed", "rescue_average": "uniform_acceleration",
                    "rescue_distance": "constant_speed"}

# Failure reasons the game logs, per level.
REASONS = {
    L1: ("fell_short", "overshot"),
    L2: ("wrong_climb_speed",),
    L3: ("braked_too_late", "stopped_above_pad", "hard_impact", "off_pad", "tilt_exceeded", "timeout"),
}
LANDING_TIP_FOR = {"braked_too_late": "brake_early", "hard_impact": "brake_early", "stopped_above_pad": "ease_off",
                   "timeout": "ease_off", "off_pad": "align", "tilt_exceeded": "align"}

# Picks that show a misconception (the agent works them out from the logged numbers).
MISCONCEPTION_TEXT = {
    "used_final_as_average": "Level 1: set v = height / time, as if the speed were v the whole burn (forgot the average is v / 2)",
    "used_total_height": "Level 2: divided the target altitude by the time instead of the climb distance (target - hover)",
}


# ---------------------------------------------------------------- plan (agent -> game)

class LevelPlan(Loose):
    """C# ArPlanLevel. variants: the level's mission ids in play order; tip: one of TIPS[level], empty for none."""
    level: int
    variants: list[str] = []
    tip: str = ""


class ArPlan(PlanBase):
    levels: list[LevelPlan]


# ---------------------------------------------------------------- the LLM's decision

class LevelDecision(BaseModel):
    missions: list[str] = Field(description="This level's mission ids in play order, 2 or more distinct ids of that level "
                                            "(Level 1: 1A-1F, Level 2: 2A-2D, Level 3: 3A-3D). A failed attempt brings the next.")
    tip: str = Field("", description="Tip shown on the mission card, empty for none. Level 1: half. Level 2: climb. "
                                     "Level 3: brake_early, ease_off or align.")


class ArDecision(DecisionBase):
    """The personalisation choices for one student's next Acceleration & Retardation session. questionIds orders the
    three rescue-question kinds (rescue_speed, rescue_average, rescue_distance): the first failed attempt gets the first."""
    level1: LevelDecision
    level2: LevelDecision
    level3: LevelDecision
