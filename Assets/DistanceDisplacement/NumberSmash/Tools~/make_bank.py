"""Single source for the Number Smash question bank: writes StudentData/distance_displacement/question_bank.json and
Assets/DistanceDisplacement/NumberSmash/Runtime/Levels/NSQuestionBankDefaults.cs (the game's offline copy).

Usage: python make_bank.py <project folder>

Every question is multiple choice (3-4 options); a wrong option shows its own hint and the learner tries again.
  MEASUREMENT questions (challenge = a walk id, when = "after") are asked right after that walk. Each level has three
  walks, tier 1 (easy, the original lesson) to tier 3 (hard); a measurement question's difficulty is its walk's tier.
  CONCEPT questions (challenge = "", when = "concept") form a pool of three per level (difficulty 1-3); the tutor
  agent's plan picks one per level (questionIds), else the game asks the original one (l1_q_back, l2_q_lap, l3_q_rule).
field/distance/displacement/direction record what a measurement question measures; they are checked against the walk
geometry (Agent tests and NSPlanTests)."""
import json
import sys
from pathlib import Path

ROOT = Path(sys.argv[1])


def q(id, concept, level, challenge, prompt, options, correct, feedback, explanation,
      field="", distance=0, displacement=0, direction="", difficulty=1):
    assert len(options) == len(feedback) and 0 <= correct < len(options) and feedback[correct] == ""
    assert all(f for i, f in enumerate(feedback) if i != correct)
    return dict(id=id, concept=concept, level=level, difficulty=difficulty, kind="choice", challenge=challenge,
                when="after" if challenge else "concept",
                prompt=prompt, options=options, correct=correct, optionFeedback=feedback, explanation=explanation,
                field=field, distance=distance, displacement=displacement, direction=direction, unit="m", tolerance=0.5)


DASH = "\u2014"
GE = "\u2265"

