"""The Rest and Motion concept questions: the one source for StudentData/rest_and_motion/question_bank.json (what the
agent picks from) and the game's built-in copy, Assets/Game_Assets/Rest_and_Motion/Scripts/Plan/RestMotionQuestionBank.cs
(what the game shows; it never reads the JSON, so a headset without the StudentData bank still has every question).

Regenerate both after a change (a test fails while either is stale):

    Agent/.venv/Scripts/python.exe -m tutor_agent.modules.rest_and_motion.bank

Every question has 3 short options (the pop-up has three answer buttons) and names the misconception its wrong
options catch (`misconception`, one of models.MISCONCEPTIONS); the planner prefers questions on the student's own
mistakes. The agent's Question model ignores that field, so the shared bank format is unchanged.
"""

from __future__ import annotations

import json
from pathlib import Path

# (id, concept, difficulty 1-3, misconception, prompt, options, correct, explanation)
QUESTIONS = [
    # ---- Level 1: rest or motion against a reference (the building)
    ("rm_still_lift", "rest_or_motion", 1, "picked_still_lift",
     "Lift A stays at floor 3 while Lift B rises. Compared with the building, Lift A is...",
     ("AT REST", "IN MOTION", "FALLING"), 0,
     "Lift A does not change its position compared with the building, so it is at rest."),
    ("rm_define", "rest_or_motion", 1, "picked_still_lift",
     "An object is in motion when its position changes compared with...",
     ("A REFERENCE", "ITS SIZE", "ITS COLOUR"), 0,
     "Motion is a change of position compared with a reference point, such as the building."),
    ("rm_parked_car", "rest_or_motion", 2, "picked_still_lift",
     "A car is parked beside a road for an hour. Compared with the road, the car is...",
     ("AT REST", "IN MOTION", "BOTH"), 0,
     "Its position compared with the road does not change, so it is at rest relative to the road."),
    ("rm_stopped", "rest_or_motion", 2, "picked_stopped_lift",
     "A lift went up two floors and has now stopped. Compared with the building, it is now...",
     ("AT REST", "IN MOTION", "FALLING"), 0,
     "It moved earlier, but its position is not changing now: it is at rest now."),
    ("rm_now", "rest_or_motion", 3, "picked_stopped_lift",
     "Lift A rose one floor and stopped. Lift B is still rising. Which lift is in motion now?",
     ("LIFT A", "LIFT B", "BOTH"), 1,
     "Only Lift B is changing its position now. Lift A moved before, but it is at rest now."),
    ("rm_trees", "rest_or_motion", 3, "picked_still_lift",
     "From a moving train, trees seem to rush past. Compared with the ground, the trees are...",
     ("AT REST", "IN MOTION", "BOTH"), 0,
     "The trees keep their place on the ground: at rest relative to the ground, moving only relative to the train."),
    # ---- Level 2: at rest relative to the lift, in motion relative to the building
    ("rl_rider", "relative_to_lift", 1, "moving_with_lift",
     "You ride a lift from floor 1 to floor 5. Relative to the lift, you are...",
     ("AT REST", "IN MOTION", "FALLING"), 0,
     "The walls and the panel stay the same distance from you: at rest relative to the lift."),
    ("rl_building", "relative_to_lift", 1, "still_relative_to_building",
     "You ride a lift from floor 1 to floor 5. Relative to the building, you are...",
     ("AT REST", "IN MOTION", "NEITHER"), 1,
     "Your position changes from floor 1 to floor 5 of the building: in motion relative to the building."),
    ("rl_bus", "relative_to_lift", 2, "moving_with_lift",
     "You sit still on a moving bus. Relative to the driver, you are...",
     ("AT REST", "IN MOTION", "BOTH"), 0,
     "Your distance from the driver does not change, so relative to the driver you are at rest."),
    ("rl_bus_road", "relative_to_lift", 2, "still_relative_to_building",
     "You sit still on a moving bus. Relative to the road, you are...",
     ("AT REST", "IN MOTION", "NEITHER"), 1,
     "The bus carries you along the road, so relative to the road you are in motion."),
    ("rl_same_time", "relative_to_lift", 3, "still_relative_to_building",
     "Riding a lift, can you be at rest and in motion at the same time?",
     ("NO", "YES", "ONLY AT STOPS"), 1,
     "Yes: at rest relative to the lift and in motion relative to the building. It depends on the reference."),
    ("rl_ball", "relative_to_lift", 3, "moving_with_lift",
     "In a rising lift you hold a ball still in your hand. Relative to you, the ball is...",
     ("AT REST", "IN MOTION", "RISING"), 0,
     "The ball keeps its place in your hand: at rest relative to you, though both rise relative to the building."),
    # ---- Level 3: during the fall both the lift and the person move relative to the ground
    ("rg_both", "relative_to_ground", 1, "lift_only",
     "A lift carrying a person goes down 5 floors. Relative to the ground, who moved?",
     ("THE LIFT", "THE PERSON", "BOTH"), 2,
     "The person is carried down with the lift, so both changed position relative to the ground."),
    ("rg_person", "relative_to_ground", 1, "lift_only",
     "A lift falls with a person inside. Did the person move relative to the ground?",
     ("YES", "NO", "ONLY THE LIFT"), 0,
     "The person falls with the lift, so the person also moved relative to the ground."),
    ("rg_lift", "relative_to_ground", 2, "person_only",
     "A person rides a lift down. Relative to the ground, did the lift itself move?",
     ("YES", "NO", "ONLY THE PERSON"), 0,
     "The lift went from a high floor to the ground: it moved relative to the ground too."),
    ("rg_inside", "relative_to_ground", 2, "person_moves_in_lift",
     "During the fall, relative to the falling lift, the person inside was...",
     ("AT REST", "IN MOTION", "RISING"), 0,
     "The person fell together with the lift, so relative to the lift the person stayed at rest."),
    ("rg_building", "relative_to_ground", 3, "nothing_moved",
     "Seen from inside a falling lift, what is moving?",
     ("THE PERSON", "THE BUILDING", "NOTHING"), 1,
     "Relative to the lift the building rushes upward past the glass; the person stays at rest."),
    ("rg_street", "relative_to_ground", 3, "lift_only",
     "A friend on the street watches the lift fall. For the friend, the person inside is...",
     ("AT REST", "IN MOTION", "FLOATING"), 1,
     "For an observer on the ground, the person falls with the lift: in motion."),
]

