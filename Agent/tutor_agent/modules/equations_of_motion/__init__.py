"""Equations of Motion: the student builds the three equations of motion from symbol blocks, applies them in an escape
room and chooses the right one in a shooting gallery. The game is
Assets/Game_Assets/Equations_of_Motion/EquationsOfMotionVR."""

from __future__ import annotations

from ...core.module import Module
from . import heuristic, rules
from .build import build_plan, default_plan
from .demo import DEMO
from .models import CONCEPTS, ESCAPE_FAMILIES, GALLERY_FAMILIES, GN, L1, L2, L3, ANSWER_CONCEPT, LEVEL_CONCEPT, UP, ZA, SHORT, EomDecision, EomPlan, Problem
from .prompts import SYSTEM

# C# EomProblemFamily order: the "family" value the game logs with each Level 2 and Level 3 attempt.
FAMILY_BY_INDEX = ESCAPE_FAMILIES + GALLERY_FAMILIES
EQUATIONS = ("v = u + at", "s = ut + 1/2 at^2", "v^2 = u^2 + 2as")


class EquationsOfMotion(Module):
    key = "equations_of_motion"
    title = "Equations of Motion (NCERT Motion: v = u + at, s = ut + 1/2 at^2, v^2 = u^2 + 2as)"
    levels = 3
    concepts = CONCEPTS
    level_concepts = LEVEL_CONCEPT
    concept_themes = {c: "acceleration" for c in CONCEPTS}
    plan_model = EomPlan
    decision_model = EomDecision
    system_prompt = SYSTEM
    option_count = (4, 4)

    def default_plan(self, student_id):
        return default_plan(student_id)

    def build_plan(self, decision, student_id, plan_number):
        return build_plan(decision, student_id, plan_number)

    def plan_errors(self, plan, bank):
        return rules.plan_errors(plan, bank)

    def heuristic(self, metrics, bank):
        return heuristic.decide(metrics, bank)

    def question_errors(self, q):
        return [] if rules.question_equation(q.id) else [f"question {q.id}: ids are Q-V-n, Q-D-n or Q-N-n (the equation it checks)"]

    def play_scores(self, recent, out):
        """Levels 2 and 3: the share of correct answers per session (recency-weighted), and evidence per problem type\n        (runs, wrong answers and their reasons)."""
        fam: dict = {}
        for s in recent:
            for a in s.attempts:
                if a.level not in (L2, L3) or a.value("family") is None:
                    continue
                i = int(a.value("family"))
                if not 0 <= i < len(FAMILY_BY_INDEX):
                    continue
                f = fam.setdefault(FAMILY_BY_INDEX[i], {"runs": 0, "wrong": 0, "reasons": {}})
                f["runs"] += 1
                if not a.success:
                    f["wrong"] += 1
                    f["reasons"][a.reason or "unknown"] = f["reasons"].get(a.reason or "unknown", 0) + 1
        out["families"] = fam
        scores = {}
        for level, concept in ANSWER_CONCEPT.items():
            per_session = []
            for s in recent:
                runs = [a for a in s.attempts if a.level == level]
                per_session.append(sum(a.success for a in runs) / len(runs) if runs else None)
            out["levels"][level]["correctShare"] = per_session
            pairs = [(v, w) for w, v in enumerate(per_session, 1) if v is not None]
            scores[concept] = sum(v * w for v, w in pairs) / sum(w for _, w in pairs) if pairs else None
        return scores

    def describe_attempt(self, a):
        parts = [a.variantId]
        if a.level == L1:
            if a.value("rowsCorrect") is not None:
                parts.append(f"{a.value('rowsCorrect'):g}/3 rows right")
            return ", ".join(parts)
        knowns = [f"{n}={a.value(n):g}" for n in ("u", "a", "t", "s") if a.value(n) is not None]
        if knowns:
            parts.append(" ".join(knowns))
        if a.value("answer") is not None:
            parts.append(f"typed {a.value('answer'):g} (answer {a.value('expected', 0):g})")
        eq = a.value("equation")
        if eq is not None and 0 <= eq < 3:
            parts.append(("chose " if a.level == L2 else "shot ") + EQUATIONS[int(eq)])
        return ", ".join(parts)

    def describe_plan(self, plan):
        lines = [f"L1: symbol card {'open' if plan.showSymbolCard else 'closed'} at the start"]
        for name, problems, fams in (("L2", plan.escape, ESCAPE_FAMILIES), ("L3", plan.gallery, GALLERY_FAMILIES)):
            for f in fams:
                lines.append(f"{name} {SHORT[f]}: " + ", ".join(_problem(p) for p in problems if p.family == f))
        return lines

    def previous_summary(self, plan):
        return {
            "planId": plan.planId, "showSymbolCard": plan.showSymbolCard,
            "escape": {f: [_problem(p) for p in plan.escape if p.family == f] for f in ESCAPE_FAMILIES},
            "gallery": {f: [_problem(p) for p in plan.gallery if p.family == f] for f in GALLERY_FAMILIES},
            "startLevel": plan.startLevel, "questionIds": plan.questionIds, "rationale": plan.rationale,
        }

    def demo(self):
        return DEMO


def _problem(p: Problem) -> str:
    names = ("u", "a", "s") if p.family == GN else ("u", "t") if p.family in (ZA, UP) else ("u", "a", "t")
    given = " ".join(f"{n}={getattr(p, n):g}" for n in names)
    return f"{p.id} {given} -> {rules.answer(p):g}"


MODULE = EquationsOfMotion()