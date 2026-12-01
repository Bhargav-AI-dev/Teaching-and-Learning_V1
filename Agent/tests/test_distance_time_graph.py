"""Distance Time Graph module, and the core through it. python -m pytest Agent/tests  (from the project folder, with the Agent virtual environment active)"""

import json
import shutil
from pathlib import Path

import pytest

from tutor_agent import cli
from tutor_agent.cli import write_demo
from tutor_agent.core import metrics
from tutor_agent.core.graph import all_errors, plan_student
from tutor_agent.core.questions import question_errors as _question_errors
from tutor_agent.core.store import Store
from tutor_agent.modules.distance_time_graph import MODULE, heuristic
from tutor_agent.modules.distance_time_graph.build import DEFAULT_COURSES, build_plan, default_plan
from tutor_agent.modules.distance_time_graph.models import Course, PlanDecision, RunRules
from tutor_agent.modules.distance_time_graph.rules import course_errors, solve


def analyse(sessions):
    return metrics.analyse(sessions, MODULE)


def question_errors(q):
    return _question_errors(q, MODULE)


PROJECT_DATA = Path(__file__).resolve().parents[2] / "StudentData"


@pytest.fixture
def store(tmp_path):
    root = tmp_path / "StudentData"
    root.mkdir()
    shutil.copy(PROJECT_DATA / "question_bank.json", root / "question_bank.json")
    s = Store(root, MODULE)
    write_demo(s)
    return s


# ---------------------------------------------------------------- rules / solver

def test_default_courses_are_valid_and_winnable():
    for c in DEFAULT_COURSES:
        assert course_errors(c) == [], c.id
        assert solve(c) is not None, c.id


def test_solver_respects_rules():
    c = next(x for x in DEFAULT_COURSES if x.id == "1D")          # 0 -> 60 m
    assert solve(c, RunRules(maxSpeed=2)) is None                 # would need 30 s
    assert solve(c, RunRules(maxSpeed=4)) == [(0, 0), (15, 60)]
    assert solve(c, RunRules(maxSpeed=4, finishBy=12)) is None
    bridge = next(x for x in DEFAULT_COURSES if x.id == "2A")
    assert solve(bridge, RunRules(maxPoints=3)) is None           # level 2 needs 4 points
    assert solve(bridge) == [(0, 0), (1, 40), (8, 40), (9, 60)]


def test_course_limits():
    assert course_errors(Course(id="x", kind=0, goal=85))
    assert course_errors(Course(id="x", kind=0, goal=42))         # not a multiple of 5
    assert course_errors(Course(id="x", kind=1, waitPad=40, bridgeEnd=70))   # 30 m bridge
    assert course_errors(Course(id="x", kind=1, waitPad=40, bridgeEnd=60, bridgeOpen=2, bridgeClose=8, waitTime=2))
    assert course_errors(Course(id="x", kind=2, turnaround=40, goal=35))


def test_question_bank_is_valid():
    bank = Store(PROJECT_DATA, MODULE).bank()
    assert len({q.id for q in bank}) == len(bank) >= 12
    assert all(question_errors(q) == [] for q in bank)
    assert {"rise-steeper", "flat-wait", "fall-return"} <= {q.id for q in bank}


# ---------------------------------------------------------------- metrics and the rule-based planner

def test_metrics_tell_the_demo_students_apart(store):
    a, b = analyse(store.sessions("demo-a")), analyse(store.sessions("demo-b"))
    assert b["bands"] == {**b["bands"], "rising": "strong", "flat": "strong", "falling": "strong"}
    assert a["bands"]["flat"] == "struggling" and a["bands"]["falling"] == "struggling"
    assert a["levels"][1]["failReasons"] == {"no_wait": 1, "early": 1}


@pytest.mark.parametrize("student", ["demo-a", "demo-b"])
def test_heuristic_plans_are_valid(store, student):
    metrics = analyse(store.sessions(student))
    plan = build_plan(heuristic.decide(metrics, store.bank()), student, 1)
    assert all_errors(MODULE, plan, store.bank()) == []


def test_heuristic_personalises(store):
    bank = store.bank()
    a = build_plan(heuristic.decide(analyse(store.sessions("demo-a")), bank), "demo-a", 1)
    b = build_plan(heuristic.decide(analyse(store.sessions("demo-b")), bank), "demo-b", 1)
    # Struggling on the bridge: wide windows and a hint about waiting from the start.
    assert min(c.bridgeClose - c.bridgeOpen for c in a.levels[1].courses) >= 7
    assert a.levels[1].hintAfterFailures == 0 and "flat" in a.levels[1].hintText
    assert a.afterFailure == "easier"
    # Confident: speed limits, fewer hints, harder questions.
    assert b.levels[0].rules.maxSpeed > 0 and not b.levels[0].hints.previewCar
    diff = {q.id: q.difficulty for q in bank}
    assert sum(diff[q] for q in b.questionIds) > sum(diff[q] for q in a.questionIds)
    assert len(set(a.questionIds)) == 3


