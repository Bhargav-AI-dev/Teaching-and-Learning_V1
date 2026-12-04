"""Speed-Time Graph data shared with the Unity game (field names match StgPlan.cs in
Assets/Game_Assets/Speed_Time_Graph_Assets/SpeedTimeGraphFree, which Unity reads with JsonUtility), plus the LLM's
smaller decision.

The student draws a speed-time graph for each of three vehicles (car, train, bike); RUN drives them and checks the
graphs. After a demo and free play come three graded questions, each with four variants (stories with different
numbers): Question 1 graph shape (match a speed story), Question 2 slope (match accelerations), Question 3 area
(design graphs that stop in a box, under a speed limit, in time; the bike also has a speed gate and a slow zone).
After 3 failed runs on a variant the game moves to a new variant. The final check asks three questions (slope,
area, crossing lines) in wording A or B; a wrong option names a misconception.

The variants are validated story data, so a plan changes their order, the runs allowed per variant, when hints
appear, one tip per question, the start level and the wording of each final-check question."""

from __future__ import annotations

from pydantic import BaseModel, Field

from ...core.models import DecisionBase, Loose, PlanBase

L1, L2, L3 = 0, 1, 2
LEVEL_CONCEPTS = {L1: "graph_shape", L2: "slope", L3: "area"}
QUIZ_CONCEPTS = ("slope", "area", "crossing")              # final-check slots, in the order asked
CONCEPTS = ("graph_shape", "slope", "area", "crossing")

VARIANTS = {L1: ("1A", "1B", "1C", "1D"), L2: ("2A", "2B", "2C", "2D"), L3: ("3A", "3B", "3C", "3D")}
RUNS_RANGE = (2, 5)          # failed runs on one variant before the game moves to a new one
DEFAULT_RUNS = 3             # course.maxRunsPerVariant
HINT_AFTER_RANGE = (0, 3)    # failed runs before the first hint (segment areas + red ring); the outline one later
DEFAULT_HINT_AFTER = 2

# One tip per question, worded by the game (StgPlanRules.TipText), added to the variant's intro card. Empty = none.
TIPS = {L1: ("height_is_speed", "end_at_zero"),
        L2: ("slope_formula", "brake_slope"),
        L3: ("area_shapes", "gate_and_zone", "speed_limit")}
TIP_TEXT = {
    "height_is_speed": "the height of the line is the speed: put each point at the speed the story gives",
    "end_at_zero": "every story ends at rest: finish each graph at 0 m/s",
    "slope_formula": "time to speed up = top speed / acceleration (24 / 6 = 4 s)",
    "brake_slope": "braking has its own slope: time to stop = speed / braking rate",
    "area_shapes": "split the area into rectangles and triangles: the total is the stopping distance",
    "gate_and_zone": "the bike must be fast at the gate and slow in the zone: brake before the zone",
    "speed_limit": "keep every point at or under the speed limit; make the flat part longer instead",
}

# Failure codes the game logs (the first failure of the first vehicle that failed).
REASONS = ("too_few_points", "shape_mismatch", "speedup_slope", "brake_slope", "ends_moving", "off_course",
           "stopped_short", "passed_stop", "speed_limit", "gate_not_reached", "gate_too_slow", "zone_not_reached",
           "zone_too_fast", "too_late")
GATE_ZONE = ("gate_not_reached", "gate_too_slow", "zone_not_reached", "zone_too_fast")
VEHICLES = ("CAR", "TRAIN", "BIKE")

# The final check (the game's finalCheck items; StudentData/speed_time_graph/question_bank.json). The right option is
# always 0 in the data (the game shuffles the display); each wrong option names a misconception.
TAGS = {
    "slope": ("correct", "reads-the-height", "multiplies", "inverts-the-ratio"),
    "area": ("correct", "whole-rectangle", "ignores-the-triangle", "reads-the-height"),
    "crossing": ("correct", "crossing-means-same-place", "crossing-means-overtaking", "crossing-means-rest"),
}
QUESTIONS = {f"{c}_{w}": c for w in ("a", "b") for c in QUIZ_CONCEPTS}      # id -> concept
QUESTION_LEVEL = {"slope": 2, "area": 3, "crossing": 1}                     # the question the game replays on a miss


# ---------------------------------------------------------------- plan (agent -> game)

class LevelPlan(Loose):
    """C# StgPlanLevel. variants: the order the question's variants are played (2-4 distinct); runs: failed runs
    allowed on a variant before a new one; hintAfter: failed runs before the first hint; tip: one of TIPS[level]."""
    level: int
    variants: list[str] = []
    runs: int = DEFAULT_RUNS
    hintAfter: int = DEFAULT_HINT_AFTER
    tip: str = ""


class StgPlan(PlanBase):
    levels: list[LevelPlan]


# ---------------------------------------------------------------- the LLM's decision

class LevelDecision(BaseModel):
    variants: list[str] = Field(description="Order to play this question's variants: 2-4 distinct ids (Question 1: 1A-1D, "
                                            "Question 2: 2A-2D, Question 3: 3A-3D). Variants not listed are not played.")
    runs: int = Field(DEFAULT_RUNS, description="Failed runs allowed on one variant before a new one: 2-5, standard 3.")
    hintAfter: int = Field(DEFAULT_HINT_AFTER, description="Failed runs before the first hint appears: 0 (from the start) to 3 "
                                                           "(only when asked), standard 2.")
    tip: str = Field("", description="Tip on the intro card, empty for none. Question 1: height_is_speed, end_at_zero. "
                                     "Question 2: slope_formula, brake_slope. Question 3: area_shapes, gate_and_zone, speed_limit.")


class StgDecision(DecisionBase):
    """The personalisation choices for one student's next Speed-Time Graph session. questionIds: the final check,
    one id per concept in the order slope, area, crossing, each in wording a or b (e.g. slope_b, area_a, crossing_b)."""
    level1: LevelDecision
    level2: LevelDecision
    level3: LevelDecision