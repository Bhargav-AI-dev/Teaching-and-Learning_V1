"""The core with a made-up second module: proves a new game plugs in without touching the core, uses the
per-module folders, and does not clash with Distance Time Graph for the same student."""

import json

import pytest
from pydantic import BaseModel, Field

from tutor_agent import cli, modules
from tutor_agent.core.graph import plan_student
from tutor_agent.core.metrics import analyse
from tutor_agent.core.models import DecisionBase, PlanBase
from tutor_agent.core.module import Module
from tutor_agent.core.questions import pick_questions
from tutor_agent.core.store import Store
from tutor_agent.modules.distance_time_graph import MODULE as DTG


class ToyLevel(BaseModel):
    speed: int = Field(description="Ball speed in m/s, 1-10.")


class ToyPlan(PlanBase):
    levels: list[ToyLevel]


class ToyDecision(DecisionBase):
    levels: list[ToyLevel]


class Toy(Module):
    key = "toy_motion"
    title = "Toy motion"
    levels = 3
    concepts = ("uniform", "graphs")
    level_concepts = {0: "uniform", 1: "uniform", 2: "graphs"}   # two levels teach the same idea
    plan_model = ToyPlan
    decision_model = ToyDecision
    system_prompt = "Plan the toy game."

    def default_plan(self, sid):
        return ToyPlan(planId=f"{sid}-default", studentId=sid, levels=[ToyLevel(speed=3)] * 3, questionIds=["q1", "q2", "q3"])

    def build_plan(self, d, sid, n):
        return ToyPlan(planId=f"{sid}-{n}", studentId=sid, levels=d.levels, startLevel=d.startLevel,
                       questionIds=d.questionIds, rationale=d.rationale, teacherNote=d.teacherNote)

    def plan_errors(self, plan, bank):
        e = [] if len(plan.levels) == 3 else ["give 3 levels"]
        return e + [f"Level {i + 1}: speed {x.speed} must be 1-10" for i, x in enumerate(plan.levels) if not 1 <= x.speed <= 10]

    def heuristic(self, metrics, bank):
        slow = metrics["bands"]["uniform"] == "struggling"
        return ToyDecision(levels=[ToyLevel(speed=2 if slow else 5)] * 3, questionIds=pick_questions(metrics, bank, self.concepts),
                           rationale="rule-based", teacherNote="note")


TOY = Toy()


def _q(qid, concept, level, difficulty=1):
    return {"id": qid, "concept": concept, "level": level, "difficulty": difficulty, "prompt": "?",
            "options": ["a", "b"], "correct": 0}


@pytest.fixture
def root(tmp_path, monkeypatch):
    monkeypatch.setitem(modules.MODULES, TOY.key, TOY)
    (tmp_path / "roster.json").write_text(json.dumps({"students": [{"id": "s1", "name": "One"}]}), encoding="utf-8")
    (tmp_path / TOY.key).mkdir()
    bank = [_q("q1", "uniform", 1), _q("q2", "uniform", 2, 2), _q("q3", "graphs", 3), _q("q4", "graphs", 3, 3),
            _q("bad-level", "graphs", 7), _q("bad-concept", "magic", 1)]
    (tmp_path / TOY.key / "question_bank.json").write_text(json.dumps({"questions": bank}), encoding="utf-8")
    return tmp_path


def _session(store, sid, name, attempts, status="ended"):
    folder = store.sessions_dir(sid)
    folder.mkdir(parents=True, exist_ok=True)
    (folder / f"{name}.json").write_text(json.dumps({"module": TOY.key, "sessionId": name, "studentId": sid,
                                                     "status": status, "attempts": attempts}), encoding="utf-8")


def _run(level, ok, reason=""):
    return {"level": level, "success": ok, "reason": reason}


class FakeLLM:
    def __init__(self, *answers):
        self.answers, self.prompts, self.modules = list(answers), [], []

    def __call__(self, module, messages):
        self.modules.append(module.key)
        self.prompts.append(messages[-1].content)
        return self.answers.pop(0)


def test_a_new_module_uses_its_own_folders(root):
    store = Store(root, TOY)
    assert store.plan_path("s1") == root / "students" / "s1" / TOY.key / "plan.json"
    assert store.bank_path() == root / TOY.key / "question_bank.json"
    assert Store(root, DTG).plan_path("s1") == root / "students" / "s1" / "plan.json"   # the first game's layout


