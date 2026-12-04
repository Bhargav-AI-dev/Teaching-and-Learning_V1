"""Distance and Displacement (Number Smash VR) module: adaptive between sessions like the other modules. Each level has
three walks (tiers 1-3); the plan picks each level's tier, one concept question per level and the start level. Checks
the question bank against the walk geometry, the rule-based planner, the plan checks, the teacher report and a round
trip (demo session -> plan -> the next session's tiers and questions)."""

import json
import math
from pathlib import Path

import pytest

from tutor_agent.cli import main, write_demo
from tutor_agent.core.graph import all_errors, plan_student
from tutor_agent.core.metrics import analyse
from tutor_agent.core.models import SessionLog
from tutor_agent.core.questions import question_errors
from tutor_agent.core.store import Store
from tutor_agent.modules import get
from tutor_agent.modules.distance_displacement import MODULE
from tutor_agent.modules.distance_displacement.build import build_plan, default_plan
from tutor_agent.modules.distance_displacement.demo import CORRECT, _level
from tutor_agent.modules.distance_displacement.models import (CHALLENGES, CONCEPT_QUESTIONS, DEFAULT_CONCEPT, LEVEL_WALKS,
                                                              LEVELS, MISCONCEPTIONS, QUESTION_CODES, QUESTION_META, TIERS,
                                                              WRONG_OPTIONS, DDDecision, LevelDecision, level_questions,
                                                              measurement_questions, tier_of, variant_id, walk_outcome)

PROJECT_DATA = Path(__file__).resolve().parents[2] / "StudentData"
BANK = PROJECT_DATA / MODULE.key / "question_bank.json"
GAME_BANK = Path(__file__).resolve().parents[2] / "Assets/DistanceDisplacement/NumberSmash/Runtime/Levels/NSQuestionBankDefaults.cs"


@pytest.fixture
def store(tmp_path):
    root = tmp_path / "StudentData"
    (root / MODULE.key).mkdir(parents=True)
    (root / MODULE.key / "question_bank.json").write_bytes(BANK.read_bytes())
    s = Store(root, MODULE)
    write_demo(s)
    return s


def raw_bank():
    return json.loads(BANK.read_text(encoding="utf-8"))["questions"]


def add_session(store, sid, levels, status="ended", when="20991231T000000Z"):
    """Writes one more session for a student: levels = [(level, answers, wrong windows, soft, tier)]."""
    runs = [_level(*lv) for lv in levels]
    log = SessionLog(sessionId=when, studentId=sid, module=MODULE.key, status=status,
                     attempts=[a for a, _ in runs], quizzes=[q for _, q in runs])
    path = store.root / "students" / sid / MODULE.key / "sessions" / f"{when}.json"
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(log.model_dump_json(by_alias=True), encoding="utf-8")


def right(*ids):
    return {q: next(x["correct"] for x in raw_bank() if x["id"] == q) for q in ids}


# ---------------------------------------------------------------- the walks and the bank

def test_alias_kind_and_bank(store):
    assert get("dd") is MODULE and get("distance_displacement") is MODULE
    assert not MODULE.report_only and MODULE.levels == 3
    bank = store.bank()
    assert [q.id for q in bank] == list(QUESTION_META)
    assert all(question_errors(q, MODULE) == [] for q in bank)


