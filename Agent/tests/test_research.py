"""Research data: the schema 2 session fields (context, comfort, events, per-question timing, hint timing), plan
provenance, and the name-free CSV export."""

import csv
import json
import shutil
from pathlib import Path

import pytest

from tutor_agent import __version__, modules
from tutor_agent.cli import main, write_demo
from tutor_agent.core.graph import plan_student
from tutor_agent.core.models import SessionLog, plan_edited
from tutor_agent.core.research import collect, export, key_path
from tutor_agent.core.store import Store
from tutor_agent.modules.speed import MODULE as SPEED
from tutor_agent.modules.speed.models import SpeedPlan

PROJECT_DATA = Path(__file__).resolve().parents[2] / "StudentData"
ALL = list(modules.MODULES.values())

SCHEMA_2 = {
    "schema": 2, "module": "speed", "sessionId": "20260301T090000Z", "studentId": "s01", "studentName": "Asha Rao",
    "planId": "s01-p3", "startedUtc": "2026-03-01T09:00:00Z", "endedUtc": "2026-03-01T09:15:00Z", "status": "ended",
    "seconds": 900, "startLevel": 0,
    "context": {"appVersion": "0.9.2", "platform": "Android", "deviceModel": "Oculus Quest 3", "xrDevice": "OpenXR Display",
                "headset": "Head Tracking - OpenXR", "refreshRate": 72, "studyId": "pilot1", "site": "school-a",
                "facilitator": "f2", "condition": "adaptive", "planSource": "llm", "planAgentModel": "gpt-x",
                "planAgentVersion": "1.1.0"},
    "comfort": {"avgFps": 71.4, "minFps": 52, "lowFpsSeconds": 3, "focusLostSeconds": 12.5, "headsetOffSeconds": 30,
                "headMovedMeters": 41.2, "headTurnedDegrees": 5120},
    "events": [{"type": "headset_off", "atSeconds": 300, "seconds": 30},
               {"type": "hint", "atSeconds": 20.5, "detail": "colours"},
               {"type": "recenter", "atSeconds": 400}],
    "attempts": [{"level": 0, "success": False, "reason": "too_fast", "atSeconds": 60, "editSeconds": 40, "edits": 3,
                  "hintShown": True, "hintAtSeconds": 20.5, "hintRequested": False,
                  "values": [{"name": "speed", "value": 0.6}]},
                 {"level": 0, "success": True, "atSeconds": 120, "editSeconds": 30, "hintShown": True, "hintAtSeconds": 20.5}],
    "quizzes": [{"questionIds": ["w1", "w2", "w3"], "concepts": ["speed", "speed", "units"], "answers": [1, 2, -1],
                 "correct": [True, False, False], "itemSeconds": [12.3, 30.1, -1], "answerChanges": [0, 2, -1],
                 "confidence": [-1, -1, -1], "score": 1, "route": "final", "atSeconds": 800}],
}


@pytest.fixture
def root(tmp_path):
    root = tmp_path / "StudentData"
    root.mkdir()
    for m in ALL:
        bank = Store(PROJECT_DATA, m).bank_path()
        if bank.exists():
            target = Store(root, m).bank_path()
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy(bank, target)
        write_demo(Store(root, m))
    roster = json.loads((root / "roster.json").read_text(encoding="utf-8"))
    roster["students"].append({"id": "s01", "name": "Asha Rao", "grade": 9, "condition": "adaptive"})
    (root / "roster.json").write_text(json.dumps(roster), encoding="utf-8")
    folder = Store(root, SPEED).sessions_dir("s01")
    folder.mkdir(parents=True)
    (folder / "20260301T090000Z.json").write_text(json.dumps(SCHEMA_2), encoding="utf-8")
    return root


def test_schema_2_session_reads():
    s = SessionLog.model_validate(SCHEMA_2)
    assert s.schema_version == 2 and s.context.condition == "adaptive" and s.comfort.headsetOffSeconds == 30
    assert [e.type for e in s.events] == ["headset_off", "hint", "recenter"]
    assert s.attempts[0].hintAtSeconds == 20.5 and s.attempts[1].hintRequested is False
    assert s.quizzes[0].itemSeconds == [12.3, 30.1, -1] and s.quizzes[0].answerChanges[1] == 2


def test_schema_1_session_still_reads():
    old = {k: v for k, v in SCHEMA_2.items() if k not in ("context", "comfort", "events")}
    old["schema"] = 1
    old["quizzes"] = [{k: v for k, v in old["quizzes"][0].items() if k not in ("itemSeconds", "answerChanges", "confidence")}]
    s = SessionLog.model_validate(old)
    assert s.context.condition == "" and s.events == [] and s.quizzes[0].itemSeconds == []
    assert s.attempts[0].hintAtSeconds == 20.5 and s.attempts[1].hintAtSeconds == 20.5


