"""data/study.sqlite3: students, visits (check-ins), the concepts the operator fixed per student, one session per
concept launched in a visit, and one row per launch attempt."""
import datetime as dt
import re
import sqlite3
from contextlib import closing
from pathlib import Path

SCHEMA = """
CREATE TABLE IF NOT EXISTS meta (key TEXT PRIMARY KEY, value TEXT NOT NULL);

CREATE TABLE IF NOT EXISTS students (
    student_id   TEXT PRIMARY KEY,                 -- student_01, student_02 … from the number the operator types; no names
    number       INTEGER NOT NULL UNIQUE,
    created_at   TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS visits (
    visit_id     INTEGER PRIMARY KEY AUTOINCREMENT,  -- one check-in: a student on a date at a place
    student_id   TEXT NOT NULL REFERENCES students(student_id),
    visit_date   TEXT NOT NULL,                    -- YYYY-MM-DD, laptop local date unless the operator corrected it
    place        TEXT NOT NULL,
    created_at   TEXT NOT NULL,
    UNIQUE (student_id, visit_date, place)         -- checking in again the same day and place reuses the visit
);

CREATE TABLE IF NOT EXISTS student_concepts (
    student_id   TEXT NOT NULL REFERENCES students(student_id),
    module_id    TEXT NOT NULL,                    -- a lesson id from config/modules.json
    assigned_at  TEXT NOT NULL,
    PRIMARY KEY (student_id, module_id)
);

CREATE TABLE IF NOT EXISTS sessions (
    session_id         INTEGER PRIMARY KEY AUTOINCREMENT,   -- one concept in one visit; retries reuse it
    visit_id           INTEGER NOT NULL REFERENCES visits(visit_id),
    student_id         TEXT NOT NULL REFERENCES students(student_id),
    module_id          TEXT NOT NULL,
    created_at         TEXT NOT NULL,
    launch_status      TEXT NOT NULL DEFAULT 'not_attempted',   -- not_attempted | starting | launched | failed
    last_launch_at     TEXT,
    study_status       TEXT NOT NULL DEFAULT 'pending',         -- pending | completed | incomplete   (operator-confirmed)
    completed_at       TEXT,
    completion_source  TEXT,
    completion_note    TEXT,
    UNIQUE (visit_id, module_id)
);

CREATE TABLE IF NOT EXISTS launch_attempts (
    attempt_id     INTEGER PRIMARY KEY AUTOINCREMENT,
    session_id     INTEGER REFERENCES sessions(session_id),   -- NULL for a bare moduleId launch (no student)
    module_id      TEXT NOT NULL,
    requested_at   TEXT NOT NULL,
    finished_at    TEXT,
    outcome        TEXT NOT NULL,                  -- launched | failed | pending (Unity Editor still opening the scene)
    error_code     TEXT,
    message        TEXT,
    serial         TEXT,
    device_model   TEXT,
    component      TEXT,
    adb_output     TEXT,
    duration_ms    INTEGER
);

CREATE INDEX IF NOT EXISTS ix_visits_student ON visits(student_id);
CREATE INDEX IF NOT EXISTS ix_sessions_visit ON sessions(visit_id);
CREATE INDEX IF NOT EXISTS ix_attempts_session ON launch_attempts(session_id);
"""

SCHEMA_VERSION = "2"
# Added to sessions after schema 2 shipped (ALTER TABLE on start-up; existing rows get NULL). The latest Game view
# recording of the session, as reported by Unity's recording.json.
_RECORDING_COLUMNS = (
    ("recording_path", "TEXT"),       # absolute .mp4 path under StudentData/students/<id>/recordings/
    ("recording_status", "TEXT"),     # requested | recording | saved | failed | off
    ("recording_bytes", "INTEGER"),
    ("recording_message", "TEXT"),
)
RECORDING_STATUSES = ("requested", "recording", "saved", "failed", "off")
STUDENT_ID_RE = re.compile(r"^student_([0-9]{2,6})$")


def student_id(number: int) -> str:
    """student_01 … student_99, then student_100 …: the same id names the student's folder in StudentData/students."""
    return f"student_{number:02d}"
