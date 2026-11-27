"""Deterministic summary of a student's history in one module (no LLM): how each level went, why runs failed,
how the final checks went per concept, and a 0-1 mastery estimate per concept that weights recent sessions more."""

from __future__ import annotations

from collections import Counter

from .models import SessionLog

RECENT_SESSIONS = 3


def band(mastery: float | None) -> str:
    if mastery is None:
        return "new"
    if mastery < 0.4:
        return "struggling"
    if mastery < 0.75:
        return "developing"
    return "strong"


def _level_score(session: SessionLog, level: int) -> float | None:
    """1 for success on the first run of the level, 1/n when it took n runs, 0 when never passed. None if not played."""
    runs = [a for a in session.attempts if a.level == level]
    if not runs:
        return None
    for n, a in enumerate(runs, 1):
        if a.success:
            return 1.0 / n
    return 0.0


def _weighted(values: list[float | None]) -> float | None:
    """Recency-weighted mean (newest counts most), ignoring missing values."""
    pairs = [(v, w) for w, v in enumerate(values, 1) if v is not None]
    if not pairs:
        return None
    return sum(v * w for v, w in pairs) / sum(w for _, w in pairs)


def _mean(values: list[float | None]) -> float | None:
    known = [v for v in values if v is not None]
    return sum(known) / len(known) if known else None


def analyse(sessions: list[SessionLog], module) -> dict:
    recent = [s for s in sessions if s.attempts or s.quizzes][-RECENT_SESSIONS:]
    out: dict = {"module": module.key, "sessions": len(sessions), "sessionsUsed": [s.sessionId for s in recent],
                 "levels": {}, "quiz": {}, "mastery": {}, "bands": {}}

    for level in range(module.levels):
        runs = [a for s in recent for a in s.attempts if a.level == level]
        fails = Counter(a.reason or "unknown" for a in runs if not a.success)
        out["levels"][level] = {
            "runs": len(runs),
            "successes": sum(a.success for a in runs),
            "scorePerSession": [_level_score(s, level) for s in recent],
            "failReasons": dict(fails.most_common()),
            "avgEditSeconds": round(sum(a.editSeconds for a in runs) / len(runs), 1) if runs else None,
            "avgEdits": round(sum(a.edits for a in runs) / len(runs), 1) if runs else None,
            "replaysUsed": sum(a.replays for a in runs),
            "hintsShown": sum(a.hintShown for a in runs),
        }

    per_concept = {c: [] for c in module.concepts}   # one accuracy value per session per concept
    for s in recent:
        asked, right = Counter(), Counter()
        for q in s.quizzes:
            for concept, ok in zip(q.concepts, q.correct):
                asked[concept] += 1
                right[concept] += bool(ok)
        for c in module.concepts:
            per_concept[c].append(right[c] / asked[c] if asked[c] else None)
    for c in module.concepts:
        values = [v for v in per_concept[c] if v is not None]
        out["quiz"][c] = {"accuracyPerSession": per_concept[c], "asked": len(values)}

    last_quiz = next((q for s in reversed(recent) for q in reversed(s.quizzes)), None)
    out["lastQuiz"] = last_quiz.model_dump() if last_quiz else None
    out["lastQuestionIds"] = list(last_quiz.questionIds) if last_quiz else []

    extra = module.play_scores(recent, out)
    for c in module.concepts:
        quiz = _weighted(per_concept[c])
        levels = [lvl for lvl, concept in module.level_concepts.items() if concept == c]
        play = _mean([_weighted(out["levels"][lvl]["scorePerSession"]) for lvl in levels]) if levels else extra.get(c)
        if play is not None and quiz is not None:
            m = 0.6 * play + 0.4 * quiz
        else:
            m = play if play is not None else quiz
        out["mastery"][c] = None if m is None else round(m, 2)
        out["bands"][c] = band(m)
        if levels and play is None and out["bands"][c] == "strong":
            # Quiz answers alone do not show the student can play the level: no stretch, no hints taken away.
            out["bands"][c] = "developing"

    out["recentAttempts"] = [
        {"session": s.sessionId, "level": a.level + 1, "course": module.describe_attempt(a), "success": a.success,
         "reason": a.reason, "editSeconds": round(a.editSeconds), "edits": a.edits, "hintShown": a.hintShown}
        for s in recent for a in s.attempts
    ][-15:]
    out["quitEarly"] = sum(s.status == "incomplete" for s in recent)
    return out


def skip_errors(start_level: int, metrics: dict, module) -> list[str]:
    """A level may be skipped only when it was passed in 2+ recent sessions and its concept is strong."""
    e = []
    if not 0 <= start_level < module.levels:
        return [f"startLevel must be 0-{module.levels - 1}"]
    for level in range(start_level):
        passed = [x for x in metrics["levels"][level]["scorePerSession"] if x is not None and x > 0]
        concept = module.level_concepts.get(level)
        b = metrics["bands"].get(concept, "new")
        if len(passed) < 2 or b != "strong":
            e.append(f"startLevel {start_level} skips Level {level + 1}, which is not mastered (passed in "
                     f"{len(passed)} recent session(s), {concept} is {b}); use a lower startLevel")
    return e
