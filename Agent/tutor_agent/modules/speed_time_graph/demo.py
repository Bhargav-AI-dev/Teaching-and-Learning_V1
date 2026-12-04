"""Made-up Speed-Time Graph sessions (as the game's ModuleSessionLogger writes them): demo-a needs many runs and
hints on every question (graphs that do not match the story, wrong slopes, a bike too slow at the gate) and gets
the final check wrong; demo-b passes every question first time and only misreads crossing lines."""

from __future__ import annotations

from .models import QUESTIONS, TAGS


def _run(level, variant, run, reason="", lane=-1, hint=0, prediction=-1, farthest=-1):
    ok = not reason
    values = {"run": run, "hintLevel": hint, "failedLane": lane, "stopCar": 0 if ok else -12, "stopTrain": 0, "stopBike": 0,
              "prediction": prediction, "farthest": farthest}
    return {"level": level, "variantId": variant, "success": ok, "reason": reason, "editSeconds": 40, "hintShown": hint > 0,
            "values": [{"name": k, "value": v} for k, v in values.items()]}


def _quiz(answers):
    ids = list(answers)
    picked = [answers[q] for q in ids]
    ok = [p == 0 for p in picked]
    return {"questionIds": ids, "concepts": [QUESTIONS[q] for q in ids], "prompts": [""] * len(ids), "answers": picked,
            "correct": ok, "score": sum(ok), "route": "final"}


DEMO = {
    "demo-a": {
        "name": "Demo A (struggling)",
        "session": {
            "attempts": [_run(0, "1A", 1, "shape_mismatch", 1), _run(0, "1A", 2, "ends_moving", 2, hint=1), _run(0, "1A", 3, hint=2),
                         _run(1, "2A", 1, "speedup_slope", 0, prediction=1, farthest=2), _run(1, "2A", 2, "speedup_slope", 1, hint=1),
                         _run(1, "2A", 3, "brake_slope", 1, hint=2), _run(1, "2B", 1, "speedup_slope", 0, prediction=0, farthest=2),
                         _run(1, "2B", 2, hint=1, prediction=0, farthest=2),
                         _run(2, "3A", 1, "gate_too_slow", 2), _run(2, "3A", 2, "gate_too_slow", 2, hint=1), _run(2, "3A", 3, hint=2)],
            "quizzes": [_quiz({"slope_a": 1, "area_a": 1, "crossing_a": 1})],
            "status": "incomplete",
        },
    },
    "demo-b": {
        "name": "Demo B (confident)",
        "session": {
            "attempts": [_run(0, "1A", 1), _run(1, "2A", 1, prediction=2, farthest=2), _run(2, "3A", 1)],
            "quizzes": [_quiz({"slope_a": 0, "area_a": 0, "crossing_a": 1})],
            "status": "incomplete",
        },
    },
}

assert all(len(t) == 4 for t in TAGS.values())