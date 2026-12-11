"""Keeps the Unity project's StudentData folder in step with Motion Lab:

    StudentData/roster.json                              each checked-in student is listed (id only, no names)
    StudentData/students/<student_id>/                   the student's folder; the Unity lessons write their sessions here
    StudentData/students/<student_id>/motionlab.json     Motion Lab's record: visits, fixed concepts, launches, completion,
                                                         and each session's gameplay recordings
    StudentData/students/<student_id>/recordings/<module>/*.mp4   Game view recordings (Unity Editor launches, media.py)

The lessons' own files (students/<id>/<module>/sessions/*.json) are written by Unity, never by Motion Lab.
"""
import json
import os
import threading
from pathlib import Path

from .db import STUDENT_ID_RE, now_local
from .media import session_recordings


class StudentDataFolder:
    def __init__(self, root: Path):
        self.root = Path(root)
        self._lock = threading.Lock()

    def student_dir(self, student_id: str) -> Path:
        if not STUDENT_ID_RE.match(student_id or ""):
            raise ValueError(f"bad student id '{student_id}'")
        return self.root / "students" / student_id

    def sync(self, student: dict, module_labels: dict) -> Path:
        """Writes the student's folder, roster entry and motionlab.json from the database record (db.get_student)."""
        with self._lock:
            folder = self.student_dir(student["student_id"])
            folder.mkdir(parents=True, exist_ok=True)
            self._add_to_roster(student["student_id"])
            record = {
                "schema": 1,
                "source": "Motion Lab",
                "studentId": student["student_id"],
                "createdAt": student["created_at"],
                "updatedAt": now_local(),
                "concepts": [{"moduleId": m, "label": module_labels.get(m, m)} for m in student["concepts"]],
                "visits": [{
                    "visitId": v["visit_id"], "date": v["visit_date"], "place": v["place"], "checkedInAt": v["created_at"],
                    "sessions": [{
                        "sessionId": s["session_id"], "moduleId": s["module_id"], "label": module_labels.get(s["module_id"], s["module_id"]),
                        "launchStatus": s["launch_status"], "launchAttempts": s["launch_attempts"], "lastLaunchAt": s["last_launch_at"],
                        "lastLaunchError": s["last_error"] if s["launch_status"] == "failed" else None,
                        "studyStatus": s["study_status"], "completedAt": s["completed_at"], "completionNote": s["completion_note"],
                        "recording": _recording(s),
                        "recordings": session_recordings(self.root, student["student_id"], s["module_id"], s["session_id"]),
                    } for s in reversed(student["sessions"]) if s["visit_id"] == v["visit_id"]],
                } for v in reversed(student["visits"])],
            }
            _write_json(folder / "motionlab.json", record)
            return folder

    def _add_to_roster(self, student_id: str) -> None:
        path = self.root / "roster.json"
        try:
            roster = json.loads(path.read_text(encoding="utf-8-sig")) if path.exists() else {}
        except ValueError:
            raise RuntimeError(f"{path} is not valid JSON; fix it so students can be added")
        students = roster.setdefault("students", [])
        if not any(isinstance(s, dict) and s.get("id") == student_id for s in students):
            students.append({"id": student_id, "name": student_id})
            _write_json(path, roster)


def _recording(s: dict) -> dict | None:
    """The session's latest recording as Unity reported it (None when nothing was recorded or requested)."""
    if not s.get("recording_status"):
        return None
    return {"status": s["recording_status"], "path": s.get("recording_path"), "sizeBytes": s.get("recording_bytes"),
            "message": s.get("recording_message")}


def _write_json(path: Path, data: dict) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    tmp = path.with_name(path.name + ".tmp")
    tmp.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    os.replace(tmp, path)
