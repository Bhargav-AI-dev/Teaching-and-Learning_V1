"""Paths and the three JSON config files (settings, study protocol, module manifest)."""
import json
import os
import re
from dataclasses import dataclass, field
from pathlib import Path

APP_DIR = Path(__file__).resolve().parent.parent
CONFIG_DIR = APP_DIR / "config"
PUBLIC_DIR = APP_DIR / "public"
DATA_DIR = APP_DIR / "data"
MANIFEST_PATH = CONFIG_DIR / "modules.json"

HOST = "127.0.0.1"   # never configurable: the API launches apps and stores participant data

# adb joins its shell arguments into one command line on the headset, so package and activity names are checked
# against Android's own naming rules before they can reach a command.
PACKAGE_RE = re.compile(r"^[A-Za-z][A-Za-z0-9_]*(\.[A-Za-z][A-Za-z0-9_]*)+$")
ACTIVITY_RE = re.compile(r"^\.?[A-Za-z][A-Za-z0-9_]*(\.[A-Za-z][A-Za-z0-9_]*)*$")   # no '$': the remote shell would expand it
MODULE_ID_RE = re.compile(r"^[a-z0-9_]{1,64}$")
SERIAL_RE = re.compile(r"^[A-Za-z0-9._:\-]{1,64}$")


def read_json(path: Path) -> dict:
    with open(path, "r", encoding="utf-8-sig") as f:
        return json.load(f)


