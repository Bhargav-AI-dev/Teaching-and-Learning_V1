"""Velocity data shared with the Unity game (field names match the C# classes in
Assets/Game_Assets/Velocity/TrainVelocityVR/Scripts/Runtime/Core/VelocityPlan.cs, which Unity reads with JsonUtility),
plus the LLM's smaller decision."""

from __future__ import annotations

from pydantic import BaseModel, Field

from ...core.models import DecisionBase, Loose, PlanBase

L1, L2, L3 = 0, 1, 2
CONCEPTS = ("same_direction", "different_direction", "opposite_direction")
LEVEL_CONCEPT = {L1: "same_direction", L2: "different_direction", L3: "opposite_direction"}


# ---------------------------------------------------------------- plan (agent -> game)

class Variant(Loose):
    """One challenge (C# VelocityPlanVariant; the game copies its curated `base` variant, for the scenery, and
    overwrites these values). Distances are metres along the level's rails, speeds m/s (0 = the student sets it).
      Level 1 race:     railIndexA (0 far / 1 near; B takes the other), checkpointCentre = the finish line
      Level 2 crossing: startDistanceA (east rail) and startDistanceB (north rail)
      Level 3 head-on:  startDistanceA, startDistanceB on one rail, dangerCentre +- dangerHalfWidth"""
    id: str
    level: int
    base: str = ""
    label: str = ""
    difficulty: int = 1
    railIndexA: int = 0
    railIndexB: int = 1
    startDistanceA: float = 0
    startDistanceB: float = 0
    initialSpeedA: float = 0
    initialSpeedB: float = 0
    timeLimitSeconds: float = 90
    checkpointCentre: float = 50
    dangerCentre: float = 100
    dangerHalfWidth: float = 10
    sceneryLayout: int = 0


class LevelPlan(Loose):
    level: int
    variants: list[Variant] = []
    successesRequired: int = 1


class VelocityPlan(PlanBase):
    levels: list[LevelPlan]


# ---------------------------------------------------------------- the LLM's decision

class RaceChallenge(BaseModel):
    """Level 1: both trains start side by side on the start line and race east to the finish line."""
    finish: int = Field(description="Finish line in m along the track, 150-285, a multiple of 5 (start line at -50: the race is finish + 50 m).")
    speedA: int = Field(0, description="Preset speed of Train A in m/s: 0 (the student sets it) or 5-60 in steps of 5.")
    speedB: int = Field(0, description="Preset speed of Train B, as speedA. If both are preset they must differ.")
    trainBOnFarTrack: bool = Field(False, description="True: Train B races on the far track, Train A on the near one.")


class CrossingChallenge(BaseModel):
    """Level 2: Train A runs east, Train B north, toward one crossing (A meets it at 52-60 m, B at 56-64 m)."""
    startA: int = Field(description="Train A start in m on the east track, 13-40 (smaller = further from the crossing).")
    startB: int = Field(description="Train B start in m on the north track, 13-44.")
    speedA: int = Field(0, description="Preset speed in m/s: 0 (the student sets it) or an even number 2-20.")
    speedB: int = Field(0, description="Preset speed of Train B, as speedA.")


class HeadOnChallenge(BaseModel):
    """Level 3: Train A starts at startA going east, Train B at startB going west, on one track (0-200 m). The red
    danger zone is dangerCentre +- dangerHalfWidth; the student must stop both trains before it."""
    startA: int = Field(description="Train A start in m, 13 or more.")
    startB: int = Field(description="Train B start in m, 187 or less.")
    dangerCentre: int = Field(description="Centre of the danger zone in m.")
    dangerHalfWidth: int = Field(10, description="Half-width of the danger zone in m, 6-12.")
    speedA: int = Field(0, description="Preset speed in m/s: 0 (the student sets it) or an even number 2-20.")
    speedB: int = Field(0, description="Preset speed of Train B, as speedA.")


class _LevelDecision(BaseModel):
    successesRequired: int = Field(1, description="Successful runs needed to finish the level, 1-3 (standard 1).")


class RaceDecision(_LevelDecision):
    challenges: list[RaceChallenge] = Field(description="2-6 challenges in play order: the first is played first.")


class CrossingDecision(_LevelDecision):
    challenges: list[CrossingChallenge] = Field(description="2-6 challenges in play order.")


class HeadOnDecision(_LevelDecision):
    challenges: list[HeadOnChallenge] = Field(description="2-6 challenges in play order.")


class VelocityDecision(DecisionBase):
    """The personalisation choices for one student's next Velocity session."""
    level1: RaceDecision
    level2: CrossingDecision
    level3: HeadOnDecision