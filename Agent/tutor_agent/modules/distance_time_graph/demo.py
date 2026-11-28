"""Made-up session logs for trying the agent without playing: demo-a struggles, demo-b breezes through.
They are written exactly as the game writes them (SessionLogger.cs)."""

from __future__ import annotations

from .build import DEFAULT_COURSES


def _course(cid: str) -> dict:
    return next(c for c in DEFAULT_COURSES if c.id == cid).model_dump()


def _run(level, cid, points, success, reason="", edit=20.0, edits=3):
    return {"level": level, "variantId": cid, "course": _course(cid), "rules": {"maxSpeed": 0, "finishBy": 0, "maxPoints": 0},
            "points": [{"t": t, "d": d} for t, d in points], "success": success, "reason": reason, "headline": "", "detail": "",
            "atSeconds": 0, "editSeconds": edit, "edits": edits, "replays": 0 if success else 1, "pauses": 0, "hintShown": False}


def _quiz(ids, concepts, answers, correct, route):
    return {"questionIds": ids, "concepts": concepts, "prompts": [""] * 3, "answers": answers,
            "correct": correct, "score": sum(correct), "route": route, "atSeconds": 0}


DEMO = {
    "demo-a": {
        "name": "Demo A (struggling)",
        "session": {
            "attempts": [
                _run(0, "1A", [(0, 0), (4, 30)], False, "short", 45, 6),
                _run(0, "1B", [(0, 0), (3, 25)], False, "short", 50, 7),
                _run(0, "1C", [(0, 0), (5, 50)], True, "", 60, 5),
                _run(1, "2A", [(0, 0), (3, 40), (4, 60)], False, "no_wait", 70, 5),
                _run(1, "2D", [(0, 0), (2, 20), (4, 20), (6, 40)], False, "early", 80, 8),
                _run(1, "2B", [(0, 0), (3, 30), (7, 30), (9, 50)], True, "", 90, 9),
                _run(2, "3A", [(0, 0), (6, 60)], False, "no_return", 40, 3),
                _run(2, "3C", [(0, 0), (5, 50), (9, 10)], True, "", 55, 6),
            ],
            "quizzes": [_quiz(["rise-steeper", "flat-wait", "fall-return"], ["rising", "flat", "falling"], [0, 0, 1], [True, False, False], "FromLevel1")],
            "status": "incomplete",
        },
    },
    "demo-b": {
        "name": "Demo B (confident)",
        "session": {
            "attempts": [
                _run(0, "1A", [(0, 0), (4, 40)], True, "", 12, 1),
                _run(1, "2A", [(0, 0), (4, 40), (8, 40), (10, 60)], True, "", 20, 3),
                _run(2, "3A", [(0, 0), (6, 60), (10, 20)], True, "", 15, 2),
            ],
            "quizzes": [_quiz(["rise-steeper", "flat-wait", "fall-return"], ["rising", "flat", "falling"], [0, 1, 0], [True, True, True], "NextTopic")],
            "status": "ended",
        },
    },
}