# ---------------------------------------------------------------- the LangGraph agent

class FakeLLM:
    """Returns the queued decisions in turn and records what it was told."""
    def __init__(self, *answers):
        self.answers = list(answers)
        self.prompts = []

    def __call__(self, module, messages):
        self.prompts.append(messages[-1].content)
        answer = self.answers.pop(0)
        if isinstance(answer, Exception):
            raise answer
        return answer


def _decision(store, student) -> PlanDecision:
    return heuristic.decide(analyse(store.sessions(student)), store.bank())


def test_llm_plan_is_written(store):
    good = _decision(store, "demo-a").model_copy(update={"rationale": "LLM says so", "teacherNote": "note"})
    state = plan_student(store, "demo-a", FakeLLM(good))
    assert state["source"] == "llm" and state["tries"] == 1
    written = json.loads(store.plan_path("demo-a").read_text())
    assert written["rationale"] == "LLM says so" and written["schema"] == 1 and len(written["levels"]) == 3
    profile = store.profile("demo-a")
    assert profile["plans"][-1]["source"] == "llm" and "20260101T090000Z:incomplete" in profile["processedSessions"]


def test_invalid_llm_plan_is_repaired(store):
    good = _decision(store, "demo-b")
    bad = good.model_copy(deep=True)
    bad.level1.courses[0].goal = 95                  # off the track
    bad.questionIds = ["made-up", "flat-wait", "fall-return"]
    llm = FakeLLM(bad, good)
    state = plan_student(store, "demo-b", llm)
    assert state["source"] == "llm" and state["tries"] == 2
    assert "REJECTED" in llm.prompts[1] and "95" in llm.prompts[1] and "made-up" in llm.prompts[1]


def test_skipping_an_unmastered_level_is_rejected(store):
    good = _decision(store, "demo-b")
    skip = good.model_copy(update={"startLevel": 1})   # Level 1 passed in only one session
    llm = FakeLLM(skip, good)
    state = plan_student(store, "demo-b", llm)
    assert state["tries"] == 2 and state["plan"].startLevel == 0
    assert "skips Level 1" in llm.prompts[1]


def test_falls_back_after_three_bad_answers(store):
    good = _decision(store, "demo-b")
    bad = good.model_copy(deep=True)
    bad.level3.rules = RunRules(maxSpeed=2)           # 80 m out and back at 2 m/s cannot fit in 20 s
    state = plan_student(store, "demo-b", FakeLLM(bad, ValueError("garbled"), bad))
    assert state["source"] == "heuristic" and state["tries"] == 3
    assert all_errors(MODULE, state["plan"], store.bank()) == []


def test_new_student_gets_the_default_plan_without_llm(store):
    llm = FakeLLM()
    state = plan_student(store, "nobody", llm)
    assert state["source"] == "default" and llm.prompts == []
    assert [c.id for c in state["plan"].levels[0].courses] == ["1A", "1B", "1C", "1D"]
    assert all_errors(MODULE, default_plan("x"), store.bank()) == []


def test_dry_run_writes_nothing(store):
    plan_student(store, "demo-a", None, dry_run=True)
    assert not store.plan_path("demo-a").exists()


# ---------------------------------------------------------------- broken files and the watcher

def _write_session(store, sid, name, data):
    folder = store.sessions_dir(sid)
    folder.mkdir(parents=True, exist_ok=True)
    (folder / name).write_text(data if isinstance(data, str) else json.dumps(data), encoding="utf-8")


def test_malformed_files_are_skipped_not_fatal(store):
    good = len(store.sessions("demo-a"))
    _write_session(store, "demo-a", "20250101T000000Z.json", '{"sessionId": "half wri')
    _write_session(store, "demo-a", "20250102T000000Z.json", {"sessionId": "x", "studentId": "demo-a",
                                                               "attempts": [{"level": "two", "success": "maybe"}]})
    assert len(store.sessions("demo-a")) == good
    store.plan_path("demo-a").write_text(json.dumps({"planId": "p", "levels": "oops"}), encoding="utf-8")
    assert store.plan("demo-a") is None
    assert plan_student(store, "demo-a", None)["source"] == "heuristic"


