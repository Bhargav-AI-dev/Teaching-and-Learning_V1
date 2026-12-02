"""Equations of Motion module: limits (mirror of EomPlanValidator in EomPlan.cs), plans and the agent."""

import json
import shutil
from pathlib import Path

import pytest

from tutor_agent.cli import write_demo
from tutor_agent.core.graph import all_errors, plan_student
from tutor_agent.core.metrics import analyse
from tutor_agent.core.store import Store
from tutor_agent.modules.equations_of_motion import MODULE
from tutor_agent.modules.equations_of_motion.build import CURATED_ESCAPE, CURATED_GALLERY, build_plan, default_plan
from tutor_agent.modules.equations_of_motion.heuristic import decide
from tutor_agent.modules.equations_of_motion.models import FV, GN, UP, ZA, Cruising, Problem, Upward
from tutor_agent.modules.equations_of_motion.rules import answer, problem_errors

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


def test_curated_problems_pass_the_limits_and_match_the_game():
    for p in CURATED_ESCAPE + CURATED_GALLERY:
        assert problem_errors(p) == [], p.id
    answers = {p.id: answer(p) for p in CURATED_ESCAPE + CURATED_GALLERY}
    assert answers["E-FV-1"] == 10 and answers["E-ZA-1"] == 60 and answers["E-UP-1"] == 0 and answers["E-UP-3"] == 5
    assert answers["G-D-1"] == 21 and answers["G-N-1"] == 10 and answers["G-N-3"] == 10


def test_rejects_problems_the_game_would_drop():
    fv = dict(id="x", family=FV, who="A car", u=2, a=3, t=4)
    assert problem_errors(Problem(**fv)) == []
    assert problem_errors(Problem(**{**fv, "a": 2.3}))                 # not a multiple of 0.5
    assert problem_errors(Problem(**{**fv, "who": "A rocket"}))        # unknown wording
    assert problem_errors(Problem(**{**fv, "a": 0}))                   # needs an acceleration
    assert problem_errors(Problem(**{**fv, "u": 30, "a": 10, "t": 12})) == []
    assert problem_errors(Problem(id="x", family=ZA, who="A bus", u=10, a=1, t=3))   # a must be 0
    assert problem_errors(Problem(id="x", family=UP, u=20, a=-10, t=2.5))           # falling after 2 s
    assert problem_errors(Problem(id="x", family=UP, u=20, a=-10, t=2)) == []       # exactly at the top
    assert problem_errors(Problem(id="x", family=GN, u=6, a=2, s=16)) == []
    assert problem_errors(Problem(id="x", family=GN, u=6, a=2, s=15))               # v not a whole number
    assert problem_errors(Problem(id="x", family="Teleport"))


def test_default_plan_is_valid(store):
    assert all_errors(MODULE, default_plan("s1"), store.bank()) == []


def test_plan_needs_every_family_and_one_question_per_equation(store):
    plan = default_plan("s1")
    plan.escape = [p for p in plan.escape if p.family != UP]
    plan.questionIds = ["Q-V-1", "Q-V-2", "Q-N-1"]
    errors = " ".join(all_errors(MODULE, plan, store.bank()))
    assert "UpwardMotion problems (has 0)" in errors and "one Q-V, one Q-D and one Q-N" in errors


@pytest.mark.parametrize("student", ["demo-a", "demo-b", "nobody"])
def test_rule_based_plans_are_valid(store, student):
    assert all_errors(MODULE, plan_for(store, student), store.bank()) == []


def test_rule_based_plans_personalise(store):
    a, b = plan_for(store, "demo-a"), plan_for(store, "demo-b")
    up_a = next(p for p in a.escape if p.family == UP)
    up_b = next(p for p in b.escape if p.family == UP)
    assert up_a.difficulty == 1 and up_b.difficulty == 3            # repeated sign errors: an easy upward ball first
    assert a.showSymbolCard and not b.showSymbolCard                # Level 1 took three checks
    assert next(p for p in a.gallery if p.family == GN).difficulty < next(p for p in b.gallery if p.family == GN).difficulty
    assert sorted(q[:3] for q in a.questionIds) == ["Q-D", "Q-N", "Q-V"]
    assert "UpwardMotion" in a.teacherNote and "GalleryNoTimeVelocity" in a.teacherNote


def test_metrics_read_the_logged_values(store):
    m = analyse(store.sessions("demo-a"), MODULE)
    assert m["levels"][1]["failReasons"] == {"sign_error": 2}
    assert m["families"]["UpwardMotion"] == {"runs": 3, "wrong": 2, "reasons": {"sign_error": 2}}
    assert m["families"]["GalleryNoTimeVelocity"]["wrong"] == 2
    courses = " ".join(x["course"] for x in m["recentAttempts"])
    assert "typed -5 (answer 5)" in courses and "shot v = u + at" in courses and "1/3 rows right" in courses


class FakeLLM:
    def __init__(self, *answers):
        self.answers, self.prompts = list(answers), []

    def __call__(self, module, messages):
        self.prompts.append(messages[-1].content)
        return self.answers.pop(0)


def test_llm_plan_is_checked_and_repaired(store):
    good = decide(analyse(store.sessions("demo-b"), MODULE), store.bank())
    bad = good.model_copy(deep=True)
    bad.escape.upward[0] = Upward(u=10, t=3)
    bad.escape.zeroAcceleration = bad.escape.zeroAcceleration[:1]
    bad.escape.finalVelocity[0] = bad.escape.finalVelocity[0].model_copy(update={"who": "A spaceship"})
    llm = FakeLLM(bad, good)
    state = plan_student(store, "demo-b", llm)
    assert state["source"] == "llm" and state["tries"] == 2
    assert "the ball is falling" in llm.prompts[1] and "ZeroAccelerationDisplacement problems (has 1)" in llm.prompts[1]
    assert "who must be one of" in llm.prompts[1]
    written = json.loads(store.plan_path("demo-b").read_text(encoding="utf-8"))
    assert written["module"] == "equations_of_motion" and len(written["escape"]) >= 6 and len(written["gallery"]) >= 6
    assert {"id", "family", "who", "u", "a", "t", "s"} <= set(written["escape"][0])


def test_new_student_gets_the_curated_plan(store):
    state = plan_student(store, "nobody", None)
    assert state["source"] == "default" and state["plan"].escape[0].id == "E-FV-1"
    assert store.plan_path("nobody") == store.root / "students" / "nobody" / "equations_of_motion" / "plan.json"


def test_cruising_and_upward_decisions_build_valid_problems():
    from tutor_agent.modules.equations_of_motion.build import build_plan as bp
    d = decide({"bands": {"build_equations": "new", "apply_equations": "new", "choose_equation": "new"}}, [])
    d.escape.zeroAcceleration = [Cruising(who="A tram", u=12.5, t=4), Cruising(who="A boat", u=3, t=0.5)]
    plan = bp(d, "x", 7)
    za = [p for p in plan.escape if p.family == ZA]
    assert [p.id for p in za] == ["p7_ZA1", "p7_ZA2"] and za[0].a == 0 and answer(za[0]) == 50
    assert all(p.a == -10 for p in plan.escape if p.family == UP)