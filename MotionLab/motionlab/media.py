"""Gameplay recordings and the live view (Unity Editor launches only).

Recordings: StudentData/students/<student_id>/recordings/<module_id>/<YYYYMMDD-HHMMSS>_session<n>.mp4, written by
Assets/Editor/MotionLab/MotionLabRecorder.cs (Unity Recorder, Game view = what the headset shows, no audio). Motion Lab
picks the path, lists the files and serves them to the operator page with HTTP Range support so the video can seek.

Live view: Assets/Editor/MotionLab/MotionLabLiveView.cs writes Library/MotionLab/live/frame.jpg (small JPEG of the
Game view) and live/live.json {seq, width, height, atUnixMs, playing} while Play mode runs; Motion Lab turns them into
an MJPEG stream for the operator page on this laptop.
"""
import datetime as dt
import json
import re
import threading
import time
from pathlib import Path
from typing import Callable, Iterator

from .config import MODULE_ID_RE
from .db import STUDENT_ID_RE

RECORDING_NAME_RE = re.compile(r"^(\d{8})-(\d{6})_session(\d{1,12})\.mp4$")
STALE_FRAME_MS = 3000            # no new picture for this long: the live view is shown as unavailable
STREAM_MAX_SECONDS = 30 * 60     # one MJPEG connection never outlives this; the page reconnects
STREAM_IDLE_SECONDS = 15         # no new picture for this long ends the stream (the page reconnects when frames return)
CHUNK = 64 * 1024


# ---------------------------------------------------------------------------- recordings
def recording_path(student_root: Path, student_id: str, module_id: str, session_id: int, when: dt.datetime | None = None) -> Path:
    """Absolute path of a new recording. Every segment is checked, so nothing can leave the students folder."""
    if not STUDENT_ID_RE.match(student_id or "") or not MODULE_ID_RE.match(module_id or ""):
        raise ValueError("bad student or module id for a recording")
    if isinstance(session_id, bool) or not isinstance(session_id, int) or session_id <= 0:
        raise ValueError("bad session id for a recording")
    stamp = (when or dt.datetime.now()).strftime("%Y%m%d-%H%M%S")
    return Path(student_root).resolve() / "students" / student_id / "recordings" / module_id / f"{stamp}_session{session_id}.mp4"


def recording_ok(path: str, student_root: Path, student_id: str) -> bool:
    """True when path is an .mp4 inside StudentData/students/<student_id>/recordings/ (used before trusting recording.json)."""
    if not isinstance(path, str) or not path.lower().endswith(".mp4") or ".." in re.split(r"[\\/]", path):
        return False
    try:
        base = (Path(student_root) / "students" / student_id / "recordings").resolve()
        return base in Path(path).resolve().parents
    except (OSError, ValueError):
        return False


def resolve_recording(student_root: Path, student_id: str, module_id: str, name: str) -> Path | None:
    """The file for /api/recordings/<student>/<module>/<name>, or None. Each segment must match its pattern and the
    resolved path must stay inside StudentData/students/."""
    if not (STUDENT_ID_RE.match(student_id or "") and MODULE_ID_RE.match(module_id or "") and RECORDING_NAME_RE.match(name or "")):
        return None
    base = (Path(student_root) / "students").resolve()
    target = (base / student_id / "recordings" / module_id / name).resolve()
    if base not in target.parents or not target.is_file():
        return None
    return target


def list_recordings(student_root: Path, student_id: str, active_path: str | None = None) -> list[dict]:
    """The student's videos, newest first. active_path: the file Unity is still writing (shown as recording)."""
    if not STUDENT_ID_RE.match(student_id or ""):
        return []
    root = Path(student_root) / "students" / student_id / "recordings"
    active = _norm(active_path) if active_path else None
    out = []
    try:
        module_dirs = [d for d in root.iterdir() if d.is_dir() and MODULE_ID_RE.match(d.name)]
    except OSError:
        return []
    for mdir in module_dirs:
        try:
            files = [f for f in mdir.iterdir() if RECORDING_NAME_RE.match(f.name) and f.is_file()]
        except OSError:
            continue
        for f in files:
            m = RECORDING_NAME_RE.match(f.name)
            try:
                st = f.stat()
                created = dt.datetime.strptime(m.group(1) + m.group(2), "%Y%m%d%H%M%S").astimezone().isoformat(timespec="seconds")
            except (OSError, ValueError):
                continue
            out.append({"moduleId": mdir.name, "file": f.name, "sizeBytes": st.st_size, "createdAt": created,
                        "sessionId": int(m.group(3)), "recording": active is not None and _norm(str(f)) == active,
                        "url": f"/api/recordings/{student_id}/{mdir.name}/{f.name}"})
    out.sort(key=lambda r: (r["createdAt"], r["file"]), reverse=True)
    return out


def session_recordings(student_root: Path, student_id: str, module_id: str, session_id: int) -> list[dict]:
    """Files of one session (for motionlab.json): name, size, start time."""
    return [{"file": r["file"], "sizeBytes": r["sizeBytes"], "createdAt": r["createdAt"]}
            for r in list_recordings(student_root, student_id)
            if r["moduleId"] == module_id and r["sessionId"] == session_id]