Q = [
    # ================ Level 1: Distance
    # ---- measurement (after the walk)
    q("l1_q_distance", "distance_total", 1, "l1_walk",          # t1: START -> 15 -> 5
      "How much distance did you travel?",
      ["5 m", "10 m", "15 m", "25 m"], 3,
      [f"That's how far you are from START {DASH} distance counts every step you walked.",
       "That's only the walk back. Add the walk out too.",
       f"You also walked back 10 m {DASH} that adds to distance.", ""],
      "15 m out + 10 m back = 25 m. Every step adds to distance.",
      field="distance", distance=25, displacement=5, direction="west"),
    q("l1_q_distance_2", "distance_total", 1, "l1_walk_2",      # t2: START -> 25 -> 10 -> 20
      "How much distance did you travel?",
      ["10 m", "20 m", "35 m", "50 m"], 3,
      ["That's only the last walk (10 to 20). Add every leg: 25 m + 15 m + 10 m.",
       f"That's where you ended (window 20) {DASH} distance counts every step you walked.",
       "You left out the walk back from 25 to 10 (15 m). Walking back still adds distance.", ""],
      "25 m out + 15 m back + 10 m out again = 50 m. Every step adds to distance.",
      field="distance", distance=50, displacement=20, direction="west", difficulty=2),
    q("l1_q_distance_3", "distance_total", 1, "l1_walk_3",      # t3: START -> 35 -> 15 -> 25
      "How much distance did you travel?",
      ["10 m", "25 m", "45 m", "65 m"], 3,
      ["That's only the last walk (15 to 25). Add every leg: 35 m + 20 m + 10 m.",
       f"That's where you ended (window 25) {DASH} distance counts every step you walked.",
       "You left out the walk back from 35 to 15 (20 m). Walking back still adds distance.", ""],
      "35 m out + 20 m back + 10 m out again = 65 m. Every step adds to distance, even round a corner.",
      field="distance", distance=65, displacement=20.6, direction="southwest", difficulty=3),
    # ---- concept pool
    q("l1_q_back", "distance_grows", 1, "",
      "When you walked back, did your distance go down?",
      ["Yes, it went down", f"No {DASH} distance only adds up", "It became zero"], 1,
      ["Walking back is still walking: the odometer went UP.", "",
       "Distance never resets: every leg you walk adds on, forward or back."],
      "Distance only adds up: walking back still adds metres."),
    q("l1_c_odometer", "distance_grows", 1, "",
      "You walk 10 m forward, then 10 m straight back to where you began. What does the odometer show?",
      ["0 m", "10 m", "20 m"], 2,
      ["You are back where you began, but the odometer never counts down: 10 m + 10 m.",
       "The walk back counts too: 10 m + 10 m = 20 m.", ""],
      "The odometer adds every metre: 10 m + 10 m = 20 m (and the displacement is 0 m).", difficulty=2),
    q("l1_c_three_legs", "distance_total", 1, "",
      "You walk 20 m West, then 20 m East, then 5 m West. What distance did you travel?",
      ["5 m", "25 m", "45 m"], 2,
      ["5 m West is where you ended up (that's the displacement). Distance adds every leg.",
       "You left out the 20 m walked East. Walking back still adds distance.", ""],
      "20 m + 20 m + 5 m = 45 m. The direction does not matter for distance.", difficulty=3),

    # ================ Level 2: Displacement
    # ---- measurement
    q("l2_q_displacement", "displacement_direction", 2, "l2_walk",   # t1: START -> 20 West -> back East to 10
      "How far are you from START, and in which direction?",
      ["10 m East", "10 m West", "20 m West", "30 m West"], 1,
      [f"Right size, wrong direction {DASH} window 10 is West of START.", "",
       "That was your farthest point, but you came back 10 m.",
       "30 m is the distance you walked. Displacement only cares where you ended up."],
      "You ended at window 10: a straight line 10 m West of START.",
      field="displacement", distance=30, displacement=10, direction="west"),
    q("l2_q_displacement_2", "displacement_direction", 2, "l2_walk_2",   # t2: START -> 30 (round the corner)
      "How far are you from START, and in which direction?",
      ["10 m South", "about 22 m South-West", "about 22 m North-East", "30 m South-West"], 1,
      ["10 m South is only the second side. The straight line from START cuts across: 20 m West and 10 m South together.", "",
       f"Right size, wrong direction {DASH} window 30 is South-West of START (look at the compass sign).",
       "30 m is the distance along the path. The straight line across the corner is shorter."],
      "Window 30 is 20 m West and 10 m South of START: the straight line is about 22 m (22.4 m), South-West.",
      field="displacement", distance=30, displacement=22.4, direction="southwest", difficulty=2),
    q("l2_q_displacement_3", "displacement_direction", 2, "l2_walk_3",   # t3: START -> 50 -> back to 35
      "How far are you from START, and in which direction?",
      ["25 m North-East", "25 m South-West", "about 28 m South-West", "65 m South-West"], 1,
      [f"Right size, wrong direction {DASH} window 35 is South-West of START.", "",
       "About 28 m was the far corner (window 40), the farthest you got. You ended at window 35.",
       "65 m is the distance you walked. Displacement only cares where you ended up."],
      "Window 35 is 20 m West and 15 m South of START: the straight line is 25 m (a 15-20-25 triangle), South-West.",
      field="displacement", distance=65, displacement=25, direction="southwest", difficulty=3),
    # ---- concept pool
    q("l2_c_direction", "displacement_direction", 2, "",
      "Asha ends 10 m West of START. Ravi ends 10 m East of START. Do they have the same displacement?",
      [f"Yes {DASH} both are 10 m", f"No {DASH} the directions are different", "Only if they walked the same path"], 1,
      ["Same size, but displacement also has a direction: West is not East.", "",
       f"The path does not matter for displacement {DASH} only start and finish. Here the finishes are on opposite sides."],
      "Displacement has a size AND a direction: 10 m West and 10 m East are different."),
    q("l2_q_lap", "round_trip", 2, "",
      "You walk all the way round the track and stop at START. What is your displacement?",
      ["0 m", "40 m", "80 m"], 0,
      ["",
       "40 m is halfway round the path. You stopped at START, so the straight line from START is 0 m.",
       "80 m is the distance you would walk. Displacement only compares START and finish: the same place."],
      "Start and finish are the same place, so the displacement is 0 m.", difficulty=2),
    q("l2_c_path", "displacement_direction", 2, "",
      "Two students both stop at window 40. One walks 40 m along the track; the other walks a whole lap and then on "
      "to window 40 (120 m). Compare their displacements.",
      ["The same: about 28 m South-West", "The lap walker's is bigger", "The lap walker's is 120 m"], 0,
      ["",
       f"Displacement does not care about the path {DASH} both start at START and stop at window 40.",
       "120 m is the distance the lap walker travelled. Displacement is the straight line from START to window 40."],
      "Same start, same finish: the same displacement, about 28 m South-West.", difficulty=3),

    # ================ Level 3: Distance vs Displacement
    # ---- measurement, tier 1 (START -> 40, then on round to START)
    q("l3_q_far_distance", "compare", 3, "l3_far",
      "Distance walked?",
      ["20 m", "28 m", "40 m", "80 m"], 2,
      ["20 m is only the first side. You walked two sides: 20 m + 20 m.",
       "About 28 m is the straight line across (displacement), not the path you walked.", "",
       "80 m is the whole lap. You stopped halfway, at window 40."],
      "Two sides of 20 m: 40 m of distance.",
      field="distance", distance=40, displacement=28.3, direction="southwest"),
    q("l3_q_far_displacement", "compare", 3, "l3_far",
      f"Displacement {DASH} straight line from START?",
      ["0 m", "about 28 m", "40 m", "20 m"], 1,
      ["You are not back at START, so the straight line is longer than 0 m.", "",
       "40 m is the path you walked. The straight line cuts across the square, so it is shorter.",
       "20 m is one side. The straight line goes diagonally across the square."],
      "The straight line from START to window 40 cuts across the square: about 28 m South-West.",
      field="displacement", distance=40, displacement=28.3, direction="southwest"),
    q("l3_q_lap_distance", "round_trip", 3, "l3_lap",
      "Distance?",
      ["0 m", "40 m", "80 m"], 2,
      ["You did move! Distance counts every step: 4 sides of 20 m.",
       "40 m was halfway. You kept walking another 40 m back to START.", ""],
      "The whole lap: 4 sides of 20 m = 80 m of distance.",
      field="distance", distance=80, displacement=0, direction="none"),
    q("l3_q_lap_displacement", "round_trip", 3, "l3_lap",
      "Displacement?",
      ["0 m", "28 m", "80 m"], 0,
      ["", "28 m was the straight line at the far corner. Now you are back at START.",
       "80 m is the distance you walked. Start and finish are the same place."],
      "You are back at START: the straight line from START is 0 m.",
      field="displacement", distance=80, displacement=0, direction="none"),
    # ---- measurement, tier 2 (START -> 30 -> back to 10)
    q("l3_q_distance_2", "compare", 3, "l3_walk_2",
      "Distance walked?",
      ["10 m", "30 m", "50 m"], 2,
      ["10 m is the straight line from START (displacement). Distance counts the whole path: 30 m out + 20 m back.",
       "30 m is only the walk out. Walking back 20 m adds to distance too.", ""],
      "30 m out + 20 m back = 50 m of distance.",
      field="distance", distance=50, displacement=10, direction="west", difficulty=2),
    q("l3_q_displacement_2", "compare", 3, "l3_walk_2",
      f"Displacement {DASH} straight line from START?",
      ["0 m", "10 m", "about 22 m", "50 m"], 1,
      ["You are not back at START: window 10 is 10 m from it.", "",
       "About 22 m was the far point (window 30). You came back to window 10.",
       "50 m is the distance you walked. The straight line from START to window 10 is much shorter."],
      "You ended at window 10: 10 m West of START. 50 m of distance, but only 10 m of displacement.",
      field="displacement", distance=50, displacement=10, direction="west", difficulty=2),
    # ---- measurement, tier 3 (START -> 25 -> back to 5 -> 45)
    q("l3_q_distance_3", "compare", 3, "l3_walk_3",
      "Distance walked?",
      ["25 m", "40 m", "45 m", "85 m"], 3,
      ["25 m is the straight line from START (displacement). Distance adds every leg: 25 m + 20 m + 40 m.",
       "40 m is only the last leg (5 to 45). Add the first two legs too.",
       f"45 is where you ended along the track {DASH} but you walked back and forth. Add every leg: 25 m + 20 m + 40 m.", ""],
      "25 m out + 20 m back + 40 m out again = 85 m of distance.",
      field="distance", distance=85, displacement=25, direction="southwest", difficulty=3),
    q("l3_q_displacement_3", "compare", 3, "l3_walk_3",
      f"Displacement {DASH} straight line from START?",
      ["20 m", "25 m", "45 m", "85 m"], 1,
      ["20 m is one side. The straight line goes diagonally: 15 m West and 20 m South.", "",
       "45 m is the distance along the track to window 45, not the straight line.",
       "85 m is the distance you walked. Displacement is only the straight line from START to window 45."],
      "Window 45 is 15 m West and 20 m South of START: the straight line is 25 m, South-West. 85 m of distance, 25 m of displacement.",
      field="displacement", distance=85, displacement=25, direction="southwest", difficulty=3),
    # ---- concept pool
    q("l3_c_equal", "compare", 3, "",
      "When are distance and displacement the same size?",
      ["When you walk in a straight line without turning back", "Whenever you walk round a corner", "Never"], 0,
      ["", "Round a corner the path bends, so the straight line from START is shorter than the path.",
       f"They can be equal: walk straight to window 15 {DASH} 15 m of distance and 15 m of displacement."],
      "Only on a straight walk with no turning back is the path the same length as the straight line."),
    q("l3_c_lap", "round_trip", 3, "",
      "A runner runs 2 laps of this 80 m track and stops at START. What are the distance and the displacement?",
      ["160 m and 0 m", "0 m and 0 m", "160 m and 160 m"], 0,
      ["", "The runner did move: 2 laps of 80 m = 160 m of distance.",
       "160 m is the distance. The runner stopped at START, so the straight line from START is 0 m."],
      "Distance 2 x 80 m = 160 m; back at START, so the displacement is 0 m.", difficulty=2),
    q("l3_q_rule", "compare", 3, "",
      "Which is always true?",
      [f"Distance {GE} displacement", f"Displacement {GE} distance", "They are always equal"], 0,
      ["", "The straight line is the shortest way, so it can never be longer than the path you walked.",
       "They are equal only when you walk in a straight line without turning back. A full lap: 80 m vs 0 m."],
      "A straight line is the shortest way between two points, so distance is always at least as big as displacement.",
      difficulty=3),
]

