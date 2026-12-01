"""Uniform Motion data shared with the Unity game (field names match the C# classes in
Assets/Game_Assets/Uniform_Motion/UniformMotionVR/Scripts/Runtime/Core/UniformMotionPlan.cs and
Data/UniformMotionChallengeVariant.cs, which Unity reads with JsonUtility), plus the LLM's smaller decision."""

from __future__ import annotations

from pydantic import BaseModel, Field

from ...core.models import DecisionBase, Loose, PlanBase

L1, L2, L3 = 0, 1, 2   # UniformMotionLevelId
CONCEPTS = ("travel_time", "constant_velocity", "future_position")
LEVEL_CONCEPT = {L1: "travel_time", L2: "constant_velocity", L3: "future_position"}


# ---------------------------------------------------------------- plan (agent -> game)

class Variant(Loose):
    """One challenge (C# UniformMotionChallengeVariant). Level 1 uses distance, ballSpeed and timeOptions; Levels 2
    and 3 use x0, velocity, observeSeconds (Level 2 only), horizon and rulerReversed."""
    id: str
    level: int
    distance: float = 6
    ballSpeed: float = 3
    timeOptions: list[float] = [2, 18, 0.5, 3]
    x0: float = 4
    velocity: float = 2
    observeSeconds: float = 2
    horizon: float = 3
    rulerReversed: bool = False
    layoutIndex: int = 0
    railDepthOffset: float = 0
    slotYawOffset: float = 0


class LevelPlan(Loose):
    level: int
    variants: list[Variant] = []
    successesRequired: int = 3
    maxHints: int = 3


class UniformMotionPlan(PlanBase):
    levels: list[LevelPlan]
    generousTolerance: bool = False


# ---------------------------------------------------------------- the LLM's decision

class L1Challenge(BaseModel):
    """Level 1: a stationary target at `distance` metres; the ball moves at `ballSpeed`; the student predicts t = d / v."""
    distance: float = Field(description="Target distance in m, a multiple of 0.5, up to 13.")
    ballSpeed: float = Field(description="Ball speed in m/s, a multiple of 0.5, 0.5-8. distance / ballSpeed must be 0.5-8 s and a multiple of 0.25.")


class RailChallenge(BaseModel):
    """Levels 2 and 3: a target on a 0-12 m ruler starts at x0 and moves at `velocity`; the student marks where it is
    after `horizon` seconds (x = x0 + velocity * horizon)."""
    x0: float = Field(description="Start position on the ruler in m, a multiple of 0.5, 0-12.")
    velocity: float = Field(description="Signed velocity in m/s, a multiple of 0.5, not 0 (negative = towards smaller numbers).")
    horizon: int = Field(description="Time T in whole seconds, 2-5. The future position must stay on the 0-12 m ruler.")
    rulerReversed: bool = Field(False, description="True: the ruler counts right to left (harder to read).")


class _LevelDecision(BaseModel):
    successesRequired: int = Field(3, description="Successful trials needed to finish the level, 2-4 (standard 3).")
    maxHints: int = Field(3, description="How many of the 3 graded hints the student may open per challenge, 0-3.")


class Level1Decision(_LevelDecision):
    challenges: list[L1Challenge] = Field(description="3-6 challenges in play order: the first is played first.")


class RailDecision(_LevelDecision):
    challenges: list[RailChallenge] = Field(description="3-6 challenges in play order: the first is played first.")


class UniformMotionDecision(DecisionBase):
    """The personalisation choices for one student's next Uniform Motion session."""
    level1: Level1Decision
    level2: RailDecision
    level3: RailDecision
    generousTolerance: bool = Field(False, description="Start with the generous (doubled) tolerance on; the student can still toggle it.")