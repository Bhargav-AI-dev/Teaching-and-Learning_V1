"""Made-up Speed sessions (as the game's ModuleSessionLogger writes them): demo-a picks fast belts, loses boxes in
every level and mixes up the colours in Level 3; demo-b passes every level at 0.8 m/s or slower and gets the
decimal problems wrong."""

from __future__ import annotations

from .models import OPTIONS, QUESTIONS

GOALS = (5, 8, 12)


def _run(level, speed, collected, missed, dropped, wrong=0, lives=5, reason="out_of_lives"):
    goal = GOALS[level]
    ok = collected >= goal and missed + dropped < lives
    values = {"speed": speed, "goal": goal, "lives": lives, "collected": collected, "wrongBin": wrong, "missed": missed,
              "dropped": dropped, "livesLeft": max(0, lives - missed - dropped), "seconds": 60}
    return {"level": level, "variantId": "", "success": ok, "reason": "" if ok else reason, "editSeconds": 12,
            "values": [{"name": k, "value": v} for k, v in values.items()]}


def _quiz(answers):
    ids = list(answers)
    right = [min(range(5), key=lambda i: abs(0.2 * (i + 1) - QUESTIONS[q][0] / QUESTIONS[q][1])) for q in ids]
    picked = [answers[q] for q in ids]
    ok = [p == r for p, r in zip(picked, right)]
    return {"questionIds": ids, "concepts": [QUESTIONS[q][2] for q in ids], "prompts": [""] * 3, "answers": picked,
            "correct": ok, "score": sum(ok), "route": "final"}


DEMO = {
    "demo-a": {
        "name": "Demo A (struggling)",
        "session": {
            "attempts": [_run(0, 2.0, 2, 4, 1), _run(0, 1.6, 3, 3, 2), _run(0, 1.2, 5, 2, 1),
                         _run(1, 1.5, 3, 4, 1), _run(1, 1.2, 6, 3, 2), _run(1, 0.9, 8, 3, 1),
                         _run(2, 1.0, 4, 2, 0, wrong=6, reason="restarted"), _run(2, 0.8, 7, 4, 1, wrong=5)],
            "quizzes": [],
            "status": "incomplete",
        },
    },
    "demo-b": {
        "name": "Demo B (confident)",
        "session": {
            "attempts": [_run(0, 0.8, 5, 0, 0), _run(1, 0.6, 8, 1, 0), _run(2, 0.4, 12, 0, 1)],
            "quizzes": [_quiz({"w1": 1, "w4": 2, "w7": 4})],
            "status": "ended",
        },
    },
}