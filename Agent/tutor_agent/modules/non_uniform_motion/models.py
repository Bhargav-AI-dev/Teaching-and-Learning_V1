"""Non-Uniform Motion data shared with the Unity game (field names match NumPlan.cs in
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Runtime/Data, which Unity reads with JsonUtility), plus the
LLM's smaller decision.

The rides are physics setups checked by the game's editor simulation, so a plan never invents one: it orders each
level's validated setups and switches on scaffolds (a "what to watch" tip and a suggested gate distance and marker
time). The levels are not graded; the final check is built from the student's own readings."""

from __future__ import annotations

from pydantic import BaseModel, Field

from ...core.models import DecisionBase, Loose, PlanBase

L1, L2, L3 = 0, 1, 2
CONCEPTS = ("non_uniform_motion", "fastest_part", "uniform_part")
QUESTION_IDS = ("final_L1", "final_L2", "final_L3")        # NumFinalQuestionBuilder, one per level
QUESTION_CONCEPT = dict(zip(QUESTION_IDS, CONCEPTS))
SETUPS = {L1: ("L1-A", "L1-B", "L1-C"), L2: ("L2-A", "L2-B", "L2-C"), L3: ("L3-A", "L3-B", "L3-C")}  # NUM_Level*.asset
DISTANCE_CHOICES = (5, 10, 20)   # NumGapAnalysis.DistanceChoices: metres between gates (sub-level A)
TIME_CHOICES = (1, 2, 3)         # NumGapAnalysis.TimeChoices: seconds between markers (sub-level B)
DISTANCE, TIME = 0, 1            # NumMeasureMode, logged as "mode"
FEW_GAPS = 4                     # a ride with fewer gaps shows the pattern poorly (usually the largest spacing)

# A wrong final-check answer by its original option index (option 0 is always the right one).
MISCONCEPTION = {
    "final_L1": {1: "equal_spacing_means_uniform", 2: "thinks_at_rest"},
    "final_L3": {1: "steady_seen_as_speeding_up", 2: "steady_seen_as_slowing_down"},
}
WRONG_FASTEST = "slower_part_as_fastest"     # final_L2: any wrong part of the ride
MISCONCEPTION_TEXT = {
    "equal_spacing_means_uniform": "took equally spaced gates or markers to mean uniform motion",
    "thinks_at_rest": "said the cart was at rest",
    "steady_seen_as_speeding_up": "saw the steady run as speeding up",
    "steady_seen_as_slowing_down": "saw the steady run as slowing down",
    WRONG_FASTEST: "picked a slower part of the ride as the fastest",
}


# ---------------------------------------------------------------- plan (agent -> game)

class LevelPlan(Loose):
    """C# NumPlanLevel. variants: the level's setup ids in play order; tips 0 = none."""
    level: int
    variants: list[str] = []
    focusTip: bool = False
    distanceTip: float = 0
    timeTip: float = 0


class NumPlan(PlanBase):
    levels: list[LevelPlan]


# ---------------------------------------------------------------- the LLM's decision

class LevelDecision(BaseModel):
    setups: list[str] = Field(description="This level's setup ids in play order, 1-3 distinct ids (Level 1: L1-A, L1-B, "
                                          "L1-C; Level 2: L2-...; Level 3: L3-...). The first is ridden first.")
    focusTip: bool = Field(False, description="Show a 'what to watch' line during the level's rides (it names what the "
                                              "final check asks about this level).")
    distanceTip: int = Field(0, description="Gate distance marked as suggested in sub-level A: 0 (none), 5, 10 or 20 m.")
    timeTip: int = Field(0, description="Marker time marked as suggested in sub-level B: 0 (none), 1, 2 or 3 s.")


class NumDecision(DecisionBase):
    """The personalisation choices for one student's next Non-Uniform Motion session."""
    level1: LevelDecision
    level2: LevelDecision
    level3: LevelDecision