def test_three_tiers_per_level_and_their_exact_outcomes():
    """Tier 1 is the original lesson; every walk's answer is computed from the track geometry."""
    assert {lvl: {t: LEVEL_WALKS[lvl][t] for t in TIERS} for lvl in LEVELS} == {
        0: {1: ("l1_walk",), 2: ("l1_walk_2",), 3: ("l1_walk_3",)},
        1: {1: ("l2_walk",), 2: ("l2_walk_2",), 3: ("l2_walk_3",)},
        2: {1: ("l3_far", "l3_lap"), 2: ("l3_walk_2",), 3: ("l3_walk_3",)},
    }
    expect = {"l1_walk": (25, 5, "West"), "l1_walk_2": (50, 20, "West"), "l1_walk_3": (65, math.sqrt(425), "South-West"),
              "l2_walk": (30, 10, "West"), "l2_walk_2": (30, math.sqrt(500), "South-West"), "l2_walk_3": (65, 25, "South-West"),
              "l3_far": (40, math.sqrt(800), "South-West"), "l3_lap": (80, 0, ""), "l3_walk_2": (50, 10, "West"),
              "l3_walk_3": (85, 25, "South-West")}
    for walk, (d, s, direction) in expect.items():
        got = walk_outcome(walk)
        assert got[0] == pytest.approx(d) and got[1] == pytest.approx(s) and got[2] == direction, walk
    assert variant_id(2, 1) == "l3_far+l3_lap" and tier_of("l3_far+l3_lap") == 1 and tier_of("l2_walk_3") == 3
    assert tier_of("l1_warmup") is None


def test_measurement_questions_match_their_walk():
    """Each tier's measurement questions: the right option is the computed answer, difficulty = tier."""
    by_id = {q["id"]: q for q in raw_bank()}
    for lvl in LEVELS:
        for tier in TIERS:
            ids = measurement_questions(lvl, tier)
            assert ids, (lvl, tier)
            for qid in ids:
                q = by_id[qid]
                d, s, direction = walk_outcome(q["challenge"])
                assert q["difficulty"] == tier and q["when"] == "after"
                assert q["distance"] == pytest.approx(d, abs=0.05) and q["displacement"] == pytest.approx(s, abs=0.05)
                assert q["direction"] == (direction.lower().replace("-", "") or "none"), qid
                answer = q["options"][q["correct"]]
                value = s if q["field"] == "displacement" else d
                assert f"{round(value)} m" in answer or f"{value:.0f} m" in answer, (qid, answer, value)
                if q["field"] == "displacement" and lvl == 1:
                    assert answer.endswith(direction), (qid, answer)   # Level 2 asks the direction too
    assert measurement_questions(2, 1) == ["l3_q_far_distance", "l3_q_far_displacement", "l3_q_lap_distance",
                                           "l3_q_lap_displacement"]


def test_concept_pools():
    """Three concept questions per level, difficulty 1, 2, 3; the defaults are the original lesson's."""
    by_id = {q["id"]: q for q in raw_bank()}
    for lvl in LEVELS:
        pool = CONCEPT_QUESTIONS[lvl]
        assert sorted(by_id[q]["difficulty"] for q in pool) == [1, 2, 3]
        assert all(by_id[q]["challenge"] == "" and by_id[q]["when"] == "concept" for q in pool)
    assert DEFAULT_CONCEPT == {0: "l1_q_back", 1: "l2_q_lap", 2: "l3_q_rule"}
    assert level_questions(0) == ["l1_q_distance", "l1_q_back"]


def test_original_lesson_questions_unchanged():
    by_id = {q["id"]: q for q in raw_bank()}
    expect = {
        "l1_q_distance": (["5 m", "10 m", "15 m", "25 m"], "25 m"),
        "l2_q_displacement": (["10 m East", "10 m West", "20 m West", "30 m West"], "10 m West"),
        "l2_q_lap": (["0 m", "40 m", "80 m"], "0 m"),
        "l3_q_far_displacement": (["0 m", "about 28 m", "40 m", "20 m"], "about 28 m"),
        "l3_q_rule": (["Distance ≥ displacement", "Displacement ≥ distance", "They are always equal"], "Distance ≥ displacement"),
    }
    for qid, (options, answer) in expect.items():
        assert by_id[qid]["options"] == options and options[by_id[qid]["correct"]] == answer, qid
    assert by_id["l1_q_distance"]["optionFeedback"][1] == "That's only the walk back. Add the walk out too."
    assert {q: by_id[q]["correct"] for q in by_id} == CORRECT


