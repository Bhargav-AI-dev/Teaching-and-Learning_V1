"""A scripted stand-in for adb.exe, plus a throwaway Motion Lab instance for tests."""
import json
import shutil
import subprocess
import tempfile
import threading
from pathlib import Path

from motionlab.adb import Adb, RunResult
from motionlab.config import Manifest, Settings, Study
from motionlab.db import Database
from motionlab.service import Service

PILOT_PKG = "com.example.motionlab.directionorigin"     # test values only; the real manifest comes from the APK
PILOT_ACT = "com.unity3d.player.UnityPlayerGameActivity"
QUEST = "1WMHH000000001"

AM_OK = f"""Starting: Intent {{ cmp={PILOT_PKG}/{PILOT_ACT} }}
Status: ok
LaunchState: COLD
Activity: {PILOT_PKG}/{PILOT_ACT}
TotalTime: 1834
WaitTime: 1840
Complete
"""
AM_ERROR = f"""Starting: Intent {{ cmp={PILOT_PKG}/{PILOT_ACT} }}
Error type 3
Error: Activity class {{{PILOT_PKG}/{PILOT_ACT}}} does not exist.
"""


class FakeAdb:
    """devices: list of (serial, state, model). installed: package set. am: output of am start, or 'timeout'."""

    def __init__(self, devices=None, installed=None, am=AM_OK):
        self.devices = [(QUEST, "device", "Quest_3")] if devices is None else devices
        self.installed = {PILOT_PKG} if installed is None else set(installed)
        self.am = am
        self.calls = []
        self.lock = threading.Lock()

    def __call__(self, argv, timeout):
        assert isinstance(argv, list) and all(isinstance(a, str) for a in argv), "adb must get an argument list"
        assert timeout and timeout > 0, "every adb call needs a timeout"
        with self.lock:
            self.calls.append(argv[1:])
        args = argv[1:]
        if args[:2] == ["devices", "-l"]:
            lines = ["List of devices attached"]
            for serial, state, model in self.devices:
                extra = f" product:eureka model:{model} device:eureka transport_id:1" if state == "device" else " transport_id:2"
                lines.append(f"{serial}\t{state}{extra}")
            return RunResult(0, "\n".join(lines) + "\n\n", "")
        assert args[0] == "-s", f"device commands must target a serial: {args}"
        cmd = args[2:]
        if cmd[:4] == ["shell", "pm", "list", "packages"]:
            return RunResult(0, "".join(f"package:{p}\n" for p in sorted(self.installed | {"com.oculus.shellenv"})), "")
        if cmd[:3] == ["shell", "pm", "path"]:
            pkg = cmd[3]
            return RunResult(0, f"package:/data/app/{pkg}-1/base.apk\n", "") if pkg in self.installed else RunResult(1, "", "")
        if cmd[:4] == ["shell", "am", "start", "-W"]:
            if self.am == "timeout":
                raise subprocess.TimeoutExpired(argv, timeout)
            return RunResult(0, self.am, "")
        if cmd[:3] == ["shell", "cmd", "package"]:
            return RunResult(0, f"priority=0 preferredOrder=0 match=0x108000 specificIndex=-1 isDefault=true\n{PILOT_PKG}/{PILOT_ACT}\n", "")
        raise AssertionError(f"unexpected adb call {args}")

    def launches(self):
        return [c for c in self.calls if c[2:5] == ["shell", "am", "start"]]


def write_test_config(root: Path, *, pilot_configured=True) -> tuple[Path, Path]:
    """Copies the real manifest, filling only the pilot with test values. Returns (manifest, study) paths."""
    real = json.loads((Path(__file__).resolve().parent.parent / "config" / "modules.json").read_text(encoding="utf-8"))
    for m in real["modules"]:
        m["package"] = m["activity"] = None
        if m["id"] == "direction_origin" and pilot_configured:
            m["package"], m["activity"] = PILOT_PKG, PILOT_ACT
    manifest = root / "modules.json"
    manifest.write_text(json.dumps(real), encoding="utf-8")
    study = root / "study.json"
    study.write_text(json.dumps({"defaultPlace": "IIIT", "export": {"includeStudentId": True, "columns": []}}), encoding="utf-8")
    return manifest, study