def _norm(path: str) -> str:
    try:
        return str(Path(path).resolve()).lower()
    except (OSError, ValueError):
        return str(path).lower()


def parse_range(header: str | None, size: int) -> tuple[int, int] | None | str:
    """One HTTP byte range -> (first, last) inclusive. None: no usable Range header (send the whole file).
    "unsatisfiable": the range lies outside the file (416)."""
    if not header:
        return None
    m = re.fullmatch(r"\s*bytes\s*=\s*(\d{0,18})\s*-\s*(\d{0,18})\s*", header)   # 18 digits: no huge ints
    if not m or (not m.group(1) and not m.group(2)):
        return None                       # malformed or several ranges: ignored, the whole file is sent (RFC 9110)
    if m.group(1):
        first = int(m.group(1))
        last = int(m.group(2)) if m.group(2) else size - 1
        if m.group(2) and last < first:
            return None                       # invalid range: ignored
        if first >= size:
            return "unsatisfiable"
        return first, min(last, size - 1)
    suffix = int(m.group(2))
    if suffix == 0 or size == 0:
        return "unsatisfiable"
    return max(0, size - suffix), size - 1


def read_chunks(path: Path, first: int, length: int) -> Iterator[bytes]:
    with open(path, "rb") as f:
        f.seek(first)
        left = length
        while left > 0:
            block = f.read(min(CHUNK, left))
            if not block:
                return
            left -= len(block)
            yield block


# ---------------------------------------------------------------------------- live view
class LiveView:
    """Reads what MotionLabLiveView.cs writes. unity: the UnityEditorLauncher (None in Quest mode)."""

    def __init__(self, unity, settings, clock: Callable[[], float] = time.time):
        self.unity, self.settings, self.clock = unity, settings, clock

    @property
    def dir(self) -> Path | None:
        return self.unity.live_dir if self.unity is not None else None

    def info(self) -> dict | None:
        try:
            data = json.loads((self.dir / "live.json").read_text(encoding="utf-8-sig"))
            return data if isinstance(data, dict) else None
        except (OSError, ValueError, TypeError):
            return None

    def frame(self) -> bytes | None:
        """The latest JPEG, or None while Unity is replacing it (or it is not a JPEG)."""
        try:
            data = (self.dir / "frame.jpg").read_bytes()
        except (OSError, TypeError):
            return None
        return data if data[:2] == b"\xff\xd8" and data[-2:] == b"\xff\xd9" else None

    def status(self, editor_mode: bool) -> dict:
        """{available, reason, playing, fps, ageMs, seq}. Unavailable in Quest mode, when switched off, when Unity is not
        playing, or when the last picture is older than STALE_FRAME_MS."""
        out = {"available": False, "reason": "", "playing": False, "fps": self.settings.live_view_fps, "ageMs": None, "seq": None}
        if not editor_mode:
            out["reason"] = ("Live view is not available in Quest mode: it shows the Unity Editor's Game view, and lessons "
                             "run on the headset itself. Set launchTarget to \"editor\" to use it.")
            return out
        if not self.settings.live_view:
            out["reason"] = "Live view is switched off (liveView in config/settings.json)."
            return out
        beat = self.unity.read_heartbeat()
        if beat is None:
            out["reason"] = "Unity is not open. Launch a lesson to watch it live."
            return out
        out["playing"] = bool(beat.get("playing"))
        if not out["playing"]:
            out["reason"] = "Unity is not playing a lesson. Launch one to watch it live."
            return out
        info = self.info()
        if not info or not info.get("seq"):
            out["reason"] = "Waiting for the first picture from Unity (live view starts with lessons launched from Motion Lab)."
            return out
        age = int(self.clock() * 1000 - float(info.get("atUnixMs", 0) or 0))
        out.update(ageMs=max(age, 0), seq=info.get("seq"))
        if not info.get("playing"):
            out["reason"] = "Unity has stopped the live picture (Play mode ended)."
        elif age > STALE_FRAME_MS:
            out["reason"] = (f"No new picture from Unity for {age // 1000} seconds. The lesson may be loading or paused, "
                             "or the Unity window is minimised.")
        else:
            out["available"] = True
        return out

    def frames(self, stop: threading.Event, max_seconds: float = STREAM_MAX_SECONDS,
               idle_seconds: float = STREAM_IDLE_SECONDS) -> Iterator[bytes]:
        """Yields each new JPEG (seq or file time changed), at most live_view_fps per second, until stop is set, the
        stream has run max_seconds, or no new picture came for idle_seconds."""
        interval = 1.0 / max(1, self.settings.live_view_fps)
        start = last_new = time.monotonic()
        last_key, last_sent = None, 0.0
        while not stop.is_set():
            now = time.monotonic()
            if now - start >= max_seconds or now - last_new >= idle_seconds:
                return
            key = self._frame_key()
            if key is not None and key != last_key and now - last_sent >= interval:
                data = self.frame()
                if data is not None:
                    last_key, last_sent, last_new = key, now, now
                    yield data
                    continue
            stop.wait(min(interval, 0.05) if key != last_key else interval / 2)

    def _frame_key(self):
        info = self.info() or {}
        try:
            mtime = (self.dir / "frame.jpg").stat().st_mtime_ns
        except (OSError, TypeError):
            return None
        return (info.get("seq"), mtime)
