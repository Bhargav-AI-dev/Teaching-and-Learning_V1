# Motion Lab

Local check-in and lesson launcher for the kinematics VR study. Runs only on this laptop (`127.0.0.1`) and stores
everything in `data/study.sqlite3`. It launches lessons in one of two ways, set by `launchTarget` in `config/settings.json`:

- **`"editor"` (current):** opens the lesson's scene in the **Unity Editor on this PC** and enters Play mode. If Unity
  is closed, Motion Lab starts it with this project first. The project's `VrAutoStart` starts VR when a Quest is on
  Quest Link / Air Link; otherwise the scene runs on the desktop.
- **`"quest"`:** opens lesson APKs **already installed** on a USB-connected Meta Quest with
  `adb -s <serial> shell am start -W -n <package>/<activity>`. It does not build or install APKs.

### How the Unity Editor launch works

`Assets/Editor/MotionLab/MotionLabGateway.cs` runs inside the Editor. Motion Lab writes
`Library/MotionLab/request.json` (`{id, scene, studentId, sessionId, recordingPath, liveView, …}`). The gateway opens that scene and enters Play mode, then answers in
`Library/MotionLab/status.json` (`opening` → `entering_play` → `playing`, or `failed` with the reason). While the Editor
runs, the gateway refreshes `Library/MotionLab/editor.json` every second.

- **Unity closed:** Motion Lab starts `Unity.exe -projectPath <project>`. The request waits until the project has
  loaded (up to `editorStartTimeoutSeconds`, 900 by default).
- **Unity open:** the scene opens within seconds. If another scene is playing, Unity leaves Play mode first. If the
  open scene has unsaved changes, Unity asks before switching; it never discards them.
- **Status:** the button shows **Starting…** until Unity reports Play mode, then the session shows **Launched**.
- **Failures:** a Unity failure or timeout shows the reason and **Retry launch**.

No dependencies beyond Python 3.10+ (standard library + SQLite).

## Start

```powershell
cd D:\Unity\Teaching_And_Learning_v1\Teaching_And_Learning\Teaching_And_Learning\MotionLab
powershell -ExecutionPolicy Bypass -File start.ps1          # starts the server and opens the check-in page
# or, with a specific Python:
C:\Users\Ashutosh\miniconda3\python.exe -m motionlab serve --open
```

- Check-in: http://127.0.0.1:8765/
- Operator: http://127.0.0.1:8765/operator
- Stop: `Ctrl+C` in the server window.

## How a visit works

1. **Check-in page**: the student ID is always `student` + a number the operator types (e.g. `student7`). Add the
   date (today by default) and the place (`IIIT` by default). A number that already exists is a returning student; a new
   number creates the student. Checking the same student in twice on the same day and place reuses that visit.
2. **Operator page** (opens automatically after check-in): tick the **concepts** this student will do and press
   **Save concepts**. Concepts are fixed per student and kept for their later visits.
3. For the visit, press **Launch** next to each concept. Then mark it **Completed** or **Incomplete** once the student
   finishes. A failed launch shows the reason and a **Retry launch** button that reuses the same session.

## Setup

- **Default place**: `config/study.json` → `defaultPlace` (currently `IIIT`). The operator can change it per visit.
- **Export columns**: `config/study.json` → `export.columns` (allowed names below). `includeStudentId: false` removes
  student IDs from the CSV.
- **Headset**: Quest in Developer Mode, USB cable to this laptop, accept *Allow USB debugging* in the headset
  (tick *Always allow from this computer*). Optional: pin the headset with `questSerial` in `config/settings.json`
  (see `python -m motionlab devices`).
- **Concepts**: in editor mode a concept can be launched when its `unityScene` (in `config/modules.json`) exists in the
  project. In Quest mode it also needs the real Android package and launch activity (next section). A concept that
  cannot launch can still be assigned to a student.

## Module manifest: `config/modules.json`

One entry per concept: stable `id`, display `label`, Unity scene, `pilot` flag, and the Android `package` + `activity`.
A concept is **unavailable** while `package`/`activity` are null, or when the headset reports the APK is not installed.
The browser only ever sends a concept ID; package, activity and all ADB arguments come from this file.

