"""Rest and Motion module: tiers per level and concept questions (mirror of RestMotionPlan.cs), the rule-based plan,
the teacher report and the agent round trip."""

import json
import shutil
from pathlib import Path

import pytest

from tutor_agent.cli import main, write_demo
from tutor_agent.core.graph import all_errors, plan_student
from tutor_agent.core.metrics import analyse
from tutor_agent.core.questions import question_errors
from tutor_agent.core.report import report_student
from tutor_agent.core.store import Store
from tutor_agent.modules import get
from tutor_agent.modules.rest_and_motion import MODULE
from tutor_agent.modules.rest_and_motion import bank as bank_source
from tutor_agent.modules.rest_and_motion.build import build_plan, default_plan
from tutor_agent.modules.rest_and_motion.heuristic import decide, next_tier
from tutor_agent.modules.rest_and_motion.models import (MISCONCEPTIONS, REASONS, LevelDecision, RestAndMotionDecision,
                                                        RestAndMotionPlan)

PROJECT_DATA = Path(__file__).resolve().parents[2] / "StudentData"
PLAN_TESTS = Path(__file__).resolve().parents[2] / "Assets/Game_Assets/Rest_and_Motion/Tests/EditMode/Fixtures"


@pytest.fixture
def store(tmp_path):
    root = tmp_path / "StudentData"
    (root / MODULE.key).mkdir(parents=True)
    shutil.copy(PROJECT_DATA / MODULE.key / "question_bank.json", root / MODULE.key / "question_bank.json")
    s = Store(root, MODULE)
    write_demo(s)
    return s


def metrics_for(store, sid):
    return analyse(store.sessions(sid), MODULE)


def plan_for(store, sid):
    return build_plan(decide(metrics_for(store, sid), store.bank(), MODULE), sid, 1)


# ---------------------------------------------------------------- module and bank

def test_alias_and_kind():
    assert get("ram") is MODULE and get("rm") is MODULE and get("rest_and_motion") is MODULE
    assert not MODULE.report_only and MODULE.levels == 3
    assert all(code in MISCONCEPTIONS for codes in REASONS.values() for code in codes)


def test_bank_files_are_generated_from_bank_py():
    assert bank_source.BANK_JSON.read_text(encoding="utf-8") == bank_source.bank_json(), "run bank.py"
    assert bank_source.BANK_CS.read_text(encoding="utf-8") == bank_source.bank_cs(), "run bank.py"


def test_bank_is_valid_and_complete(store):
    bank = store.bank()
    assert sorted(q.id for q in bank) == sorted(bank_source.BY_ID)
    assert all(question_errors(q, MODULE) == [] for q in bank)
    for concept in MODULE.concepts:   # every concept has every difficulty
        assert {q.difficulty for q in bank if q.concept == concept} == {1, 2, 3}
    assert all(code in MISCONCEPTIONS for code in bank_source.TARGET.values())
    assert all(len(o) <= 15 for q in bank for o in q.options)   # fits an answer button


def test_bank_check_catches_a_changed_question(store):
    q = store.bank()[0]
    assert question_errors(q.model_copy(update={"correct": 2}), MODULE)
    assert question_errors(q.model_copy(update={"id": "made_up"}), MODULE)


# ---------------------------------------------------------------- plans and limits

def test_default_plan_is_valid_tier_1(store):
    plan = default_plan("s1")
    assert all_errors(MODULE, plan, store.bank()) == []
    assert [lp.tier for lp in plan.levels] == [1, 1, 1] and plan.startLevel == 0


def test_rejects_what_the_game_would_repair(store):
    plan = default_plan("s1")
    bad_tier = plan.model_copy(deep=True)
    bad_tier.levels[1].tier = 4
    assert any("tier 4" in e for e in all_errors(MODULE, bad_tier, store.bank()))
    assert all_errors(MODULE, plan.model_copy(update={"levels": plan.levels[:2]}), store.bank())
    assert all_errors(MODULE, plan.model_copy(update={"startLevel": 3}), store.bank())
    assert all_errors(MODULE, plan.model_copy(update={"questionIds": ["rm_now", "rm_now", "rl_bus"]}), store.bank())
    assert any("not built into the game" in e
               for e in all_errors(MODULE, plan.model_copy(update={"questionIds": ["rm_now", "rl_bus", "zz"]}), store.bank()))


