"""The cross-module profile: one summary per student across every module, and one table for the class (no LLM).

    StudentData/students/<id>/summary.json    per module: sessions, mastery, weakest concepts, the latest teacher note;
                                              overall: skills shared across modules, cross-module weaknesses, focus
    StudentData/class_summary.json            every student's band per module, and the class's weakest skills

Mastery is recomputed from the sessions (core/metrics.py), so the summary is right even for a module the agent has
not planned yet. A skill (THEMES) groups concepts from different games, e.g. reading motion graphs in Distance Time
Graph and Speed-Time Graph; a skill weak in two or more modules is a cross-module weakness.
"""

from __future__ import annotations

import json
from pathlib import Path

from .metrics import analyse, band
from .store import SAFE_ID, Store, _write_text

THEMES = {
    "graphs": "reading motion graphs",
    "speed_calc": "speed = distance / time",
    "direction": "direction and the reference point",
    "changing_speed": "constant versus changing speed",
    "acceleration": "acceleration and the equations of motion",
}
WEAK = ("struggling", "developing")


def summary_path(root: Path, student_id: str) -> Path:
    if not SAFE_ID.match(student_id):
        raise ValueError(f"bad student id {student_id!r} (letters, digits, - and _ only)")
    return Path(root) / "students" / student_id / "summary.json"


def _mean(values) -> float | None:
    known = [v for v in values if v is not None]
    return round(sum(known) / len(known), 2) if known else None


def _teacher_note(module, profile: dict) -> str:
    if module.report_only:
        return (profile.get("report") or {}).get("teacherNote", "")
    plans = profile.get("plans") or []
    return plans[-1].get("teacherNote", "") if plans else ""


def module_entry(store: Store, student_id: str) -> dict:
    module = store.module
    sessions = store.sessions(student_id)
    played = [s for s in sessions if s.attempts or s.quizzes]
    metrics = analyse(sessions, module)
    mastery = metrics["mastery"]
    known = {c: m for c, m in mastery.items() if m is not None}
    overall = _mean(known.values())
    return {
        "title": module.title.split(" (")[0],
        "kind": "report" if module.report_only else "plan",
        "played": bool(played),
        "sessions": len(played),
        "finished": sum(s.status == "ended" for s in played),
        "minutes": round(sum(s.seconds for s in played) / 60, 1),
        "lastPlayedUtc": max((s.startedUtc for s in played), default=""),
        "mastery": overall,
        "band": band(overall) if played else "new",
        "concepts": {c: {"mastery": mastery[c], "band": metrics["bands"][c], "theme": module.concept_themes.get(c, "")}
                     for c in module.concepts},
        "needsWork": [c for c in sorted(known, key=known.get) if metrics["bands"][c] in WEAK],
        "teacherNote": _teacher_note(module, store.profile(student_id)),
    }


def themes(entries: dict) -> dict:
    """Per skill: the mean mastery of its concepts over every module played, and the modules where it is weak."""
    out = {}
    for theme, title in THEMES.items():
        values, modules, weak_in = [], [], []
        for key, e in entries.items():
            cs = [c for c in e["concepts"].values() if c["theme"] == theme and c["mastery"] is not None]
            if not cs:
                continue
            values += [c["mastery"] for c in cs]
            modules.append(key)
            if any(c["band"] in WEAK for c in cs):
                weak_in.append(key)
        m = _mean(values)
        out[theme] = {"title": title, "mastery": m, "band": band(m), "modules": modules, "weakIn": weak_in}
    return out


def focus(entries: dict, skills: dict, limit: int = 3) -> list[dict]:
    """The weakest concepts to work on next, one per module, cross-module weaknesses first."""
    cross = {t for t, s in skills.items() if len(s["weakIn"]) >= 2}
    picks = []
    for key, e in entries.items():
        if e["needsWork"]:
            c = e["needsWork"][0]
            info = e["concepts"][c]
            picks.append({"module": key, "concept": c, "mastery": info["mastery"], "band": info["band"],
                          "theme": info["theme"], "crossModule": info["theme"] in cross})
    picks.sort(key=lambda p: (not p["crossModule"], p["mastery"]))
    return picks[:limit]