Fill an entry from evidence, not guesswork:

```powershell
# from the built APK (uses aapt from Unity's Android SDK; records the APK's SHA-256)
python -m motionlab inspect-apk C:\path\to\DirectionOrigin.apk --module direction_origin --write

# or from the app already installed on the connected headset (Android resolves the launch activity)
python -m motionlab inspect-device --package <package.from.your.build> --module direction_origin --write
```

Leave out `--write` for a dry run. Restart the server after editing the manifest.

## API

All POSTs need `Content-Type: application/json` and must come from the Motion Lab page (Host/Origin are checked).

| Method | Path | Purpose |
|---|---|---|
| GET | `/api/status` | laptop date, default place, headset state, concept availability |
| POST | `/api/checkin` | `{"studentNumber": 7, "visitDate": "2026-11-24", "place": "IIIT"}` |
| GET | `/api/students` | all students with visit and concept counts |
| GET | `/api/students/student7` | one student: fixed concepts, visits, sessions |
| POST | `/api/students/student7/concepts` | `{"moduleIds": ["direction_origin", "speed"]}` replaces the student's concepts |
| POST | `/api/vr/launch` | `{"visitId": 1, "moduleId": "direction_origin"}`; retry with `{"sessionId": 3}`; `{"moduleId": "…"}` alone launches without a student |
| GET | `/api/sessions?studentId=&date=&place=&moduleId=&status=` | all sessions, filtered |
| POST | `/api/sessions/<id>/completion` | `{"status": "completed" \| "incomplete" \| "pending", "note": ""}` |
| POST | `/api/exports` | write CSV to `data/exports/` |

```powershell
Invoke-RestMethod http://127.0.0.1:8765/api/vr/launch -Method Post -ContentType application/json -Body '{"visitId": 1, "moduleId": "direction_origin"}'
```

A launch for a visit only works for concepts fixed for that student.

- **Editor mode:** returns `202` with code `starting`. Poll `GET /api/sessions/<sessionId>` until `launch_status` is
  `launched` or `failed`. Error codes: `scene_not_found`, `unity_not_found`, `unity_failed`, `unity_timeout`,
  `unity_replaced`.
- **Quest mode:** result codes are `launched`, `headset_disconnected`, `configured_headset_missing`,
  `headset_unauthorized`, `headset_offline`, `multiple_devices`, `module_not_configured`, `apk_not_installed`,
  `launch_failed`, `adb_timeout`, `adb_not_found`, `adb_failed`.

## Student folders: `StudentData/students/student_01/` …

The operator types a number; the student ID is `student_` + the number with at least two digits (`1` → `student_01`,
`12` → `student_12`, `100` → `student_100`). Each check-in creates the student's folder in the Unity project's
`StudentData/students/` (setting `studentDataPath` overrides the location) and adds the ID to `StudentData/roster.json`.

- **Unity's data:** Launch passes the student ID to Unity (`MotionLabGateway` →
  `Assets/Game_Assets/StudentData/Runtime/MotionLabStudent.cs`). The lesson skips "Who is playing?" and writes its own
  results to `StudentData/students/<id>/<module>/sessions/*.json`: levels, failure reasons, quiz answers and timing,
  comfort (FPS, head movement), interruptions. All 11 lessons record this, including Direction & Origin
  (`ConceptFlow.cs`, module key `direction_origin`).
- **Motion Lab's data:** Motion Lab keeps `StudentData/students/<id>/motionlab.json` up to date (visits with date and
  place, fixed concepts, every launch, completion status), next to Unity's files.

## Live view & recordings (editor mode only)

