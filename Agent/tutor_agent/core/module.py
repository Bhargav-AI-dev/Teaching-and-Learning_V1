"""What a module (one VR game) gives the agent. The core does the rest: reading and writing StudentData,
metrics and mastery, the LLM repair loop, the fallback and the profile.

To add a game: make a package under tutor_agent/modules/, subclass Module, and list it in modules/__init__.py.
"""

from __future__ import annotations

from .models import AttemptLog, DecisionBase, PlanBase, Question, SessionLog


class Module:
    key: str = ""                          # folder name under StudentData, e.g. "distance_time_graph"
    title: str = ""                        # shown to the LLM and the teacher
    levels: int = 0                        # number of levels, 0-based in logs and plans
    concepts: tuple[str, ...] = ()         # what mastery is tracked for
    level_concepts: dict[int, str] = {}    # level -> the concept it teaches (several levels may share one)
    concept_themes: dict[str, str] = {}    # concept -> the skill it shares with other modules (core/summary.py THEMES)
    session_model: type[SessionLog] = SessionLog
    plan_model: type[PlanBase] = PlanBase
    decision_model: type[DecisionBase] = DecisionBase
    system_prompt: str = ""
    option_count: tuple[int, int] = (2, 6)  # allowed number of options per question
    # True: files sit directly in students/<id>/ and StudentData/question_bank.json (the first game's layout).
    legacy_layout: bool = False
    # True: the game reads no plan. The agent writes only profile.json with report() (core/report.py), and the
    # plan methods below are not needed.
    report_only: bool = False

    # ---- required
    def default_plan(self, student_id: str) -> PlanBase:
        """The game's own behaviour, for a student with no sessions."""
        raise NotImplementedError

    def build_plan(self, decision: DecisionBase, student_id: str, plan_number: int) -> PlanBase:
        raise NotImplementedError

    def plan_errors(self, plan: PlanBase, bank: list[Question]) -> list[str]:
        """Everything the game would reject or replace in the module's own part of the plan."""
        raise NotImplementedError

    def heuristic(self, metrics: dict, bank: list[Question]) -> DecisionBase:
        """A rule-based decision that always passes plan_errors."""
        raise NotImplementedError

    # ---- optional
    def question_errors(self, q: Question) -> list[str]:
        return []

    def play_scores(self, recent: list[SessionLog], out: dict) -> dict[str, float | None]:
        """0-1 play scores for concepts no level teaches directly (e.g. speed under a speed limit).
        May add module-specific evidence to out."""
        return {}

    def describe_attempt(self, a: AttemptLog) -> str:
        return a.variantId

    def describe_plan(self, plan: PlanBase) -> list[str]:
        return []

    def previous_summary(self, plan: PlanBase) -> dict:
        return plan.model_dump(exclude={"createdUtc", "studentId", "schema_version", "module",
                                         "source", "agentModel", "agentVersion", "teacherEdited", "agentHash"})

    def report(self, metrics: dict, name: str) -> dict:
        """report_only modules: what the teacher sees, built from analyse() without an LLM."""
        return {}

    def demo(self) -> dict:
        """{student id: {"name": ..., "session": {...SessionLog fields}}} for `demo`."""
        return {}
