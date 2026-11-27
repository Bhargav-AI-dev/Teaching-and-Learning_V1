"""The context the LLM sees when it plans a student's next session (the module supplies the system prompt)."""

from __future__ import annotations

import json

from .models import DecisionBase, PlanBase, Question

COMMON_RULES = """
RULES FOR EVERY MODULE:
  - Levels are numbered from 0 in startLevel. Skip a level only if it was passed in 2+ recent sessions and its
    concept is strong; otherwise start at 0.
  - questionIds: exactly 3 distinct ids from the bank, aimed at the weakest concepts at a matching difficulty
    (1 easy, 3 hard). Avoid repeating the last session's questions when an equivalent exists.
  - Change one or two things at a time relative to the previous plan; do not jump from very easy to very hard.
  - Write the rationale citing the evidence, and a plain teacherNote a teacher can read in 10 seconds.
"""


def system_message(module) -> str:
    return module.system_prompt.strip() + "\n" + COMMON_RULES


def user_message(module, student: dict, metrics: dict, previous: PlanBase | None, bank: list[Question],
                 baseline: DecisionBase, errors: list[str]) -> str:
    bank_list = [f"{q.id} [{q.concept}, level {q.level}, d{q.difficulty}] {q.prompt}" for q in bank]
    prev = module.previous_summary(previous) if previous is not None else None
    parts = [
        f"MODULE: {module.title}",
        f"STUDENT: {json.dumps(student)}",
        f"EVIDENCE (last sessions, computed exactly):\n{json.dumps(metrics, indent=1, default=str)}",
        f"PREVIOUS PLAN:\n{json.dumps(prev, indent=1, default=str) if prev else 'none'}",
        "QUESTION BANK:\n" + "\n".join(bank_list),
        "RULE-BASED BASELINE (valid; improve on it using the evidence, or keep parts of it):\n" + baseline.model_dump_json(indent=1),
    ]
    if errors:
        parts.append("YOUR PREVIOUS ANSWER WAS REJECTED. Fix every problem:\n- " + "\n- ".join(errors))
    parts.append("Return the plan decision for this student's next session.")
    return "\n\n".join(parts)