def test_next_tier_rule():
    assert next_tier(None) == 1
    assert next_tier({"lastTier": 1, "lastAnswers": 1, "lastPassed": True}) == 2
    assert next_tier({"lastTier": 3, "lastAnswers": 1, "lastPassed": True}) == 3
    assert next_tier({"lastTier": 2, "lastAnswers": 2, "lastPassed": True}) == 2
    assert next_tier({"lastTier": 2, "lastAnswers": 3, "lastPassed": True}) == 1
    assert next_tier({"lastTier": 1, "lastAnswers": 4, "lastPassed": False}) == 1


def test_struggling_student_stays_at_tier_1_with_questions_on_their_mistakes(store):
    m = metrics_for(store, "demo-a")
    assert [m["levels"][lvl]["scorePerSession"] for lvl in range(3)] == [[0.5], [pytest.approx(1 / 3)], [0.5]]
    assert m["bands"] == {"rest_or_motion": "developing", "relative_to_lift": "struggling", "relative_to_ground": "developing"}
    assert m["misconceptions"] == {"moving_with_lift": 2, "picked_still_lift": 1, "lift_only": 1}
    plan = plan_for(store, "demo-a")
    assert all_errors(MODULE, plan, store.bank(), m) == []
    assert [lp.tier for lp in plan.levels] == [1, 1, 1] and plan.startLevel == 0
    first = bank_source.BY_ID[plan.questionIds[0]]
    assert first[1] == "relative_to_lift" and first[3] == "moving_with_lift" and first[2] == 1   # weakest, easy
    assert "Next session" in plan.teacherNote


def test_confident_student_goes_up_a_tier(store):
    m = metrics_for(store, "demo-b")
    assert set(m["bands"].values()) == {"strong"}
    plan = plan_for(store, "demo-b")
    assert all_errors(MODULE, plan, store.bank(), m) == []
    assert [lp.tier for lp in plan.levels] == [2, 2, 2]
    assert plan.startLevel == 0                                     # one session: nothing may be skipped
    assert not set(plan.questionIds) & set(m["lastQuestionIds"])    # no repeats
    assert all(bank_source.BY_ID[q][2] == 3 for q in plan.questionIds)   # strong: hard questions


def test_mixed_student_tiers_follow_each_level(store):
    m = metrics_for(store, "demo-c")
    assert m["play"][0] == {"tiers": [2], "answers": [1], "tierReached": 2, "lastTier": 2, "lastAnswers": 1, "lastPassed": True}
    plan = plan_for(store, "demo-c")
    assert all_errors(MODULE, plan, store.bank(), m) == []
    assert [lp.tier for lp in plan.levels] == [3, 2, 1]   # first try up, 2 answers same, 3 answers down
    assert bank_source.BY_ID[plan.questionIds[0]][1] == "relative_to_lift"


def test_skips_only_levels_done_at_tier_3(store):
    path = store.sessions_dir("demo-b") / "20260101T090000Z.json"
    log = json.loads(path.read_text(encoding="utf-8"))
    for a in log["attempts"]:
        for v in a["values"]:
            if v["name"] == "tier":
                v["value"] = 3
    for n in (1, 2):
        path.with_name(f"2026010{n + 1}T090000Z.json").write_text(json.dumps({**log, "sessionId": f"2026010{n + 1}T090000Z"}),
                                                                  encoding="utf-8")
    plan = plan_for(store, "demo-b")
    assert [lp.tier for lp in plan.levels] == [3, 3, 3] and plan.startLevel == 2
    assert all_errors(MODULE, plan, store.bank(), metrics_for(store, "demo-b")) == []


def test_old_logs_without_tiers_count_as_tier_1(store):
    path = store.sessions_dir("demo-b") / "20260101T090000Z.json"
    log = json.loads(path.read_text(encoding="utf-8"))
    for a in log["attempts"]:
        a["values"] = [v for v in a["values"] if v["name"] != "tier"]
    path.write_text(json.dumps(log), encoding="utf-8")
    assert [lp.tier for lp in plan_for(store, "demo-b").levels] == [2, 2, 2]


# ---------------------------------------------------------------- the agent

def test_agent_without_llm_writes_the_heuristic_plan(store):
    state = plan_student(store, "demo-c", None)
    assert state["source"] == "heuristic"
    saved = RestAndMotionPlan.model_validate_json(store.plan_path("demo-c").read_text(encoding="utf-8"))
    assert saved.module == MODULE.key and [lp.tier for lp in saved.levels] == [3, 2, 1]
    assert len(saved.questionIds) == 3 and saved.agentHash


