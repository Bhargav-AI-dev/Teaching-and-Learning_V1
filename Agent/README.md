# Personalisation agent for the VR physics modules

The agent reads what a student did in a VR module and writes the plan for their **next** session in that
module. Each module decides what a plan can change. In Distance Time Graph, for example, it changes the courses,
the speed and time limits, the hints and the final questions.

The games and the agent talk only through JSON files in `StudentData/` (next to `Assets/`):

```
StudentData/roster.json                                  the class list, shared by every module
StudentData/<module>/question_bank.json                  the module's final-check questions
StudentData/students/<id>/<module>/sessions/<time>.json  written by the game: every run, why it failed, quiz answers
StudentData/students/<id>/<module>/plan.json             written by the agent, read by the game at session start
StudentData/students/<id>/<module>/profile.json          written by the agent: mastery per concept, plan history
StudentData/students/<id>/summary.json                   written by the agent: the student across every module
StudentData/class_summary.json                           written by the agent: the whole class in one table
```
Distance Time Graph, the first module, still uses the older layout without the `<module>` folder:
`StudentData/question_bank.json` and `StudentData/students/<id>/{plan.json, profile.json, sessions/}`.

## Set up (once)
```
cd Agent
python -m venv .venv
.venv\Scripts\python -m pip install -r requirements.txt
copy .env.example .env      # then fill in FOUNDRY_BASE_URL, FOUNDRY_API_KEY, FOUNDRY_MODEL
```
Put the class list in `StudentData/roster.json`. Ids may contain only letters, digits, `-` and `_`.

## Use
```
.venv\Scripts\python -m tutor_agent watch            # leave running: re-plans a student when a session ends
.venv\Scripts\python -m tutor_agent plan s01         # plan one student now, in every module
.venv\Scripts\python -m tutor_agent plan --all
.venv\Scripts\python -m tutor_agent -m dtg plan s01  # one module only (repeat -m for several)
.venv\Scripts\python -m tutor_agent show s01         # current plans, mastery, last rationales
.venv\Scripts\python -m tutor_agent summary s01      # the student across every module (summary.json)
.venv\Scripts\python -m tutor_agent summary --all    # every student, plus class_summary.json
.venv\Scripts\python -m tutor_agent modules          # the modules the agent knows
.venv\Scripts\python -m tutor_agent --no-llm plan s01   # rule-based planner, no API call
.venv\Scripts\python -m tutor_agent --data <copy of StudentData> demo   # made-up students to try it on
```
`demo` overwrites `roster.json` in the folder it is given, so point it at a copy.

## How it decides
The same small LangGraph runs for every module (`tutor_agent/core/graph.py`):
1. `load_context` reads the roster, the module's sessions, its question bank and the previous plan.
2. `analyze` (`core/metrics.py`, no LLM) computes each level's success, failure reasons, quiz accuracy per
   concept, and a recency-weighted mastery score per concept.
3. `decide`: the Foundry OpenAI model returns the module's decision as structured output. It sees the evidence,
   the previous plan, the question bank and the module's rule-based baseline.
4. `validate` checks the module's hard limits (the same ones the game checks), the question choice, and that no
   unmastered level is skipped. If a check fails, the errors go back to `decide`, up to 3 tries.
5. `fallback`: if the LLM never produces a valid plan, the agent uses the rule-based plan. A student with no
   sessions gets the game's standard plan without an LLM call.
6. `write_plan` writes `plan.json` and `profile.json` atomically.

**Report-only modules** (none at the moment; Rest and Motion was one until it became adaptive) skip all of this: their game reads no plan. `plan` and `watch` run
`core/report.py` instead, which analyses the sessions the same way and writes only `profile.json` with the mastery
and a teacher report (`report`: how many answers each level took per session, the mistakes made and a
`teacherNote`). No LLM is called.

Broken files never stop the agent. A malformed session, plan or roster entry is skipped with one warning, and
one student's failure does not stop `plan --all` or `watch`. A session the game left `in_progress` (it crashed)
counts as finished after an hour without changes.

