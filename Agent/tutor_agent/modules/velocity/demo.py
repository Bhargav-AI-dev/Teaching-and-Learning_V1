"""Made-up Velocity sessions (as ModuleSessionLogger.cs writes them): demo-a struggles with the head-on level,
demo-b breezes through."""

from __future__ import annotations


def _run(level, vid, ok, reason="", **values):
    return {"level": level, "variantId": vid, "success": ok, "reason": "" if ok else reason, "editSeconds": 20 if ok else 35,
            "values": [{"name": k, "value": v} for k, v in values.items()]}


def _quiz(correct):
    ids = ["Q1_SameDirection", "Q2_PerpendicularDirections", "Q3_OppositeDirections"]
    right = [1, 1, 2]
    answers = [r if ok else (r + 1) % 3 for r, ok in zip(right, correct)]
    return {"questionIds": ids, "concepts": ["same_direction", "different_direction", "opposite_direction"], "answers": answers,
            "correct": correct, "score": sum(correct)}


DEMO = {
    "demo-a": {
        "name": "Demo A (struggling)",
        "session": {
            "attempts": [
                _run(0, "L1_A_Showcase", False, "wrong_answer", speedA=20, speedB=40, answer=0, correctAnswer=1),
                _run(0, "L1_B_Swapped", True, speedA=30, speedB=15, answer=0, correctAnswer=0),
                _run(1, "L2_A_EqualDistance", False, "crossing_conflict", speedA=10, speedB=10),
                _run(1, "L2_B_BCloser", True, speedA=8, speedB=12),
                _run(2, "L3_A_Showcase", False, "danger_zone", speedA=16, speedB=14, closingSpeed=30),
                _run(2, "L3_B_LongGap", False, "collision", speedA=12, speedB=12, closingSpeed=24),
                _run(2, "L3_C_ShiftedZone", True, speedA=6, speedB=6, closingSpeed=12),
            ],
            "quizzes": [_quiz([True, False, False])],
            "status": "incomplete",
        },
    },
    "demo-b": {
        "name": "Demo B (confident)",
        "session": {
            "attempts": [_run(0, "L1_A_Showcase", True, speedA=50, speedB=25, answer=0, correctAnswer=0),
                         _run(1, "L2_A_EqualDistance", True, speedA=16, speedB=6),
                         _run(2, "L3_A_Showcase", True, speedA=12, speedB=10, closingSpeed=22)],
            "quizzes": [_quiz([True, True, True])],
            "status": "ended",
        },
    },
}