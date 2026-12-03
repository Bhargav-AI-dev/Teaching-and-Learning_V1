"""Made-up Non-Uniform Motion sessions (as ModuleSessionLogger.cs writes them): demo-a picks the largest spacing,
stops a ride and gets two final questions wrong; demo-b reads the evidence well."""

from __future__ import annotations

from .models import CONCEPTS, DISTANCE, QUESTION_IDS, TIME


def _ride(level, setup, mode, spacing, rows, lo, hi, steady=None, ok=True):
    values = {"mode": mode, "spacing": spacing, "suggested": 0, "tags": 0, "tagsRight": 0}
    if ok:
        values.update(rows=rows, gapMin=lo, gapMax=hi)
        if steady is not None:
            values["steadyRows"] = steady
    return {"level": level, "variantId": setup, "success": ok, "reason": "" if ok else "stopped", "editSeconds": 20,
            "values": [{"name": k, "value": v} for k, v in values.items()]}


def _quiz(answers):
    return {"questionIds": list(QUESTION_IDS), "concepts": list(CONCEPTS), "answers": answers,
            "correct": [a == 0 for a in answers], "score": sum(a == 0 for a in answers), "route": "RestartLevel1"}


DEMO = {
    "demo-a": {
        "name": "Demo A (struggling)",
        "session": {
            "attempts": [
                _ride(0, "L1-A", DISTANCE, 20, 3, 1.4, 2.9), _ride(0, "L1-A", TIME, 3, 4, 14.0, 49.5),
                _ride(1, "L2-A", DISTANCE, 20, 9, 1.0, 3.8), _ride(1, "L2-A", TIME, 3, 0, 0, 0, ok=False),
                _ride(1, "L2-A", TIME, 3, 6, 13.1, 52.0),
                _ride(2, "L3-A", DISTANCE, 20, 11, 0.7, 2.1), _ride(2, "L3-A", TIME, 3, 7, 29.0, 88.0, steady=1),
            ],
            "quizzes": [_quiz([1, 2, 0])],
            "status": "incomplete",
        },
    },
    "demo-b": {
        "name": "Demo B (confident)",
        "session": {
            "attempts": [
                _ride(0, "L1-A", DISTANCE, 10, 9, 0.6, 2.1), _ride(0, "L1-A", TIME, 1, 14, 4.6, 17.4),
                _ride(1, "L2-A", DISTANCE, 10, 19, 0.5, 1.9), _ride(1, "L2-A", TIME, 1, 20, 5.0, 21.0),
                _ride(2, "L3-A", DISTANCE, 10, 22, 0.3, 1.0), _ride(2, "L3-A", TIME, 1, 21, 10.1, 30.9, steady=6),
            ],
            "quizzes": [_quiz([0, 0, 0])],
            "status": "ended",
        },
    },
}