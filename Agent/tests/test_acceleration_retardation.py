"""Acceleration & Retardation module: limits (mirror of ArPlanLoader.Sanitize in ArPlan.cs), plans and the agent."""

import json
import shutil
from pathlib import Path

import pytest

from tutor_agent.cli import write_demo
from tutor_agent.core.graph import all_errors, plan_student
from tutor_agent.core.metrics import analyse
from tutor_agent.core.models import SessionLog
from tutor_agent.core.store import Store
from tutor_agent.modules import get
from tutor_agent.modules.acceleration_retardation import MODULE
from tutor_agent.modules.acceleration_retardation.build import build_plan, default_plan
from tutor_agent.modules.acceleration_retardation.demo import DEMO
from tutor_agent.modules.acceleration_retardation.heuristic import decide
from tutor_agent.modules.acceleration_retardation.models import QUESTION_IDS, VARIANTS, LevelDecision, LevelPlan
from tutor_agent.modules.acceleration_retardation.rules import level_errors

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
    assert get("ar") is MODULE and get("acc") is MODULE
    assert sorted(q.id for q in store.bank()) == sorted(QUESTION_IDS)


def test_default_plan_is_valid_and_standard(store):
    plan = default_plan("s1")
    assert all_errors(MODULE, plan, store.bank()) == []
    assert [lp.variants for lp in plan.levels] == [list(VARIANTS[i]) for i in range(3)]
    assert not any(lp.tip for lp in plan.levels) and plan.startLevel == 0


@pytest.mark.parametrize("student", ["demo-a", "demo-b"])
def test_rule_based_plans_are_valid(store, student):
    assert all_errors(MODULE, plan_for(store, student), store.bank(), metrics_for(store, student)) == []


def test_rule_based_plans_personalise(store):
    a, b = plan_for(store, "demo-a"), plan_for(store, "demo-b")
    assert [lp.tip for lp in a.levels] == ["half", "climb", "brake_early"]
    assert a.levels[0].variants[0] == "1D" and a.levels[2].variants[0] == "3A"      # struggling: easiest first
    assert a.questionIds[0] == "rescue_average"                                      # weakest concept first
    assert not any(lp.tip for lp in b.levels)
    assert b.levels[0].variants[:2] == ["1F", "1E"] and b.levels[0].variants[-1] == "1A"   # strong: hardest, played last
    assert b.startLevel == 0                                                          # one session is not enough to skip


def test_metrics_read_the_logged_values(store):
    m = metrics_for(store, "demo-a")
    assert m["misconceptions"] == {"used_final_as_average": 2, "used_total_height": 2}
    assert m["levels"][2]["failReasons"] == {"braked_too_late": 2, "hard_impact": 1}
    assert m["rescuedAttempts"] == {1: 1, 2: 1}
    assert m["missions"][0] == ["1B", "1C", "1D"]
    assert m["quiz"]["uniform_acceleration"]["accuracyPerSession"] == [0.0]
    courses = " ".join(x["course"] for x in m["recentAttempts"])
    assert "1B (300 m in 10 s (v = 60)), picked 30 m/s, fell short, chance lost, used_final_as_average" in courses
    assert "touchdown 9.5 m/s" in courses and "saved by the rescue question" in courses
    assert "Landing failures: braked too late (2x)" in decide(m, store.bank(), MODULE).teacherNote


def test_mastered_levels_can_be_skipped(store):
    session = DEMO["demo-b"]["session"]
    for n in (1, 2):
        log = SessionLog(sessionId=f"2026010{n + 1}T090000Z", studentId="demo-b", module=MODULE.key, **session)
        (store.sessions_dir("demo-b") / f"{log.sessionId}.json").write_text(log.model_dump_json(), encoding="utf-8")
    plan = plan_for(store, "demo-b")
    assert plan.startLevel == 2
    assert all_errors(MODULE, plan, store.bank(), metrics_for(store, "demo-b")) == []


def test_rejects_plans_the_game_would_repair(store):
    assert level_errors(LevelPlan(level=0, variants=["1A"]))                    # fewer than 2
    assert level_errors(LevelPlan(level=0, variants=["1A", "1A"]))
    assert level_errors(LevelPlan(level=1, variants=["2A", "1B"]))
    assert level_errors(LevelPlan(level=1, variants=["2A", "2B"], tip="half"))  # Level 1's tip
    assert level_errors(LevelPlan(level=2, variants=["3A", "3B"], tip="hover"))
    assert not level_errors(LevelPlan(level=2, variants=["3C", "3A"], tip="align"))
    plan = default_plan("s1")
    plan.questionIds = ["rescue_speed", "rescue_speed", "rescue_distance"]
    assert any("questionIds" in e for e in all_errors(MODULE, plan, store.bank()))


class FakeLLM:
    def __init__(self, *answers):
        self.answers, self.prompts = list(answers), []

    def __call__(self, module, messages):
        self.prompts.append(messages[-1].content)
        return self.answers.pop(0)


def test_llm_plan_is_checked_and_repaired(store):
    good = decide(metrics_for(store, "demo-a"), store.bank(), MODULE)
    bad = good.model_copy(deep=True)
    bad.level1 = LevelDecision(missions=["1G", "1A"], tip="climb")
    bad.startLevel = 2
    llm = FakeLLM(bad, good)
    state = plan_student(store, "demo-a", llm)
    assert state["source"] == "llm" and state["tries"] == 2
    assert "unknown missions ['1G']" in llm.prompts[1] and "tip 'climb' must be" in llm.prompts[1]
    assert "skips Level 1" in llm.prompts[1]
    written = json.loads(store.plan_path("demo-a").read_text(encoding="utf-8"))
    assert written["module"] == "acceleration_retardation" and written["levels"][0]["tip"] == "half"
    assert set(written["levels"][0]) == {"level", "variants", "tip"}


def test_new_student_gets_the_standard_plan(store):
    state = plan_student(store, "nobody", None)
    assert state["source"] == "default" and state["plan"].levels[0].variants[0] == "1A"
    assert store.plan_path("nobody") == store.root / "students" / "nobody" / "acceleration_retardation" / "plan.json"
