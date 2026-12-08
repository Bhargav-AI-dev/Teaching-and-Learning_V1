"""The rule-based Rest and Motion planner: the LLM's baseline and the fallback. Every plan it makes passes plan_errors
and the skip check (see tests).

Tiers move between sessions on the most recent session that played the level: right first time -> one tier up;
right on the second answer -> the same tier; more answers or never right -> one tier down (never below 1). The concept
questions go to the weakest concepts first, at a difficulty that follows mastery, preferring questions on the
student's own mistakes and avoiding the last check's questions."""

from __future__ import annotations

from ...core.metrics import skip_errors
from .bank import TARGET
from .models import CONCEPTS, L1, L2, L3, LEVEL_CONCEPTS, REASON_CONCEPT, TIER_TEXT, LevelDecision, RestAndMotionDecision
from .report import note


def next_tier(play: dict | None) -> int:
    if not play:
        return 1
    last = play["lastTier"]
    if play["lastPassed"] and play["lastAnswers"] == 1:
        return min(3, last + 1)
    if play["lastPassed"] and play["lastAnswers"] == 2:
        return last
    return max(1, last - 1)


def start_level(metrics: dict, module) -> int:
    """The first level not yet done (done: strong, and passed first time at tier 3 in the last session), lowered until
    the skip check allows it. A level that can still go up a tier is never skipped."""
    play = metrics.get("play", {})

    def done(lvl):
        p = play.get(lvl)
        return (metrics["bands"][LEVEL_CONCEPTS[lvl]] == "strong" and p is not None and p["lastTier"] == 3
                and p["lastPassed"] and p["lastAnswers"] == 1)

    start = next((lvl for lvl in (L1, L2, L3) if not done(lvl)), L3)
    while start > 0 and skip_errors(start, metrics, module):
        start -= 1
    return start


def question_order(metrics: dict, bank) -> list[str]:
    """Three questions from the bank (only ids the game has built in). Concepts weakest first; when the weakest is
    struggling and the strongest is strong, two questions go to the weakest. Per concept: questions on the student's
    most frequent mistakes first, then the difficulty nearest mastery (easy under 0.4, hard from 0.75), and the last
    final check's questions last."""
    mastery = metrics.get("mastery", {})
    known = [v for v in mastery.values() if v is not None]
    overall = sum(known) / len(known) if known else None
    mistakes = metrics.get("misconceptions", {})
    last = set(metrics.get("lastQuestionIds", []))
    available = [q for q in bank if q.id in TARGET]

    def m(c):
        return mastery.get(c) if mastery.get(c) is not None else overall

    order = sorted(CONCEPTS, key=lambda c: (0.5 if mastery.get(c) is None else mastery[c], CONCEPTS.index(c)))
    weak, mid, strong = order
    mw, ms = m(weak), m(strong)
    slots = [weak, weak, mid] if mw is not None and mw < 0.4 and ms is not None and ms >= 0.75 else [weak, mid, strong]

    chosen: list[str] = []
    for concept in slots:
        mc = m(concept)
        target = 1 if mc is None or mc < 0.4 else 2 if mc < 0.75 else 3
        pool = [q for q in available if q.concept == concept and q.id not in chosen]
        if not pool:
            continue
        pool.sort(key=lambda q: (-mistakes.get(TARGET[q.id], 0), q.id in last, abs(q.difficulty - target), q.id))
        chosen.append(pool[0].id)
    for q in available:   # a tiny bank: fill up with anything unused
        if len(chosen) == 3:
            break
        if q.id not in chosen:
            chosen.append(q.id)
    return chosen[:3]


def decide(metrics: dict, bank, module) -> RestAndMotionDecision:
    play = metrics.get("play", {})
    tiers = {lvl: next_tier(play.get(lvl)) for lvl in (L1, L2, L3)}
    start = start_level(metrics, module)
    questions = question_order(metrics, bank)
    bands = ", ".join(f"Level {lvl + 1} {metrics['bands'][LEVEL_CONCEPTS[lvl]]}" for lvl in (L1, L2, L3))
    plan_text = "; ".join(f"Level {lvl + 1} tier {t} ({TIER_TEXT[lvl][t]})" for lvl, t in tiers.items())
    mistakes = metrics.get("misconceptions", {})
    aimed = sorted({REASON_CONCEPT.get(code, "") for code in mistakes} - {""})
    rationale = (f"Rule-based plan from recent sessions ({bands}). Each level's tier follows the last session that "
                 f"played it: right first time goes up a tier, right on the second answer stays, more answers go down "
                 f"a tier. The concept questions start with the weakest concept"
                 + (f" and pick questions on the student's own mistakes ({', '.join(mistakes)})" if mistakes else "")
                 + (f"; the session starts at Level {start + 1}, as the earlier levels are mastered at the top tier."
                    if start else "."))
    teacher = note(metrics, "The student", mistakes) + f" Next session: {plan_text}."
    if aimed:
        teacher += f" Concept questions aimed at: {', '.join(aimed)}."
    return RestAndMotionDecision(level1=LevelDecision(tier=tiers[L1]), level2=LevelDecision(tier=tiers[L2]),
                                 level3=LevelDecision(tier=tiers[L3]), startLevel=start, questionIds=questions,
                                 rationale=rationale, teacherNote=teacher)