class Lab:
    """A complete Motion Lab (service + optional HTTP server) on a temporary data folder."""

    def __init__(self, fake: FakeAdb | None = None, serial: str = "", pilot_configured=True, editor=False):
        self.tmp = Path(tempfile.mkdtemp(prefix="motionlab-test-"))
        manifest_path, study_path = write_test_config(self.tmp, pilot_configured=pilot_configured)
        self.fake = fake or FakeAdb()
        self.data_dir = self.tmp / "data"
        self.unity = None
        if editor:   # a fake Unity project with the pilot scene only, and a recorded "Unity.exe" start
            from motionlab.unity import UnityEditorLauncher
            self.project = self.tmp / "UnityProject"
            (self.project / "Assets" / "Scenes").mkdir(parents=True)
            (self.project / "Assets" / "Scenes" / "Direction_Origin.unity").write_text("%YAML 1.1", encoding="utf-8")
            exe = self.tmp / "Unity.exe"
            exe.write_text("", encoding="utf-8")
            self.started = []
            self.unity = UnityEditorLauncher(self.project, str(exe), popen=lambda argv, **kw: self.started.append(argv))
        from motionlab.studentdata import StudentDataFolder
        self.student_data = self.tmp / "StudentData"
        self.service = Service(
            manifest=Manifest.load(manifest_path),
            settings=Settings(quest_serial=serial, launch_target="editor" if editor else "quest"),
            study=Study.load(study_path), database=Database(self.data_dir / "study.sqlite3"),
            adb=Adb("adb.exe", runner=self.fake), data_dir=self.data_dir, unity=self.unity,
            student_data=StudentDataFolder(self.student_data))
        self.server = None

    def unity_reports(self, state: str, message: str = "", request_id: str | None = None, vr: bool = False, headset: str = ""):
        """Writes status.json as the Unity gateway would, for the latest request unless one is given."""
        gw = self.project / "Library" / "MotionLab"
        rid = request_id or json.loads((gw / "request.json").read_text(encoding="utf-8"))["id"]
        (gw / "status.json").write_text(json.dumps({"id": rid, "state": state, "scene": "", "message": message, "vr": vr,
                                                    "headset": headset, "atUnix": 0}), encoding="utf-8")

    def unity_heartbeat(self, age_seconds: float = 0.0, playing: bool = False):
        import time
        gw = self.project / "Library" / "MotionLab"
        gw.mkdir(parents=True, exist_ok=True)
        (gw / "editor.json").write_text(json.dumps({"pid": 1, "playing": playing, "activeScene": "",
                                                    "updatedUnix": time.time() - age_seconds}), encoding="utf-8")

    def unity_records(self, state: str, request: dict | None = None, latest: bool = True, own: bool = True, **over):
        """Writes the report as MotionLabRecorder.cs would, for the latest request.json unless one is given:
        recordings/<requestId>.json (own) and recording.json (latest)."""
        gw = self.project / "Library" / "MotionLab"
        req = request or json.loads((gw / "request.json").read_text(encoding="utf-8"))
        rec = {"requestId": req["id"], "sessionId": req["sessionId"], "studentId": req["studentId"], "path": req["recordingPath"],
               "state": state, "message": "", "startedUnix": 1796900000, "endedUnix": 0, "bytes": 0, **over}
        if own:
            (gw / "recordings").mkdir(parents=True, exist_ok=True)
            (gw / "recordings" / f"{rec['requestId']}.json").write_text(json.dumps(rec), encoding="utf-8")
        if latest:
            (gw / "recording.json").write_text(json.dumps(rec), encoding="utf-8")
        return rec

    def unity_live_frame(self, seq: int = 1, age_ms: int = 0, jpg: bytes = b"\xff\xd8" + b"motionlab" * 10 + b"\xff\xd9",
                         playing: bool = True):
        """Writes live/frame.jpg and live/live.json as MotionLabLiveView.cs would."""
        import time
        live = self.project / "Library" / "MotionLab" / "live"
        live.mkdir(parents=True, exist_ok=True)
        (live / "frame.jpg").write_bytes(jpg)
        (live / "live.json").write_text(json.dumps({"seq": seq, "width": 960, "height": 540, "playing": playing,
                                                    "atUnixMs": int(time.time() * 1000) - age_ms}), encoding="utf-8")
        return jpg

    def serve(self, extra_static=None):
        from motionlab.server import MotionLabServer
        self.server = MotionLabServer(self.service, 0, extra_static=extra_static, quiet=True)
        threading.Thread(target=self.server.serve_forever, daemon=True).start()
        return f"http://127.0.0.1:{self.server.port}"

    def close(self):
        if self.server:
            self.server.shutdown()
            self.server.server_close()
        shutil.rmtree(self.tmp, ignore_errors=True)
