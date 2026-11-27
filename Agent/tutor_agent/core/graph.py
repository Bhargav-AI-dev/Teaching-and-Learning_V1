"""The planning agent: a small LangGraph with one repair loop, the same for every module.

    load_context -> analyze --(no history)-----------------------------> fallback -> write_plan
                            --(no LLM)----------------------------------> fallback
                            --> decide (LLM) -> validate --ok---------------------> write_plan
                                                   |--errors, tries < 3--> decide
                                                   |--errors, tries = 3--> fallback

`decide` asks the LLM for the module's decision (structured output); `validate` builds the full plan and checks it
with the same limits the game uses, feeding any errors back to the LLM. The fallback is the module's rule-based
planner (or the game's defaults for a student with no sessions), so a plan is always written.
"""

from __future__ import annotations

import logging
import os
from datetime import datetime, timezone
from typing import Any, Callable, Optional, TypedDict

from langchain_core.messages import HumanMessage, SystemMessage
from langgraph.graph import END, START, StateGraph

from .. import __version__
from .metrics import analyse, skip_errors
from .prompts import system_message, user_message
from .questions import choice_errors
from .store import Store

log = logging.getLogger("tutor_agent")
MAX_TRIES = 3

# decide_fn(module, messages) -> the module's decision. In production: llm.make_decide_fn().
DecideFn = Callable[[Any, list], Any]


class PlanState(TypedDict, total=False):
    student_id: str
    student: dict
    sessions: list
    bank: list
    previous: Optional[Any]
    profile: dict
    metrics: dict
    baseline: Any
    decision: Any
    plan: Any
    errors: list[str]
    tries: int
    source: str          # llm | heuristic | default
    written: str


def now_utc() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def plan_number(profile: dict) -> int:
    """The number of the plan being made. planCount keeps counting after the 20-entry history is trimmed;
    older profiles only have the history."""
    return profile.get("planCount", len(profile.get("plans", []))) + 1


def all_errors(module, plan, bank, metrics=None) -> list[str]:
    """Everything wrong with a plan: the module's limits, the question choice, and (with metrics) skipped levels."""
    e = module.plan_errors(plan, bank) + choice_errors(plan.questionIds, bank)
    if metrics is not None:
        e += skip_errors(plan.startLevel, metrics, module)
    return e


def _has_history(sessions) -> bool:
    return any(s.attempts or s.quizzes for s in sessions)


def build_agent(store: Store, decide_fn: DecideFn | None, dry_run: bool = False):
    module = store.module

    def load_context(state: PlanState) -> PlanState:
        sid = state["student_id"]
        return {
            "student": store.student(sid).model_dump(),
            "sessions": store.sessions(sid),
            "bank": store.bank(),
            "previous": store.plan(sid),
            "profile": store.profile(sid),
            "tries": 0,
            "errors": [],
        }

    def analyze(state: PlanState) -> PlanState:
        metrics = analyse(state["sessions"], module)
        baseline = module.heuristic(metrics, state["bank"]) if state["bank"] else None
        return {"metrics": metrics, "baseline": baseline}

    def route_after_analyze(state: PlanState) -> str:
        if not _has_history(state["sessions"]):
            return "fallback"
        return "decide" if decide_fn is not None and state["bank"] else "fallback"

    def decide(state: PlanState) -> PlanState:
        messages = [
            SystemMessage(system_message(module)),
            HumanMessage(user_message(module, state["student"], state["metrics"], state["previous"], state["bank"],
                                      state["baseline"], state.get("errors", []))),
        ]
        tries = state.get("tries", 0) + 1
        try:
            decision = decide_fn(module, messages)
            if not isinstance(decision, module.decision_model):
                decision = module.decision_model.model_validate(decision)
            return {"decision": decision, "tries": tries}
        except Exception as e:  # malformed output, network error: count it as a failed try
            log.warning("LLM call %d failed: %s", tries, e)
            return {"decision": None, "tries": tries, "errors": [f"the answer could not be used: {e}"]}

    def validate(state: PlanState) -> PlanState:
        decision = state.get("decision")
        if decision is None:
            return {"plan": None}
        plan = module.build_plan(decision, state["student_id"], plan_number(state["profile"]))
        errors = all_errors(module, plan, state["bank"], state["metrics"])
        if errors:
            log.info("plan rejected (try %d): %s", state["tries"], errors)
            return {"plan": None, "errors": errors}
        return {"plan": plan, "errors": [], "source": "llm"}

    def route_after_validate(state: PlanState) -> str:
        if state.get("plan") is not None:
            return "write_plan"
        return "decide" if state["tries"] < MAX_TRIES else "fallback"

    def fallback(state: PlanState) -> PlanState:
        sid = state["student_id"]
        if _has_history(state["sessions"]) and state["bank"]:
            plan = module.build_plan(state["baseline"], sid, plan_number(state["profile"]))
            errors = all_errors(module, plan, state["bank"])
            if not errors:
                if decide_fn is not None:
                    plan.rationale += " (The LLM plans were rejected; this is the rule-based plan.)"
                return {"plan": plan, "source": "heuristic"}
            log.warning("%s: the rule-based plan for %s is invalid: %s", module.key, sid, errors)
        return {"plan": module.default_plan(sid), "source": "default"}

    def write_plan(state: PlanState) -> PlanState:
        plan, sid = state["plan"], state["student_id"]
        plan.module = module.key
        plan.source = state.get("source", "")
        plan.agentModel = os.getenv("FOUNDRY_MODEL", "").strip() if plan.source == "llm" else ""
        plan.agentVersion = __version__
        profile = dict(state["profile"])
        profile["studentId"] = sid
        profile["module"] = module.key
        profile["name"] = state["student"].get("name", sid)
        profile["updatedUtc"] = now_utc()
        profile["mastery"] = state["metrics"]["mastery"]
        profile["bands"] = state["metrics"]["bands"]
        profile["plans"] = (profile.get("plans", []) + [{
            "planId": plan.planId, "createdUtc": plan.createdUtc, "source": state.get("source", "?"),
            "rationale": plan.rationale, "teacherNote": plan.teacherNote,
        }])[-20:]
        profile["planCount"] = plan_number(state["profile"])
        done = set(profile.get("processedSessions", []))
        done.update(f"{s.sessionId}:{s.status}" for s in state["sessions"])
        profile["processedSessions"] = sorted(done)
        if dry_run:
            return {"written": "(dry run)"}
        path = store.write_plan(plan)
        store.write_profile(sid, profile)
        return {"written": str(path)}

    g = StateGraph(PlanState)
    g.add_node("load_context", load_context)
    g.add_node("analyze", analyze)
    g.add_node("decide", decide)
    g.add_node("validate", validate)
    g.add_node("fallback", fallback)
    g.add_node("write_plan", write_plan)
    g.add_edge(START, "load_context")
    g.add_edge("load_context", "analyze")
    g.add_conditional_edges("analyze", route_after_analyze, {"decide": "decide", "fallback": "fallback"})
    g.add_edge("decide", "validate")
    g.add_conditional_edges("validate", route_after_validate, {"write_plan": "write_plan", "decide": "decide", "fallback": "fallback"})
    g.add_edge("fallback", "write_plan")
    g.add_edge("write_plan", END)
    return g.compile()


def plan_student(store: Store, student_id: str, decide_fn: DecideFn | None, dry_run: bool = False) -> PlanState:
    agent = build_agent(store, decide_fn, dry_run)
    return agent.invoke({"student_id": student_id})