def write_json_atomic(path: Path, data: dict) -> None:
    tmp = path.with_suffix(path.suffix + ".tmp")
    with open(tmp, "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, indent=2, ensure_ascii=False)
        f.write("\n")
    os.replace(tmp, path)


def _bool_setting(raw: dict, key: str, default: bool) -> bool:
    """Only JSON true/false count: a string such as "false" would otherwise switch the feature on."""
    value = raw.get(key, default)
    if isinstance(value, bool):
        return value
    print(f"[Motion Lab] settings.json: {key} must be true or false, not {value!r}; using {str(default).lower()}.")
    return default


def _int_setting(raw: dict, key: str, default: int, low: int, high: int) -> int:
    value = raw.get(key, default)
    if isinstance(value, bool) or not isinstance(value, (int, float)) or int(value) != value or not low <= value <= high:
        raise ValueError(f"settings.json: {key} must be a whole number from {low} to {high}, not {value!r}")
    return int(value)


@dataclass
class Settings:
    port: int = 8765
    launch_target: str = "quest"        # quest: APK on the headset over ADB. editor: the scene in the Unity Editor on this PC.
    quest_serial: str = ""
    adb_path: str = ""
    adb_timeout: float = 10.0
    launch_timeout: float = 30.0
    unity_editor_path: str = ""
    unity_project_path: str = ""
    editor_start_timeout: float = 900.0  # Unity closed: time allowed to start, import and enter Play mode
    editor_open_timeout: float = 180.0   # Unity open: time allowed to open the scene and enter Play mode
    editor_require_vr: bool = True       # refuse to run a lesson on the PC screen: it must render in the Quest (Link)
    student_data_path: str = ""          # the Unity project's StudentData folder (default <unity project>/StudentData)
    record_gameplay: bool = True         # editor mode: student launches record the Game view (headset mirror) to an MP4
    recording_fps: int = 30
    recording_max_width: int = 1280      # lower = less work for the PC while it also renders the headset
    live_view: bool = True               # editor mode: the operator page can watch the Game view live
    live_view_fps: int = 10
    live_view_width: int = 960

    @classmethod
    def load(cls, path: Path = CONFIG_DIR / "settings.json") -> "Settings":
        raw = read_json(path) if path.exists() else {}
        s = cls(
            port=int(raw.get("port", 8765)),
            launch_target=str(raw.get("launchTarget", "quest") or "quest").strip().lower(),
            quest_serial=str(raw.get("questSerial", "") or "").strip(),
            adb_path=str(raw.get("adbPath", "") or "").strip(),
            adb_timeout=float(raw.get("adbTimeoutSeconds", 10)),
            launch_timeout=float(raw.get("launchTimeoutSeconds", 30)),
            unity_editor_path=str(raw.get("unityEditorPath", "") or "").strip(),
            unity_project_path=str(raw.get("unityProjectPath", "") or "").strip(),
            editor_start_timeout=float(raw.get("editorStartTimeoutSeconds", 900)),
            editor_open_timeout=float(raw.get("editorOpenTimeoutSeconds", 180)),
            editor_require_vr=_bool_setting(raw, "editorRequireVr", True),
            student_data_path=str(raw.get("studentDataPath", "") or "").strip(),
            record_gameplay=_bool_setting(raw, "recordGameplay", True),
            recording_fps=_int_setting(raw, "recordingFps", 30, 5, 60),
            recording_max_width=_int_setting(raw, "recordingMaxWidth", 1280, 320, 3840),
            live_view=_bool_setting(raw, "liveView", True),
            live_view_fps=_int_setting(raw, "liveViewFps", 10, 1, 30),
            live_view_width=_int_setting(raw, "liveViewWidth", 960, 160, 1920),
        )
        if s.launch_target not in ("quest", "editor"):
            raise ValueError(f"settings.json: launchTarget must be \"quest\" or \"editor\", not '{s.launch_target}'")
        if s.quest_serial and not SERIAL_RE.match(s.quest_serial):
            raise ValueError(f"settings.json: questSerial '{s.quest_serial}' is not a valid device serial")
        return s

    @property
    def unity_project(self) -> Path:
        return Path(self.unity_project_path) if self.unity_project_path else APP_DIR.parent

    @property
    def student_data(self) -> Path:
        """Where the Unity lessons record in the Editor (StudentDataStore.Root): next to Assets/."""
        return Path(self.student_data_path) if self.student_data_path else self.unity_project / "StudentData"


@dataclass
class Study:
    default_place: str = "IIIT"
    export_columns: list = field(default_factory=list)
    export_include_student_id: bool = True

    @classmethod
    def load(cls, path: Path = CONFIG_DIR / "study.json") -> "Study":
        raw = read_json(path) if path.exists() else {}
        export = raw.get("export", {}) or {}
        return cls(
            default_place=str(raw.get("defaultPlace", "IIIT") or "IIIT").strip(),
            export_columns=list(export.get("columns", []) or []),
            export_include_student_id=bool(export.get("includeStudentId", True)),
        )


@dataclass
class Module:
    id: str
    label: str
    concept: str
    unity_scene: str
    viz: str
    pilot: bool
    package: str | None
    activity: str | None
    verified_from: dict | None

    @property
    def configured(self) -> bool:
        return bool(self.package and self.activity)

    @property
    def component(self) -> str:
        return f"{self.package}/{self.activity}"


class Manifest:
    def __init__(self, modules: list[Module], path: Path):
        self.modules = modules
        self.path = path
        self._by_id = {m.id: m for m in modules}

    def get(self, module_id: str) -> Module | None:
        return self._by_id.get(module_id)

    @classmethod
    def load(cls, path: Path = MANIFEST_PATH) -> "Manifest":
        raw = read_json(path)
        modules, seen = [], set()
        for i, e in enumerate(raw.get("modules", [])):
            mid = str(e.get("id", ""))
            if not MODULE_ID_RE.match(mid) or mid in seen:
                raise ValueError(f"{path.name}: module #{i + 1} has a missing, invalid or duplicate id '{mid}'")
            seen.add(mid)
            pkg, act = e.get("package"), e.get("activity")
            if pkg is not None and not PACKAGE_RE.match(str(pkg)):
                raise ValueError(f"{path.name}: {mid}: package '{pkg}' is not a valid Android package name")
            if act is not None and not ACTIVITY_RE.match(str(act)):
                raise ValueError(f"{path.name}: {mid}: activity '{act}' is not a valid activity class name")
            modules.append(Module(
                id=mid,
                label=str(e.get("label") or mid),
                concept=str(e.get("concept") or ""),
                unity_scene=str(e.get("unityScene") or ""),
                viz=str(e.get("viz") or "numberline"),
                pilot=bool(e.get("pilot", False)),
                package=pkg or None,
                activity=act or None,
                verified_from=e.get("verifiedFrom"),
            ))
        return cls(modules, path)

    def update_module(self, module_id: str, package: str, activity: str, verified_from: dict) -> None:
        """Writes verified values for one module back into the manifest file."""
        if not PACKAGE_RE.match(package) or not ACTIVITY_RE.match(activity):
            raise ValueError(f"refusing to write invalid package/activity '{package}/{activity}'")
        raw = read_json(self.path)
        for e in raw.get("modules", []):
            if e.get("id") == module_id:
                e["package"], e["activity"], e["verifiedFrom"] = package, activity, verified_from
                write_json_atomic(self.path, raw)
                return
        raise KeyError(f"no module '{module_id}' in {self.path}")
