"""Reads and writes the StudentData folder shared with the games.

    StudentData/roster.json                                   {"students": [{"id", "name", "grade"}]}, all modules
    StudentData/<module>/question_bank.json                   {"questions": [...]}
    StudentData/students/<id>/<module>/plan.json              written here, read by the game at session start
    StudentData/students/<id>/<module>/profile.json           written here only (mastery, plan history)
    StudentData/students/<id>/<module>/sessions/*.json        written by the game

A module with legacy_layout (Distance Time Graph, the first game) keeps its files one level up:
StudentData/question_bank.json and StudentData/students/<id>/{plan.json, profile.json, sessions/}.
"""

from __future__ import annotations

import json
import logging
import os
import re
import time
from pathlib import Path

from pydantic import ValidationError

from .models import Question, RosterEntry, plan_edited
from .questions import question_errors

SAFE_ID = re.compile(r"^[A-Za-z0-9_-]{1,40}$")
log = logging.getLogger("tutor_agent")


class Store:
    def __init__(self, root: str | os.PathLike, module):
        self.root = Path(root)
        self.module = module

    # ---------------------------------------------------------------- paths
    def student_dir(self, student_id: str) -> Path:
        if not SAFE_ID.match(student_id):
            raise ValueError(f"bad student id {student_id!r} (letters, digits, - and _ only)")
        base = self.root / "students" / student_id
        return base if self.module.legacy_layout else base / self.module.key

    def bank_path(self) -> Path:
        return self.root / "question_bank.json" if self.module.legacy_layout else self.root / self.module.key / "question_bank.json"

    def plan_path(self, student_id: str) -> Path:
        return self.student_dir(student_id) / "plan.json"

    def profile_path(self, student_id: str) -> Path:
        return self.student_dir(student_id) / "profile.json"

    def sessions_dir(self, student_id: str) -> Path:
        return self.student_dir(student_id) / "sessions"

    # ---------------------------------------------------------------- reading
    def roster(self) -> list[RosterEntry]:
        data = _read_json(self.root / "roster.json") or {}
        entries = [_validate(RosterEntry, s, "roster entry") for s in data.get("students", []) if isinstance(s, dict)]
        return [s for s in entries if s and SAFE_ID.match(s.id)]

    def student(self, student_id: str) -> RosterEntry:
        return next((s for s in self.roster() if s.id == student_id), RosterEntry(id=student_id, name=student_id))

    def bank(self) -> list[Question]:
        """The question bank without the questions the game would drop, so plans never name one."""
        data = _read_json(self.bank_path()) or {}
        questions = []
        for raw in data.get("questions", []):
            q = _validate(Question, raw, "question bank entry")
            errors = question_errors(q, self.module) if q else []
            if errors:
                _warn_once(f"{self.module.key} question bank: skipped {q.id}: {'; '.join(errors)}")
            elif q:
                questions.append(q)
        return questions

    def sessions(self, student_id: str) -> list:
        """All session logs of a student in this module, oldest first. Half-written or malformed files are skipped."""
        folder = self.sessions_dir(student_id)
        logs = []
        for f in sorted(folder.glob("*.json")) if folder.exists() else []:
            data = _read_json(f)
            s = _validate(self.module.session_model, data, str(f)) if data is not None else None
            if s is not None:
                logs.append(s)
        return logs

    def session_age_seconds(self, student_id: str, session_id: str) -> float | None:
        """Seconds since the game last rewrote the session file (None when it is gone)."""
        try:
            return time.time() - (self.sessions_dir(student_id) / f"{session_id}.json").stat().st_mtime
        except OSError:
            return None

    def plan(self, student_id: str):
        """The student's plan; teacherEdited is also true when the file changed after the agent wrote it."""
        path = self.plan_path(student_id)
        data = _read_json(path)
        plan = _validate(self.module.plan_model, data, str(path)) if data else None
        if plan is not None and not plan.teacherEdited:
            plan.teacherEdited = plan_edited(path.read_text(encoding="utf-8-sig"))
        return plan

    def profile(self, student_id: str) -> dict:
        return _read_json(self.profile_path(student_id)) or {"studentId": student_id, "plans": [], "processedSessions": []}

    # ---------------------------------------------------------------- writing
    def write_plan(self, plan) -> Path:
        path = self.plan_path(plan.studentId)
        old = self.plan(plan.studentId) if path.exists() else None
        if old is not None and old.teacherEdited:
            log.warning(f"replacing {path}, which a teacher edited (planId {old.planId})")
        _write_text(path, plan.stamped_json())
        return path

    def write_profile(self, student_id: str, profile: dict) -> Path:
        path = self.profile_path(student_id)
        _write_text(path, json.dumps(profile, indent=2))
        return path


_warned: set[str] = set()   # the watcher re-reads every few seconds; say each problem once


def _warn_once(message: str) -> None:
    if message not in _warned:
        _warned.add(message)
        log.warning(message)


def _validate(model, data, where: str):
    """The parsed model, or None (with a warning) when the file has the wrong shape."""
    try:
        return model.model_validate(data)
    except ValidationError as e:
        _warn_once(f"skipped {where}: {e.error_count()} field error(s), first: {e.errors()[0]['msg']}")
        return None


def _read_json(path: Path):
    try:
        # utf-8-sig: files saved by some Windows editors start with a BOM
        return json.loads(path.read_text(encoding="utf-8-sig"))
    except FileNotFoundError:
        return None
    except (json.JSONDecodeError, OSError):
        return None


def _write_text(path: Path, text: str) -> None:
    """Atomic write, so the game never reads half a plan."""
    path.parent.mkdir(parents=True, exist_ok=True)
    tmp = path.with_suffix(path.suffix + ".tmp")
    tmp.write_text(text, encoding="utf-8")
    os.replace(tmp, path)
