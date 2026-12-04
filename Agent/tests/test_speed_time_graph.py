"""Speed-Time Graph module: limits (mirror of StgPlanRules.Sanitize in StgPlan.cs), plans and the agent."""

import json
import shutil
from pathlib import Path

import pytest

from tutor_agent.cli import write_demo
from tutor_agent.core.graph import all_errors, plan_student
from tutor_agent.core.metrics import analyse
from tutor_agent.core.questions import question_errors
from tutor_agent.core.store import Store
from tutor_agent.modules import get
from tutor_agent.modules.speed_time_graph import MODULE
from tutor_agent.modules.speed_time_graph.build import build_plan, default_plan
from tutor_agent.modules.speed_time_graph.heuristic import decide
from tutor_agent.modules.speed_time_graph.models import QUESTIONS, TAGS, LevelPlan
from tutor_agent.modules.speed_time_graph.rules import level_errors

ROOT = Path(__file__).resolve().parents[2]
PROJECT_DATA = ROOT / "StudentData"
GAME_DATA = ROOT / "Assets/Game_Assets/Speed_Time_Graph_Assets/SpeedTimeGraphFree/Data/speed_time_free_questions.json"


@pytest.fixture
def store(tmp_path):
    root = tmp_path / "StudentData"
    (root / MODULE.key).mkdir(parents=True)
    shutil.copy(PROJECT_DATA / MODULE.key / "question_bank.json", root / MODULE.key / "question_bank.json")
    s = Store(root, MODULE)
    write_demo(s)
    return s


def metrics_for(store, student):
    return analyse(store.sessions(student), MODULE)


def plan_for(store, student):
    return build_plan(decide(metrics_for(store, student), store.bank(), MODULE), student, 1)


def test_alias_and_bank(store):
    assert get("stg") is MODULE and get("speed_time_graph") is MODULE
    bank = store.bank()
    assert sorted(q.id for q in bank) == sorted(QUESTIONS)
    assert all(question_errors(q, MODULE) == [] for q in bank)


def test_bank_matches_the_game():
    game = json.loads(GAME_DATA.read_text(encoding="utf-8-sig"))
    bank = json.loads((PROJECT_DATA / MODULE.key / "question_bank.json").read_text(encoding="utf-8"))["questions"]
    assert len(game["finalCheck"]) == len(bank) == 6
    for item, q in zip(game["finalCheck"], bank):
        assert q["id"] == f"{item['concept'].lower()}_{item['wording'].lower()}"
        assert (q["prompt"], q["options"], q["correct"]) == (item["prompt"], item["options"], item["correct"])
        assert tuple(item["tags"]) == TAGS[q["concept"]]
    ids = {v["id"] for v in game["variants"]}
    assert ids == {f"{q}{x}" for q in "123" for x in "ABCD"}


def test_bank_check_catches_a_wrong_answer(store):
    q = store.bank()[0].model_copy(update={"correct": 2})
    assert any("correct" in e for e in question_errors(q, MODULE))


def test_default_plan_is_valid_and_standard(store):
    plan = default_plan("s1")
    assert all_errors(MODULE, plan, store.bank()) == []
    assert [(lp.variants[0], lp.runs, lp.hintAfter, lp.tip) for lp in plan.levels] == [("1A", 3, 2, ""), ("2A", 3, 2, ""), ("3A", 3, 2, "")]


@pytest.mark.parametrize("student", ["demo-a", "demo-b"])
def test_rule_based_plans_are_valid(store, student):
    assert all_errors(MODULE, plan_for(store, student), store.bank(), metrics_for(store, student)) == []


def test_rule_based_plans_personalise(store):
    a, b = plan_for(store, "demo-a"), plan_for(store, "demo-b")
    assert [lp.tip for lp in a.levels] == ["height_is_speed", "slope_formula", "gate_and_zone"]
    assert [(lp.runs, lp.hintAfter) for lp in a.levels] == [(5, 0)] * 3
    assert a.levels[1].variants[:2] == ["2C", "2D"] and a.levels[1].variants[-1] == "2A"   # least played first
    assert [lp.tip for lp in b.levels] == ["", "", ""] and all(lp.hintAfter == 3 for lp in b.levels)
    assert b.startLevel == 0                                                                # one session is not enough
    assert b.questionIds == ["slope_b", "area_b", "crossing_b"]                             # other wording


