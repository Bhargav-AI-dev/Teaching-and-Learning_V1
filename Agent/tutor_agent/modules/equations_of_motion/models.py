"""Equations of Motion data shared with the Unity game (field names match the C# classes in
Assets/Game_Assets/Equations_of_Motion/EquationsOfMotionVR/Runtime/Data/EomPlan.cs, which Unity reads with JsonUtility),
plus the LLM's smaller decision."""

from __future__ import annotations

from pydantic import BaseModel, Field

from ...core.models import DecisionBase, Loose, PlanBase

L1, L2, L3 = 0, 1, 2
CONCEPTS = ("build_equations", "apply_equations", "choose_equation")
# Only Level 1 is scored by "passed on the first run". Levels 2 and 3 are several cards / rounds in one run of the
# level, so their concepts are scored by the share of correct answers (EquationsOfMotion.play_scores).
LEVEL_CONCEPT = {L1: "build_equations"}
ANSWER_CONCEPT = {L2: "apply_equations", L3: "choose_equation"}

# Problem families (C# EomProblemFamily names). The escape room (Level 2) has one card per escape family; the
# shooting gallery (Level 3) one round per gallery family.
FV, ZA, UP = "FinalVelocity", "ZeroAccelerationDisplacement", "UpwardMotion"
GV, GD, GN = "GalleryVelocity", "GalleryDisplacement", "GalleryNoTimeVelocity"
ESCAPE_FAMILIES = (FV, ZA, UP)
GALLERY_FAMILIES = (GV, GD, GN)
SHORT = {FV: "FV", ZA: "ZA", UP: "UP", GV: "GV", GD: "GD", GN: "GN"}

# Final-check questions are per equation (C# EomEquationId): one of each is asked.
QUESTION_EQUATION = {"Q-V": "VelocityTime", "Q-D": "DisplacementTime", "Q-N": "VelocityDisplacement"}


# ---------------------------------------------------------------- plan (agent -> game)

class Problem(Loose):
    """One problem (C# EomPlanProblem). The game writes the wording from the numbers (SI units, signed, positive
    forward / upward). Which numbers are given depends on the family:
      FinalVelocity, GalleryVelocity, GalleryDisplacement:  u, a, t
      ZeroAccelerationDisplacement:                       u, t (a is 0)
      UpwardMotion:                                       u, t (a is -10, a ball thrown up)
      GalleryNoTimeVelocity:                              u, a, s
    who names the moving object in the escape-room wording (FinalVelocity and ZeroAccelerationDisplacement)."""
    id: str
    family: str
    who: str = ""
    u: float = 0
    a: float = 0
    t: float = 0
    s: float = 0
    difficulty: int = 1


class EomPlan(PlanBase):
    showSymbolCard: bool = False          # Level 1: the symbol card is open from the first board
    escape: list[Problem] = []            # Level 2, grouped by family; within a family in play order
    gallery: list[Problem] = []           # Level 3, likewise


# ---------------------------------------------------------------- the LLM's decision

class UAT(BaseModel):
    u: float = Field(description="Initial velocity u in m/s, 0-30, a multiple of 0.5.")
    a: float = Field(description="Acceleration a in m/s^2, 0.5-10, a multiple of 0.5.")
    t: float = Field(description="Time t in s, 0.5-12, a multiple of 0.5.")


class Moving(UAT):
    who: str = Field("A car", description="The moving object: A car, A cyclist, A cart, A scooter, A runner or A skateboarder.")


class Cruising(BaseModel):
    who: str = Field("A train", description="The moving object: A train, A bus, A boat, A truck or A tram.")
    u: float = Field(description="Constant velocity u in m/s, 0.5-30, a multiple of 0.5.")
    t: float = Field(description="Time t in s, 0.5-12, a multiple of 0.5.")


class Upward(BaseModel):
    u: float = Field(description="Launch velocity u in m/s upward, 5-40, a multiple of 0.5.")
    t: float = Field(description="Time t in s, 0.5-4, a multiple of 0.5; u - 10t must be 0 or more (still rising or at the top).")


class UAS(BaseModel):
    u: float = Field(description="Initial velocity u in m/s, 0-30, a multiple of 0.5.")
    a: float = Field(description="Acceleration a in m/s^2, 0.5-10, a multiple of 0.5.")
    s: float = Field(description="Displacement s in m, 0.5-200, a multiple of 0.5; u^2 + 2as must be a perfect square.")


class EscapeDecision(BaseModel):
    """Level 2: one card per family. The first problem of a family is shown first; each wrong answer brings the next."""
    finalVelocity: list[Moving] = Field(description="2-4 'find v from u, a, t' problems.")
    zeroAcceleration: list[Cruising] = Field(description="2-4 'displacement with a = 0' problems.")
    upward: list[Upward] = Field(description="2-4 'ball thrown upward, velocity after t' problems.")


class GalleryDecision(BaseModel):
    """Level 3: the student shoots the equation that solves each problem. One round per family; a wrong pick brings
    the family's next problem."""
    velocity: list[UAT] = Field(description="2-4 'find v from u, a, t' problems (answer v = u + at).")
    displacement: list[UAT] = Field(description="2-4 'find s from u, a, t' problems (answer s = ut + 1/2 at^2).")
    noTime: list[UAS] = Field(description="2-4 'find v from u, a, s' problems (answer v^2 = u^2 + 2as).")


class EomDecision(DecisionBase):
    """The personalisation choices for one student's next Equations of Motion session."""
    showSymbolCard: bool = Field(False, description="Level 1: open the symbol meanings card from the start (a scaffold).")
    escape: EscapeDecision
    gallery: GalleryDecision