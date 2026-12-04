"""Speed (Parcel Sort) data shared with the Unity game (field names match SpeedPlan.cs in
Assets/Game_Assets/Speed/Scripts/Runtime, which Unity reads with JsonUtility), plus the LLM's smaller decision.

The student picks one belt speed per run (Level 1 buttons 4-20 = 0.4-2.0 m/s, Level 2 3-15 = 0.3-1.5 m/s, Level 3
2-10 = 0.2-1.0 m/s) and grabs boxes off the belt into the bins until the goal. A box that runs off the belt end or is
dropped on the floor costs a life. There is no time limit, so a plan changes only the goal, the lives and one tip per
level, the start level and the three final questions (the game's built-in word problems)."""

from __future__ import annotations

from pydantic import BaseModel, Field

from ...core.models import DecisionBase, Loose, PlanBase

L1, L2, L3 = 0, 1, 2
LEVEL_CONCEPTS = {L1: "belt_speed", L2: "two_belts", L3: "mixed_sorting"}
QUIZ_CONCEPTS = ("speed_formula", "speed_decimals")
CONCEPTS = tuple(LEVEL_CONCEPTS.values()) + QUIZ_CONCEPTS

GOAL_RANGE = {L1: (3, 8), L2: (4, 12), L3: (6, 16)}
DEFAULT_GOAL = {L1: 5, L2: 8, L3: 12}       # LevelRules.Goals
EASY_GOAL = {L1: 3, L2: 5, L3: 8}
HARD_GOAL = {L1: 7, L2: 10, L3: 15}
LIVES_RANGE = (3, 7)
DEFAULT_LIVES = 5

# Belt speeds offered per level, m/s (LevelRules: button number / 10).
SPEEDS = {L1: (0.4, 0.8, 1.2, 1.6, 2.0), L2: (0.3, 0.6, 0.9, 1.2, 1.5), L3: (0.2, 0.4, 0.6, 0.8, 1.0)}
BONUS_SPEED = 0.8                           # ScoreRules.SpeedBonusMinSpeed: +5 a box at this speed or faster

# One tip per level, worded by the game (SpeedPlanLoader.TipText). Empty = none. Level 1 has one bin for every
# colour, so no colour tip there.
TIPS = {L1: ("slow_down", "speed_up"), L2: ("slow_down", "speed_up", "colours"), L3: ("slow_down", "speed_up", "colours")}
TIP_TEXT = {
    "slow_down": "a slower belt gives more time to catch each box (time = distance / speed)",
    "speed_up": "try 0.8 m/s or faster: +5 points a box",
    "colours": "check the colour before you drop: a wrong bin does not count",
}

REASONS = ("out_of_lives", "restarted")     # restarted: the student left the run before it ended

# The final questions: the game's word problems (QuestionBank.Words), each answered with one of the five speeds.
OPTIONS = ("0.2 m/s", "0.4 m/s", "0.6 m/s", "0.8 m/s", "1.0 m/s")
QUESTIONS = {   # id: (distance m, time s, concept, difficulty)
    "w1": (2, 5, "speed_formula", 1),
    "w2": (4, 4, "speed_formula", 1),
    "w3": (3, 5, "speed_formula", 2),
    "w4": (1.6, 2, "speed_decimals", 2),
    "w5": (2, 10, "speed_formula", 1),
    "w6": (1.2, 3, "speed_decimals", 3),
    "w7": (2, 2.5, "speed_decimals", 3),
}


# ---------------------------------------------------------------- plan (agent -> game)

class LevelPlan(Loose):
    """C# SpeedPlanLevel. goal: boxes to collect; lives: boxes that may be lost; tip: one of TIPS[level] or empty."""
    level: int
    goal: int
    lives: int = DEFAULT_LIVES
    tip: str = ""


class SpeedPlan(PlanBase):
    levels: list[LevelPlan]


# ---------------------------------------------------------------- the LLM's decision

class LevelDecision(BaseModel):
    goal: int = Field(description="Boxes to collect. Level 1: 3-8 (standard 5), Level 2: 4-12 (8), Level 3: 6-16 (12).")
    lives: int = Field(description="Boxes the student may lose (run off the belt or dropped) before the run is lost: 3-7, standard 5.")
    tip: str = Field("", description="Tip on the level card, empty for none: slow_down, speed_up, or (Levels 2 and 3) colours.")


class SpeedDecision(DecisionBase):
    """The personalisation choices for one student's next Speed (Parcel Sort) session. questionIds: 3 of the
    word problems w1-w7, asked in this order after Level 3."""
    level1: LevelDecision
    level2: LevelDecision
    level3: LevelDecision