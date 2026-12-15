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

## Gameplay

Each silent preview loops for nine seconds. Select it to open the full run with audio. The videos are 540p copies of the 4K, 60 fps recordings. GitHub may offer a download for larger files.

