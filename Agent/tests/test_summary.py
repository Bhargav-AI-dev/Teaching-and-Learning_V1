"""The cross-module profile: summary.json per student and class_summary.json, over every module."""

import json
import shutil
from pathlib import Path

import pytest

from tutor_agent import modules
from tutor_agent.cli import main, write_demo
from tutor_agent.core.graph import plan_student
from tutor_agent.core.store import Store
from tutor_agent.core.summary import THEMES, class_summary, summarise_student, summary_path

PROJECT_DATA = Path(__file__).resolve().parents[2] / "StudentData"
ALL = list(modules.MODULES.values())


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
    for m in ALL:
        write_demo(Store(root, m))
    return root


def test_every_concept_has_a_known_skill():
    for m in ALL:
        assert set(m.concept_themes) == set(m.concepts), m.key
        assert set(m.concept_themes.values()) <= set(THEMES), m.key


def test_confident_student(root):
    s = summarise_student(root, ALL, "demo-b", "Demo B")
    assert s["overall"]["modulesPlayed"] == len(ALL) and s["overall"]["notStarted"] == []
    assert s["overall"]["band"] == "strong" and s["overall"]["crossModuleWeaknesses"] == []
    assert "Strong in every module played." in s["teacherNote"]
    # a weak concept in a single module is a focus point, but not a cross-module weakness
    assert {p["module"] for p in s["focus"]} == {"speed", "speed_time_graph", "distance_displacement"}
    assert not any(p["crossModule"] for p in s["focus"])


def test_struggling_student_has_cross_module_weaknesses(root):
    s = summarise_student(root, ALL, "demo-a", "Demo A")
    assert s["skills"]["direction"]["weakIn"] == ["velocity", "distance_displacement", "rest_and_motion"]
    assert "direction" in s["overall"]["crossModuleWeaknesses"]
    assert "Weak across modules in" in s["teacherNote"] and "more skill(s)" in s["teacherNote"]
    assert len(s["focus"]) == 3 and all(p["crossModule"] for p in s["focus"])
    masteries = [p["mastery"] for p in s["focus"]]
    assert masteries == sorted(masteries)


def test_new_and_partial_students(root):
    s = summarise_student(root, ALL, "nobody")
    assert s["overall"]["modulesPlayed"] == 0 and s["overall"]["band"] == "new"
    assert s["teacherNote"] == "nobody has not played any module yet."
    folder = Store(root, modules.get("ram")).sessions_dir("solo")
    folder.mkdir(parents=True)
    src = Store(root, modules.get("ram")).sessions_dir("demo-b") / "20260101T090000Z.json"
    log = json.loads(src.read_text(encoding="utf-8"))
    log["studentId"] = "solo"
    (folder / src.name).write_text(json.dumps(log), encoding="utf-8")
    s = summarise_student(root, ALL, "solo")
    assert s["overall"]["modulesPlayed"] == 1 and len(s["overall"]["notStarted"]) == len(ALL) - 1
    assert s["modules"]["rest_and_motion"]["band"] == "strong" and s["modules"]["speed"]["band"] == "new"


def test_teacher_notes_come_from_the_module_profiles(root):
    ram = Store(root, modules.get("ram"))
    plan_student(ram, "demo-a", None)
    s = summarise_student(root, ALL, "demo-a")
    assert s["modules"]["rest_and_motion"]["teacherNote"] == ram.profile("demo-a")["plans"][-1]["teacherNote"] != ""
    assert s["modules"]["speed"]["teacherNote"] == ""   # not planned yet


def test_class_summary(root):
    data = class_summary([summarise_student(root, ALL, sid) for sid in ("demo-a", "demo-b")])
    assert [x["studentId"] for x in data["students"]] == ["demo-a", "demo-b"]
    assert data["students"][1]["modules"]["velocity"] == "strong"
    counts = [len(x["weakStudents"]) for x in data["skills"]]
    assert counts == sorted(counts, reverse=True) and data["skills"][0]["weakStudents"] == ["demo-a"]


def test_plan_all_writes_the_summaries(root, capsys):
    main(["--data", str(root), "--no-llm", "plan", "--all"])
    summary = json.loads(summary_path(root, "demo-a").read_text(encoding="utf-8"))
    assert summary["modules"]["speed"]["teacherNote"]   # written after the plans
    assert (root / "class_summary.json").exists()
    capsys.readouterr()
    main(["--data", str(root), "--dry-run", "summary", "demo-b"])
    out = capsys.readouterr().out
    assert "demo-b (Demo B (confident)): 10 modules played" in out and "(dry run)" in out


def test_plan_one_module_still_summarises_every_module(root):
    main(["--data", str(root), "-m", "ram", "--no-llm", "plan", "demo-b"])
    summary = json.loads(summary_path(root, "demo-b").read_text(encoding="utf-8"))
    assert set(summary["modules"]) == set(modules.MODULES)
    assert not (root / "class_summary.json").exists()   # only plan --all and watch rewrite the class table