def test_bank_schema_and_hints():
    fields = {"id", "concept", "level", "difficulty", "kind", "challenge", "when", "prompt", "options", "correct",
              "optionFeedback", "explanation", "field", "distance", "displacement", "unit", "tolerance"}
    for q in raw_bank():
        assert fields <= set(q), q["id"]
        assert q["kind"] == "choice" and q["unit"] == "m" and 3 <= len(q["options"]) <= 4
        assert q["challenge"] == QUESTION_META[q["id"]][2] and (q["challenge"] == "" or q["challenge"] in CHALLENGES)
        assert len(q["optionFeedback"]) == len(q["options"]) and q["optionFeedback"][q["correct"]] == ""
        assert all(f for i, f in enumerate(q["optionFeedback"]) if i != q["correct"]), q["id"]
        assert len(set(q["options"])) == len(q["options"]) and q["explanation"]


def test_game_copy_of_the_bank_matches():
    text = GAME_BANK.read_text(encoding="utf-8")
    for q in raw_bank():
        assert f'id = "{q["id"]}"' in text and json.dumps(q["prompt"], ensure_ascii=False) in text, q["id"]


def test_every_wrong_option_names_a_misconception():
    for q in raw_bank():
        for i in range(len(q["options"])):
            if i != q["correct"]:
                assert WRONG_OPTIONS.get((q["id"], i)) in MISCONCEPTIONS, (q["id"], i)
    assert all(QUESTION_CODES[q] for q in QUESTION_META)


def test_bank_check_catches_a_wrong_concept(store):
    q = store.bank()[0].model_copy(update={"concept": "compare"})
    assert any("concept must be" in e for e in question_errors(q, MODULE))


# ---------------------------------------------------------------- plans

def test_default_plan_is_the_original_lesson(store):
    plan = default_plan("x")
    assert [lp.tier for lp in plan.levels] == [1, 1, 1] and plan.startLevel == 0
    assert plan.questionIds == ["l1_q_back", "l2_q_lap", "l3_q_rule"]
    assert plan.levels[2].walks == ["l3_far", "l3_lap"]
    assert all_errors(MODULE, plan, store.bank()) == []
    state = plan_student(store, "nobody", None)
    assert state["source"] == "default"


def test_struggling_student_stays_easy_with_targeted_questions(store):
    state = plan_student(store, "demo-a", None)
    plan, m = state["plan"], state["metrics"]
    assert state["source"] == "heuristic"
    assert m["play"][0]["lastTier"] == 1 and m["misconceptionsByLevel"][1] == {"distance_as_displacement": 2}
    assert [lp.tier for lp in plan.levels] == [1, 1, 1]
    # L1: showed distance_goes_down -> l1_c_odometer targets it and was not asked; L2: l2_q_lap targets
    # distance_as_displacement (l2_c_path would be 2 difficulty steps up); L3 not played: the easiest
    assert plan.questionIds == ["l1_c_odometer", "l2_q_lap", "l3_c_equal"]
    assert plan.startLevel == 0
    assert "0/2 right first try on the easy walk, stays" in plan.teacherNote
    assert json.loads(store.plan_path("demo-a").read_text(encoding="utf-8"))["levels"][0]["tier"] == 1


def test_confident_student_moves_up(store):
    plan = plan_student(store, "demo-b", None)["plan"]
    assert [lp.tier for lp in plan.levels] == [2, 2, 1], "all right -> up one tier; 4/5 -> same"
    assert plan.levels[0].walks == ["l1_walk_2"] and plan.levels[1].questions == ["l2_q_displacement_2"]
    assert plan.questionIds == ["l1_c_three_legs", "l2_c_path", "l3_c_lap"]
    assert "up to the medium walk" in plan.teacherNote


