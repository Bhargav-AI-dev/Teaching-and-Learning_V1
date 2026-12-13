# Teaching and Learning · VR kinematics

What changes when a learner walks back to the starting point? The distance keeps growing, but the displacement returns to zero. This Unity project lets students explore questions like this in VR, then connect their movements to measurements, graphs and equations.

[Watch the lessons](#lesson-recordings) · [Run the project](#run-the-project) · [Motion Lab](MotionLab/README.md) · [Personalisation](Agent/README.md)

## Lesson recordings

Select a frame or title to open the MP4. GitHub stores the [15 original recordings](Recordings/) in Git LFS. If playback is unavailable, use **Download raw file** on the video page.

| Preview | Lesson | What to look for |
| --- | --- | --- |
| [<img src="Docs/Walkthroughs/Direction_Origin-preview.jpg" width="190" alt="Direction and origin">](Recordings/Direction_Origin.mp4) | [Direction and origin](Recordings/Direction_Origin.mp4) | Choose zero and a positive direction, then read the sign of each position. |
| [<img src="Docs/Walkthroughs/Direction-and-Distance-preview.jpg" width="190" alt="Direction and distance">](Recordings/Direction%20and%20Distance.mp4) | [Direction and distance](Recordings/Direction%20and%20Distance.mp4) | Compare the length of a move with its direction. |
| [<img src="Docs/Walkthroughs/Distance_And_Displacement-preview.jpg" width="190" alt="Distance and displacement">](Recordings/Distance_And_Displacement.mp4) | [Distance and displacement](Recordings/Distance_And_Displacement.mp4) | Trace a route and compare its length with the arrow joining its endpoints. |
| [<img src="Docs/Walkthroughs/Motion-preview.jpg" width="190" alt="Motion">](Recordings/Motion.mp4) | [Motion](Recordings/Motion.mp4) | Track how position changes over time. |
| [<img src="Docs/Walkthroughs/Rest_and_Motion-preview.jpg" width="190" alt="Rest and motion">](Recordings/Rest_and_Motion.mp4) | [Rest and motion](Recordings/Rest_and_Motion.mp4) | Switch reference frames and decide which objects are moving. |
| [<img src="Docs/Walkthroughs/Speed-preview.jpg" width="190" alt="Speed">](Recordings/Speed.mp4) | [Speed](Recordings/Speed.mp4) | Divide the total distance by the elapsed time. |
| [<img src="Docs/Walkthroughs/Velocity-preview.jpg" width="190" alt="Velocity">](Recordings/Velocity.mp4) | [Velocity](Recordings/Velocity.mp4) | Reverse direction and watch the sign of velocity. |
| [<img src="Docs/Walkthroughs/Unfirom_Motion-preview.jpg" width="190" alt="Uniform motion">](Recordings/Unfirom_Motion.mp4) | [Uniform motion](Recordings/Unfirom_Motion.mp4) | Compare the distances covered in equal time intervals. |
| [<img src="Docs/Walkthroughs/Non_Unifrom_Motion-preview.jpg" width="190" alt="Non-uniform motion">](Recordings/Non_Unifrom_Motion.mp4) | [Non-uniform motion](Recordings/Non_Unifrom_Motion.mp4) | Find intervals where the same amount of time produces different distances. |
| [<img src="Docs/Walkthroughs/Distance_Time_Graph-preview.jpg" width="190" alt="Distance–time graph">](Recordings/Distance_Time_Graph.mp4) | [Distance–time graph](Recordings/Distance_Time_Graph.mp4) | Compare steep, shallow and horizontal segments. |
| [<img src="Docs/Walkthroughs/Speed-time-graph-preview.jpg" width="190" alt="Speed–time graph">](Recordings/Speed%20time%20graph.mp4) | [Speed–time graph](Recordings/Speed%20time%20graph.mp4) | Use the area under the curve to recover the distance travelled. |
| [<img src="Docs/Walkthroughs/Velocity_time_graph-preview.jpg" width="190" alt="Velocity–time graph">](Recordings/Velocity_Time_Graph.mp4) | [Velocity–time graph](Recordings/Velocity_Time_Graph.mp4) | Read acceleration from the slope. |
| [<img src="Docs/Walkthroughs/Velocity-time-graph-preview.jpg" width="190" alt="Velocity–time graph · extended">](Recordings/Velocity%20time%20graph.mp4) | [Velocity–time graph · extended](Recordings/Velocity%20time%20graph.mp4) | Compare areas above and below zero to find net displacement. |
| [<img src="Docs/Walkthroughs/Acceleration_Retardation-preview.jpg" width="190" alt="Acceleration and braking">](Recordings/Acceleration_Retardation.mp4) | [Acceleration and braking](Recordings/Acceleration_Retardation.mp4) | Watch how velocity changes when acceleration opposes the motion. |
| [<img src="Docs/Walkthroughs/Equations_of_Motion-preview.jpg" width="190" alt="Equations of motion">](Recordings/Equations_of_Motion.mp4) | [Equations of motion](Recordings/Equations_of_Motion.mp4) | Relate initial velocity, acceleration and time to the final velocity. |

## From check-in to the next lesson

```mermaid
flowchart TD
    A[Student checks in] --> B[Motion Lab operator selects a lesson]
    B --> C[(Local study database)]
    B --> D{Launch target}
    D -->|Editor| E[Unity gateway opens the scene]
    D -->|Quest| F[ADB starts an installed APK]
    E --> G[Practice and assessment]
    F --> G
    E --> H[Live view and local recording]
    G -->|Supported modules| I[Session JSON]
    I -->|Available on the PC| J[Python tutor]
    J --> K[Student and class summaries]
    J -->|Adaptive modules| L[Next lesson plan]
    L -->|Next session| G
```

1. **Check in.** The operator selects a student visit and lesson in [Motion Lab](MotionLab/README.md). The [module manifest](MotionLab/config/modules.json) maps each lesson to its Unity scene.
2. **Run the activity.** In Editor mode, the [gateway](Assets/Editor/MotionLab/MotionLabGateway.cs) opens the scene and reports launch status. Quest mode requires an installed APK and a verified package and activity. It does not automatically copy session files to the PC.
3. **Review the attempt.** Supported lessons save attempts and quiz answers in [StudentData](StudentData/README.md). The tutor reads local session files, updates profiles and prepares the next plan where supported. For example, Distance–Time Graph can change the course, time limit, hints and final questions.

The study database, individual reports and student recordings stay local. The videos above come from the separate demonstration folder.

## Run the project

Install Git LFS and Unity **6000.5.5f1** through Unity Hub.

```powershell
git lfs install
git clone https://github.com/bhargavm-iiits/Teaching-and-Learning_V1.git
cd Teaching-and-Learning_V1
git lfs pull
```

Open the cloned folder containing `Assets`, `Packages` and `ProjectSettings` in Unity Hub. Allow packages to restore. Open [Direction and Origin](Assets/Scenes/Direction_Origin.unity) and press **Play**. For headset testing, connect the headset and enable its OpenXR runtime.

For a managed session, run `.\MotionLab\start.ps1` from the repository root. Open [check-in](http://127.0.0.1:8765/) and the [operator console](http://127.0.0.1:8765/operator). Check [recording and launch settings](MotionLab/config/settings.json) before starting. Editor recording and live view default to on.

For adaptive practice, follow the [tutor setup](Agent/README.md) and run `.venv\Scripts\python -m tutor_agent watch` from `Agent` in a separate terminal.

## Unity scenes

| # | Scene File | Concept Covered | Pedagogical Objective |
|---|---|---|---|
| **1** | [`Direction_Origin.unity`](Assets/Scenes/Direction_Origin.unity) | Direction & Coordinate Origin | Understanding reference points $(x=0)$, positive/negative orientation, and position measurement. |
| **2** | [`Distance_And_Displacement.unity`](Assets/Scenes/Distance_And_Displacement.unity) | Distance vs. Displacement | Scalar total path length vs. vector shortest path between initial and final coordinates. |
| **3** | [`Rest_and_Motion.unity`](Assets/Scenes/Rest_and_Motion.unity) | Reference Frames (Rest & Motion) | Elevator ride simulation demonstrating that state of motion depends entirely on the chosen observer reference frame. |
| **4** | [`Speed.unity`](Assets/Scenes/Speed.unity) | Speed (Scalar Rate) | Rate of change of distance, instantaneous vs. average speed, and digital/analog speedometer readouts. |
| **5** | [`Velocity.unity`](Assets/Scenes/Velocity.unity) | Velocity (Vector Rate) | Rate of change of displacement with explicit directional heading and signed vector indicators. |
| **6** | [`Distance_Time_Graph.unity`](Assets/Scenes/Distance_Time_Graph.unity) | Distance–Time Graphs | Real-time plotting where slope represents speed; linear vs curved slopes for uniform vs non-uniform motion. |
| **7** | [`Velocity_Time_Graph.unity`](Assets/Scenes/Velocity_Time_Graph.unity) | Velocity–Time Graphs | Interactive graph plotting where slope $\frac{\Delta v}{\Delta t}$ equals acceleration, and area equals displacement. |
| **8** | [`Unfirom_Motion.unity`](Assets/Scenes/Unfirom_Motion.unity) | Uniform Motion | Motion covering equal distances in equal intervals of time with constant velocity and zero acceleration. |
| **9** | [`Non_Unifrom_Motion.unity`](Assets/Scenes/Non_Unifrom_Motion.unity) | Non-Uniform Motion | Variable speeds and accelerations along curved circuits and elevation changes. |
| **10** | [`Acceleration_Retardation.unity`](Assets/Scenes/Acceleration_Retardation.unity) | Acceleration & Retardation | Positive acceleration (speeding up) vs negative acceleration / retardation / deceleration (braking). |
| **11** | [`Equations_of_Motion.unity`](Assets/Scenes/Equations_of_Motion.unity) | Equations of Motion | Numerical validation of Newton's kinematic formulas ($v = u + at$, $s = ut + \frac{1}{2}at^2$, $v^2 = u^2 + 2as$). |

---

## 🥽 VR Interaction & Controls

### Hardware Support
- **XR Runtime:** OpenXR
- **Target Devices:** Meta Quest 2 / 3 / Pro (Link / AirLink), HTC Vive, Valve Index, Windows Mixed Reality
- **Desktop Simulation:** XR Device Simulator enabled for development without headset hardware

### Controls Overview
| Action | VR Controllers | XR Device Simulator (Desktop) |
|---|---|---|
| **Look / Aim** | Head Tracking (HMD) | Mouse Right-Click + Drag |
| **Interact / Select** | Trigger / Grip / Poke Interactor | Space / Left-Click |
| **Locomotion** | Primary Thumbstick / Teleport Ray | WASD Keys |
| **Turn** | Secondary Thumbstick (Snap / Smooth) | Q / E Keys |
| **Reset / Menu** | Menu Button (Left Controller) | Tab / Esc |


## 👤 Author & Maintainer
- **Author:** Bhargav
- **Email:** `bhargav.m23@iiits.in`
- **Institution:** Indian Institute of Information Technology, Sri City (IIIT Sri City)
