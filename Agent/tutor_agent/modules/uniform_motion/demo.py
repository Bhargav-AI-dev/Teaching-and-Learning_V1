"""Made-up Uniform Motion sessions (as ModuleSessionLogger.cs writes them): demo-a struggles with signs on the
rail, demo-b breezes through."""

from __future__ import annotations


def _run(level, vid, ok, reason="", hints=0, **values):
    return {"level": level, "variantId": vid, "success": ok, "reason": "" if ok else reason, "editSeconds": 25 if ok else 40,
            "hintShown": hints > 0, "values": [{"name": "hints", "value": hints}] + [{"name": k, "value": v} for k, v in values.items()]}


def _quiz(correct):
    ids = ["UM_Quiz_Q1_UniformMotion", "UM_Quiz_Q2_Displacement", "UM_Quiz_Q3_FuturePosition"]
    right = [0, 1, 1]
    answers = [r if ok else (r + 1) % 3 for r, ok in zip(right, correct)]
    return {"questionIds": ids, "concepts": ["constant_velocity", "travel_time", "future_position"], "answers": answers,
            "correct": correct, "score": sum(correct)}


DEMO = {
    "demo-a": {
        "name": "Demo A (struggling)",
        "session": {
            "attempts": [
                _run(0, "L1_A", True, hints=1), _run(0, "L1_C", False, "wrong_time", 2, predicted=4, correct=3),
                _run(0, "L1_B", True), _run(0, "L1_D", True),
                _run(1, "L2_B", False, "wrong_marker", 2, predicted=14, correct=2), _run(1, "L2_A", True, hints=3),
                _run(1, "L2_D", False, "wrong_marker", 1, predicted=13, correct=5), _run(1, "L2_C", True), _run(1, "L2_E", True),
                _run(2, "L3_C", False, "wrong_marker", 3, predicted=6, correct=2), _run(2, "L3_A", True, hints=2),
            ],
            "quizzes": [_quiz([True, True, False])],
            "status": "incomplete",
        },
    },
    "demo-b": {
        "name": "Demo B (confident)",
        "session": {
            "attempts": [_run(lvl, f"L{lvl + 1}_{c}", True) for lvl in range(3) for c in "ABC"],
            "quizzes": [_quiz([True, True, True])],
            "status": "ended",
        },
    },
}