"""Uniform Motion module: limits (mirror of UniformMotionChallengeValidator.cs), plans and the agent."""

import json
import shutil
from pathlib import Path

import pytest

from tutor_agent.cli import write_demo
from tutor_agent.core.graph import all_errors, plan_student
from tutor_agent.core.metrics import analyse
from tutor_agent.core.store import Store
from tutor_agent.modules.uniform_motion import MODULE
from tutor_agent.modules.uniform_motion.build import CURATED, build_plan, default_plan, time_options
from tutor_agent.modules.uniform_motion.heuristic import decide
from tutor_agent.modules.uniform_motion.models import L1, L2, L3, RailChallenge, Variant
from tutor_agent.modules.uniform_motion.rules import ball_speed_to, variant_errors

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


def test_ball_speed_matches_the_scene_geometry():
    l3b = next(v for v in CURATED if v.id == "L3_B")          # x = 7 m in 2 s, rail 0.5 m further back
    assert ball_speed_to(l3b, 7) == pytest.approx(4.374, abs=0.001)


def test_rejects_challenges_the_game_would_drop():
    assert variant_errors(Variant(id="x", level=L2, x0=10, velocity=2, horizon=3))                       # x = 16 m: off the ruler
    assert variant_errors(Variant(id="x", level=L3, x0=1, velocity=1.5, horizon=3, observeSeconds=0)) == []   # x = 5.5 ok...
    assert variant_errors(Variant(id="x", level=L3, x0=1, velocity=0.75, horizon=2, observeSeconds=0))   # ...0.75 is not a 0.5 step
    assert variant_errors(Variant(id="x", level=L2, x0=1, velocity=2, horizon=3, observeSeconds=3))      # observation = T
    assert variant_errors(Variant(id="x", level=L1, distance=7, ballSpeed=3, timeOptions=time_options(7, 3)))  # 2.33 s


def test_generated_time_choices_are_always_valid():
    count = 0
    for d in [x / 2 for x in range(1, 27)]:
        for v in [x / 2 for x in range(1, 17)]:
            t = d / v
            if 0.5 <= t <= 8 and abs(t * 4 - round(t * 4)) < 1e-9:
                assert variant_errors(Variant(id="x", level=L1, distance=d, ballSpeed=v, timeOptions=time_options(d, v))) == [], (d, v)
                count += 1
    assert count > 50


def test_default_plan_is_valid(store):
    assert all_errors(MODULE, default_plan("s1"), store.bank()) == []


@pytest.mark.parametrize("student", ["demo-a", "demo-b"])
def test_rule_based_plans_are_valid(store, student):
    plan = build_plan(decide(analyse(store.sessions(student), MODULE), store.bank()), student, 1)
    assert all_errors(MODULE, plan, store.bank()) == []


def test_rule_based_plans_personalise(store):
    a = build_plan(decide(analyse(store.sessions("demo-a"), MODULE), store.bank()), "demo-a", 1)
    b = build_plan(decide(analyse(store.sessions("demo-b"), MODULE), store.bank()), "demo-b", 1)
    assert a.generousTolerance and not b.generousTolerance
    assert all(not v.rulerReversed and v.velocity > 0 for v in a.levels[2].variants[:2])    # easiest first
    assert b.levels[0].successesRequired == 2 and b.levels[0].maxHints == 1
    assert a.levels[1].maxHints == 3


def test_metrics_read_the_logged_values(store):
    m = analyse(store.sessions("demo-a"), MODULE)
    assert m["levels"][1]["failReasons"] == {"wrong_marker": 2}
    assert m["bands"]["constant_velocity"] in ("struggling", "developing")
    assert "predicted 14 (correct 2)" in " ".join(x["course"] for x in m["recentAttempts"])


class FakeLLM:
    def __init__(self, *answers):
        self.answers, self.prompts = list(answers), []

    def __call__(self, module, messages):
        self.prompts.append(messages[-1].content)
        return self.answers.pop(0)


def test_llm_plan_is_checked_and_repaired(store):
    good = decide(analyse(store.sessions("demo-b"), MODULE), store.bank())
    bad = good.model_copy(deep=True)
    bad.level3.challenges[0] = RailChallenge(x0=11, velocity=2, horizon=3)       # ends at 17 m
    bad.level2.successesRequired = 9
    llm = FakeLLM(bad, good)
    state = plan_student(store, "demo-b", llm)
    assert state["source"] == "llm" and state["tries"] == 2
    assert "17 m is off" in llm.prompts[1] and "successesRequired must be 2-4" in llm.prompts[1]
    written = json.loads(store.plan_path("demo-b").read_text(encoding="utf-8"))
    assert written["module"] == "uniform_motion" and len(written["levels"]) == 3
    assert {"timeOptions", "x0", "velocity", "horizon", "rulerReversed"} <= set(written["levels"][0]["variants"][0])


def test_new_student_gets_the_curated_plan(store):
    state = plan_student(store, "nobody", None)
    assert state["source"] == "default" and [v.id for v in state["plan"].levels[0].variants][:2] == ["L1_A", "L1_B"]
    assert store.plan_path("nobody") == store.root / "students" / "nobody" / "uniform_motion" / "plan.json"

def test_level2_demonstration_fits_a_short_horizon(store):
    d = decide(analyse(store.sessions("demo-b"), MODULE), store.bank())
    d.level2.challenges[0] = RailChallenge(x0=2, velocity=2, horizon=2)
    plan = build_plan(d, "demo-b", 1)
    assert plan.levels[1].variants[0].observeSeconds == 1 and all_errors(MODULE, plan, store.bank()) == []