def test_new_student_gets_the_default_plan(store):
    state = plan_student(store, "nobody", None)
    assert state["source"] == "default" and [lp.tier for lp in state["plan"].levels] == [1, 1, 1]


def test_llm_plan_is_used_when_valid_and_repaired_when_not(store):
    good = RestAndMotionDecision(level1=LevelDecision(tier=2), level2=LevelDecision(tier=1), level3=LevelDecision(tier=1),
                                 questionIds=["rl_rider", "rl_bus", "rm_define"], rationale="r", teacherNote="t")
    bad = good.model_copy(update={"level1": LevelDecision(tier=5)})
    calls = []

    def fn(module, messages):
        calls.append(messages)
        return bad if len(calls) == 1 else good

    state = plan_student(store, "demo-a", fn)
    assert state["source"] == "llm" and len(calls) == 2
    assert "tier 5" in calls[1][1].content            # the error was fed back
    assert [lp.tier for lp in state["plan"].levels] == [2, 1, 1]
    assert "rl_rider: moving_with_lift" in calls[0][0].content   # the LLM sees each question's misconception

    state = plan_student(store, "demo-a", lambda module, messages: bad)
    assert state["source"] == "heuristic" and "rejected" in state["plan"].rationale


def test_agent_plans_match_the_game_fixtures(store):
    """The EditMode tests parse these files; they must stay valid agent plans."""
    for name in ("rest_and_motion_plan_demo_a.json", "rest_and_motion_plan_demo_c.json"):
        plan = RestAndMotionPlan.model_validate_json((PLAN_TESTS / name).read_text(encoding="utf-8"))
        assert all_errors(MODULE, plan, store.bank()) == [], name


# ---------------------------------------------------------------- the teacher report

def test_struggling_student_report(store):
    report = report_student(store, "demo-a")["profile"]["report"]
    assert report["levels"] == ["Level 1 (Which lift is moving?): 2 tries", "Level 2 (Inside the moving lift): 3 tries",
                                "Level 3 (Emergency free fall): 2 tries"]
    assert report["tiers"] == ["Level 1: tier 1 of 3 passed (last played at tier 1)"] * 1 + [
        "Level 2: tier 1 of 3 passed (last played at tier 1)", "Level 3: tier 1 of 3 passed (last played at tier 1)"]
    assert [x["code"] for x in report["misconceptions"]] == ["moving_with_lift", "picked_still_lift", "lift_only"]
    assert "Level 2 (Inside the moving lift)" in report["teacherNote"]
    assert MISCONCEPTIONS["moving_with_lift"] in report["teacherNote"]


def test_confident_and_tier_2_reports(store):
    report = report_student(store, "demo-b")["profile"]["report"]
    assert report["misconceptions"] == [] and "every level first time" in report["teacherNote"]
    tiers = report_student(store, "demo-c")["profile"]["report"]["tiers"]
    assert tiers[0] == "Level 1: tier 2 of 3 passed (last played at tier 2)"


def test_new_student_and_quit_early(store):
    assert report_student(store, "nobody")["profile"]["report"]["teacherNote"] == "nobody has not played Rest and Motion yet."
    path = store.sessions_dir("demo-b") / "20260101T090000Z.json"
    log = json.loads(path.read_text(encoding="utf-8"))
    log["attempts"] = log["attempts"][:1]
    log["quizzes"] = []
    log["status"] = "incomplete"
    path.write_text(json.dumps(log), encoding="utf-8")
    note = report_student(store, "demo-b")["profile"]["report"]["teacherNote"]
    assert "has not finished the game yet" in note and "Left 1 of the last 1 session(s)" in note


def test_cli_plan_writes_plans_without_llm(store, capsys):
    main(["--data", str(store.root), "-m", "ram", "--no-llm", "plan", "--all"])
    out = capsys.readouterr().out
    assert "demo-a / rest_and_motion: plan" in out and "L1: tier 1" in out and "L1: tier 3" in out
    assert store.plan_path("demo-c").exists()
    main(["--data", str(store.root), "-m", "ram", "show", "demo-c"])
    assert '"tier": 3' in capsys.readouterr().out