LEVEL = {"rest_or_motion": 1, "relative_to_lift": 2, "relative_to_ground": 3}
BY_ID = {q[0]: q for q in QUESTIONS}
TARGET = {q[0]: q[3] for q in QUESTIONS}            # id -> the misconception its wrong options catch
STANDARD = ["rm_still_lift", "rl_rider", "rg_both"]  # one easy question per level: the default plan's check

ROOT = Path(__file__).resolve().parents[4]
BANK_JSON = ROOT / "StudentData" / "rest_and_motion" / "question_bank.json"
BANK_CS = ROOT / "Assets" / "Game_Assets" / "Rest_and_Motion" / "Scripts" / "Plan" / "RestMotionQuestionBank.cs"


def bank_json() -> str:
    questions = [{"id": i, "concept": c, "level": LEVEL[c], "difficulty": d, "misconception": m, "prompt": p,
                  "options": list(o), "correct": k, "explanation": e} for i, c, d, m, p, o, k, e in QUESTIONS]
    return json.dumps({"questions": questions}, indent=2, ensure_ascii=True) + "\n"


def _s(text: str) -> str:
    return json.dumps(text, ensure_ascii=True)   # a JSON string is a valid C# string literal for this text


def bank_cs() -> str:
    rows = "\n".join(
        f"            Q({_s(i)}, {_s(c)}, {d}, {_s(m)},\n"
        f"              {_s(p)},\n"
        f"              new[] {{ {', '.join(_s(x) for x in o)} }}, {k},\n"
        f"              {_s(e)}),"
        for i, c, d, m, p, o, k, e in QUESTIONS)
    return f"""// GENERATED by Agent/tutor_agent/modules/rest_and_motion/bank.py - do not edit by hand; change bank.py and run
//     Agent/.venv/Scripts/python.exe -m tutor_agent.modules.rest_and_motion.bank
// The same questions as StudentData/rest_and_motion/question_bank.json, built into the game: a plan names them by id.
namespace TeachingAndLearning.RestAndMotion
{{
    public static partial class RestMotionQuestionBank
    {{
        public static readonly Entry[] All =
        {{
{rows}
        }};
    }}
}}
"""


def write() -> list[Path]:
    BANK_JSON.parent.mkdir(parents=True, exist_ok=True)
    BANK_JSON.write_text(bank_json(), encoding="utf-8", newline="\n")
    BANK_CS.write_text(bank_cs(), encoding="utf-8", newline="\n")
    return [BANK_JSON, BANK_CS]


if __name__ == "__main__":
    for path in write():
        print("wrote", path)
