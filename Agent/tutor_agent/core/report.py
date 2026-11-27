"""The path for a report-only module: the game logs sessions but reads no plan, so the agent only summarises them.

    load sessions -> analyse (core/metrics.py) -> module.report(metrics) -> profile.json

No LLM and no plan.json: the profile holds the mastery, the bands and the module's report for the teacher, and
processedSessions so `watch` re-reports only when a session finishes.
"""

from __future__ import annotations

from .graph import now_utc
from .metrics import analyse
from .store import Store


def report_student(store: Store, student_id: str, dry_run: bool = False) -> dict:
    module = store.module
    sessions = store.sessions(student_id)
    metrics = analyse(sessions, module)
    student = store.student(student_id)
    profile = dict(store.profile(student_id))
    profile.pop("plans", None)
    profile.update({
        "studentId": student_id,
        "module": module.key,
        "name": student.name or student_id,
        "updatedUtc": now_utc(),
        "mastery": metrics["mastery"],
        "bands": metrics["bands"],
        "report": module.report(metrics, student.name or student_id),
    })
    done = set(profile.get("processedSessions", []))
    done.update(f"{s.sessionId}:{s.status}" for s in sessions)
    profile["processedSessions"] = sorted(done)
    written = "(dry run)" if dry_run else str(store.write_profile(student_id, profile))
    return {"student_id": student_id, "metrics": metrics, "profile": profile, "written": written}