## Code layout
```
tutor_agent/
  cli.py                     the commands above
  core/                      shared by every module
    models.py                the common file format: SessionLog, AttemptLog, QuizLog, Question, PlanBase, DecisionBase
    module.py                Module: what a module must provide
    store.py                 StudentData paths, reading and writing
    metrics.py               evidence and mastery; skip check
    questions.py             question-bank checks and question choice
    graph.py, prompts.py, llm.py
    report.py                the report-only path (no plan, no LLM)
    summary.py               the cross-module profile: summary.json and class_summary.json
  modules/
    __init__.py              the list of modules
    distance_time_graph/     models, rules (limits and a solver), heuristic, prompts, build, demo
    uniform_motion/          the same for Uniform Motion; rules.py mirrors UniformMotionChallengeValidator.cs
    velocity/, equations_of_motion/, non_uniform_motion/, acceleration_retardation/, speed/,
    distance_displacement/, speed_time_graph/   the same for those games
    rest_and_motion/         models, rules, heuristic, prompts, build, bank (question generator), report, demo
```

## Cross-module profile
`summary.json` puts one student's modules side by side (no LLM). Mastery is recomputed from the sessions, so it is
right even for a module that has not been planned yet. For each module it gives the sessions, minutes, mastery, band,
the concepts that need work and the latest teacher note. Across modules, each concept belongs to one shared skill
(`concept_themes` on each module, the skills listed in `core/summary.py` `THEMES`):
- reading motion graphs
- speed = distance / time
- direction and the reference point
- constant versus changing speed
- acceleration and the equations of motion

A skill that is weak (struggling or developing) in two or more modules is a **cross-module weakness**, which usually
needs teaching rather than more play. `focus` lists the 3 weakest concepts to work on next, one per module,
cross-module weaknesses first. `teacherNote` says this in a few sentences.

`plan` rewrites `summary.json` for the students it planned, always over every module even with `-m`. `plan --all` and
`watch` also rewrite `class_summary.json`: every student's band per module, and how many students are weak in
each skill, weakest skill first.

## Adding a module
1. Make `tutor_agent/modules/<key>/` with a `Module` subclass (see `core/module.py` and `distance_time_graph/__init__.py`):
   `levels`, `concepts`, `level_concepts`, `concept_themes` (the shared skill of each concept), a plan model and a decision model (subclasses of `PlanBase` and
   `DecisionBase`), `plan_errors` (the same limits the game enforces, including a check that each level can still
   be won), a rule-based `heuristic`, `default_plan`, `build_plan` and a `system_prompt` describing the game.
2. List its `MODULE` in `modules/__init__.py`.
3. Add `StudentData/<key>/question_bank.json`.
4. In the game, write session logs in the common format and read `plan.json`.
5. Add tests like `tests/test_distance_time_graph.py`.

## Tests
```
.venv\Scripts\python -m pytest tests
```
`tests/test_core.py` checks the core with a made-up module; `tests/test_distance_time_graph.py` checks the first module.

Distance Time Graph in Unity: run **Tools > Distance Time Graph > Validate**. It checks the failure reasons, the
plan rules, the solver (same numbers as these tests), how plans are cleaned up, the question bank and placeholders.
(**Build and Validate** regenerates `Assets/Scenes/Distance_Time_Graph.unity` from scratch; the personalisation
needs no scene rebuild.)

## Uniform Motion: what a plan controls
Per level: the challenges played and their order (curated or new; the game re-checks each with
`UniformMotionChallengeValidator` and drops any that fail), successes needed (2-4) and hints allowed (0-3).
Per session: the start level and generous tolerance. The game logs every attempt with its failure reason
(`wrong_time`, `wrong_marker`, `missed_hit`, `wrong_target`, `temporal_miss`, `timeout`), the challenge numbers and
the prediction, and the 3 quiz answers. Unity side: `Scripts/Runtime/Core/UniformMotionPlan.cs` and
`UniformMotionGameFlowController.cs`. The student comes from `CurrentStudent` (picked earlier in the run); a guest
plays the curated challenges and is not recorded.
## Velocity: what a plan controls
Per level: the challenges played and their order, and the successful runs needed (1-3). Level 1 (race): the finish
line, preset speeds and which train is on the far track. Level 2 (crossing): where each train starts (the crossing is
fixed). Level 3 (head-on): the start positions and the danger zone; each train must keep 30-80 m of track before the
zone, and a preset speed must leave room to brake. A planned challenge copies a curated variant (`base`, for the
scenery) and overwrites those values; the game re-checks it with `VelocityPlanValidator` and drops it if it fails. Per
session: the start level. The game logs every run with its failure reason (`wrong_answer`, `crossing_conflict`,
`collision`, `danger_zone`, `timeout`, `rail_end`, `wrong_direction`), the speeds set at START, timings, the Level 1
answer and the 3 quiz answers. Unity side: `Scripts/Runtime/Core/VelocityPlan.cs` and `VelocityGameFlowController.cs`.

