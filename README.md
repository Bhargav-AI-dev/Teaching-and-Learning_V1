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


## Run a lesson locally

1. Install Git LFS, Python 3.10+ for Motion Lab and [Unity 6000.5.5f1](ProjectSettings/ProjectVersion.txt). After cloning, run `git lfs pull` at the project root. Open the folder containing `Assets`, `Packages` and `ProjectSettings` in Unity Hub and let the import finish.
2. For a quick trial, open any scene linked below and press **Play**. For a tracked visit, start the local launcher from the repository root.

```powershell
cd MotionLab
python -m motionlab serve --open
```

3. At [local check-in](http://127.0.0.1:8765/), enter a student number. On the operator page choose **Save concepts**, then **Launch**. Mark the lesson **Completed** or **Incomplete** after play. If the launch fails, inspect the reported reason and use **Retry launch** to reuse that session.
4. To run the tutor locally, use a second PowerShell window at the project root. Add a test ID to `StudentData/roster.json` and use the same ID in the lesson. Replace `s01` below with that ID.

```powershell
cd Agent
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
.\.venv\Scripts\python.exe -m tutor_agent --no-llm plan s01
.\.venv\Scripts\python.exe -m tutor_agent show s01
.\.venv\Scripts\python.exe -m tutor_agent --no-llm watch
```

Leave the watcher running during play. After a session ends, check the session file and updated plan before relaunching. For a standalone Quest, configure the [installed app identifiers](MotionLab/README.md) and sync the device’s persistent StudentData folder with the tutor’s working copy. Keep student records and credentials private.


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


### 03 · Rest and motion

Watch two lifts from the landing, ride inside one, then compare the falling lift with the ground. Ask which separation changes. A rider can stay beside the same wall while moving relative to the landing. An incorrect answer triggers an explanation and replay before the final check.

[![Rest and motion gameplay](Docs/Gameplay/Rest_and_Motion.webp)](Docs/Gameplay/Rest_and_Motion.mp4)

[Full video · 1:30](Docs/Gameplay/Rest_and_Motion.mp4) · [Unity scene](Assets/Scenes/Rest_and_Motion.unity)

### 04 · Speed · Parcel Sort

Choose a conveyor speed and sort parcels into bins. One belt becomes two, then mixed colours make timing more important. For a parcel 6 m away on a belt moving at 2 m/s, you have 3 s to prepare. The final problems connect that timing to speed = distance ÷ time.

[![Speed · Parcel Sort gameplay](Docs/Gameplay/Speed.webp)](Docs/Gameplay/Speed.mp4)

[Full video · 2:12](Docs/Gameplay/Speed.mp4) · [Unity scene](Assets/Scenes/Speed.unity)

