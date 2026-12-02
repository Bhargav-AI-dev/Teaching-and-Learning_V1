"""Made-up Equations of Motion sessions (as ModuleSessionLogger.cs writes them): demo-a struggles with signs on the
upward ball and with choosing the no-time equation, demo-b breezes through."""

from __future__ import annotations

FAMILY = {"FV": 0, "ZA": 1, "UP": 2, "GV": 3, "GD": 4, "GN": 5}


def _run(level, vid, ok, reason="", **values):
    return {"level": level, "variantId": vid, "success": ok, "reason": "" if ok else reason, "editSeconds": 40 if ok else 60,
            "values": [{"name": k, "value": v} for k, v in values.items()]}


def _card(vid, fam, ok, reason="", **values):
    return _run(1, vid, ok, reason, family=FAMILY[fam], **values)


def _round(vid, fam, ok, picked, right):
    return _run(2, vid, ok, "wrong_equation", family=FAMILY[fam], equation=picked, correctEquation=right)


def _quiz(correct):
    ids = ["Q-V-1", "Q-D-1", "Q-N-1"]
    return {"questionIds": ids, "concepts": ["apply_equations", "apply_equations", "choose_equation"],
            "answers": [0 if ok else 1 for ok in correct], "correct": correct, "score": sum(correct)}


DEMO = {
    "demo-a": {
        "name": "Demo A (struggling)",
        "session": {
            "attempts": [
                _run(0, "layout-0", False, "rows_wrong", rowsCorrect=1),
                _run(0, "layout-0", False, "rows_wrong", rowsCorrect=2),
                _run(0, "layout-3", True, rowsCorrect=3),
                _card("E-FV-1", "FV", True, u=0, a=2, t=5, answer=10, expected=10, equation=0),
                _card("E-ZA-1", "ZA", True, u=15, a=0, t=4, answer=60, expected=60, equation=1),
                _card("E-UP-1", "UP", False, "sign_error", u=20, a=-10, t=2, answer=-0.0, expected=0, equation=0),
                _card("E-UP-3", "UP", False, "sign_error", u=15, a=-10, t=1, answer=-5, expected=5, equation=0),
                _card("E-UP-2", "UP", True, u=30, a=-10, t=2, answer=10, expected=10, equation=0),
                _round("G-V-1", "GV", True, 0, 0),
                _round("G-D-1", "GD", True, 1, 1),
                _round("G-N-1", "GN", False, 0, 2),
                _round("G-N-2", "GN", False, 1, 2),
                _round("G-N-3", "GN", True, 2, 2),
            ],
            "quizzes": [_quiz([True, False, False])],
            "status": "incomplete",
        },
    },
    "demo-b": {
        "name": "Demo B (confident)",
        "session": {
            "attempts": [
                _run(0, "layout-0", True, rowsCorrect=3),
                _card("E-FV-1", "FV", True, u=0, a=2, t=5, answer=10, expected=10, equation=0),
                _card("E-ZA-1", "ZA", True, u=15, a=0, t=4, answer=60, expected=60, equation=1),
                _card("E-UP-1", "UP", True, u=20, a=-10, t=2, answer=0, expected=0, equation=0),
                _round("G-V-1", "GV", True, 0, 0), _round("G-D-1", "GD", True, 1, 1), _round("G-N-1", "GN", True, 2, 2),
            ],
            "quizzes": [_quiz([True, True, True])],
            "status": "ended",
        },
    },
}