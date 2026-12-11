"""Research export: every module's session logs as flat CSV tables, without student names
(Docs/Research_Data_Parameters.md).

    students.csv     one row per student: grade, condition
    sessions.csv     one row per session: study, condition, build, device, plan provenance, comfort, totals
    attempts.csv     one row per run of a level
    quiz_items.csv   one row per final-check question: answer, correct, time, answer changes, confidence
    events.csv       one row per interruption or hint (focus lost, app paused, headset off, recenter, hint)

With pseudonymise, student ids become P001, P002, ... and the key goes to <out>_pseudonym_key.csv next to (not
inside) the export folder; keep it apart from the export.
"""

from __future__ import annotations

import csv
import json
from pathlib import Path

from .models import RosterEntry, SessionLog
from .store import SAFE_ID, Store

STUDENTS = ["studentId", "grade", "condition"]
SESSIONS = ["studentId", "module", "sessionId", "schema", "condition", "studyId", "site", "facilitator", "status",
            "startedUtc", "endedUtc", "seconds", "startLevel", "planId", "planSource", "planAgentModel",
            "planAgentVersion", "planTeacherEdited", "appVersion", "unityVersion", "platform", "deviceModel", "xrDevice",
            "headset", "refreshRate", "avgFps", "minFps", "lowFpsSeconds", "focusLostSeconds", "headsetOffSeconds",
            "headMovedMeters", "headTurnedDegrees", "attempts", "successes", "hintsShown", "quizzes", "lastQuizScore",
            "lastQuizItems", "interruptions"]
ATTEMPTS = ["studentId", "module", "sessionId", "condition", "attempt", "level", "variantId", "success", "reason",
            "atSeconds", "editSeconds", "edits", "replays", "pauses", "hintShown", "hintAtSeconds", "hintRequested",
            "values"]
QUIZ_ITEMS = ["studentId", "module", "sessionId", "condition", "quiz", "route", "atSeconds", "item", "questionId",
              "concept", "answer", "correct", "itemSeconds", "answerChanges", "confidence"]
EVENTS = ["studentId", "module", "sessionId", "condition", "type", "atSeconds", "seconds", "detail"]
INTERRUPTIONS = {"focus_lost", "app_paused", "headset_off"}


def _at(values: list, i: int, default=-1):
    return values[i] if i < len(values) else default


def _student_ids(root: Path, roster: list[RosterEntry]) -> list[str]:
    """The roster's students, then anyone with a session folder who is not on it."""
    ids = [s.id for s in roster]
    folder = root / "students"
    if folder.exists():
        ids += sorted(p.name for p in folder.iterdir() if p.is_dir() and SAFE_ID.match(p.name) and p.name not in ids)
    return ids


def collect(root: str | Path, modules: list, pseudonymise: bool = False) -> dict[str, list[dict]]:
    """The export's tables as lists of rows (also "key": the pseudonym key, empty unless pseudonymise)."""
    root = Path(root)
    roster = Store(root, modules[0]).roster() if modules else []
    by_id = {s.id: s for s in roster}
    ids = _student_ids(root, roster)
    alias = {sid: (f"P{i + 1:03d}" if pseudonymise else sid) for i, sid in enumerate(ids)}
    tables: dict[str, list[dict]] = {"students": [], "sessions": [], "attempts": [], "quiz_items": [], "events": [],
                                     "key": [{"pseudonym": alias[sid], "studentId": sid} for sid in ids] if pseudonymise else []}
    for sid in ids:
        entry = by_id.get(sid, RosterEntry(id=sid))
        tables["students"].append({"studentId": alias[sid], "grade": entry.grade, "condition": entry.condition})
        for module in modules:
            for s in Store(root, module).sessions(sid):
                _add_session(tables, alias[sid], module.key, s, entry.condition)
    return tables