DATE_RE = re.compile(r"^\d{4}-\d{2}-\d{2}$")
LAUNCH_STATUSES = ("not_attempted", "starting", "launched", "failed")
STUDY_STATUSES = ("pending", "completed", "incomplete")
MAX_STUDENT_NUMBER = 999_999


class ValidationError(Exception):
    def __init__(self, errors: dict):
        super().__init__("; ".join(f"{k}: {v}" for k, v in errors.items()))
        self.errors = errors


class NotFound(Exception):
    pass


def now_local() -> str:
    return dt.datetime.now().astimezone().isoformat(timespec="seconds")


def today_local() -> str:
    return dt.date.today().isoformat()


def parse_date(value) -> str | None:
    if not isinstance(value, str) or not DATE_RE.match(value):
        return None
    try:
        return dt.date.fromisoformat(value).isoformat()
    except ValueError:
        return None


def clean_place(value) -> str | None:
    if not isinstance(value, str):
        return None
    place = " ".join(value.split())
    return place if 1 <= len(place) <= 60 else None


class Database:
    def __init__(self, path: Path):
        self.path = Path(path)
        self.path.parent.mkdir(parents=True, exist_ok=True)
        with closing(self.connect()) as c:
            old = c.execute("SELECT name FROM sqlite_master WHERE type='table' AND name='meta'").fetchone() and \
                c.execute("SELECT value FROM meta WHERE key='schema_version'").fetchone()
            if old and old[0] != SCHEMA_VERSION:
                raise RuntimeError(f"{self.path} uses schema {old[0]}; this Motion Lab needs schema {SCHEMA_VERSION}. "
                                   "Move the old file aside (it is kept, not changed) and start again.")
            c.executescript(SCHEMA)
            c.execute("INSERT OR IGNORE INTO meta(key, value) VALUES ('schema_version', ?)", (SCHEMA_VERSION,))
            # Additive columns for databases created before they existed (existing rows keep their values).
            cols = {r[1] for r in c.execute("PRAGMA table_info(launch_attempts)")}
            if "request_id" not in cols:
                c.execute("ALTER TABLE launch_attempts ADD COLUMN request_id TEXT")   # the Unity gateway request this attempt waits on
            cols = {r[1] for r in c.execute("PRAGMA table_info(sessions)")}
            for name, decl in _RECORDING_COLUMNS:
                if name not in cols:
                    c.execute(f"ALTER TABLE sessions ADD COLUMN {name} {decl}")

    def connect(self) -> sqlite3.Connection:
        c = sqlite3.connect(self.path, timeout=15, isolation_level=None)   # explicit BEGIN IMMEDIATE below
        c.row_factory = sqlite3.Row
        c.execute("PRAGMA foreign_keys = ON")
        c.execute("PRAGMA journal_mode = WAL")
        return c

    # ------------------------------------------------------------------ students
    def list_students(self) -> list[dict]:
        with closing(self.connect()) as c:
            rows = c.execute("""
                SELECT s.student_id, s.number, s.created_at,
                       (SELECT COUNT(*) FROM visits v WHERE v.student_id = s.student_id) AS visits,
                       (SELECT MAX(visit_date) FROM visits v WHERE v.student_id = s.student_id) AS last_visit_date,
                       (SELECT COUNT(*) FROM student_concepts k WHERE k.student_id = s.student_id) AS concepts
                FROM students s ORDER BY s.number""").fetchall()
        return [dict(r) for r in rows]

    def get_student(self, student_id: str) -> dict:
        with closing(self.connect()) as c:
            row = c.execute("SELECT * FROM students WHERE student_id = ?", (student_id,)).fetchone()
            if not row:
                raise NotFound(f"{student_id} is not a saved student")
            s = dict(row)
            s["concepts"] = [r[0] for r in c.execute(
                "SELECT module_id FROM student_concepts WHERE student_id = ?", (student_id,)).fetchall()]
            s["visits"] = [dict(r) for r in c.execute(
                "SELECT * FROM visits WHERE student_id = ? ORDER BY visit_date DESC, visit_id DESC", (student_id,)).fetchall()]
        s["sessions"] = self.list_sessions(student_id=student_id)
        return s

    def set_concepts(self, student_id: str, module_ids: list, known_modules: set) -> dict:
        """Replaces the concepts fixed for one student."""
        if not isinstance(module_ids, list) or not all(isinstance(m, str) for m in module_ids):
            raise ValidationError({"moduleIds": "send a list of lesson ids"})
        unknown = [m for m in module_ids if m not in known_modules]
        if unknown:
            raise ValidationError({"moduleIds": f"unknown lessons: {', '.join(unknown)}"})
        c = self.connect()
        try:
            c.execute("BEGIN IMMEDIATE")
            if not c.execute("SELECT 1 FROM students WHERE student_id = ?", (student_id,)).fetchone():
                raise NotFound(f"{student_id} is not a saved student")
            keep = set(module_ids)
            for (m,) in c.execute("SELECT module_id FROM student_concepts WHERE student_id = ?", (student_id,)).fetchall():
                if m not in keep:
                    c.execute("DELETE FROM student_concepts WHERE student_id = ? AND module_id = ?", (student_id, m))
            stamp = now_local()
            for m in keep:
                c.execute("INSERT OR IGNORE INTO student_concepts(student_id, module_id, assigned_at) VALUES (?, ?, ?)",
                          (student_id, m, stamp))
            c.execute("COMMIT")
        except Exception:
            if c.in_transaction:
                c.execute("ROLLBACK")
            raise
        finally:
            c.close()
        return self.get_student(student_id)

    # ------------------------------------------------------------------ check-in
    def check_in(self, *, student_number, visit_date, place) -> tuple[dict, bool, bool]:
        """Creates the student if the number is new and the visit if there is none for that day and place.
        Returns (visit, student_was_new, visit_was_new). Submitting twice returns the same visit."""
        errors = {}
        if isinstance(student_number, bool) or not isinstance(student_number, int) or not (1 <= student_number <= MAX_STUDENT_NUMBER):
            errors["studentNumber"] = f"enter the student number (1 to {MAX_STUDENT_NUMBER})"
        date = parse_date(visit_date)
        if not date:
            errors["visitDate"] = "enter a real date as YYYY-MM-DD"
        place = clean_place(place)
        if not place:
            errors["place"] = "enter the place (up to 60 characters)"
        if errors:
            raise ValidationError(errors)
        sid = student_id(student_number)
        c = self.connect()
        try:
            c.execute("BEGIN IMMEDIATE")
            stamp = now_local()
            student_new = c.execute("INSERT OR IGNORE INTO students(student_id, number, created_at) VALUES (?, ?, ?)",
                                    (sid, student_number, stamp)).rowcount == 1
            visit_new = c.execute("INSERT OR IGNORE INTO visits(student_id, visit_date, place, created_at) VALUES (?, ?, ?, ?)",
                                  (sid, date, place, stamp)).rowcount == 1
            visit_id = c.execute("SELECT visit_id FROM visits WHERE student_id = ? AND visit_date = ? AND place = ?",
                                 (sid, date, place)).fetchone()[0]
            c.execute("COMMIT")
        except Exception:
            if c.in_transaction:
                c.execute("ROLLBACK")
            raise
        finally:
            c.close()
        return self.get_visit(visit_id), student_new, visit_new

    def get_visit(self, visit_id: int) -> dict:
        with closing(self.connect()) as c:
            row = c.execute("SELECT * FROM visits WHERE visit_id = ?", (visit_id,)).fetchone()
        if not row:
            raise NotFound(f"visit {visit_id} not found")
        return dict(row)

    # ------------------------------------------------------------------ sessions (one concept in one visit)
    def ensure_session(self, visit_id: int, module_id: str) -> dict:
        visit = self.get_visit(visit_id)
        with closing(self.connect()) as c:
            c.execute("INSERT OR IGNORE INTO sessions(visit_id, student_id, module_id, created_at) VALUES (?, ?, ?, ?)",
                      (visit_id, visit["student_id"], module_id, now_local()))
            sid = c.execute("SELECT session_id FROM sessions WHERE visit_id = ? AND module_id = ?",
                            (visit_id, module_id)).fetchone()[0]
        return self.get_session(sid)

    def is_assigned(self, student_id: str, module_id: str) -> bool:
        with closing(self.connect()) as c:
            return c.execute("SELECT 1 FROM student_concepts WHERE student_id = ? AND module_id = ?",
                             (student_id, module_id)).fetchone() is not None

    def get_session(self, session_id: int) -> dict:
        with closing(self.connect()) as c:
            row = c.execute(_SESSION_SELECT + " WHERE x.session_id = ? GROUP BY x.session_id", (session_id,)).fetchone()
            if not row:
                raise NotFound(f"session {session_id} not found")
            s = dict(row)
            s["attempts"] = [dict(r) for r in c.execute(
                "SELECT * FROM launch_attempts WHERE session_id = ? ORDER BY attempt_id", (session_id,)).fetchall()]
        return s

    def list_sessions(self, *, student_id=None, visit_date=None, module_id=None, status=None, place=None, limit=500) -> list[dict]:
        where, args = [], []
        if student_id:
            where.append("x.student_id = ?"); args.append(student_id)
        if visit_date:
            where.append("v.visit_date = ?"); args.append(visit_date)
        if module_id:
            where.append("x.module_id = ?"); args.append(module_id)
        if place:
            where.append("v.place = ?"); args.append(place)
        if status in LAUNCH_STATUSES:
            where.append("x.launch_status = ?"); args.append(status)
        elif status in STUDY_STATUSES:
            where.append("x.study_status = ?"); args.append(status)
        sql = _SESSION_SELECT + (" WHERE " + " AND ".join(where) if where else "") + \
            " GROUP BY x.session_id ORDER BY x.session_id DESC LIMIT ?"
        with closing(self.connect()) as c:
            return [dict(r) for r in c.execute(sql, (*args, int(limit))).fetchall()]

    def set_completion(self, session_id: int, status: str, note: str = "") -> dict:
        if status not in ("completed", "incomplete", "pending"):
            raise ValidationError({"status": "use completed, incomplete or pending"})
        note = (note or "").strip()[:500]
        with closing(self.connect()) as c:
            cur = c.execute("""UPDATE sessions SET study_status = ?, completed_at = ?, completion_source = ?, completion_note = ?
                               WHERE session_id = ?""",
                            (status, None if status == "pending" else now_local(),
                             None if status == "pending" else "operator", note or None, session_id))
            if cur.rowcount == 0:
                raise NotFound(f"session {session_id} not found")
        return self.get_session(session_id)

    # ------------------------------------------------------------------ launch audit
    def record_attempt(self, *, session_id, module_id, requested_at, outcome, error_code=None, message=None,
                       serial=None, device_model=None, component=None, adb_output=None, duration_ms=None, request_id=None) -> int:
        finished = None if outcome == "pending" else now_local()
        c = self.connect()
        try:
            c.execute("BEGIN IMMEDIATE")
            cur = c.execute("""
                INSERT INTO launch_attempts(session_id, module_id, requested_at, finished_at, outcome, error_code, message,
                                            serial, device_model, component, adb_output, duration_ms, request_id)
                VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)""",
                (session_id, module_id, requested_at, finished, outcome, error_code, message, serial, device_model,
                 component, (adb_output or "")[:4000] or None, duration_ms, request_id))
            if session_id is not None:
                _set_session_launch(c, session_id, outcome, finished or now_local())
            c.execute("COMMIT")
            return cur.lastrowid
        except Exception:
            if c.in_transaction:
                c.execute("ROLLBACK")
            raise
        finally:
            c.close()

    def attempt_for_request(self, request_id: str) -> dict | None:
        """The launch attempt that wrote this Unity gateway request id, or None."""
        if not request_id:
            return None
        with closing(self.connect()) as c:
            row = c.execute("SELECT * FROM launch_attempts WHERE request_id = ? ORDER BY attempt_id DESC LIMIT 1",
                            (request_id,)).fetchone()
        return dict(row) if row else None

    def set_recording(self, session_id: int, path: str | None, status: str, size: int | None = None, message: str | None = None) -> bool:
        """Stores the session's latest recording. Returns True when something changed."""
        if status not in RECORDING_STATUSES:
            raise ValueError(f"bad recording status '{status}'")
        size = int(size) if isinstance(size, (int, float)) and not isinstance(size, bool) and size >= 0 else None
        message = (message or "")[:500] or None
        with closing(self.connect()) as c:
            cur = c.execute("""UPDATE sessions SET recording_path = ?, recording_status = ?, recording_bytes = ?, recording_message = ?
                               WHERE session_id = ? AND NOT (recording_path IS ? AND recording_status IS ? AND
                                                             recording_bytes IS ? AND recording_message IS ?)""",
                            (path, status, size, message, session_id, path, status, size, message))
            return cur.rowcount == 1

    def sessions_with_recording(self, statuses: tuple) -> list[int]:
        """Ids of sessions whose latest recording is in one of these states."""
        marks = ",".join("?" * len(statuses))
        with closing(self.connect()) as c:
            return [r[0] for r in c.execute(f"SELECT session_id FROM sessions WHERE recording_status IN ({marks})",
                                            tuple(statuses)).fetchall()]

    def pending_attempts(self) -> list[dict]:
        with closing(self.connect()) as c:
            return [dict(r) for r in c.execute("SELECT * FROM launch_attempts WHERE outcome = 'pending' ORDER BY attempt_id").fetchall()]

    def finish_attempt(self, attempt_id: int, outcome: str, message: str, error_code: str | None = None) -> None:
        """Settles a pending attempt (launched or failed) and its session's launch status."""
        c = self.connect()
        try:
            c.execute("BEGIN IMMEDIATE")
            row = c.execute("SELECT session_id, requested_at FROM launch_attempts WHERE attempt_id = ? AND outcome = 'pending'",
                            (attempt_id,)).fetchone()
            if row is None:
                c.execute("COMMIT")
                return
            finished = now_local()
            ms = int((dt.datetime.fromisoformat(finished) - dt.datetime.fromisoformat(row["requested_at"])).total_seconds() * 1000)
            c.execute("UPDATE launch_attempts SET outcome = ?, error_code = ?, message = ?, finished_at = ?, duration_ms = ? WHERE attempt_id = ?",
                      (outcome, error_code, message, finished, ms, attempt_id))
            if row["session_id"] is not None:
                _set_session_launch(c, row["session_id"], outcome, finished)
            c.execute("COMMIT")
        except Exception:
            if c.in_transaction:
                c.execute("ROLLBACK")
            raise
        finally:
            c.close()