def test_round_trip_next_session_on_the_new_tiers(store):
    """demo-b plays the plan's tiers: Level 1 all right again (-> 3), Level 2 mostly wrong (-> back to 1), Level 3 all
    right (-> 2). The plan follows, and never asks last session's concept questions again when it need not."""
    plan_student(store, "demo-b", None)
    l1 = right("l1_q_distance_2", "l1_c_three_legs")
    l2 = {"l2_q_displacement_2": 3, "l2_c_path": 2}                       # 30 m S-W = distance; 120 m
    l3 = right("l3_q_far_distance", "l3_q_far_displacement", "l3_q_lap_distance", "l3_q_lap_displacement", "l3_c_lap")
    add_session(store, "demo-b", [(0, l1, 0, 0, 2), (1, l2, 0, 0, 2), (2, l3, 0, 0, 1)])
    state = plan_student(store, "demo-b", None)
    plan = state["plan"]
    assert state["metrics"]["play"][1]["lastTier"] == 2
    assert [lp.tier for lp in plan.levels] == [3, 1, 2]
    assert plan.levels[0].questions == ["l1_q_distance_3"] and plan.levels[2].walks == ["l3_walk_2"]
    assert plan.questionIds[0] in CONCEPT_QUESTIONS[0] and plan.questionIds[0] != "l1_c_three_legs"
    assert plan.questionIds[1] in ("l2_q_lap", "l2_c_path")              # both target distance_as_displacement / path
    assert all_errors(MODULE, plan, store.bank(), state["metrics"]) == []
    log = store.sessions("demo-b")[-1]
    assert [a.variantId for a in log.attempts] == ["l1_walk_2", "l2_walk_2", "l3_far+l3_lap"]


def test_skip_only_when_mastered_at_the_hardest_tier(store):
    for n, when in enumerate(("20990101T000000Z", "20990102T000000Z", "20990103T000000Z")):
        add_session(store, "demo-c", [(0, right("l1_q_distance_3", "l1_c_three_legs"), 0, 0, 3)], when=when)
    plan = plan_student(store, "demo-c", None)["plan"]
    assert plan.startLevel == 1 and plan.levels[0].tier == 3
    add_session(store, "demo-d", [(0, right("l1_q_distance_2", "l1_c_odometer"), 0, 0, 2)], when="20990101T000000Z")
    add_session(store, "demo-d", [(0, right("l1_q_distance_2", "l1_c_odometer"), 0, 0, 2)], when="20990102T000000Z")
    assert plan_student(store, "demo-d", None)["plan"].startLevel == 0, "strong but not at tier 3: no skip"


def _decision(t1=1, t2=1, t3=1, qs=("l1_q_back", "l2_q_lap", "l3_q_rule"), start=0):
    return DDDecision(level1=LevelDecision(tier=t1), level2=LevelDecision(tier=t2), level3=LevelDecision(tier=t3),
                      startLevel=start, questionIds=list(qs), rationale="r", teacherNote="n")


def test_plan_errors(store):
    bank = store.bank()
    assert MODULE.plan_errors(build_plan(_decision(2, 3, 2), "x", 1), bank) == []
    assert any("tier 4 must be 1, 2 or 3" in e for e in MODULE.plan_errors(build_plan(_decision(t2=4), "x", 1), bank))
    assert any("tier 0" in e for e in MODULE.plan_errors(build_plan(_decision(t1=0), "x", 1), bank))
    e = MODULE.plan_errors(build_plan(_decision(qs=("l2_q_lap", "l2_c_path", "l3_q_rule")), "x", 1), bank)
    assert any("questionIds[0] 'l2_q_lap' is a Level 2 question" in x for x in e)
    e = MODULE.plan_errors(build_plan(_decision(qs=("l1_q_distance", "l2_q_lap", "l3_q_rule")), "x", 1), bank)
    assert any("is a measurement question" in x for x in e)
    assert any("not a game question" in x for x in
               MODULE.plan_errors(build_plan(_decision(qs=("w1", "l2_q_lap", "l3_q_rule")), "x", 1), bank))
    plan = build_plan(_decision(t1=2), "x", 1)
    plan.levels[0].questions = ["l1_q_distance"]
    assert any("do not match tier 2's walk" in x for x in MODULE.plan_errors(plan, bank))
    plan = build_plan(_decision(t1=2), "x", 1)
    plan.levels[0].walks = ["l1_walk_3"]
    assert any("walks ['l1_walk_3'] do not match tier 2" in x for x in MODULE.plan_errors(plan, bank))
    plan = build_plan(_decision(), "x", 1)
    plan.levels = plan.levels[:2]
    assert MODULE.plan_errors(plan, bank) == ["plan must have levels 0, 1, 2 in order"]
    short = [q for q in bank if q.id != "l2_q_displacement_3"]
    assert any("lacks tier 3's measurement" in x for x in MODULE.plan_errors(build_plan(_decision(t2=3), "x", 1), short))
    # the core checks too: 3 distinct ids, and no skipping an unmastered level
    plan = build_plan(_decision(start=2), "x", 1)
    assert any("skips Level 1" in x for x in all_errors(MODULE, plan, bank, analyse(store.sessions("demo-b"), MODULE)))


