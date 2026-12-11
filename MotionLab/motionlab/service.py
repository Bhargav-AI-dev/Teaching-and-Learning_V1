"""What the API does, independent of HTTP: headset/lesson status, check-in, concepts per student, launch, completion, export."""
import csv
import datetime as dt
import json
import threading
import time
from pathlib import Path

from . import db as dbm
from .adb import Adb, AdbError, msg
from .config import Manifest, Settings, Study
from . import media
from .studentdata import StudentDataFolder
from .unity import UnityEditorLauncher

# Columns the CSV export may contain (study.json export.columns).
EXPORT_COLUMNS = (
    "session_id", "visit_id", "student_id", "session_date", "place", "module_id", "module_label", "created_at",
    "launch_status", "launch_attempts", "last_launch_at", "study_status", "completed_at", "completion_source",
    "completion_note",
)


# Unity not playing (or closed) this long while a session still shows "recording": the video was never finished.
RECORDING_STALE_SECONDS = 20   # longer than MotionLabRecorder's 15 s wait for the file after Play mode ends


class LaunchBusy(Exception):
    pass


class Service:
    def __init__(self, *, manifest: Manifest, settings: Settings, study: Study, database: dbm.Database, adb: Adb, data_dir: Path,
                 unity: UnityEditorLauncher | None = None, student_data: StudentDataFolder | None = None):
        self.manifest, self.settings, self.study, self.db, self.adb, self.unity = manifest, settings, study, database, adb, unity
        self.student_data = student_data
        self.last_sync_error = None
        self.data_dir = Path(data_dir)
        self._launch_lock = threading.Lock()   # one headset / one Editor: one launch at a time
        self._poll_lock = threading.Lock()
        self._stop = threading.Event()
        self.live = media.LiveView(unity, settings)
        self._rec_lock = threading.Lock()
        self._rec_seen = {}     # requestId -> the report content last applied to the database
        self._not_playing_since = None
        self.recording_stale_seconds = RECORDING_STALE_SECONDS

    @property
    def editor_mode(self) -> bool:
        return self.settings.launch_target == "editor" and self.unity is not None

    # ------------------------------------------------------------------ status
    def headset_status(self) -> tuple[dict, set | None]:
        """Plain-language headset state, plus the installed package set when a headset is usable (else None)."""
        state = {"ok": False, "code": None, "message": "", "device": None, "adbPath": self.adb.path,
                 "configuredSerial": self.settings.quest_serial or None}
        try:
            device = self.adb.select_device(self.settings.quest_serial)
            installed = self.adb.installed_packages(device.serial)
        except AdbError as e:
            state.update(code=e.code, message=e.message)
            return state, None
        name = device.model or "Android device"
        state.update(ok=True, code="ready", device=device.to_dict(),
                     message=f"{name} connected and authorized (serial {device.serial}).")
        return state, installed

    def status(self) -> dict:
        self.poll_pending()
        if self.editor_mode:
            modules = []
            for m in self.manifest.modules:
                found = self.unity.scene_exists(m.unity_scene)
                modules.append({"id": m.id, "label": m.label, "concept": m.concept, "viz": m.viz, "pilot": m.pilot,
                                "configured": found, "availability": "available" if found else "unavailable",
                                "reason": "Opens in the Unity Editor on this PC" if found else f"Scene {m.unity_scene or '(none)'} not found"})
            return {"today": dbm.today_local(), "defaultPlace": self.study.default_place, "target": "editor",
                    "headset": self.unity.state(), "modules": modules, "dataDir": str(self.data_dir),
                    "studentData": self.student_data_status()}
        headset, installed = self.headset_status()
        modules = []
        for m in self.manifest.modules:
            if not m.configured:
                avail, reason = "unavailable", "APK not configured in the module manifest"
            elif installed is None:
                avail, reason = "unknown", "Headset not ready; installation not checked"
            elif m.package in installed:
                avail, reason = "available", "Installed on headset"
            else:
                avail, reason = "unavailable", "APK not installed on headset"
            modules.append({"id": m.id, "label": m.label, "concept": m.concept, "viz": m.viz, "pilot": m.pilot,
                            "configured": m.configured, "availability": avail, "reason": reason})
        return {"today": dbm.today_local(), "defaultPlace": self.study.default_place, "target": "quest", "headset": headset,
                "modules": modules, "dataDir": str(self.data_dir), "studentData": self.student_data_status()}

    # ------------------------------------------------------------------ the student's folder in StudentData
    def sync_student(self, student_id: str | None) -> str | None:
        """Refreshes StudentData/students/<id>/ (folder, roster entry, motionlab.json). Returns the folder, or None.
        A failure never undoes what was saved in the database; it is reported in /api/status until the next success."""
        if not student_id or self.student_data is None:
            return None
        try:
            folder = self.student_data.sync(self.db.get_student(student_id), {m.id: m.label for m in self.manifest.modules})
            self.last_sync_error = None
            return str(folder)
        except Exception as e:
            self.last_sync_error = f"Could not update the StudentData folder for {student_id}: {e}"
            print(f"[Motion Lab] {self.last_sync_error}")
            return None

    def student_data_status(self) -> dict:
        root = self.student_data.root if self.student_data else None
        return {"path": str(root / "students") if root else None, "ok": self.last_sync_error is None and root is not None,
                "error": self.last_sync_error}

    # ------------------------------------------------------------------ check-in and concepts
    def check_in(self, body: dict) -> tuple[dict, bool, bool]:
        visit, student_new, visit_new = self.db.check_in(student_number=body.get("studentNumber"),
                                                         visit_date=body.get("visitDate"), place=body.get("place"))
        visit["studentFolder"] = self.sync_student(visit["student_id"])
        visit["studentFolderError"] = self.last_sync_error
        return visit, student_new, visit_new

    def set_concepts(self, student_id: str, body: dict) -> dict:
        ids = body.get("moduleIds")
        if isinstance(ids, list):
            order = {m.id: i for i, m in enumerate(self.manifest.modules)}
            ids = sorted(dict.fromkeys(ids), key=lambda m: order.get(m, len(order))) if all(isinstance(m, str) for m in ids) else ids
        student = self.db.set_concepts(student_id, ids, {m.id for m in self.manifest.modules})
        self.sync_student(student_id)
        return student

    def set_completion(self, session_id: int, status: str, note: str) -> dict:
        session = self.db.set_completion(session_id, status, note)
        self.sync_student(session["student_id"])
        return session

    # ------------------------------------------------------------------ launch
    def launch(self, *, session_id: int | None = None, visit_id: int | None = None, module_id: str | None = None) -> dict:
        result = self._launch(session_id=session_id, visit_id=visit_id, module_id=module_id)
        if result.get("sessionId") is not None:
            self.sync_student(self.db.get_session(result["sessionId"])["student_id"])
        return result

    def _launch(self, *, session_id: int | None = None, visit_id: int | None = None, module_id: str | None = None) -> dict:
        """Resolves the lesson server-side, picks the headset, checks the app is installed, starts it, audits the attempt.
        session_id: retry a session. visit_id + module_id: launch one of the student's concepts in that visit (the
        session is created once and reused). module_id alone: launch without a student. Never raises for headset problems."""
        if session_id is not None:
            session = self.db.get_session(session_id)          # NotFound -> 404
            module_id = session["module_id"]
        module = self.manifest.get(module_id or "")
        if module is None:
            raise dbm.ValidationError({"moduleId": "unknown lesson"})
        if visit_id is not None:
            visit = self.db.get_visit(visit_id)                 # NotFound -> 404
            if not self.db.is_assigned(visit["student_id"], module.id):
                raise dbm.ValidationError({"moduleId": f"{module.label} is not one of {visit['student_id']}'s concepts. "
                                                       "Tick it under Concepts first."})
            session_id = self.db.ensure_session(visit_id, module.id)["session_id"]
        if not self._launch_lock.acquire(blocking=False):
            raise LaunchBusy()
        if self.editor_mode:
            try:
                return self._launch_in_editor(module, session_id)
            finally:
                self._launch_lock.release()
        requested = dbm.now_local()
        device = None
        try:
            if not module.configured:
                raise AdbError("module_not_configured", msg("module_not_configured"))
            device = self.adb.select_device(self.settings.quest_serial)
            if not self.adb.is_installed(device.serial, module.package):
                raise AdbError("apk_not_installed", msg("apk_not_installed", label=module.label, package=module.package))
            r = self.adb.launch(device.serial, module.package, module.activity, module.label)
            note = " It was already running and was brought to the front." if r.already_running else ""
            message = (f"Android opened {module.label} on the headset.{note} "
                       "Ask the student to put the headset on and confirm the lesson is showing.")
            attempt = self.db.record_attempt(session_id=session_id, module_id=module.id, requested_at=requested, outcome="launched",
                                             message=message, serial=device.serial, device_model=device.model,
                                             component=r.component, adb_output=r.output, duration_ms=r.total_ms)
            return {"ok": True, "code": "launched", "message": message, "attemptId": attempt, "sessionId": session_id,
                    "moduleId": module.id, "moduleLabel": module.label, "serial": device.serial, "component": r.component,
                    "alreadyRunning": r.already_running}
        except AdbError as e:
            attempt = self.db.record_attempt(session_id=session_id, module_id=module.id, requested_at=requested, outcome="failed",
                                             error_code=e.code, message=e.message, serial=device.serial if device else None,
                                             device_model=device.model if device else None,
                                             component=module.component if module.configured else None, adb_output=e.detail)
            return {"ok": False, "code": e.code, "message": e.message, "attemptId": attempt, "sessionId": session_id,
                    "moduleId": module.id, "moduleLabel": module.label}
        finally:
            self._launch_lock.release()

    # ------------------------------------------------------------------ Unity Editor on this PC
    def _launch_in_editor(self, module, session_id) -> dict:
        """Writes the gateway request (starting Unity if it is closed) and returns at once; poll_pending settles it."""
        requested = dbm.now_local()
        student_id = self.db.get_session(session_id)["student_id"] if session_id is not None else None
        # Only lessons launched for a student are recorded (guests record nothing), into that student's folder.
        rec_path = ""
        if student_id and self.settings.record_gameplay and self.student_data is not None:
            rec_path = str(media.recording_path(self.student_data.root, student_id, module.id, session_id))
        rec_root = str(self.student_data.root.resolve()) if rec_path else ""
        try:
            r = self.unity.request(module.unity_scene, require_vr=self.settings.editor_require_vr, student_id=student_id,
                                   session_id=session_id, recording_path=rec_path, student_data_root=rec_root,
                                   recording_fps=self.settings.recording_fps,
                                   recording_max_width=self.settings.recording_max_width, live_view=self.settings.live_view,
                                   live_fps=self.settings.live_view_fps, live_width=self.settings.live_view_width)
        except (ValueError, FileNotFoundError, OSError) as e:
            code = "unity_not_found" if isinstance(e, FileNotFoundError) else "scene_not_found" if isinstance(e, ValueError) else "unity_failed"
            text = str(e) if code != "unity_failed" else f"Unity could not be started: {e}"
            attempt = self.db.record_attempt(session_id=session_id, module_id=module.id, requested_at=requested, outcome="failed",
                                             error_code=code, message=text, device_model="Unity Editor", component=module.unity_scene)
            return {"ok": False, "code": code, "message": text, "attemptId": attempt, "sessionId": session_id,
                    "moduleId": module.id, "moduleLabel": module.label}
        # A newer request replaces any launch still waiting on the Editor.
        for old in self.db.pending_attempts():
            self.db.finish_attempt(old["attempt_id"], "failed", "Replaced by a newer launch before Unity opened it.", "unity_replaced")
            self._recording_not_started(old["session_id"], "a newer launch replaced it before Unity opened the lesson")
        message = (f"Starting Unity to open {module.label}. The first start can take a few minutes." if r["startedEditor"]
                   else f"Asked Unity to open {module.label} in Play mode.")
        attempt = self.db.record_attempt(session_id=session_id, module_id=module.id, requested_at=requested, outcome="pending",
                                         message=message, device_model="Unity Editor", component=module.unity_scene,
                                         adb_output=json.dumps(r), request_id=r["requestId"])
        if rec_path:
            self.db.set_recording(session_id, rec_path, "requested", message="Recording starts when the lesson is playing.")
            self._rec_seen.pop(r["requestId"], None)      # Unity may already have answered for this request
        return {"ok": True, "code": "starting", "message": message, "attemptId": attempt, "sessionId": session_id,
                "moduleId": module.id, "moduleLabel": module.label, "startedEditor": r["startedEditor"]}

    def poll_pending(self) -> None:
        """Settles Editor launches from the gateway's status.json, or fails them after their time limit."""
        if self.unity is None or not self._poll_lock.acquire(blocking=False):
            return
        try:
            pending = self.db.pending_attempts()
            if not pending:
                return
            settled = self._settle(pending)
            for session_id in {a["session_id"] for a in settled if a["session_id"] is not None}:
                self.sync_student(self.db.get_session(session_id)["student_id"])
        finally:
            self._poll_lock.release()

    def _settle(self, pending: list) -> list:
        """Settles what the gateway has answered or what ran out of time; returns the settled attempts."""
        settled = []
        status = self.unity.read_status() or {}
        now = dt.datetime.now().astimezone()
        for a in pending:
            label = (self.manifest.get(a["module_id"]).label if self.manifest.get(a["module_id"]) else a["module_id"])
            answered = status.get("id") == a["request_id"]
            if answered and status.get("state") == "playing":
                where = (f"in VR{' on ' + status['headset'] if status.get('headset') else ''} (Unity Editor, Quest Link)"
                         if status.get("vr") else "on the PC screen only (no headset)")
                self.db.finish_attempt(a["attempt_id"], "launched", f"{label} is running {where}.")
            elif answered and status.get("state") == "failed":
                self.db.finish_attempt(a["attempt_id"], "failed", f"Unity could not open {label}: {status.get('message', '')}", "unity_failed")
            else:
                started = json.loads(a["adb_output"] or "{}").get("startedEditor", False)
                limit = self.settings.editor_start_timeout if started else self.settings.editor_open_timeout
                if (now - dt.datetime.fromisoformat(a["requested_at"])).total_seconds() <= limit:
                    continue
                self.db.finish_attempt(a["attempt_id"], "failed",
                                       f"Unity did not open {label} within {int(limit)} seconds. Check the Unity window "
                                       "(a dialog or compiler errors can block it), then retry.", "unity_timeout")
                self._recording_not_started(a["session_id"], "Unity did not open the lesson in time")
            settled.append(a)
        return settled

    # ------------------------------------------------------------------ recordings and live view (Unity Editor only)
    def poll_recording(self) -> None:
        """Applies Unity's recording reports (one per launch) to the sessions they belong to. A report is matched to a
        launch by its request id and session id, and only the session's latest launch may change it, so a report left
        over from an earlier launch is never put on a newer session. Then fails recordings Unity can no longer finish."""
        if not self.editor_mode or self.student_data is None or not self._rec_lock.acquire(blocking=False):
            return
        try:
            changed = set()
            for rec in self.unity.read_recording_reports():
                student = self._apply_recording(rec)
                if student:
                    changed.add(student)
            changed |= self._fail_abandoned_recordings()
            for student in sorted(changed):
                self.sync_student(student)
        finally:
            self._rec_lock.release()

    def _apply_recording(self, rec: dict) -> str | None:
        """Stores one report; returns the student whose record changed, else None."""
        rid = str(rec.get("requestId") or "")
        key = json.dumps(rec, sort_keys=True)
        if not rid or self._rec_seen.get(rid) == key:
            return None
        attempt = self.db.attempt_for_request(rid)
        if attempt is None:
            return None                                   # not (yet) a launch in this database: looked at again next poll
        self._rec_seen[rid] = key
        if len(self._rec_seen) > 500:
            self._rec_seen.pop(next(iter(self._rec_seen)))
        sid = rec.get("sessionId")
        if attempt["session_id"] is None or attempt["session_id"] != sid:
            return None                                   # a guest launch, or a session id that does not match the launch
        session = self.db.get_session(sid)
        if session["attempts"] and session["attempts"][-1]["attempt_id"] != attempt["attempt_id"]:
            return None                                   # an earlier launch of this session: a newer one owns the columns
        state = rec.get("state")
        path = rec.get("path") or None
        path_ok = not path or media.recording_ok(path, self.student_data.root, session["student_id"])
        if state not in dbm.RECORDING_STATUSES or rec.get("studentId") != session["student_id"] or not path_ok:
            print(f"[Motion Lab] ignored the recording report for request {rid}: unexpected state, student or path")
            return None
        if self.db.set_recording(sid, path, state, rec.get("bytes"), str(rec.get("message") or "")):
            return session["student_id"]
        return None

    def _fail_abandoned_recordings(self) -> set:
        """Unity closed or out of Play mode for recording_stale_seconds: a session still "recording" (or "requested"
        after its launch settled) can no longer get a finished video, so it is marked failed. A later "saved" report from
        Unity still wins. Returns the students whose record changed."""
        beat = self.unity.read_heartbeat()
        now = time.monotonic()
        if beat and beat.get("playing"):
            self._not_playing_since = None
            return set()
        if self._not_playing_since is None:
            self._not_playing_since = now
        if now - self._not_playing_since < self.recording_stale_seconds:
            return set()
        changed = set()
        for sid in self.db.sessions_with_recording(("recording", "requested")):
            s = self.db.get_session(sid)
            last = s["attempts"][-1] if s["attempts"] else None
            if last is not None and last["outcome"] == "pending":
                continue                                  # Unity is still starting or opening this lesson
            if s["recording_status"] == "requested" and last is not None and last["outcome"] == "failed":
                self.db.set_recording(sid, s["recording_path"], "off", message="Not recorded: the lesson did not start.")
            else:
                self.db.set_recording(sid, s["recording_path"], "failed", s["recording_bytes"],
                                      "Unity stopped before the video was finished.")
            changed.add(s["student_id"])
        return changed

    def _recording_not_started(self, session_id: int | None, why: str) -> None:
        """A launch that never played leaves no recording: its 'requested' status becomes 'off'."""
        if session_id is None:
            return
        s = self.db.get_session(session_id)
        if s["recording_status"] == "requested":
            self.db.set_recording(session_id, s["recording_path"], "off", message=f"Not recorded: {why}.")

    def recording_now(self) -> dict:
        """What Unity is recording right now: {state, studentId, moduleId, sessionId, startedUnix, path}."""
        out = {"state": "off", "studentId": None, "moduleId": None, "sessionId": None, "startedUnix": None, "path": None}
        if not self.editor_mode:
            return out
        rec = self.unity.read_recording() or {}
        beat = self.unity.read_heartbeat()
        if rec.get("state") not in ("recording", "saved", "failed") or (rec.get("state") == "recording" and not (beat and beat.get("playing"))):
            return out
        attempt = self.db.attempt_for_request(str(rec.get("requestId") or ""))
        out.update(state=rec["state"], studentId=rec.get("studentId") or None, sessionId=rec.get("sessionId") or None,
                   moduleId=attempt["module_id"] if attempt else None, startedUnix=rec.get("startedUnix") or None,
                   path=rec.get("path") or None)
        return out

    def live_status(self) -> dict:
        self.poll_recording()
        return {**self.live.status(self.editor_mode), "recording": self.recording_now()}

    def list_recordings(self, student_id: str) -> list[dict]:
        self.db.get_student(student_id)                    # NotFound -> 404
        if self.student_data is None:
            return []
        now = self.recording_now()
        active = now["path"] if now["state"] == "recording" else None
        return media.list_recordings(self.student_data.root, student_id, active)

    def recording_file(self, student_id: str, module_id: str, name: str):
        if self.student_data is None:
            return None
        return media.resolve_recording(self.student_data.root, student_id, module_id, name)

    def start_monitor(self, interval: float = 1.0) -> None:
        def run():
            while not self._stop.wait(interval):
                try:
                    self.poll_pending()
                    self.poll_recording()
                except Exception as e:   # keep the monitor alive; the next poll retries
                    print(f"[Motion Lab] launch monitor: {e}")
        threading.Thread(target=run, name="motionlab-launch-monitor", daemon=True).start()

    def stop_monitor(self) -> None:
        self._stop.set()

    # ------------------------------------------------------------------ export
    def export_csv(self) -> dict:
        unknown = [c for c in self.study.export_columns if c not in EXPORT_COLUMNS]
        if unknown:
            raise dbm.ValidationError({"export": f"study.json export.columns has unknown columns: {', '.join(unknown)}"})
        cols = list(self.study.export_columns or EXPORT_COLUMNS)
        if not self.study.export_include_student_id:
            cols = [c for c in cols if c != "student_id"]
        labels = {m.id: m.label for m in self.manifest.modules}
        rows = list(reversed(self.db.list_sessions(limit=1_000_000)))
        out_dir = self.data_dir / "exports"
        out_dir.mkdir(parents=True, exist_ok=True)
        stem = f"motionlab-sessions-{dt.datetime.now():%Y%m%d-%H%M%S}"
        path, n = out_dir / f"{stem}.csv", 1
        while path.exists():
            n += 1
            path = out_dir / f"{stem}-{n}.csv"
        with open(path, "x", newline="", encoding="utf-8") as f:
            w = csv.writer(f)
            w.writerow(cols)
            for r in rows:
                r["module_label"] = labels.get(r["module_id"], r["module_id"])
                w.writerow([_cell(r.get(c)) for c in cols])
        return {"path": str(path), "rows": len(rows), "columns": cols}


def _cell(value) -> str:
    """CSV cell; free text that a spreadsheet would run as a formula is prefixed with a quote."""
    if value is None:
        return ""
    s = str(value)
    return "'" + s if isinstance(value, str) and s[:1] in ("=", "+", "-", "@", "\t", "\r") else s