ids = [x["id"] for x in Q]
assert len(ids) == len(set(ids))

bank_path = ROOT / "StudentData" / "distance_displacement" / "question_bank.json"
bank_path.write_text(json.dumps({"questions": Q}, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def cs(s):
    return '"' + s.replace("\\", "\\\\").replace('"', '\\"').replace("\n", "\\n") + '"'


def num(v):
    return f"{v}f"


lines = []
for x in Q:
    lines.append("            new NSBankQuestion {")
    lines.append(f"                id = {cs(x['id'])}, concept = {cs(x['concept'])}, level = {x['level']}, difficulty = {x['difficulty']}, kind = {cs(x['kind'])},")
    lines.append(f"                challenge = {cs(x['challenge'])}, when = {cs(x['when'])},")
    lines.append(f"                prompt = {cs(x['prompt'])},")
    lines.append("                options = new List<string> { " + ", ".join(cs(o) for o in x["options"]) + " }, correct = " + str(x["correct"]) + ",")
    lines.append("                optionFeedback = new List<string> { " + ", ".join(cs(o) for o in x["optionFeedback"]) + " },")
    lines.append(f"                explanation = {cs(x['explanation'])},")
    lines.append(f"                field = {cs(x['field'])}, distance = {num(x['distance'])}, displacement = {num(x['displacement'])}, direction = {cs(x['direction'])}, unit = {cs(x['unit'])}, tolerance = {num(x['tolerance'])}")
    lines.append("            },")

cs_text = """// <auto-generated> by Tools~/make_bank.py (same data as StudentData/distance_displacement/question_bank.json). </auto-generated>
using System.Collections.Generic;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>The game's built-in copy of the question bank, used when StudentData is missing or unreadable.</summary>
    public static class NSQuestionBankDefaults
    {
        public static List<NSBankQuestion> Create()
        {
            return new List<NSBankQuestion>
            {
""" + "\n".join("    " + l for l in lines) + """
            };
        }
    }
}
"""
cs_path = ROOT / "Assets" / "DistanceDisplacement" / "NumberSmash" / "Runtime" / "Levels" / "NSQuestionBankDefaults.cs"
cs_path.write_text(cs_text, encoding="utf-8")
print(len(Q), "questions written")