## Equations of Motion: what a plan controls
Level 1 (assembly): whether the symbol card is open from the first board. Level 2 (escape room) and Level 3 (shooting
gallery): the numbers of every problem, 2-4 per problem type in play order (a wrong answer brings the type's next
problem). The game writes the wording from the numbers. Limits: multiples of 0.5, the upward ball still rising or at
the top, `u^2 + 2as` a perfect square. The game re-checks each problem with `EomPlanValidator`, and a type with
fewer than 2 playable problems keeps the standard ones. Per session: the start level and the 3 final questions
(one Q-V, one Q-D and one Q-N). The game logs every CHECK ALL (`rows_wrong`, rows right), every submitted answer
(`wrong_equation`, `sign_error`, `forgot_u`, `wrong_value`, plus the numbers, the typed value and the chosen
equation), every gallery shot (`wrong_equation`) and the quiz answers. Levels 2 and 3 are scored by the share of
correct answers, and the evidence lists mistakes per problem type. Unity side: `Runtime/Data/EomPlan.cs` and
`Runtime/Core/EomGameFlowController.cs`.
## Non-Uniform Motion: what a plan controls
The rides are physics setups checked by the editor simulation, so a plan never changes them. Per level it gives the
order of the level's three validated setups (`L1-A`... ; a replay after the final check takes the next, never the
one just ridden), a "what to watch" tip shown during the rides, and a suggested gate distance (5/10/20 m) and marker
time (1/2/3 s) that are marked on the choice panel (the student still picks). The final check is always built by the
game from the student's readings (`final_L1`-`final_L3`, right answer listed first), so `startLevel` is 0 and the
question ids are fixed. The rides are not graded: mastery comes from the final check. The game logs every ride
(spacing, number of gaps, shortest and longest gap, gaps in the Level 3 steady run, `stopped` when the ride was cut
short) and each final answer as its original option, which names the misconception (for example
`equal_spacing_means_uniform`). Unity side: `Runtime/Data/NumPlan.cs` and `Runtime/Core/NumGameFlowController.cs`;
progress is kept per student.
## Acceleration & Retardation: what a plan controls
The missions are validated by the editor simulation, so a plan never changes them. Per level it gives the order of the
level's missions (2 or more of `1A`-`1F`, `2A`-`2D`, `3A`-`3D`; each new attempt takes the next) and one tip on the
mission card: Level 1 `half` (the average speed is half of v), Level 2 `climb` (distance = target - hover), Level 3
`brake_early`, `ease_off` or `align`. Per session: the start level, and the order of the three rescue-question kinds
(`rescue_speed`, `rescue_average`, `rescue_distance`; the first failed attempt gets the first). There is no final
check: the rescue answers are logged as one-question quizzes, and mastery comes from the levels and those answers.
The game logs every attempt when it is decided (`fell_short`, `overshot`, `wrong_climb_speed`, `braked_too_late`,
`stopped_above_pad`, `hard_impact`, `off_pad`, `tilt_exceeded`, `timeout`) with the dial pick and the right answer,
whether a rescue answer saved it, whether a Level 2 climb was fixed in the alert, and the touchdown speed, offset and
tilt. The agent reads mistakes from the numbers (`used_final_as_average`: v = height / time; `used_total_height`: the
whole altitude divided by the time). Unity side: `Scripts/Data/ArPlan.cs` and `Scripts/Flow/ArFreePlayDirector*.cs`.
## Speed: what a plan controls
The student picks the belt speed before each run, and there is no time limit, so a plan never sets the speed. Per
level it gives the goal (boxes to collect: Level 1 3-8, standard 5; Level 2 4-12, standard 8; Level 3 6-16, standard
12), the lives (3-7, standard 5) and one tip on the level card: `slow_down` (a slower belt gives more time per box),
`speed_up` (0.8 m/s or faster earns +5 a box) or, in Levels 2 and 3, `colours`. Per session: the start level and the
3 final word problems (`w1`-`w7`, the game's built-in problems, in the bank with the concepts `speed_formula` and
`speed_decimals`). The game logs every run when it ends (`out_of_lives`, or `restarted` when the student left it) with
the speed picked, the goal and lives, boxes collected, missed, dropped and put in a wrong bin, and the final answers
(the option index of the speed chosen). Unity side: `Scripts/Runtime/SpeedPlan.cs` and `GameManager.cs`; unlocked
levels and best scores are kept per student.
## Distance & Displacement: what a plan controls
Number Smash VR (`Assets/DistanceDisplacement/NumberSmash`): the student walks a 20 m square track and punches
numbered windows (window number = metres from START; START -> 20 runs West, 20 -> 40 South). Always three levels
(1 distance, 2 displacement, 3 the difference), each: intro, walk + punch, measurement question(s), reveal, one concept
question, level complete. Each level has three walks (tiers); tier 1 is the original lesson:

