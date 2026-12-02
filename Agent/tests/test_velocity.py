"""Velocity module: limits (mirror of VelocityPlanValidator.cs), plans and the agent."""

import json
import shutil
from pathlib import Path

import pytest

from tutor_agent.cli import write_demo
from tutor_agent.core.graph import all_errors, plan_student
from tutor_agent.core.metrics import analyse
from tutor_agent.core.store import Store
from tutor_agent.modules.velocity import MODULE
from tutor_agent.modules.velocity.build import CURATED, build_plan, default_plan
from tutor_agent.modules.velocity.heuristic import decide
from tutor_agent.modules.velocity.models import L1, L2, L3, HeadOnChallenge, RaceChallenge, Variant
from tutor_agent.modules.velocity.rules import gaps, variant_errors

PROJECT_DATA = Path(__file__).resolve().parents[2] / "StudentData"


@pytest.fixture
def store(tmp_path):
    root = tmp_path / "StudentData"
    (root / MODULE.key).mkdir(parents=True)
    shutil.copy(PROJECT_DATA / MODULE.key / "question_bank.json", root / MODULE.key / "question_bank.json")
    s = Store(root, MODULE)
    write_demo(s)
    return s


def test_curated_challenges_pass_the_limits():
    for v in CURATED:
        assert variant_errors(v) == [], v.id


def test_head_on_gaps_match_the_scene():
    a = next(v for v in CURATED if v.id == "L3_A_Showcase")
    assert gaps(a) == pytest.approx((48.09, 48.09), abs=0.01)


def test_rejects_challenges_the_game_would_drop():
    race = dict(id="x", level=L1, base="L1_A_Showcase", railIndexA=0, railIndexB=1, startDistanceA=-50, startDistanceB=-50, timeLimitSeconds=120)
    assert variant_errors(Variant(**race, checkpointCentre=290))                                  # past the finish limit
    assert variant_errors(Variant(**race, checkpointCentre=200, initialSpeedA=20, initialSpeedB=20))  # equal speeds
    assert variant_errors(Variant(**race, checkpointCentre=200, initialSpeedA=7))                  # not a step of 5
    assert variant_errors(Variant(**{**race, "timeLimitSeconds": 45}, checkpointCentre=280, initialSpeedA=5, initialSpeedB=10))  # too slow
    cross = dict(id="x", level=L2, base="L2_B_BCloser", railIndexA=0, railIndexB=1)
    assert variant_errors(Variant(**cross, startDistanceA=13, startDistanceB=29)) == []
    assert variant_errors(Variant(**cross, startDistanceA=45, startDistanceB=29))                 # A inside the crossing
    assert variant_errors(Variant(**cross, startDistanceA=13, startDistanceB=29, initialSpeedA=3))  # odd speed
    head = dict(id="x", level=L3, base="L3_A_Showcase", railIndexA=0, railIndexB=0, startDistanceA=30, startDistanceB=170, dangerCentre=100)
    assert variant_errors(Variant(**head, dangerHalfWidth=10)) == []
    assert variant_errors(Variant(**head, dangerHalfWidth=10, initialSpeedA=20))                  # cannot stop in 48 m
    assert variant_errors(Variant(**{**head, "startDistanceA": 70}, dangerHalfWidth=10))          # gap 8 m
    assert variant_errors(Variant(**{**head, "base": "L2_A_EqualDistance"}, dangerHalfWidth=10))         # base of another level


def test_default_plan_is_valid(store):
    assert all_errors(MODULE, default_plan("s1"), store.bank()) == []


@pytest.mark.parametrize("student", ["demo-a", "demo-b"])
def test_rule_based_plans_are_valid(store, student):
    plan = build_plan(decide(analyse(store.sessions(student), MODULE), store.bank()), student, 1)
    assert all_errors(MODULE, plan, store.bank()) == []


def test_rule_based_plans_personalise(store):
    a = build_plan(decide(analyse(store.sessions("demo-a"), MODULE), store.bank()), "demo-a", 1)
    b = build_plan(decide(analyse(store.sessions("demo-b"), MODULE), store.bank()), "demo-b", 1)
    first_a, first_b = a.levels[2].variants[0], b.levels[2].variants[0]
    assert min(gaps(first_a)) > min(gaps(first_b))                         # struggling: more room to brake
    assert a.levels[2].successesRequired == 2 and b.levels[2].successesRequired == 1


def test_metrics_read_the_logged_values(store):
    m = analyse(store.sessions("demo-a"), MODULE)
    assert m["levels"][2]["failReasons"] == {"danger_zone": 1, "collision": 1}
    assert "closing 30 m/s" in " ".join(x["course"] for x in m["recentAttempts"])


class FakeLLM:
    def __init__(self, *answers):
        self.answers, self.prompts = list(answers), []

    def __call__(self, module, messages):
        self.prompts.append(messages[-1].content)
        return self.answers.pop(0)


def test_llm_plan_is_checked_and_repaired(store):
    good = decide(analyse(store.sessions("demo-b"), MODULE), store.bank())
    bad = good.model_copy(deep=True)
    bad.level3.challenges[0] = HeadOnChallenge(startA=60, startB=140, dangerCentre=100, dangerHalfWidth=10)
    bad.level1.challenges[0] = RaceChallenge(finish=200, speedA=30, speedB=30)
    llm = FakeLLM(bad, good)
    state = plan_student(store, "demo-b", llm)
    assert state["source"] == "llm" and state["tries"] == 2
    assert "must be 30-80 m" in llm.prompts[1] and "preset speeds must differ" in llm.prompts[1]
    written = json.loads(store.plan_path("demo-b").read_text(encoding="utf-8"))
    assert written["module"] == "velocity" and len(written["levels"]) == 3
    assert {"base", "checkpointCentre", "dangerCentre", "initialSpeedA", "railIndexB"} <= set(written["levels"][0]["variants"][0])


def test_new_student_gets_the_curated_plan(store):
    state = plan_student(store, "nobody", None)
    assert state["source"] == "default" and state["plan"].levels[0].variants[0].id == "L1_A_Showcase"
    assert store.plan_path("nobody") == store.root / "students" / "nobody" / "velocity" / "plan.json"