def test_metrics_read_the_logged_values(store):
    m = metrics_for(store, "demo-a")
    p = m["play"][1]
    assert p["runs"] == 5 and p["hintRuns"] == 3 and p["variants"]["2A"] == {"runs": 3, "passed": 0}
    assert p["failedVehicle"] == {"CAR": 2, "TRAIN": 2} and p["predictions"] == 3 and p["predictedFarthest"] == 0
    assert m["levels"][1]["failReasons"] == {"speedup_slope": 3, "brake_slope": 1}
    assert m["misconceptions"] == {"reads-the-height": 1, "whole-rectangle": 1, "crossing-means-same-place": 1}
    courses = " ".join(x["course"] for x in m["recentAttempts"])
    assert "2A run 1: speedup slope (CAR)" in courses and "3A run 3: pass, hint 2 showing" in courses
    mb = metrics_for(store, "demo-b")
    assert mb["mastery"]["slope"] == 1.0 and mb["mastery"]["crossing"] == 0.0


@pytest.mark.parametrize("change, fragment", [
    ({"variants": ["1A"]}, "2-4 distinct"),
    ({"variants": ["1A", "1A", "1B"]}, "2-4 distinct"),
    ({"variants": ["1A", "2B"]}, "['2B'] are not"),
    ({"runs": 6}, "runs 6 must be 2-5"),
    ({"hintAfter": 4}, "hintAfter 4 must be 0-3"),
    ({"tip": "slope_formula"}, "tip 'slope_formula'"),
])
def test_level_limits(change, fragment):
    lp = LevelPlan(level=0, variants=["1A", "1B"]).model_copy(update=change)
    assert any(fragment in e for e in level_errors(lp))


def test_plan_limits(store):
    plan = default_plan("s1")
    for ids in (["area_a", "slope_a", "crossing_a"], ["slope_a", "slope_b", "crossing_a"], ["slope_a", "area_c", "crossing_a"]):
        assert any("one final-check id per concept" in e for e in all_errors(MODULE, plan.model_copy(update={"questionIds": ids}), store.bank()))
    assert all_errors(MODULE, plan.model_copy(update={"levels": plan.levels[:2]}), store.bank())


def test_agent_writes_valid_plans_without_llm(store):
    for sid in ("demo-a", "demo-b"):
        state = plan_student(store, sid, None)
        assert state["source"] != "llm"
        data = json.loads(store.plan_path(sid).read_text(encoding="utf-8"))
        assert data["module"] == "speed_time_graph" and len(data["levels"]) == 3 and len(data["questionIds"]) == 3


class FakeLLM:
    def __init__(self, *answers):
        self.answers, self.prompts = list(answers), []

    def __call__(self, module, messages):
        self.prompts.append(messages[-1].content)
        return self.answers.pop(0)


def test_llm_plan_is_checked_and_repaired(store):
    good = decide(metrics_for(store, "demo-a"), store.bank(), MODULE)
    bad = good.model_copy(deep=True)
    bad.level1 = bad.level1.model_copy(update={"runs": 9, "tip": "brake_slope"})
    bad.startLevel = 2
    llm = FakeLLM(bad, good)
    state = plan_student(store, "demo-a", llm)
    assert state["source"] == "llm" and state["tries"] == 2
    assert "runs 9 must be 2-5" in llm.prompts[1] and "tip 'brake_slope'" in llm.prompts[1] and "skips Level 1" in llm.prompts[1]
    written = json.loads(store.plan_path("demo-a").read_text(encoding="utf-8"))
    assert set(written["levels"][0]) == {"level", "variants", "runs", "hintAfter", "tip"}