def _add_session(tables: dict, pid: str, module: str, s: SessionLog, roster_condition: str) -> None:
    c, comfort = s.context, s.comfort
    condition = c.condition or roster_condition
    base = {"studentId": pid, "module": module, "sessionId": s.sessionId, "condition": condition}
    last = s.quizzes[-1] if s.quizzes else None
    tables["sessions"].append({
        **base, "schema": s.schema_version, "studyId": c.studyId, "site": c.site, "facilitator": c.facilitator,
        "status": s.status, "startedUtc": s.startedUtc, "endedUtc": s.endedUtc, "seconds": s.seconds,
        "startLevel": s.startLevel, "planId": s.planId, "planSource": c.planSource, "planAgentModel": c.planAgentModel,
        "planAgentVersion": c.planAgentVersion, "planTeacherEdited": c.planTeacherEdited, "appVersion": c.appVersion,
        "unityVersion": c.unityVersion, "platform": c.platform, "deviceModel": c.deviceModel, "xrDevice": c.xrDevice,
        "headset": c.headset, "refreshRate": c.refreshRate, "avgFps": comfort.avgFps, "minFps": comfort.minFps,
        "lowFpsSeconds": comfort.lowFpsSeconds, "focusLostSeconds": comfort.focusLostSeconds,
        "headsetOffSeconds": comfort.headsetOffSeconds, "headMovedMeters": comfort.headMovedMeters,
        "headTurnedDegrees": comfort.headTurnedDegrees, "attempts": len(s.attempts),
        "successes": sum(a.success for a in s.attempts), "hintsShown": sum(a.hintShown for a in s.attempts),
        "quizzes": len(s.quizzes), "lastQuizScore": last.score if last else "",
        "lastQuizItems": len(last.questionIds) if last else "",
        "interruptions": sum(e.type in INTERRUPTIONS for e in s.events),
    })
    for i, a in enumerate(s.attempts):
        tables["attempts"].append({
            **base, "attempt": i + 1, "level": a.level + 1, "variantId": a.variantId, "success": a.success,
            "reason": a.reason, "atSeconds": a.atSeconds, "editSeconds": a.editSeconds, "edits": a.edits,
            "replays": a.replays, "pauses": a.pauses, "hintShown": a.hintShown, "hintAtSeconds": a.hintAtSeconds,
            "hintRequested": a.hintRequested, "values": json.dumps({v.name: v.value for v in a.values}),
        })
    for qi, q in enumerate(s.quizzes):
        for i, qid in enumerate(q.questionIds):
            tables["quiz_items"].append({
                **base, "quiz": qi + 1, "route": q.route, "atSeconds": q.atSeconds, "item": i + 1, "questionId": qid,
                "concept": _at(q.concepts, i, ""), "answer": _at(q.answers, i), "correct": _at(q.correct, i, False),
                "itemSeconds": _at(q.itemSeconds, i), "answerChanges": _at(q.answerChanges, i),
                "confidence": _at(q.confidence, i),
            })
    for e in s.events:
        tables["events"].append({**base, "type": e.type, "atSeconds": e.atSeconds, "seconds": e.seconds, "detail": e.detail})


def export(root: str | Path, modules: list, out: str | Path, pseudonymise: bool = False) -> list[Path]:
    """Writes the CSV tables to out and returns their paths."""
    out = Path(out)
    out.mkdir(parents=True, exist_ok=True)
    tables = collect(root, modules, pseudonymise)
    columns = {"students": STUDENTS, "sessions": SESSIONS, "attempts": ATTEMPTS, "quiz_items": QUIZ_ITEMS, "events": EVENTS}
    paths = []
    for name, cols in columns.items():
        paths.append(_write_csv(out / f"{name}.csv", cols, tables[name]))
    if pseudonymise:
        paths.append(_write_csv(key_path(out), ["pseudonym", "studentId"], tables["key"]))
    return paths


def key_path(out: str | Path) -> Path:
    out = Path(out)
    return out.parent / f"{out.name}_pseudonym_key.csv"


def _write_csv(path: Path, columns: list[str], rows: list[dict]) -> Path:
    with path.open("w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=columns)
        w.writeheader()
        w.writerows(rows)
    return path