| Level | tier 1 (easy) | tier 2 (medium) | tier 3 (hard) |
|---|---|---|---|
| 1 Distance | 15 -> 5 (25 m) | 25 -> 10 -> 20 (50 m) | 35 -> 15 -> 25 (65 m) |
| 2 Displacement | 20 -> 10 (10 m West) | 30 (22.4 m South-West) | 50 -> 35 (25 m South-West) |
| 3 Distance vs Displacement | 40, then on to START (40/28.3 m, 80/0 m) | 30 -> 10 (50 m vs 10 m) | 25 -> 5 -> 45 (85 m vs 25 m) |

A plan gives each level's `tier` (1-3; it fixes the walk and its measurement questions, which the plan also lists as
`walks` and `questions`), `questionIds` = the concept question of Level 1, 2 and 3 in that order (each from its
level's pool of three, difficulty 1-3: `l1_q_back`, `l1_c_odometer`, `l1_c_three_legs`; `l2_c_direction`, `l2_q_lap`,
`l2_c_path`; `l3_c_equal`, `l3_c_lap`, `l3_q_rule`) and the start level. The bank (23 multiple-choice questions,
generated by `Tools~/make_bank.py`) holds every tier's measurement questions (difficulty = tier) and the pools; every
wrong option names a misconception (`models.py WRONG_OPTIONS`). Rule-based planner: per level, the latest run answered
all right first try -> one tier up; at least half right -> same tier; fewer -> one tier down; not played -> tier 1.
The concept question targets a misconception shown in that level, else avoids last session's questions, with a
difficulty that follows mastery. A level is skipped only when it is strong at tier 3 (and the core skip check allows).
No plan, a guest or a bad plan: tiers 1/1/1 and `l1_q_back`, `l2_q_lap`, `l3_q_rule`. The game logs one attempt per
level (variantId = the walks, e.g. `l1_walk_2`, so the tier shows; values `tier`, `wrongWindows`, `questions`,
`firstTryRight`...) and one quiz per level with the first answers, under the plan's id. The plan's teacherNote says per
level the tier played, the score and where the next session goes. Unity side: `Runtime/Levels/NSPlan.cs` (reads and
repairs the plan like `rules.py`), `NSLevelData.cs` (the walks), `Core/NSSessionRecorder.cs` and `NSGameManager.cs`.
## Speed-Time Graph: what a plan controls
The game is `SpeedTimeGraphFree` (scene `Velocity_Time_Graph.unity`). Its variants are validated stories, so a plan
never changes their numbers. Per question (1 graph shape, 2 slope, 3 area) it gives:
- the order of the variants (2-4 of `1A`-`1D`, `2A`-`2D` or `3A`-`3D`; unlisted ones are not played);
- the failed runs allowed on a variant before the game moves on (2-5, standard 3);
- `hintAfter`: the failed runs before the first hint (0-3, standard 2; 3 means hints only when asked);
- one tip on the intro card: Question 1 `height_is_speed` or `end_at_zero`, Question 2 `slope_formula` or
  `brake_slope`, Question 3 `area_shapes`, `gate_and_zone` or `speed_limit`.

