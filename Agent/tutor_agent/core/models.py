"""The shared file format every module uses with the agent. A module subclasses these and adds its own fields
(for example the course a Distance Time Graph run was played on); unknown fields are ignored, so a game may
write more than the agent reads.

    session log (game -> agent)   SessionLog: attempts (one per run of a level) and quizzes (final checks)
    plan        (agent -> game)   PlanBase: the module's plan adds what the game changes per student
    decision    (LLM -> agent)    DecisionBase: the module's decision adds the choices the LLM makes
"""

from __future__ import annotations

import hashlib
import re

from pydantic import BaseModel, ConfigDict, Field


class Loose(BaseModel):
    """Game files may gain fields; ignore what we do not know."""
    model_config = ConfigDict(extra="ignore", populate_by_name=True)


# ---------------------------------------------------------------- session log (game -> agent)

class NamedValue(Loose):
    """A module-specific number recorded with a run (C# NamedValue), e.g. {"name": "speed", "value": 4}."""
    name: str = ""
    value: float = 0


class AttemptLog(Loose):
    """One run of a level (C# ModuleAttempt in Assets/Game_Assets/StudentData). level is 0-based; reason is the
    module's failure code ("" on success); values are module-specific numbers."""
    level: int
    variantId: str = ""
    success: bool = False
    reason: str = ""
    headline: str = ""
    detail: str = ""
    atSeconds: float = 0       # when the run was judged, from the session start
    editSeconds: float = 0     # time spent preparing the run (planning, editing, aiming...)
    edits: int = 0             # changes made before the run
    replays: int = 0
    pauses: int = 0
    hintShown: bool = False
    hintAtSeconds: float = -1  # when the level's hint first appeared, from the session start; -1 none
    hintRequested: bool = False
    values: list[NamedValue] = []

    def value(self, name: str, default: float | None = None) -> float | None:
        return next((v.value for v in self.values if v.name == name), default)


class QuizLog(Loose):
    """One submitted final check. concepts[i] is the concept of question i; answers[i] is -1 when unanswered.
    itemSeconds[i], answerChanges[i] and confidence[i] are -1 when the module does not measure them (and the lists
    are empty in logs written before schema 2)."""
    questionIds: list[str] = []
    concepts: list[str] = []
    prompts: list[str] = []
    answers: list[int] = []
    correct: list[bool] = []
    itemSeconds: list[float] = []   # time question i was on screen until its final answer
    answerChanges: list[int] = []   # times the answer was changed before submitting
    confidence: list[int] = []      # 1 guess .. 3 sure
    score: int = 0
    route: str = ""
    atSeconds: float = 0


class SessionContext(Loose):
    """The build, device and study a session was recorded with, and the plan's provenance at session start."""
    appVersion: str = ""
    unityVersion: str = ""
    platform: str = ""
    deviceModel: str = ""
    xrDevice: str = ""
    headset: str = ""
    refreshRate: float = 0
    studyId: str = ""
    site: str = ""
    facilitator: str = ""
    condition: str = ""
    planSource: str = ""
    planAgentModel: str = ""
    planAgentVersion: str = ""
    planTeacherEdited: bool = False


class SessionEvent(Loose):
    """An interruption or change: focus_lost, app_paused, headset_off, recenter, hint. seconds is how long it lasted."""
    type: str = ""
    atSeconds: float = 0
    seconds: float = 0
    detail: str = ""


class SessionComfort(Loose):
    """Comfort and movement over the session. FPS counts only time the app had focus."""
    avgFps: float = 0
    minFps: float = 0               # the slowest whole second
    lowFpsSeconds: float = 0        # below 80% of the display rate (30 FPS on desktop)
    focusLostSeconds: float = 0
    headsetOffSeconds: float = 0
    headMovedMeters: float = 0
    headTurnedDegrees: float = 0


class SessionLog(Loose):
    """C# ModuleSessionLog. status: in_progress while playing, ended when the topic is complete, incomplete when the
    game closed first. context, comfort and events are research data (schema 2); older logs leave them empty."""
    schema_version: int = Field(1, alias="schema")
    module: str = ""
    sessionId: str
    studentId: str
    studentName: str = ""
    planId: str = ""
    startedUtc: str = ""
    endedUtc: str = ""
    status: str = "in_progress"
    seconds: float = 0
    startLevel: int = 0
    context: SessionContext = SessionContext()
    comfort: SessionComfort = SessionComfort()
    events: list[SessionEvent] = []
    attempts: list[AttemptLog] = []
    quizzes: list[QuizLog] = []


# ---------------------------------------------------------------- shared files

class RosterEntry(Loose):
    id: str
    name: str = ""
    grade: int = 0
    condition: str = ""     # the study group; "" uses study.json's condition


class Question(Loose):
    id: str
    concept: str
    level: int = 0          # 1-based: the level whose idea it checks; games pick final-check questions by level
    difficulty: int = 1     # 1 easy .. 3 hard
    prompt: str
    options: list[str]
    correct: int
    explanation: str = ""


# ---------------------------------------------------------------- plan (agent -> game) and the LLM's decision

class PlanBase(Loose):
    schema_version: int = Field(1, alias="schema")
    module: str = ""
    planId: str
    studentId: str
    createdUtc: str = ""
    startLevel: int = 0
    questionIds: list[str] = []
    rationale: str = ""
    teacherNote: str = ""
    source: str = ""            # llm, heuristic or default
    agentModel: str = ""        # the LLM deployment that decided it ("" when no LLM was used)
    agentVersion: str = ""
    teacherEdited: bool = False  # a teacher may set this by hand; a changed file is also caught by agentHash
    agentHash: str = ""         # the file's fingerprint as the agent wrote it (plan_edited)

    def to_json(self) -> str:
        return self.model_dump_json(by_alias=True, indent=2)

    def stamped_json(self) -> str:
        """to_json with agentHash set, so an edit by hand shows (plan_edited; the game checks the same way)."""
        self.agentHash = ""
        self.agentHash = _fingerprint(self.to_json())
        return self.to_json()


_HASH = re.compile(r'"agentHash"\s*:\s*"([0-9a-f]*)"')
_JSON_SPACE = re.compile(r"[ \t\r\n]+")


def _fingerprint(text: str) -> str:
    """First 16 hex digits of the SHA-256 of the text without JSON whitespace (re-indenting is not an edit)."""
    return hashlib.sha256(_JSON_SPACE.sub("", text).encode("utf-8")).hexdigest()[:16]


def plan_edited(text: str) -> bool:
    """True when a plan file's text changed after the agent wrote it. False when it has no agentHash (an older
    plan, or one a teacher wrote from scratch: its teacherEdited says)."""
    m = _HASH.search(text)
    if not m or not m.group(1):
        return False
    return _fingerprint(text[:m.start(1)] + text[m.end(1):]) != m.group(1)


class DecisionBase(BaseModel):
    """Fields every module's LLM decision has. A module subclass adds its per-level choices."""
    startLevel: int = Field(0, description="0-based level to start at. Skip earlier levels only when they are clearly mastered across sessions.")
    questionIds: list[str] = Field(description="Exactly 3 distinct question ids from the bank, aimed at the weakest concepts.")
    rationale: str = Field(description="2-4 sentences: why these choices, citing the evidence.")
    teacherNote: str = Field(description="One or two plain sentences for the teacher about this student's progress.")
