# Research Data Parameters for Student Testing

What to record when testing students with the VR physics modules, so the results can be used for research.
The in-game session logs already cover most of the process data. The main gaps are the measures taken **outside**
the game and the context fields that let runs be compared fairly.

---

## What the logs already record

Source: `Assets/Game_Assets/StudentData/Runtime/StudentDataFiles.cs`

- **Per run (`ModuleAttempt`):** level, variant, success, failure reason, time spent preparing (`editSeconds`),
  edits, replays, pauses, whether a hint was shown, and module-specific named values.
- **Per quiz (`ModuleQuiz`):** question IDs, concepts, the answer chosen for each question, correctness, score, route.
- **Per session (`ModuleSessionLog`):** start/end time, status (ended / incomplete), starting level, plan ID.

This supports process analysis: learning curves, attempts to success, and which mistakes are common.

---

## 1. Learning outcomes (most important)

- **Pre-test, immediate post-test, and delayed post-test** (2–4 weeks later), given outside the game, using the same
  or parallel items. Without these, learning gains can't be shown. In-game quiz scores are confounded by practice on
  the same items.
- **A validated instrument** where one exists. For kinematics graphs, **TUG-K** (Test of Understanding Graphs in
  Kinematics) is the standard. Map its items to the module concept tags.
- **Transfer items:** problems that don't look like the game, to show understanding rather than skill at the game.
- **Misconception coding:** the `reason` codes (`too_fast`, `no_wait`, ...) already work as a misconception
  taxonomy. Document them as one.

## 2. Study design fields (missing from the logs)

- **Condition / group** (e.g. adaptive agent / fixed sequence / non-VR control). The biggest gap; store it on the session.
- **App build version, schema version, headset model, module version**, so results from different builds stay separable.
- **Agent provenance:** model ID, prompt or plan-generator version, and whether a teacher edited or overrode the plan
  (`teacherNote` exists, but there is no "was it modified" flag).
- **Facilitator ID and site / school**, if more than one person runs sessions.

## 3. Learner background (collected once per student)

- Age, grade, gender (optional, with "prefer not to say"), prior physics grade or teacher rating.
- Prior VR and gaming experience. These strongly affect performance and sickness.
- Math / graph-reading baseline. Prior knowledge is the strongest covariate.
- **Privacy:** use pseudonymous IDs only. Currently `studentName` is written into every session JSON. For a research
  export, strip it, keep the name ↔ ID key separately, and record consent / assent status.

## 4. Experience questionnaires (after each session or module)

| Construct | Standard instrument |
|---|---|
| Cybersickness | SSQ (Simulator Sickness Questionnaire), before and after |
| Cognitive load | Leppink scale (intrinsic / extraneous / germane) or NASA-TLX |
| Presence | IPQ or a short presence scale |
| Motivation / engagement | IMI (interest / enjoyment, perceived competence) |
| Usability | SUS (System Usability Scale) |
| Physics self-efficacy | Short pre/post scale |

Keep these short for school-age students. Picking 2–3 is better than using all of them.

## 5. Finer process data worth adding to the logs

- **Per-question quiz timing and answer changes.** Only the submit time is stored now; response time per item is very useful.
- **Confidence rating per quiz answer** (1–3). It separates guessing from misconceptions held with confidence.
- **Hint details:** when the hint appeared, and whether it was requested or automatic, not just a bool.
- **Interruptions:** headset removed, app lost focus, recentering, breaks. Log them as timestamped events
  (`VrSessionWatcher` may already detect some of these).
- **Performance and comfort signals:** average and minimum frame rate (low FPS predicts sickness), and session length
  before quitting.
- **Optional VR telemetry:** amount of head movement, gaze / attention targets (which object was looked at).
  Valuable but heavy, so log summaries, not per-frame data.

## 6. Qualitative data

- Short teacher observation notes per session.
- A 2–3 question student reflection ("What was confusing?").
- Brief interviews with a subsample to explain the numbers.

---

## Recommended minimum set

1. Pre / post / delayed test (TUG-K-based)
2. Condition / group
3. Build and agent version
4. Prior knowledge and VR experience
5. SSQ
6. One cognitive-load scale
7. The existing session logs, with per-question quiz timing added

---

## Implemented logging (session log schema 2)

Code: `Assets/Game_Assets/StudentData/Runtime/` (`StudentDataFiles.cs`, `SessionResearch.cs`, `ModuleSessionLogger.cs`),
the Distance Time Graph logger, and `Agent/tutor_agent/core/models.py`. Logs written before schema 2 still read; the new
fields are just empty.

