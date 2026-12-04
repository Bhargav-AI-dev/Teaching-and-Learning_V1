"""Made-up Number Smash sessions, as NSSessionRecorder.cs writes them: one attempt per level run (variantId = the
walks played, so the tier shows) and one quiz per level (the FIRST answer to each question). demo-a counts only the
walk back, thinks distance goes down, gives the distance as the displacement and quits during Level 2; demo-b plays
all three levels on the easy walks and misses only the lap displacement."""

from __future__ import annotations

from .models import QUESTION_META, level_questions, variant_id


# the correct option of every bank question (the tests check this against question_bank.json)
CORRECT = {"l1_q_distance": 3, "l1_q_distance_2": 3, "l1_q_distance_3": 3, "l1_q_back": 1, "l1_c_odometer": 2,
           "l1_c_three_legs": 2, "l2_q_displacement": 1, "l2_q_displacement_2": 1, "l2_q_displacement_3": 1,
           "l2_c_direction": 1, "l2_q_lap": 0, "l2_c_path": 0, "l3_q_far_distance": 2, "l3_q_far_displacement": 1,
           "l3_q_lap_distance": 2, "l3_q_lap_displacement": 0, "l3_q_distance_2": 2, "l3_q_displacement_2": 1,
           "l3_q_distance_3": 3, "l3_q_displacement_3": 1, "l3_c_equal": 0, "l3_c_lap": 0, "l3_q_rule": 0}


def _level(level, answers, wrong_windows=0, soft=0, tier=1):
    """One level run and its quiz: answers = {question id: first option picked}, in the order asked."""
    assert list(answers) == level_questions(level, tier, list(answers)[-1])
    right = sum(answers[q] == CORRECT[q] for q in answers)
    ok = right == len(answers) and wrong_windows == 0
    reason = "" if ok else ("wrong_window" if wrong_windows else "wrong_answer")
    values = {"wrongPunches": wrong_windows, "softPunches": soft, "wrongWindows": wrong_windows,
              "questions": len(answers), "firstTryRight": right, "tier": tier}
    attempt = {"level": level, "variantId": variant_id(level, tier), "success": ok, "reason": reason, "editSeconds": 90,
               "values": [{"name": k, "value": v} for k, v in values.items()]}
    ids = list(answers)
    quiz = {"questionIds": ids, "concepts": [QUESTION_META[q][0] for q in ids], "prompts": ids,
            "answers": [answers[q] for q in ids], "correct": [answers[q] == CORRECT[q] for q in ids],
            "score": right, "route": f"L{level + 1}"}
    return attempt, quiz


def _session(levels, status):
    runs = [_level(*lv) for lv in levels]
    return {"attempts": [a for a, _ in runs], "quizzes": [q for _, q in runs], "status": status}


DEMO = {
    "demo-a": {
        "name": "Demo A (struggling)",
        "session": _session([(0, {"l1_q_distance": 1, "l1_q_back": 0}, 2, 2),
                             (1, {"l2_q_displacement": 3, "l2_q_lap": 2}, 1)], "incomplete"),
    },
    "demo-b": {
        "name": "Demo B (confident)",
        "session": _session([(0, {"l1_q_distance": 3, "l1_q_back": 1}),
                             (1, {"l2_q_displacement": 1, "l2_q_lap": 0}),
                             (2, {"l3_q_far_distance": 2, "l3_q_far_displacement": 1, "l3_q_lap_distance": 2,
                                  "l3_q_lap_displacement": 2, "l3_q_rule": 0})], "ended"),
    },
}
