"""Made-up Acceleration & Retardation sessions (as the game's ModuleSessionLogger writes them): demo-a forgets the
factor 2 in Level 1, divides the whole altitude in Level 2 and brakes too late in Level 3; demo-b passes every level
on the first attempt."""

from __future__ import annotations

HOVER = 240
L1_NUMBERS = {"1A": (200, 8), "1B": (300, 10), "1C": (400, 10), "1D": (100, 5), "1E": (450, 10), "1F": (350, 7)}
L2_NUMBERS = {"2A": (640, 10), "2B": (640, 8), "2C": (840, 10), "2D": (940, 10)}


def _attempt(level, mission, ok, reason="", tip=False, **values):
    return {"level": level, "variantId": mission, "success": ok, "reason": "" if ok else reason, "editSeconds": 25,
            "hintShown": tip, "values": [{"name": k, "value": v} for k, v in values.items()]}


def _launch(mission, pick, rescued=0):
    h, t = L1_NUMBERS[mission]
    answer = 2 * h / t
    return _attempt(0, mission, pick == answer, "fell_short" if pick < answer else "overshot", pick=pick, answer=answer,
                    height=h, seconds=t, reached=pick * t / 2, rescued=rescued)


def _climb(mission, pick, fixed=0, rescued=0):
    target, t = L2_NUMBERS[mission]
    answer = (target - HOVER) / t
    fix = (target - HOVER - pick * t / 2) / (t / 2) if fixed else 0
    return _attempt(1, mission, pick == answer or bool(fixed), "wrong_climb_speed", pick=pick, answer=answer, hover=HOVER,
                    target=target, seconds=t, fixed=fixed, fixSpeed=fix, rescued=rescued)


def _land(mission, ok, reason="", touchdown=1.0, offset=0.2, tilt=1.0, rescued=0):
    return _attempt(2, mission, ok, reason, touched=1, touchdown=touchdown, offset=offset, tilt=tilt, rescued=rescued)


def _rescue(qid, concept, answer, correct):
    ok = answer >= 0 and answer == correct
    return {"questionIds": [qid], "concepts": [concept], "answers": [answer], "correct": [ok], "score": int(ok),
            "route": "rescue"}


DEMO = {
    "demo-a": {
        "name": "Demo A (struggling)",
        "session": {
            "attempts": [
                _launch("1B", 30), _launch("1C", 40), _launch("1D", 40),
                _climb("2A", 60), _climb("2C", 80, rescued=1), _climb("2C", 60),
                _land("3A", False, "braked_too_late", touchdown=9.5, offset=0.4, tilt=2),
                _land("3B", False, "hard_impact", touchdown=4.1, offset=0.9, tilt=3, rescued=1),
                _land("3B", False, "braked_too_late", touchdown=8.0, offset=0.3, tilt=1),
            ],
            "quizzes": [_rescue("rescue_average", "uniform_acceleration", 1, 0),
                        _rescue("rescue_average", "uniform_acceleration", 2, 0),
                        _rescue("rescue_speed", "constant_speed", -1, 1),
                        _rescue("rescue_distance", "constant_speed", 0, 0),
                        _rescue("rescue_speed", "constant_speed", 2, 0),
                        _rescue("rescue_distance", "constant_speed", 1, 1),
                        _rescue("rescue_speed", "constant_speed", 0, 2)],
            "status": "incomplete",
        },
    },
    "demo-b": {
        "name": "Demo B (confident)",
        "session": {
            "attempts": [_launch("1A", 50), _climb("2B", 50), _land("3C", True, touchdown=1.2, offset=0.3, tilt=0.5)],
            "quizzes": [],
            "status": "ended",
        },
    },
}
