"""Opening a lesson in the Unity Editor on this PC, through Assets/Editor/MotionLab/MotionLabGateway.cs.

Motion Lab writes Library/MotionLab/request.json; the gateway opens the scene, enters Play mode and answers in
status.json, and keeps editor.json fresh while the Editor runs. If the Editor is closed, Motion Lab starts it with
-projectPath and the gateway picks the request up once the project has loaded.

The request also says whether to record the Game view (recordingPath, empty = no recording) and whether to stream it
to the operator page. Assets/Editor/MotionLab/MotionLabRecorder.cs reports the recording in recording.json;
MotionLabLiveView.cs writes live/frame.jpg and live/live.json while Play mode runs.
"""
import json
import os
import re
import secrets
import subprocess
import time
from pathlib import Path
from typing import Callable

HEARTBEAT_FRESH_SECONDS = 5
REPORTS_KEPT = 50          # MotionLabRecorder keeps this many per-launch recording reports
_REQUEST_FILE_RE = re.compile(r"^[A-Za-z0-9_-]{1,64}\.json$")
FINAL_STATES = ("playing", "failed")


class UnityEditorLauncher:
    def __init__(self, project: Path, editor: str | None, popen: Callable = subprocess.Popen, clock: Callable = time.time):
        self.project = Path(project).resolve()
        self.editor = editor
        self.popen, self.clock = popen, clock
        self.dir = self.project / "Library" / "MotionLab"

    # ------------------------------------------------------------------ state
    def _read(self, name: str) -> dict | None:
        try:
            return json.loads((self.dir / name).read_text(encoding="utf-8-sig"))
        except (OSError, ValueError):
            return None

    def editor_locked(self) -> bool:
        """True while a Unity Editor has this project open: it holds Temp/UnityLockfile exclusively."""
        lock = self.project / "Temp" / "UnityLockfile"
        if not lock.exists():
            return False
        try:
            with open(lock, "a"):
                return False           # a leftover file from an Editor that has closed
        except PermissionError:
            return True
        except OSError:
            return False

    def state(self) -> dict:
        """ready: the gateway answers. busy: Unity has the project open but is loading or showing a dialog.
        closed: no Editor; one will be started on launch. not_found: closed and Unity.exe is missing."""
        beat = self._read("editor.json")
        if beat and self.clock() - float(beat.get("updatedUnix", 0)) <= HEARTBEAT_FRESH_SECONDS:
            scene = beat.get("activeScene") or ""
            playing = bool(beat.get("playing"))
            vr = bool(beat.get("vr"))
            now = f" and playing {Path(scene).stem}{' in VR' if vr else ''}" if playing and scene else ""
            return {"ok": True, "code": "unity_ready", "label": "Unity ready",
                    "message": f"Unity is open{now}. Put the Quest on Quest Link before pressing Launch.",
                    "playing": playing, "vr": vr, "activeScene": scene}
        if self.editor_locked():
            return {"ok": True, "code": "unity_busy", "label": "Unity loading",
                    "message": "Unity has the project open but is still loading (or waiting on a dialog). Launch will run when it is ready."}
        if not self.editor or not Path(self.editor).is_file():
            return {"ok": False, "code": "unity_not_found", "label": "Unity not found",
                    "message": "Unity is closed and the Unity Editor was not found. Set unityEditorPath in config/settings.json."}
        return {"ok": True, "code": "unity_closed", "label": "Unity closed",
                "message": "Unity is closed. Launch starts it and opens the lesson in VR (the first start takes 1–2 minutes). "
                           "Put the Quest on Quest Link first."}

    def read_status(self) -> dict | None:
        return self._read("status.json")

    def read_recording(self) -> dict | None:
        """recording.json, the latest report: {requestId, sessionId, studentId, path, state, message, startedUnix,
        endedUnix, bytes}."""
        rec = self._read("recording.json")
        return rec if isinstance(rec, dict) else None

    def read_recording_reports(self, limit: int = REPORTS_KEPT) -> list[dict]:
        """One report per launch (recordings/<requestId>.json), oldest first, then recording.json. A launch that is
        replaced at once still has its own final report here even after recording.json moved on."""
        out = []
        try:
            files = sorted((f for f in (self.dir / "recordings").glob("*.json") if _REQUEST_FILE_RE.match(f.name)),
                           key=lambda f: f.stat().st_mtime)[-limit:]
        except OSError:
            files = []
        for f in files:
            rec = self._read(f"recordings/{f.name}")
            if isinstance(rec, dict) and rec.get("requestId") == f.name[:-5]:
                out.append(rec)
        latest = self.read_recording()
        if latest:
            out.append(latest)
        return out

    def read_heartbeat(self) -> dict | None:
        """editor.json while it is fresh (the Editor is running), else None."""
        beat = self._read("editor.json")
        if isinstance(beat, dict) and self.clock() - float(beat.get("updatedUnix", 0) or 0) <= HEARTBEAT_FRESH_SECONDS:
            return beat
        return None

    @property
    def live_dir(self) -> Path:
        return self.dir / "live"

    # ------------------------------------------------------------------ launch
    def scene_exists(self, scene: str) -> bool:
        return bool(scene) and _scene_ok(scene) and (self.project / scene).is_file()

    def request(self, scene: str, require_vr: bool = True, student_id: str | None = None, *, session_id: int | None = None,
                recording_path: str = "", student_data_root: str = "", recording_fps: int = 30, recording_max_width: int = 1280,
                live_view: bool = False, live_fps: int = 10, live_width: int = 960) -> dict:
        """Asks the gateway to open scene in Play mode; starts the Editor first when it is closed.
        require_vr: the gateway stops Play mode and reports failure unless the scene renders in a headset (Quest Link).
        student_id: the lesson records under StudentData/students/<student_id>/ without asking who is playing.
        recording_path: absolute .mp4 path for the Game view recording; empty records nothing.
        live_view: Unity writes live/frame.jpg for the operator page while Play mode runs."""
        if recording_path and not (student_id and recording_path.lower().endswith(".mp4")):
            raise ValueError("a recording needs a student and an .mp4 path")
        if not self.scene_exists(scene):
            raise ValueError(f"scene '{scene}' was not found in the Unity project")
        before = self.state()
        if before["code"] == "unity_not_found":
            raise FileNotFoundError(before["message"])
        req_id = f"ml-{int(self.clock())}-{secrets.token_hex(4)}"
        self.dir.mkdir(parents=True, exist_ok=True)
        tmp = self.dir / "request.json.tmp"
        tmp.write_text(json.dumps({"id": req_id, "scene": scene, "requestedUnix": int(self.clock()), "requireVr": bool(require_vr),
                                   "studentId": student_id or "", "sessionId": int(session_id or 0),
                                   "recordingPath": recording_path or "", "studentDataRoot": student_data_root or "",
                                   "recordingFps": int(recording_fps),
                                   "recordingMaxWidth": int(recording_max_width), "liveView": bool(live_view),
                                   "liveFps": int(live_fps), "liveWidth": int(live_width)}), encoding="utf-8")
        os.replace(tmp, self.dir / "request.json")
        started = False
        if before["code"] == "unity_closed":
            flags = (subprocess.DETACHED_PROCESS | subprocess.CREATE_NEW_PROCESS_GROUP) if os.name == "nt" else 0
            self.popen([self.editor, "-projectPath", str(self.project)], creationflags=flags, close_fds=True,
                       stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            started = True
        return {"requestId": req_id, "startedEditor": started, "editorState": before["code"]}


_SCENE_RE = re.compile(r"^Assets/[^<>:\"|?*]+\.unity$")


def _scene_ok(scene: str) -> bool:
    return bool(_SCENE_RE.match(scene)) and ".." not in scene.split("/")


def find_unity_editor(project: Path, configured: str = "") -> str | None:
    """configured unityEditorPath, else the Hub install matching ProjectSettings/ProjectVersion.txt."""
    if configured:
        return configured if Path(configured).is_file() else None
    try:
        text = (Path(project) / "ProjectSettings" / "ProjectVersion.txt").read_text(encoding="utf-8")
        version = re.search(r"m_EditorVersion:\s*(\S+)", text).group(1)
    except (OSError, AttributeError):
        return None
    exe = Path(r"C:\Program Files\Unity\Hub\Editor") / version / "Editor" / "Unity.exe"
    return str(exe) if exe.is_file() else None
