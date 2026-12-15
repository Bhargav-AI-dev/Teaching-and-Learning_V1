# VR Kinematics | Teaching and Learning

Eleven Unity games explore how motion depends on where you measure from, how long you observe and which direction you call positive. Start with a simple question **Can you travel 10 metres and end up 0 metres from where you started?** Follow the same journey through a number line, a train ride and a graph.

## From check-in to the next lesson

```mermaid
flowchart TD
  A[Student check-in] --> B[Motion Lab assigns a concept]
  B --> C{Launch target}
  C -->|Editor| D[Unity gateway opens the scene]
  C -->|Quest| E[ADB starts the installed app]
  D --> F[Play the lesson]
  E --> F
  F --> G[Record attempts and answers in supported lessons]
  G --> H[Analyse performance by concept]
  H --> I[Validate the next lesson plan]
  H --> J[Summarise student and class progress]
  I -->|Next session| F
```

1. **Check in.** [Motion Lab](MotionLab/README.md) stores visits and assignments in local SQLite. The [module manifest](MotionLab/config/modules.json) translates the selected concept into a scene path or Android package and activity.
2. **Launch.** In Editor mode, Motion Lab writes `Library/MotionLab/request.json`. The [Editor gateway](Assets/Editor/MotionLab/MotionLabGateway.cs) opens the scene, enters Play mode and reports progress in `status.json`. A linked headset enables VR. Desktop play is available without one. Quest mode starts an already installed app over USB.
3. **Play and reflect.** Compare a prediction with the observed motion. In adaptive lessons, the game records attempts, failure reasons and quiz answers. The tutor uses that evidence to prepare the next session.

### How a session changes the next one

[Ten lessons](Agent/tutor_agent/modules/__init__.py) have a registered planner. Direction and Origin is a standalone introduction. Motion Lab tracks attendance and completion in `MotionLab/data/study.sqlite3`. Unity and the Python tutor exchange JSON under `StudentData/`.

| Stage | What happens | Evidence to inspect |
| --- | --- | --- |
| Load | Look up the roster ID and read the module’s previous plan and question bank. | `roster.json`, `<module>/question_bank.json` |
| Observe | Capture each run, the reason for a failed attempt and the answers to the final check. | `students/<id>/<module>/sessions/<time>.json` |
| Analyse | [Metrics](Agent/tutor_agent/core/metrics.py) combine level results and concept accuracy, giving more weight to recent evidence. | `profile.json` in the student’s module folder |
| Plan | The [planning graph](Agent/tutor_agent/core/graph.py) starts from module rules. With Foundry configured, a model can propose a structured decision. Validation checks limits, question choices and skipped levels. After three unsuccessful tries the rule-based plan takes over. | `plan.json` beside the profile |
| Review | Compare concepts across lessons. A skill rated struggling or developing in at least two modules becomes a shared teaching priority. | `students/<id>/summary.json` and `class_summary.json` |

**Example · Distance–Time Graph.** A learner can drive forward but misses the question about stopping. The game sends them back to practise the flat segment. For the next visit the tutor can adjust the course, speed limits, hints and questions. The road stays 80 m long and the graph still covers 20 s. This lesson keeps its bank directly under `StudentData/` and its sessions, profile and plan directly under `students/<id>/`.

**Example · Uniform Motion.** The plan can change challenge order, require two to four successful runs and allow zero to three hints per level. Unity checks each proposed challenge before presenting it. See the [module rules and data layouts](Agent/README.md).


## Gameplay

Each silent preview loops for nine seconds. Select it to open the full run with audio. The videos are 540p copies of the 4K, 60 fps recordings. GitHub may offer a download for larger files.


### 01 · Direction and origin

Choose zero and a positive direction on the number line before reading a position. Imagine a marker three metres to the right. If right is positive, the reading is +3 m. Reverse the axis and it becomes −3 m even though the marker stayed still.

[![Direction and origin gameplay](Docs/Gameplay/Direction_Origin.webp)](Docs/Gameplay/Direction_Origin.mp4)

[Full video · 3:48](Docs/Gameplay/Direction_Origin.mp4) · [Unity scene](Assets/Scenes/Direction_Origin.unity)

### 02 · Distance and displacement

Walk the square track in Number Smash VR and punch the numbered glass panels. First follow the odometer, then watch the blue arrow from START. The last challenge asks you to distinguish the two readings. Walk 5 m out and 5 m back and the odometer adds both legs, while the arrow returns to zero.

[![Distance and displacement gameplay](Docs/Gameplay/Distance_And_Displacement.webp)](Docs/Gameplay/Distance_And_Displacement.mp4)

[Full video · 3:56](Docs/Gameplay/Distance_And_Displacement.mp4) · [Unity scene](Assets/Scenes/Distance_And_Displacement.unity)