def test_llm_plan_rejected_then_fixed(store):
    """The repair loop: a bad LLM decision is rejected with the module's errors, the next one is used."""
    answers = iter([_decision(t1=5), _decision(2, 2, 1, ("l1_c_three_legs", "l2_c_path", "l3_c_lap"))])
    seen = []

    def fake(module, messages):
        seen.append(messages[-1].content)
        return next(answers)

    state = plan_student(store, "demo-b", fake)
    assert state["source"] == "llm" and state["tries"] == 2
    assert "tier 5 must be 1, 2 or 3" in seen[1]
    assert [lp.tier for lp in state["plan"].levels] == [2, 2, 1]


# ---------------------------------------------------------------- evidence and the teacher report

def test_struggling_student_evidence(store):
    m = analyse(store.sessions("demo-a"), MODULE)
    assert m["levels"][0]["failReasons"] == {"wrong_window": 1}
    assert m["play"][0]["softPunches"] == 2 and m["play"][1]["wrongWindows"] == 1
    assert m["misconceptions"] == {"distance_as_displacement": 2, "only_last_leg": 1, "distance_goes_down": 1}
    assert m["bands"]["distance_total"] == "struggling"
    assert m["lastSessionQuestionIds"] == ["l1_q_distance", "l1_q_back", "l2_q_displacement", "l2_q_lap"]
    report = MODULE.report(m, "Demo A")
    assert report["levels"][0] == "Level 1 (Distance), tier 1 (easy walk): 0/2 questions right first try, 2 wrong window(s) punched"
    assert report["levels"][2] == "Level 3 (Distance vs Displacement): not played yet"
    assert MISCONCEPTIONS["distance_as_displacement"] in report["teacherNote"]


def test_report_shows_the_tier_reached(store):
    add_session(store, "demo-b", [(0, right("l1_q_distance_2", "l1_c_odometer"), 0, 0, 2)])
    m = analyse(store.sessions("demo-b"), MODULE)
    assert MODULE.report(m, "B")["levels"][0].startswith("Level 1 (Distance), tier 2 (medium walk): 2/2")
    assert "l1_walk_2 (tier 2)" in m["recentAttempts"][-1]["course"]


def test_cli_plans_without_llm(store, capsys):
    main(["--data", str(store.root), "-m", "dd", "--no-llm", "plan", "--all"])
    out = capsys.readouterr().out
    assert "demo-a / distance_displacement: plan" in out and "L1: tier 1 (easy) l1_walk" in out
    assert store.plan_path("demo-b").exists()
    plan = json.loads(store.plan_path("demo-b").read_text(encoding="utf-8"))
    assert plan["module"] == "distance_displacement" and plan["source"] == "heuristic" and plan["agentHash"]
    assert [lv["tier"] for lv in plan["levels"]] == [2, 2, 1]