def test_bank_drops_questions_the_game_would_drop(store):
    path = store.root / "question_bank.json"
    data = json.loads(path.read_text(encoding="utf-8"))
    data["questions"].append({**data["questions"][0], "id": "broken", "options": ["only one"]})
    data["questions"].append({"id": "no-prompt"})
    path.write_text(json.dumps(data), encoding="utf-8")
    ids = {q.id for q in store.bank()}
    assert "broken" not in ids and "no-prompt" not in ids and "rise-steeper" in ids


def test_plan_all_continues_past_a_broken_student(store, monkeypatch, capsys):
    calls = []

    def fake_plan(st, sid, fn, dry):
        calls.append(sid)
        if sid == "demo-a":
            raise RuntimeError("disk full")
        return plan_student(st, sid, fn, dry)

    monkeypatch.setattr(cli, "plan_student", fake_plan)
    with pytest.raises(SystemExit, match="demo-a"):
        cli.main(["--data", str(store.root), "--no-llm", "-m", "dtg", "plan", "--all"])
    assert calls == ["demo-a", "demo-b"] and store.plan_path("demo-b").exists()


def test_bad_student_id_is_a_clean_error(store):
    for argv in (["show", "../x"], ["--no-llm", "plan", "../x"]):
        with pytest.raises(SystemExit, match="bad student id"):
            cli.main(["--data", str(store.root), *argv])


def test_watch_survives_errors_and_does_not_retry_until_something_changes(store, monkeypatch):
    calls = []

    def fake_plan(st, sid, fn, dry):
        calls.append(sid)
        if sid == "demo-a":
            raise RuntimeError("LLM down")
        return plan_student(st, sid, fn, dry)

    sleeps = []

    def fake_sleep(_):
        sleeps.append(1)
        if len(sleeps) == 1:   # a new session for demo-a arrives between the 1st and 2nd poll
            _write_session(store, "demo-a", "20260102T090000Z.json",
                           {"sessionId": "20260102T090000Z", "studentId": "demo-a", "status": "ended"})
        if len(sleeps) == 3:
            raise KeyboardInterrupt

    monkeypatch.setattr(cli, "plan_student", fake_plan)
    monkeypatch.setattr(cli.time, "sleep", fake_sleep)
    with pytest.raises(KeyboardInterrupt):
        cli.main(["--data", str(store.root), "--no-llm", "watch"])
    # poll 1: both tried (demo-a fails); poll 2: demo-a retried once because a session arrived; poll 3: nothing new.
    assert calls == ["demo-a", "demo-b", "demo-a"]


def test_watch_plans_from_a_session_left_in_progress_by_a_crash(store):
    import os
    import time
    _write_session(store, "demo-b", "20260102T090000Z.json",
                   {"sessionId": "20260102T090000Z", "studentId": "demo-b", "status": "in_progress"})
    plan_student(store, "demo-b", None)
    assert cli._pending(store, "demo-b") == []
    _write_session(store, "demo-b", "20260103T090000Z.json",
                   {"sessionId": "20260103T090000Z", "studentId": "demo-b", "status": "in_progress"})
    assert cli._pending(store, "demo-b") == []                     # still being played
    old = time.time() - cli.STALE_SECONDS - 60
    os.utime(store.sessions_dir("demo-b") / "20260103T090000Z.json", (old, old))
    assert cli._pending(store, "demo-b") == ["20260103T090000Z:in_progress"]


def test_plan_numbers_keep_counting_past_the_trimmed_history(store):
    for _ in range(22):
        state = plan_student(store, "demo-a", None)
    profile = store.profile("demo-a")
    assert len(profile["plans"]) == 20 and profile["planCount"] == 22
    assert state["plan"].levels[0].courses[0].id == "1a22"


# ---------------------------------------------------------------- personalisation details

def test_a_level_never_played_is_not_strong_from_the_quiz_alone(store):
    s = store.sessions("demo-b")[0]
    s.attempts = [a for a in s.attempts if a.level != 0]          # Level 1 not played, rising quiz answer right
    m = analyse([s])
    assert m["mastery"]["rising"] == 1.0 and m["bands"]["rising"] == "developing"
    plan = build_plan(heuristic.decide(m, store.bank()), "demo-b", 1)
    assert plan.levels[0].rules.maxSpeed == 0 and plan.levels[0].hints.previewCar


def test_no_hint_about_a_rule_the_new_plan_drops(store):
    s = store.sessions("demo-a")[0]
    for a in s.attempts:
        if a.level == 2 and not a.success:
            a.reason, a.rules = "too_slow", RunRules(finishBy=16)
    m = analyse([s])
    level3 = heuristic.decide(m, store.bank()).level3
    assert level3.rules.finishBy == 0 and level3.hintText != heuristic.HINTS["too_slow"]