def _note(name: str, entries: dict, skills: dict, picks: list[dict]) -> str:
    played = [k for k, e in entries.items() if e["played"]]
    if not played:
        return f"{name} has not played any module yet."
    parts = [f"{name} has played {len(played)} of {len(entries)} modules."]
    strong = [entries[k]["title"] for k in played if entries[k]["band"] == "strong"]
    if strong and len(strong) == len(played):
        parts.append("Strong in every module played.")
    elif strong:
        parts.append(f"Strong in {', '.join(strong)}." if len(strong) <= 3 else f"Strong in {len(strong)} modules.")
    cross = sorted((s for s in skills.values() if len(s["weakIn"]) >= 2), key=lambda s: s["mastery"] or 0)
    if cross:
        named = [f"{s['title']} ({len(s['weakIn'])} modules)" for s in cross[:2]]
        more = f", and {len(cross) - 2} more skill(s)" if len(cross) > 2 else ""
        parts.append(f"Weak across modules in {' and '.join(named)}{more}: worth working on directly.")
    if picks:
        parts.append("Next focus: " + "; ".join(f"{entries[p['module']]['title']}: {p['concept'].replace('_', ' ')}"
                                                for p in picks) + ".")
    return " ".join(parts)


def summarise_student(root: Path, modules: list, student_id: str, name: str = "", now: str = "") -> dict:
    entries = {m.key: module_entry(Store(root, m), student_id) for m in modules}
    played = {k: e for k, e in entries.items() if e["played"]}
    skills = themes(entries)
    picks = focus(entries, skills)
    overall = _mean(e["mastery"] for e in played.values())
    return {
        "schema": 1,
        "studentId": student_id,
        "name": name or student_id,
        "updatedUtc": now,
        "overall": {
            "modulesPlayed": len(played),
            "notStarted": [k for k, e in entries.items() if not e["played"]],
            "mastery": overall,
            "band": band(overall) if played else "new",
            "strong": [k for k, e in played.items() if e["band"] == "strong"],
            "needsWork": sorted((k for k, e in played.items() if e["band"] in WEAK), key=lambda k: played[k]["mastery"] or 0),
            "crossModuleWeaknesses": [t for t, s in skills.items() if len(s["weakIn"]) >= 2],
        },
        "skills": skills,
        "focus": picks,
        "teacherNote": _note(name or student_id, entries, skills, picks),
        "modules": entries,
    }


def class_summary(summaries: list[dict], now: str = "") -> dict:
    """Every student's band per module, and per skill how many students are weak in it, weakest first."""
    weak = {t: [s["studentId"] for s in summaries if s["skills"][t]["band"] in WEAK] for t in THEMES}
    return {
        "schema": 1,
        "updatedUtc": now,
        "students": [{"studentId": s["studentId"], "name": s["name"], "band": s["overall"]["band"],
                      "mastery": s["overall"]["mastery"], "modules": {k: e["band"] for k, e in s["modules"].items()},
                      "crossModuleWeaknesses": s["overall"]["crossModuleWeaknesses"]} for s in summaries],
        "skills": sorted(({"theme": t, "title": THEMES[t], "weakStudents": ids} for t, ids in weak.items()),
                         key=lambda x: -len(x["weakStudents"])),
    }


def write_summary(root: Path, summary: dict) -> Path:
    path = summary_path(root, summary["studentId"])
    _write_text(path, json.dumps(summary, indent=2))
    return path


def write_class_summary(root: Path, data: dict) -> Path:
    path = Path(root) / "class_summary.json"
    _write_text(path, json.dumps(data, indent=2))
    return path
