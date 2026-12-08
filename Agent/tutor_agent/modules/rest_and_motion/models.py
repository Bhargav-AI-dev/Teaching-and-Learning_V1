"""Rest and Motion: levels, tiers, the failure codes the game logs (ElevatorVRLesson.cs / RestMotionRules.cs), the plan
the game reads (field names match RestMotionPlan.cs in Assets/Game_Assets/Rest_and_Motion/Scripts/Plan, read with
JsonUtility) and the LLM's smaller decision.

A plan sets one difficulty tier (1-3) per level, the start level and the 3 concept questions asked after Level 3.
Tier 1 is the game's own behaviour (no plan, a guest or an unreadable plan play tier 1 with no concept questions)."""

from __future__ import annotations

from pydantic import BaseModel, Field

from ...core.models import DecisionBase, Loose, PlanBase

L1, L2, L3 = 0, 1, 2
LEVEL_TITLES = {L1: "Which lift is moving?", L2: "Inside the moving lift", L3: "Emergency free fall"}

# Level 1: motion means changing position against a reference (the building); Level 2: at rest relative to the
# lift while moving with it; Level 3: during the fall both the lift and the person move relative to the ground.
LEVEL_CONCEPTS = {L1: "rest_or_motion", L2: "relative_to_lift", L3: "relative_to_ground"}
CONCEPTS = tuple(LEVEL_CONCEPTS.values())

TIERS = (1, 2, 3)
DEFAULT_TIER = 1
TIER_TEXT = {
    L1: {1: "one lift rides 7 floors up and back while the other stays still",
         2: "the moving lift creeps up only 2 floors, slowly: a small change of position to spot",
         3: "both lifts start, one stops after a short hop: which is in motion NOW?"},
    L2: {1: "asked about the lift as the reference (right: at rest)",
         2: "asked about the building as the reference (right: in motion)",
         3: "the reference is the lift or the building, picked afresh for every question"},
    L3: {1: "who moved relative to the ground (right: both)",
         2: "what moved relative to the falling lift (right: the building)",
         3: "the reference is the ground or the lift, picked afresh for every question"},
}

# What the game logs per answer. variantId names the scenario; the option picked is the value "answer", the tier the
# value "tier". Level 1: the lift that moved (tier 1 lift_*, tier 2 short_*, tier 3 stop_* = the one still moving);
# Level 2: ride (lift as the reference) or ride_building; Level 3: fall (ground) or fall_lift.
VARIANT_ANSWERS = {
    "lift": ("LIFT A", "LIFT B"), "short": ("LIFT A", "LIFT B"), "stop": ("LIFT A", "LIFT B"),
    "ride": ("AT REST", "IN MOTION"), "ride_building": ("AT REST", "IN MOTION"),
    "fall": ("LIFT", "PERSON", "BOTH"), "fall_lift": ("THE PERSON", "THE BUILDING", "NOTHING"),
}
ANSWERS = {L1: VARIANT_ANSWERS["lift"], L2: VARIANT_ANSWERS["ride"], L3: VARIANT_ANSWERS["fall"]}   # tier 1
VARIANTS = {L1: ("lift_a", "lift_b", "short_a", "short_b", "stop_a", "stop_b"), L2: ("ride", "ride_building"),
            L3: ("fall", "fall_lift")}


def variant_answers(variant_id: str) -> tuple[str, ...]:
    key = variant_id if variant_id in VARIANT_ANSWERS else variant_id.rsplit("_", 1)[0]
    return VARIANT_ANSWERS.get(key, ())


# reason -> what the wrong answer shows, for the teacher
MISCONCEPTIONS = {
    "picked_still_lift": "picked the lift that stayed still: did not compare each lift's position with the building",
    "picked_stopped_lift": "picked the lift that had already stopped: motion is a change of position now, not earlier",
    "moving_with_lift": "said they moved relative to the lift they rode in: mixed up the lift and the building as the reference",
    "still_relative_to_building": "said they were at rest relative to the building while the lift carried them: kept the lift as the reference",
    "lift_only": "said only the lift fell: forgot that the person inside falls with it",
    "person_only": "said only the person fell: forgot that the lift itself moved from floor 12 to the ground",
    "person_moves_in_lift": "said the person moved relative to the falling lift: the person fell with it and stayed at rest relative to it",
    "nothing_moved": "said nothing moved relative to the falling lift: the building rushed past it",
}
REASONS = {L1: ("picked_still_lift", "picked_stopped_lift"), L2: ("moving_with_lift", "still_relative_to_building"),
           L3: ("lift_only", "person_only", "person_moves_in_lift", "nothing_moved")}
REASON_CONCEPT = {code: LEVEL_CONCEPTS[lvl] for lvl, codes in REASONS.items() for code in codes}


# ---------------------------------------------------------------- plan (agent -> game)

class LevelPlan(Loose):
    """C# RestMotionPlanLevel. tier 1-3 (1 = the game's standard scenario)."""
    level: int
    tier: int = DEFAULT_TIER


class RestAndMotionPlan(PlanBase):
    """questionIds: the 3 concept questions asked after Level 3, in order (ids of the built-in bank)."""
    levels: list[LevelPlan]


# ---------------------------------------------------------------- the LLM's decision

class LevelDecision(BaseModel):
    tier: int = Field(description="Difficulty tier 1-3 for this level (see the tiers in the instructions; 1 = standard).")


class RestAndMotionDecision(DecisionBase):
    """The personalisation choices for one student's next Rest and Motion session. questionIds: 3 concept questions
    from the bank, asked in this order after Level 3."""
    level1: LevelDecision
    level2: LevelDecision
    level3: LevelDecision
