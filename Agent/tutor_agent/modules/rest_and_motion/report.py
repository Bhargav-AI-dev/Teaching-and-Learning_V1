"""The teacher report for Rest and Motion, built from analyse() (no LLM). The rule-based planner puts its note in the
plan's teacherNote; `report_student` (core/report.py) can still write it to profile.json on its own."""

from __future__ import annotations

from .models import LEVEL_CONCEPTS, LEVEL_TITLES, MISCONCEPTIONS


def _tries(score: float | None) -> str:
    if score is None:
        return "not reached"
    if score == 0:
        return "not passed"
    n = round(1 / score)
    return "first try" if n == 1 else f"{n} tries"


def level_lines(metrics: dict) -> list[str]:
    """Per level: how many answers it took in each recent session, oldest first."""
    lines = []
    for level, title in LEVEL_TITLES.items():
        scores = metrics["levels"][level]["scorePerSession"]
        played = [s for s in scores if s is not None]
        if not played:
            lines.append(f"Level {level + 1} ({title}): not played yet")
            continue
        lines.append(f"Level {level + 1} ({title}): " + ", ".join(_tries(s) for s in scores))
    return lines


def tier_lines(metrics: dict) -> list[str]:
    """Per level: the highest difficulty tier (1-3) passed in recent sessions, and the tier played last."""
    play = metrics.get("play", {})
    lines = []
    for level in LEVEL_TITLES:
        p = play.get(level)
        if not p:
            lines.append(f"Level {level + 1}: not played yet")
            continue
        reached = f"tier {p['tierReached']} of 3 passed" if p["tierReached"] else "no tier passed yet"
        lines.append(f"Level {level + 1}: {reached} (last played at tier {p['lastTier']})")
    return lines


def note(metrics: dict, name: str, misconceptions: dict) -> str:
    played = [lvl for lvl in LEVEL_TITLES if metrics["levels"][lvl]["runs"]]
    mistakes = [MISCONCEPTIONS.get(code, code.replace("_", " ")) for code in misconceptions]
    if not played:
        text = f"{name} has not played Rest and Motion yet."
    else:
        weak = [lvl for lvl in played if metrics["bands"][LEVEL_CONCEPTS[lvl]] in ("struggling", "developing")]
        if not weak and len(played) == len(LEVEL_TITLES):
            text = (f"{name} answers every level first time: they can tell rest from motion and see that it depends "
                    f"on the reference point.")
        elif not weak:
            text = f"{name} answers the levels reached so far first time, but has not finished the game yet."
        else:
            names = [f"Level {lvl + 1} ({LEVEL_TITLES[lvl]})" for lvl in weak]
            levels = names[0] if len(names) == 1 else ", ".join(names[:-1]) + " and " + names[-1]
            text = f"{name} needed more than one answer at {levels}."
            if mistakes:
                text += f" Most common mistake: {mistakes[0]}."
            text += " Worth a short talk about choosing the reference point before the next session."
    if metrics["quitEarly"]:
        text += f" Left {metrics['quitEarly']} of the last {len(metrics['sessionsUsed'])} session(s) before the end."
    return text


def report(metrics: dict, name: str, misconceptions: dict) -> dict:
    return {
        "sessions": metrics["sessions"],
        "sessionsUsed": metrics["sessionsUsed"],
        "levels": level_lines(metrics),
        "tiers": tier_lines(metrics),
        "misconceptions": [{"code": code, "count": n, "meaning": MISCONCEPTIONS.get(code, code.replace("_", " "))}
                           for code, n in misconceptions.items()],
        "teacherNote": note(metrics, name, misconceptions),
    }