Both use Unity's **Game view**, which mirrors what the headset shows over Quest Link. In Quest mode (`launchTarget:
"quest"`) neither is available: the operator page says so and nothing else changes.

- **Recordings:** every lesson launched **for a student** (Launch / Retry launch on the operator page) is recorded to
  `StudentData/students/<student_id>/recordings/<module>/<YYYYMMDD-HHMMSS>_session<sessionId>.mp4` (H.264 MP4, no
  audio). Recording starts once Unity reports the lesson playing and the file is finished when Play mode ends or a newer
  launch replaces it. Launches without a student (guests) are not recorded. `StudentData/students/` is git-ignored.
  Motion Lab picks the path and passes it to Unity in `request.json` (`recordingPath`, `sessionId`);
  `Assets/Editor/MotionLab/MotionLabRecorder.cs` (Unity Recorder) reports progress per launch in
  `Library/MotionLab/recordings/<requestId>.json` (newest 50 kept) and the latest in `Library/MotionLab/recording.json`.
  Motion Lab stores the latest result on the session (`recording_path`, `recording_status`, `recording_bytes`,
  `recording_message`) and lists the session's files in the student's `motionlab.json`. A video cut off by a script
  reload or an Editor crash is reported as `failed`; if Unity stays closed or out of Play mode for 20 seconds while a
  session still says `recording`, Motion Lab marks it `failed` ("Unity stopped before the video was finished").
  Recordings and the live stream refuse requests that another website embeds (`Sec-Fetch-Site: cross-site`).
- **Live view:** while a lesson launched from Motion Lab plays (student or guest),
  `Assets/Editor/MotionLab/MotionLabLiveView.cs` writes a small JPEG of the Game view to `Library/MotionLab/live/frame.jpg`.
  The operator page shows it under **Live view** (only on this laptop; the server stays on `127.0.0.1`), with a red
  **● REC** badge while a recording runs, and a **Full screen** button. The student's videos are listed under
  **Recordings** with a player.

Settings (`config/settings.json`):

| Setting | Default | Meaning |
|---|---|---|
| `recordGameplay` | `true` | record student launches |
| `recordingFps` | `30` | frames per second written to the video (5–60) |
| `recordingMaxWidth` | `1280` | largest video width; the Game view's aspect ratio is kept (320–3840). The height is never below 720, so a wide Game view can come out wider than this. Lower costs the PC less while it renders the headset |
| `liveView` | `true` | send the live picture to the operator page |
| `liveViewFps` | `10` | live pictures per second (1–30) |
| `liveViewWidth` | `960` | live picture width in pixels (160–1920) |

| Method | Path | Purpose |
|---|---|---|
| GET | `/api/students/student_07/recordings` | the student's videos: `moduleId, file, sizeBytes, createdAt, sessionId, url, recording` |
| GET | `/api/recordings/student_07/<module>/<file>.mp4` | the video, with HTTP Range (206/416) so the player can seek |
| GET | `/api/live/status` | `{available, reason, playing, fps, ageMs, recording: {state, studentId, moduleId, startedUnix}}` |
| GET | `/api/live/stream` | MJPEG stream (`multipart/x-mixed-replace`) of the live picture; closes after 30 minutes |

## Data: `data/` (git-ignored, created at startup)

`data/study.sqlite3`:
- `students`: `student_id` (`student` + the operator's number), `number`, `created_at`. No names, no ages.
- `visits`: one check-in: student, date (`YYYY-MM-DD`), place.
- `student_concepts`: the concepts the operator fixed for each student.
- `sessions`: one concept in one visit: `launch_status` (Android: `not_attempted`, `launched`, `failed`) and,
  separately, `study_status` (`pending`, `completed`, `incomplete`; set by the operator). Editor mode adds the latest
  gameplay recording: `recording_path`, `recording_status` (`requested`, `recording`, `saved`, `failed`, `off`),
  `recording_bytes`, `recording_message` (added automatically to older databases).
- `launch_attempts`: one row per launch request: time, outcome, error code and message, headset serial and model,
  component, raw `am start` output.

`data/exports/motionlab-sessions-<timestamp>.csv`: allowed export columns are `session_id, visit_id, student_id,
session_date, place, module_id, module_label, created_at, launch_status, launch_attempts, last_launch_at,
study_status, completed_at, completion_source, completion_note`.

## Tests

```powershell
python -m unittest discover -s tests -t .     # mocked ADB, HTTP API, SQLite, and the real pages in headless Edge/Chrome
```
