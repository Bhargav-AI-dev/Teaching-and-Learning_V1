"""The teacher report for Distance and Displacement, built from analyse() (no LLM): per level the tier reached and
the first-try score, the misconceptions, and a short note. The plan's teacherNote (heuristic.py) says the same per level."""

from __future__ import annotations

from .models import LEVEL_CONCEPTS, LEVEL_NAMES, LEVELS, MISCONCEPTIONS, TIER_NAMES


def level_lines(metrics: dict) -> list[str]:
    """Per level: the tier reached (the latest run's walk) and its questions right first try, or 'not played yet'."""
    lines = []
    play = metrics.get("play", {})
    for lvl in LEVELS:
        p = play.get(lvl)
        name = f"Level {lvl + 1} ({LEVEL_NAMES[lvl]})"
        if not p or not p["runs"]:
            lines.append(f"{name}: not played yet")
            continue
        tier = p.get("lastTier") or 1
        text = (f"{name}, tier {tier} ({TIER_NAMES[tier]} walk): {p['lastFirstTry']}/{p['lastQuestions']} "
                "questions right first try")
        if p["wrongWindows"]:
            text += f", {p['wrongWindows']} wrong window(s) punched"
        lines.append(text)
    return lines


def report(metrics: dict, name: str, misconceptions: dict) -> dict:
    played = [lvl for lvl in LEVELS if metrics["levels"][lvl]["runs"]]
    mistakes = [{"code": code, "count": n, "meaning": MISCONCEPTIONS.get(code, code.replace("_", " "))}
                for code, n in misconceptions.items()]
    if not played:
        note = f"{name} has not played Distance and Displacement yet."
    else:
        weak = [lvl for lvl in played if metrics["bands"][LEVEL_CONCEPTS[lvl]] in ("struggling", "developing")]
        if not weak and not mistakes and len(played) == len(LEVELS):
            note = f"{name} answered every question first time: they can tell distance (the whole path) from displacement (the straight line from START)."
        elif not weak and not mistakes:
            note = f"{name} answers the levels reached so far first time, but has not finished the lesson yet."
        else:
            names = [f"Level {lvl + 1} ({LEVEL_NAMES[lvl]})" for lvl in weak] or ["a few questions"]
            levels = names[0] if len(names) == 1 else ", ".join(names[:-1]) + " and " + names[-1]
            note = f"{name} needed more than one try at {levels}."
            if mistakes:
                note += f" Most common mistake: {mistakes[0]['meaning']}."
            note += " Worth walking a short path together: count every step for distance, then draw the straight line from START."
    if metrics["quitEarly"]:
        note += f" Left {metrics['quitEarly']} of the last {len(metrics['sessionsUsed'])} session(s) before the end."
    return {
        "sessions": metrics["sessions"],
        "sessionsUsed": metrics["sessionsUsed"],
        "levels": level_lines(metrics),
        "misconceptions": mistakes,
        "teacherNote": note,
    }
