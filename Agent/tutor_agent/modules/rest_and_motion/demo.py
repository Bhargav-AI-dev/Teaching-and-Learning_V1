"""Made-up Rest and Motion sessions (as ElevatorVRLesson's logger writes them): demo-a (tier 1, no plan yet) picks the
still lift once, says twice that they moved relative to the lift and thinks only the lift fell; demo-b answers every
level and concept question right first time at tier 1; demo-c plays a tier-2 plan, passes Level 1 first time, needs
two answers at Level 2 (at rest relative to the building?) and three at Level 3, and misses one concept question."""

from __future__ import annotations

from .bank import BY_ID
from .models import L1, L2, L3


def _attempt(level, variant, ok, reason, answer, tier, seconds, **values):
    vals = {"answer": answer, "wording": 0, "tier": tier, **values}
    return {"level": level, "variantId": variant, "success": ok, "reason": "" if ok else reason, "editSeconds": seconds,
            "values": [{"name": k, "value": v} for k, v in vals.items()]}


def _l1(moving_b, answer, tier=1):
    ok = answer == int(moving_b)
    prefix = {1: "lift", 2: "short", 3: "stop"}[tier]
    return _attempt(L1, f"{prefix}_{'b' if moving_b else 'a'}", ok,
                    "picked_stopped_lift" if tier == 3 else "picked_still_lift", answer, tier, 14, watchSeconds=14)


def _l2(answer, floors=3, building=False, tier=1):
    right = 1 if building else 0
    reason = "still_relative_to_building" if building else "moving_with_lift"
    return _attempt(L2, "ride_building" if building else "ride", answer == right, reason, answer, tier, 25, floors=floors)


def _l3(answer, lift_frame=False, tier=1):
    if lift_frame:
        return _attempt(L3, "fall_lift", answer == 1, ("person_moves_in_lift", "", "nothing_moved")[answer], answer, tier, 12)
    return _attempt(L3, "fall", answer == 2, ("lift_only", "person_only", "")[answer], answer, tier, 12)


def _quiz(answers: dict):
    ids = list(answers)
    picked = [answers[q] for q in ids]
    ok = [p == BY_ID[q][6] for q, p in zip(ids, picked)]
    return {"questionIds": ids, "concepts": [BY_ID[q][1] for q in ids], "prompts": [BY_ID[q][4] for q in ids],
            "answers": picked, "correct": ok, "score": sum(ok), "route": "final"}


DEMO = {
    "demo-a": {
        "name": "Demo A (struggling)",
        "session": {
            "attempts": [_l1(True, 0), _l1(True, 1), _l2(1), _l2(1, floors=2), _l2(0), _l3(0), _l3(2)],
            "status": "ended",
        },
    },
    "demo-b": {
        "name": "Demo B (confident)",
        "session": {"attempts": [_l1(False, 0), _l2(0), _l3(2)],
                    "quizzes": [_quiz({"rm_still_lift": 0, "rl_rider": 0, "rg_both": 2})], "status": "ended"},
    },
    "demo-c": {
        "name": "Demo C (tier 2)",
        "session": {
            "attempts": [_l1(True, 1, tier=2), _l2(0, building=True, tier=2), _l2(1, building=True, tier=2),
                         _l3(2, lift_frame=True, tier=2), _l3(0, lift_frame=True, tier=2), _l3(1, lift_frame=True, tier=2)],
            "quizzes": [_quiz({"rm_now": 1, "rl_bus_road": 0, "rg_inside": 0})],
            "status": "ended",
        },
    },
}
