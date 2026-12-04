"""Speed module: limits (mirror of SpeedPlanLoader.Sanitize in SpeedPlan.cs), plans and the agent."""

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
from tutor_agent.modules.speed import MODULE
from tutor_agent.modules.speed.build import build_plan, default_plan
from tutor_agent.modules.speed.heuristic import decide
from tutor_agent.modules.speed.models import QUESTIONS, LevelPlan
from tutor_agent.modules.speed.rules import level_errors

PROJECT_DATA = Path(__file__).resolve().parents[2] / "StudentData"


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
    assert get("spd") is MODULE and get("speed") is MODULE
    bank = store.bank()
    assert sorted(q.id for q in bank) == sorted(QUESTIONS)
    assert all(question_errors(q, MODULE) == [] for q in bank)


def test_bank_check_catches_a_wrong_answer(store):
    q = store.bank()[0].model_copy(update={"correct": 0})
    assert any("correct" in e for e in question_errors(q, MODULE))


def test_default_plan_is_valid_and_standard(store):
    plan = default_plan("s1")
    assert all_errors(MODULE, plan, store.bank()) == []
    assert [(lp.goal, lp.lives, lp.tip) for lp in plan.levels] == [(5, 5, ""), (8, 5, ""), (12, 5, "")]


@pytest.mark.parametrize("student", ["demo-a", "demo-b"])
def test_rule_based_plans_are_valid(store, student):
    assert all_errors(MODULE, plan_for(store, student), store.bank(), metrics_for(store, student)) == []


def test_rule_based_plans_personalise(store):
    a, b = plan_for(store, "demo-a"), plan_for(store, "demo-b")
    assert [lp.tip for lp in a.levels] == ["slow_down", "slow_down", "colours"]
    assert a.levels[0].goal < 5 and a.levels[0].lives > 5
    assert [lp.goal for lp in b.levels] == [7, 10, 15] and all(lp.lives == 4 for lp in b.levels)
    assert [lp.tip for lp in b.levels] == ["", "speed_up", "speed_up"]       # kept to belts under 0.8 m/s
    assert b.startLevel == 0                                                  # one session is not enough to skip
    assert [QUESTIONS[q][2] for q in b.questionIds] == ["speed_decimals", "speed_decimals", "speed_formula"]


def test_questions_avoid_the_last_check(store):
    b = plan_for(store, "demo-b")
    assert "w1" not in b.questionIds                                          # asked last time, other easy ones exist


def test_metrics_read_the_logged_values(store):
    m = metrics_for(store, "demo-a")
    p = m["play"][0]
    assert p["runs"] == 3 and p["speeds"] == [2.0, 1.6, 1.2] and p["livesLost"] == 13 and p["fastestPassed"] == 1.2
    assert m["play"][2]["wrongBins"] == 11
    assert m["levels"][2]["failReasons"] == {"restarted": 1, "out_of_lives": 1}
    courses = " ".join(x["course"] for x in m["recentAttempts"])
    assert "2 m/s, 2/5 boxes, 5 lost of 5 lives (4 missed, 1 dropped), out of lives" in courses
    mb = metrics_for(store, "demo-b")
    assert mb["mastery"]["speed_formula"] == 1.0 and mb["mastery"]["speed_decimals"] == 0.0


@pytest.mark.parametrize("change, fragment", [
    ({"goal": 2}, "goal 2 must be 3-8"),
    ({"goal": 9}, "goal 9 must be 3-8"),
    ({"lives": 8}, "lives 8 must be 3-7"),
    ({"tip": "colours"}, "tip 'colours'"),
    ({"tip": "hurry"}, "tip 'hurry'"),
])
def test_level_limits(change, fragment):
    lp = LevelPlan(level=0, goal=5, lives=5).model_copy(update=change)
    assert any(fragment in e for e in level_errors(lp))


def test_plan_limits(store):
    plan = default_plan("s1")
    assert all_errors(MODULE, plan.model_copy(update={"questionIds": ["w1", "w1", "w2"]}), store.bank())
    assert all_errors(MODULE, plan.model_copy(update={"levels": plan.levels[:2]}), store.bank())


def test_agent_writes_valid_plans_without_llm(store):
    for sid in ("demo-a", "demo-b"):
        state = plan_student(store, sid, None)
        assert state["source"] != "llm"
        data = json.loads(store.plan_path(sid).read_text(encoding="utf-8"))
        assert data["module"] == "speed" and len(data["levels"]) == 3 and len(data["questionIds"]) == 3

class FakeLLM:
    def __init__(self, *answers):
        self.answers, self.prompts = list(answers), []

    def __call__(self, module, messages):
        self.prompts.append(messages[-1].content)
        return self.answers.pop(0)


def test_llm_plan_is_checked_and_repaired(store):
    from tutor_agent.modules.speed.models import LevelDecision
    good = decide(metrics_for(store, "demo-a"), store.bank(), MODULE)
    bad = good.model_copy(deep=True)
    bad.level1 = LevelDecision(goal=12, lives=5, tip="colours")
    bad.startLevel = 2
    llm = FakeLLM(bad, good)
    state = plan_student(store, "demo-a", llm)
    assert state["source"] == "llm" and state["tries"] == 2
    assert "goal 12 must be 3-8" in llm.prompts[1] and "tip 'colours'" in llm.prompts[1]
    assert "skips Level 1" in llm.prompts[1]
    written = json.loads(store.plan_path("demo-a").read_text(encoding="utf-8"))
    assert written["module"] == "speed" and set(written["levels"][0]) == {"level", "goal", "lives", "tip"}