def test_plan_records_provenance(root):
    store = Store(root, SPEED)
    state = plan_student(store, "demo-a", None)
    written = json.loads(store.plan_path("demo-a").read_text(encoding="utf-8"))
    assert written["source"] == state["source"] != "llm"
    assert written["agentModel"] == "" and written["agentVersion"] == __version__ and written["teacherEdited"] is False
    assert len(written["agentHash"]) == 16 and store.plan("demo-a").teacherEdited is False


def test_plan_edited_by_hand(root):
    store = Store(root, SPEED)
    plan_student(store, "demo-a", None)
    path = store.plan_path("demo-a")
    text = path.read_text(encoding="utf-8")
    assert not plan_edited(text)
    assert not plan_edited(text.replace("\n", "\r\n    "))          # re-indented or saved with Windows line ends
    path.write_text(text.replace('"startLevel": 0', '"startLevel": 1'), encoding="utf-8")
    assert store.plan("demo-a").teacherEdited is True
    assert not plan_edited('{"planId": "x"}')                        # no agentHash: an older plan, cannot tell


def test_plan_fingerprint_matches_the_game():
    """The same text as StudentData's SessionResearchTests.PlanEditedMatchesTheAgent, so both sides agree."""
    p = SpeedPlan(planId="s01-p2", studentId="s01", module="speed", source="llm", agentModel="gpt-x", levels=[],
                  teacherNote="Asha – très bien")
    text = p.stamped_json()
    assert p.agentHash == "bce1264a1c6b50a6" and '"agentHash": "bce1264a1c6b50a6"' in text


def test_export_has_no_names(root):
    out = root.parent / "export"
    paths = export(root, ALL, out)
    assert {p.name for p in paths} == {"students.csv", "sessions.csv", "attempts.csv", "quiz_items.csv", "events.csv"}
    for p in paths:
        text = p.read_text(encoding="utf-8")
        assert "Asha" not in text and "studentName" not in text


def test_export_rows(root):
    t = collect(root, ALL)
    session = next(r for r in t["sessions"] if r["studentId"] == "s01")
    assert session["condition"] == "adaptive" and session["headset"] == "Head Tracking - OpenXR"
    assert session["planAgentModel"] == "gpt-x" and session["interruptions"] == 1 and session["lastQuizScore"] == 1
    attempts = [r for r in t["attempts"] if r["studentId"] == "s01"]
    assert [a["level"] for a in attempts] == [1, 1] and json.loads(attempts[0]["values"]) == {"speed": 0.6}
    items = [r for r in t["quiz_items"] if r["studentId"] == "s01"]
    assert [(i["questionId"], i["itemSeconds"], i["answerChanges"]) for i in items] == [("w1", 12.3, 0), ("w2", 30.1, 2), ("w3", -1, -1)]
    assert {e["type"] for e in t["events"] if e["studentId"] == "s01"} == {"headset_off", "hint", "recenter"}
    student = next(r for r in t["students"] if r["studentId"] == "s01")
    assert student == {"studentId": "s01", "grade": 9, "condition": "adaptive"}


def test_old_sessions_take_the_roster_condition(root):
    roster = json.loads((root / "roster.json").read_text(encoding="utf-8"))
    for s in roster["students"]:
        s["condition"] = "control"
    (root / "roster.json").write_text(json.dumps(roster), encoding="utf-8")
    t = collect(root, ALL)
    demo = [r for r in t["sessions"] if r["studentId"].startswith("demo")]
    assert demo and all(r["condition"] == "control" for r in demo)
    assert next(r for r in t["sessions"] if r["studentId"] == "s01")["condition"] == "adaptive"   # recorded wins


def test_pseudonymised_export_keeps_the_key_outside(root):
    out = root.parent / "export"
    main(["--data", str(root), "export", "--out", str(out), "--pseudonymise"])
    key = key_path(out)
    assert key.exists() and key.parent == out.parent and not (out / key.name).exists()
    with key.open(encoding="utf-8") as f:
        mapping = {r["studentId"]: r["pseudonym"] for r in csv.DictReader(f)}
    with (out / "sessions.csv").open(encoding="utf-8") as f:
        ids = {r["studentId"] for r in csv.DictReader(f)}
    assert mapping["s01"] in ids and "s01" not in ids and all(i.startswith("P") for i in ids)