Per session: the start level (0 also plays the demo) and the final-check wording, one id per concept in the order
`slope_?`, `area_?`, `crossing_?` (a or b; a re-ask after a miss uses the other wording). The game logs every graded
run with its first failure (`shape_mismatch`, `speedup_slope`, `brake_slope`, `ends_moving`, `stopped_short`,
`passed_stop`, `speed_limit`, `gate_too_slow`, `zone_too_fast`, `too_late`...), the vehicle that failed, the hint
showing, the stop errors and the Question 2 prediction. It logs each final check with the option picked, which
names the misconception. Unity side: `Scripts/Logic/StgPlanRules.cs`, `Scripts/Runtime/StgPlanLoader.cs` and
`GameFlowManager.cs`.
## Rest and Motion: what a plan controls
The game (`Assets/Game_Assets/Rest_and_Motion`, scene `Rest_and_Motion.unity`) asks one question per level and
replays the level after a wrong answer. A plan changes, between sessions:
- a difficulty **tier** per level (1 = the game's standard scenario):
  - Level 1 (which lift moves?): 1 one lift rides 7 floors up and back; 2 it creeps up only 2 floors, slowly;
    3 both lifts start, one stops after a one-floor hop: which is in motion NOW?
  - Level 2 (ride the lift): the reference asked about: 1 the lift (at rest); 2 the building (in motion); 3 either,
    picked afresh for every question
  - Level 3 (free fall): 1 relative to the ground (both moved); 2 relative to the lift (the building moved);
    3 either, picked afresh
- `startLevel` (a level is skipped only when mastered and passed first time at tier 3)
- 3 concept questions asked after Level 3, from `StudentData/rest_and_motion/question_bank.json` (3 options each,
  difficulty 1-3; each names the misconception it catches)

Every answer is an attempt: `variantId` names the scenario (`lift_a`/`lift_b`, `short_*`, `stop_*`, `ride`,
`ride_building`, `fall`, `fall_lift`), values `answer`, `tier`, `wording`, `watchSeconds` (Level 1), `floors`
(Level 2). Wrong answers: `picked_still_lift`, `picked_stopped_lift`, `moving_with_lift`,
`still_relative_to_building`, `lift_only`, `person_only`, `person_moves_in_lift`, `nothing_moved`. The concept
questions are logged as a final check. Mastery per level is 1/n for n answers (0.6) plus the concept questions (0.4).

Rule-based plan: per level, on the last session that played it, right first time -> one tier up, right on the second
answer -> same tier, more -> one tier down (1-3). Concept questions: weakest concept first (two of it when it is
struggling and another is strong), questions on the student's own mistakes first, difficulty following mastery, the
last check's questions avoided. The teacher note (in the plan) keeps the report: levels that needed retries, the most
common mistake and the tiers for the next session; `report()` (tiers reached, mistakes) is still available to
`core/report.py`.

No plan, a guest or an unreadable plan: tier 1 everywhere from Level 1 and no concept questions (the game as it
was). The questions live in `modules/rest_and_motion/bank.py`, which generates both the JSON bank and the game's
built-in copy (`Scripts/Plan/RestMotionQuestionBank.cs`): `python -m tutor_agent.modules.rest_and_motion.bank`
(a test fails while either is stale). Unity side: `Scripts/Plan/RestMotionPlan.cs` (plan + loader, the C# copy of
`rules.py`), `Scripts/Plan/RestMotionRules.cs` (the tiers), `Scripts/ElevatorVRLesson.cs`; EditMode tests in
`Tests/EditMode` (in an open Editor: create `Temp/RestAndMotionTests/tests_edit.txt`, the result appears in
`tests_edit_result.txt`).
## Distance Time Graph: what a plan controls
- the course distances and times for each level
- rules for each level: `maxSpeed`, `finishBy`, `maxPoints`
- hint switches, and a hint sentence shown after N failures
- `startLevel`, and which alternate course to pick after a failure
- 3 preferred final questions (the game sizes the final check itself: more, harder questions on the levels the
  student failed in that session)

**Fixed:** the 0-20 s / 0-80 m graph and road, and the rule after the final check (each missed question sends only
its own level back for practice).

**Question bank:** questions may use `{L1.goal}`, `{L2.waitPad}`, `{L3.back}` and similar placeholders. The game
fills these with the student's own course numbers. The full list is in
`tutor_agent/modules/distance_time_graph/rules.py` (`TEMPLATE_KEYS`).

**Unity side:** `Assets/Game_Assets/DistanceTimeGraph/Scripts/`:
- `Logic/SessionPlan.cs`, `SessionLog.cs`, `QuestionBank.cs`: the JSON files (field names match `models.py`)
- `Logic/PlanValidator.cs`: the C# copy of `rules.py`
- `Runtime/StudentStore.cs`, `SessionLogger.cs`, `StudentPicker.cs`: the StudentData folder, the session log and the picker
- `Runtime/GameFlowManager.cs`: wires it all in

The game finds `StudentData` at:
- the `DTG_STUDENT_DATA` environment variable, if set
- otherwise, in the Editor, next to `Assets/`
- otherwise, in a desktop build, next to the executable
- otherwise, on Quest/Android, `Application.persistentDataPath/StudentData`. Copy `roster.json` and
  `question_bank.json` there, and point `--data` at a synced copy.