### Recorded automatically in every module (no module code needed)

| Field | Where | Meaning |
|---|---|---|
| `context.appVersion`, `unityVersion`, `platform`, `deviceModel` | session | Build and device |
| `context.xrDevice`, `headset`, `refreshRate` | session | Filled once the headset is tracked |
| `context.studyId`, `site`, `facilitator` | session | From `StudentData/study.json` |
| `context.condition` | session | Roster entry's `condition`, else `study.json`'s |
| `context.planSource`, `planAgentModel`, `planAgentVersion`, `planTeacherEdited` | session | Provenance of the plan the session played |
| `comfort.avgFps`, `minFps`, `lowFpsSeconds` | session | FPS while focused; "low" is below 80% of the display rate (30 on desktop) |
| `comfort.focusLostSeconds`, `headsetOffSeconds` | session | Time away |
| `comfort.headMovedMeters`, `headTurnedDegrees` | session | Head movement (VR only) |
| `events[]`: `focus_lost`, `app_paused`, `headset_off`, `recenter`, `hint` | session | `atSeconds` and how long it lasted (`seconds`) |

### Recorded through module hooks

| Field | Where | Hook |
|---|---|---|
| `hintAtSeconds`, `hintRequested` | attempt | `logger.HintShown(requested)` |
| `itemSeconds`, `answerChanges` | quiz | `logger.QuestionShown(id)` / `QuestionsShown(ids)` and `AnswerPicked(id, option)` |
| `confidence` | quiz | `logger.Confidence(id, 1..3)`, asked only when `study.json` has `"askConfidence": true` (below) |

Modules wired: Distance Time Graph, Speed, Distance and Displacement, Equations of Motion, Non-Uniform Motion, Uniform
Motion, Velocity, Speed-Time Graph, Acceleration-Retardation. Rest and Motion has no quiz or hints, so it gets only the
automatic data. `-1` means "not measured".

### Confidence ratings (`"askConfidence": true`)

Off by default, so normal play is unchanged. When it's on, a recorded student (never a guest) is asked
**"How sure are you?"** with the answers *I guessed* (1), *Not sure* (2) and *I'm sure* (3). The question uses the
quiz's own answer buttons, so it works with each module's input (`ConfidenceAsk.cs`).

| Module | When it is asked |
|---|---|
| Speed, Distance and Displacement, Equations of Motion, Non-Uniform Motion, Velocity | After each answer, before its feedback (Distance and Displacement: only the bank's concept questions, the ones that are logged) |
| Distance Time Graph, Uniform Motion, Speed-Time Graph | All questions are on one panel: the first SUBMIT asks about each answer, and the second SUBMIT submits |
| Acceleration-Retardation | Not asked. Its questions are 10-second rescue and alert questions during a flight, and a pause would change the rescue. |

### Plan provenance (agent → `plan.json`)

`source` (llm / heuristic / default), `agentModel` (the `FOUNDRY_MODEL` deployment when the LLM decided),
`agentVersion` (`tutor_agent.__version__`), `agentHash` and `teacherEdited`.

**Teacher edits are detected automatically.** The agent stamps each plan with `agentHash`, a fingerprint of the file's
text (SHA-256 with JSON whitespace ignored, so re-indenting or Windows line ends don't count). If anyone changes the
file afterwards, the game records `planTeacherEdited: true` on the session, and the agent sees it on its next run (it
logs a warning when it replaces an edited plan). A teacher can still set `teacherEdited: true` by hand, for example on
a plan written from scratch.

### Study set-up files

`StudentData/study.json` (optional):

```json
{ "studyId": "pilot-2026", "site": "school-a", "facilitator": "f1", "condition": "adaptive", "askConfidence": true }
```

`roster.json`: give a student their own group with `"condition": "control"`.

### Research export (no names)

```
python -m tutor_agent export                                   # -> StudentData/research_export/
python -m tutor_agent export --pseudonymise --out D:/study/export
```

The export writes `students.csv`, `sessions.csv`, `attempts.csv`, `quiz_items.csv` and `events.csv`, with no student
names. `--pseudonymise` replaces ids with P001… and writes the key to `<out>_pseudonym_key.csv`, outside the export
folder.

Collected **outside** the game, as before: pre/post/delayed tests, background questionnaire, SSQ, cognitive load and
other scales, and consent.