def _set_session_launch(c, session_id, outcome, at):
    # A failed or pending retry never downgrades a session that has already launched once.
    c.execute("""UPDATE sessions SET last_launch_at = ?,
                 launch_status = CASE WHEN ? = 'launched' THEN 'launched'
                                      WHEN launch_status = 'launched' THEN 'launched'
                                      WHEN ? = 'pending' THEN 'starting' ELSE 'failed' END
                 WHERE session_id = ?""", (at, outcome, outcome, session_id))


_SESSION_SELECT = """
    SELECT x.session_id, x.visit_id, x.student_id, v.visit_date AS session_date, v.place, x.module_id, x.created_at,
           x.launch_status, x.last_launch_at, x.study_status, x.completed_at, x.completion_source, x.completion_note,
           x.recording_path, x.recording_status, x.recording_bytes, x.recording_message,
           COUNT(a.attempt_id) AS launch_attempts,
           (SELECT message FROM launch_attempts f WHERE f.session_id = x.session_id AND f.outcome = 'failed'
             ORDER BY f.attempt_id DESC LIMIT 1) AS last_error,
           (SELECT error_code FROM launch_attempts f WHERE f.session_id = x.session_id AND f.outcome = 'failed'
             ORDER BY f.attempt_id DESC LIMIT 1) AS last_error_code
    FROM sessions x JOIN visits v ON v.visit_id = x.visit_id LEFT JOIN launch_attempts a ON a.session_id = x.session_id
"""
