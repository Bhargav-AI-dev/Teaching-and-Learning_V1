"""Non-Uniform Motion module: limits (mirror of NumPlanLoader.Sanitize in NumPlan.cs), plans and the agent."""

import json
import shutil
from pathlib import Path

import pytest

from tutor_agent.cli import write_demo
from tutor_agent.core.graph import all_errors, plan_student
from tutor_agent.core.metrics import analyse
from tutor_agent.core.store import Store
from tutor_agent.modules import get
from tutor_agent.modules.non_uniform_motion import MODULE
from tutor_agent.modules.non_uniform_motion.build import build_plan, default_plan
from tutor_agent.modules.non_uniform_motion.heuristic import decide
from tutor_agent.modules.non_uniform_motion.models import QUESTION_IDS, LevelDecision, LevelPlan
from tutor_agent.modules.non_uniform_motion.rules import level_errors

PROJECT_DATA = Path(__file__).resolve().parents[2] / "StudentData"


@pytest.fixture
def store(tmp_path):
    root = tmp_path / "StudentData"
    (root / MODULE.key).mkdir(parents=True)
    shutil.copy(PROJECT_DATA / MODULE.key / "question_bank.json", root / MODULE.key / "question_bank.json")
    s = Store(root, MODULE)
    write_demo(s)
    return s


def plan_for(store, student):
    return build_plan(decide(analyse(store.sessions(student), MODULE), store.bank()), student, 1)


def test_alias_and_bank(store):
    assert get("num") is MODULE
    assert [q.id for q in store.bank()] == list(QUESTION_IDS)
    assert all(q.correct == 0 for q in store.bank())          # the game's questions always list the right answer first


def test_default_plan_is_valid_and_standard(store):
    plan = default_plan("s1")
    assert all_errors(MODULE, plan, store.bank()) == []
    assert [lp.variants for lp in plan.levels] == [["L1-A", "L1-B", "L1-C"], ["L2-A", "L2-B", "L2-C"], ["L3-A", "L3-B", "L3-C"]]
    assert not any(lp.focusTip or lp.distanceTip or lp.timeTip for lp in plan.levels)


@pytest.mark.parametrize("student", ["demo-a", "demo-b"])
def test_rule_based_plans_are_valid(store, student):
    assert all_errors(MODULE, plan_for(store, student), store.bank()) == []


def test_rule_based_plans_personalise(store):
    a, b = plan_for(store, "demo-a"), plan_for(store, "demo-b")
    l1, l2, l3 = a.levels
    assert l1.focusTip and (l1.distanceTip, l1.timeTip) == (5, 1)           # final_L1 wrong
    assert l2.focusTip and (l2.distanceTip, l2.timeTip) == (5, 1)           # final_L2 wrong
    assert not l3.focusTip and l3.timeTip == 1                               # right, but one steady gap only
    assert l1.variants == ["L1-B", "L1-C", "L1-A"]                          # setups not ridden yet come first
    assert not any(lp.focusTip or lp.distanceTip or lp.timeTip for lp in b.levels)


def test_metrics_read_the_logged_values(store):
    m = analyse(store.sessions("demo-a"), MODULE)
    assert m["misconceptions"] == {"equal_spacing_means_uniform": 1, "slower_part_as_fastest": 1}
    assert m["rides"][1]["stopped"] == 1 and m["rides"][0]["fewGaps"] == 1 and m["rides"][2]["fewGaps"] == 1
    assert m["bands"] == {"non_uniform_motion": "struggling", "fastest_part": "struggling", "uniform_part": "strong"}
    courses = " ".join(x["course"] for x in m["recentAttempts"])
    assert "L1-A A: 20 m gates, 3 gaps, 1.40-2.90 s each" in courses and "ride stopped" in courses
    assert "Final-check mistakes" in decide(m, store.bank()).teacherNote


def test_rejects_plans_the_game_would_repair(store):
    assert level_errors(LevelPlan(level=0, variants=["L1-D"]))
    assert level_errors(LevelPlan(level=0, variants=["L1-A", "L1-A"]))
    assert level_errors(LevelPlan(level=1, variants=[]))
    assert level_errors(LevelPlan(level=1, variants=["L2-A"], distanceTip=7))
    assert level_errors(LevelPlan(level=2, variants=["L3-A"], timeTip=1.5))
    plan = default_plan("s1")
    plan.startLevel = 1
    assert any("startLevel must be 0" in e for e in all_errors(MODULE, plan, store.bank()))


class FakeLLM:
    def __init__(self, *answers):
        self.answers, self.prompts = list(answers), []

    def __call__(self, module, messages):
        self.prompts.append(messages[-1].content)
        return self.answers.pop(0)


def test_llm_plan_is_checked_and_repaired(store):
    good = decide(analyse(store.sessions("demo-a"), MODULE), store.bank())
    bad = good.model_copy(deep=True)
    bad.level1 = LevelDecision(setups=["L1-D"], focusTip=True, timeTip=4)
    bad.questionIds = ["x", "y", "z"]                     # ignored: the game builds the questions
    llm = FakeLLM(bad, good)
    state = plan_student(store, "demo-a", llm)
    assert state["source"] == "llm" and state["tries"] == 2
    assert "unknown setups ['L1-D']" in llm.prompts[1] and "timeTip 4 must be" in llm.prompts[1]
    written = json.loads(store.plan_path("demo-a").read_text(encoding="utf-8"))
    assert written["module"] == "non_uniform_motion" and written["questionIds"] == list(QUESTION_IDS)
    assert set(written["levels"][0]) >= {"level", "variants", "focusTip", "distanceTip", "timeTip"}


def test_new_student_gets_the_standard_plan(store):
    state = plan_student(store, "nobody", None)
    assert state["source"] == "default" and state["plan"].levels[0].variants[0] == "L1-A"
    assert store.plan_path("nobody") == store.root / "students" / "nobody" / "non_uniform_motion" / "plan.json"