def test_bank_checks_use_the_module_levels_and_concepts(root):
    assert [q.id for q in Store(root, TOY).bank()] == ["q1", "q2", "q3", "q4"]


def test_levels_sharing_a_concept_are_averaged(root):
    store = Store(root, TOY)
    _session(store, "s1", "20260101T000000Z", [_run(0, True), _run(1, False, "late"), _run(1, False, "late"), _run(2, True)])
    m = analyse(store.sessions("s1"), TOY)
    assert m["mastery"]["uniform"] == 0.5 and m["mastery"]["graphs"] == 1.0
    assert m["levels"][1]["failReasons"] == {"late": 2}


def test_llm_plan_is_validated_by_the_module_and_repaired(root):
    store = Store(root, TOY)
    _session(store, "s1", "20260101T000000Z", [_run(0, True), _run(1, True), _run(2, False, "wrong")])
    bad = ToyDecision(levels=[ToyLevel(speed=50)] * 3, questionIds=["q1", "q2", "nope"], rationale="r", teacherNote="t")
    good = bad.model_copy(update={"levels": [ToyLevel(speed=4)] * 3, "questionIds": ["q1", "q3", "q4"]})
    llm = FakeLLM(bad, good)
    state = plan_student(store, "s1", llm)
    assert state["source"] == "llm" and state["tries"] == 2 and llm.modules == [TOY.key, TOY.key]
    assert "speed 50 must be 1-10" in llm.prompts[1] and "nope" in llm.prompts[1] and "MODULE: Toy motion" in llm.prompts[0]
    written = json.loads(store.plan_path("s1").read_text(encoding="utf-8"))
    assert written["module"] == TOY.key and written["levels"][0]["speed"] == 4


def test_two_modules_for_one_student_do_not_clash(root):
    toy, dtg = Store(root, TOY), Store(root, DTG)
    _session(toy, "s1", "20260101T000000Z", [_run(0, False, "slow"), _run(0, False, "slow")])
    plan_student(toy, "s1", None)
    plan_student(dtg, "s1", None)
    assert toy.profile("s1")["module"] == TOY.key and dtg.profile("s1")["module"] == DTG.key
    assert toy.plan("s1").levels[0].speed == 2                     # struggling: slower ball
    assert dtg.plan("s1").planId == "s1-default"                   # no Distance Time Graph sessions yet


def test_cli_plans_every_module_and_rejects_unknown_ones(root, capsys):
    cli.main(["--data", str(root), "--no-llm", "plan", "s1"])
    out = capsys.readouterr().out
    assert "s1 / toy_motion" in out and "s1 / distance_time_graph" in out
    with pytest.raises(SystemExit, match="unknown module"):
        cli.main(["--data", str(root), "--no-llm", "-m", "nope", "plan", "s1"])
    cli.main(["--data", str(root), "--no-llm", "-m", "toy_motion", "plan", "s1"])
    assert "distance_time_graph" not in capsys.readouterr().out

def test_reads_a_session_written_by_the_unity_logger(root):
    """tests/fixtures/unity_module_session.json was written by ModuleSessionLogger in the Unity Editor."""
    from pathlib import Path
    store = Store(root, TOY)
    fixture = Path(__file__).parent / "fixtures" / "unity_module_session.json"
    folder = store.sessions_dir("s9")
    folder.mkdir(parents=True)
    (folder / fixture.name).write_text(fixture.read_text(encoding="utf-8"), encoding="utf-8")
    [s] = store.sessions("s9")
    assert s.module == TOY.key and s.status == "ended" and len(s.attempts) == 2
    first = s.attempts[0]
    assert first.reason == "too_fast" and first.edits == 2 and first.hintShown and first.value("speed") == 4.5
    assert s.attempts[1].value("speed") is None
    assert s.quizzes[0].answers == [1, -1] and s.quizzes[0].correct == [True, False]
    m = analyse(store.sessions("s9"), TOY)
    assert m["levels"][0]["failReasons"] == {"too_fast": 1} and m["mastery"]["uniform"] is not None
