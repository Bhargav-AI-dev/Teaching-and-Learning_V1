"""Command line.

    python -m tutor_agent plan s01            plan one student's next session in every module (report-only
                                              modules such as Rest and Motion get a teacher report instead)
    python -m tutor_agent plan --all          plan every student in the roster
    python -m tutor_agent watch               re-plan a student whenever a game finishes one of their sessions
    python -m tutor_agent show s01            print a student's current plans and mastery
    python -m tutor_agent summary s01         write and print a student's cross-module summary (summary.json)
    python -m tutor_agent summary --all       the same for every student, plus class_summary.json
    python -m tutor_agent export              write the research CSVs (no names) to StudentData/research_export
    python -m tutor_agent export --pseudonymise --out D:/study   ... with P001-style ids (key kept outside --out)
    python -m tutor_agent modules             list the modules
    python -m tutor_agent demo                write made-up sessions for two students (for trying the agent)

Options: --data <StudentData folder> (default: ../StudentData next to this Agent folder, or STUDENT_DATA_DIR),
         -m/--module <key> (repeatable; default: every module), --no-llm (rule-based planner only),
         --dry-run (print, do not write).
"""

from __future__ import annotations

import argparse
import json
import logging
import os
import sys
import time
from pathlib import Path

from dotenv import load_dotenv

from . import modules
from .core.graph import now_utc, plan_student
from .core.report import report_student
from .core.research import export as research_export
from .core.store import SAFE_ID, Store
from .core.summary import class_summary, summarise_student, write_class_summary, write_summary

AGENT_DIR = Path(__file__).resolve().parent.parent
STALE_SECONDS = 3600   # an in_progress session untouched this long was left by a crashed game


def _root(args) -> Path:
    return Path(args.data or os.getenv("STUDENT_DATA_DIR") or (AGENT_DIR.parent / "StudentData"))


def _modules(args) -> list:
    try:
        return [modules.get(m) for m in args.module] if args.module else list(modules.MODULES.values())
    except KeyError as e:
        sys.exit(str(e.args[0]))


def _stores(args) -> list[Store]:
    root = _root(args)
    return [Store(root, m) for m in _modules(args)]


def _decide_fn(args, stores: list[Store]):
    if args.no_llm or all(s.module.report_only for s in stores):   # a report needs no LLM
        return None
    from .core.llm import LlmNotConfigured, make_decide_fn
    try:
        return make_decide_fn()
    except LlmNotConfigured as e:
        sys.exit(f"{e}")


def _report(store: Store, state) -> None:
    plan = state["plan"]
    print(f"\n== {plan.studentId} / {store.module.key}: plan {plan.planId} ({state.get('source')}, "
          f"{state.get('tries', 0)} LLM tries) -> {state.get('written')}")
    bands = state["metrics"]["bands"]
    print("   mastery: " + ", ".join(f"{c} {state['metrics']['mastery'][c]} ({bands[c]})" for c in bands))
    for line in store.module.describe_plan(plan):
        print(f"   {line}")
    print(f"   start level {plan.startLevel + 1}, questions {plan.questionIds}")
    print(f"   why: {plan.rationale}")
    print(f"   teacher: {plan.teacherNote}")


def _report_only(store: Store, state) -> None:
    report = state["profile"]["report"]
    print(f"\n== {state['student_id']} / {store.module.key}: report only -> {state['written']}")
    bands = state["metrics"]["bands"]
    print("   mastery: " + ", ".join(f"{c} {state['metrics']['mastery'][c]} ({bands[c]})" for c in bands))
    for line in report.get("levels", []):
        print(f"   {line}")
    for m in report.get("misconceptions", []):
        print(f"   mistake x{m['count']}: {m['meaning']}")
    print(f"   teacher: {report.get('teacherNote', '')}")


def _run(store: Store, sid: str, fn, dry_run: bool) -> None:
    """Plans the student's next session, or only reports for a module whose game reads no plan."""
    if store.module.report_only:
        _report_only(store, report_student(store, sid, dry_run))
    else:
        _report(store, plan_student(store, sid, fn, dry_run))


def _check_id(student_id: str) -> None:
    if not SAFE_ID.match(student_id or ""):
        sys.exit(f"bad student id {student_id!r} (letters, digits, - and _ only)")


def cmd_plan(args) -> None:
    stores = _stores(args)
    fn = _decide_fn(args, stores)
    ids = [s.id for s in stores[0].roster()] if args.all else [args.student]
    if not ids or ids == [None]:
        sys.exit("Give a student id or --all (and make sure roster.json lists students).")
    if not args.all:
        _check_id(args.student)
    failed = []
    for sid in ids:
        for store in stores:
            try:
                _run(store, sid, fn, args.dry_run)
            except Exception as e:  # one student's broken files must not stop the rest of the class
                logging.exception("planning %s / %s failed: %s", sid, store.module.key, e)
                failed.append(f"{sid}/{store.module.key}")
    if not args.dry_run:
        _refresh_summaries(stores[0], ids, whole_class=args.all)
    if failed:
        sys.exit(f"planning failed for {', '.join(failed)}")


def _summaries(store: Store, ids: list[str]) -> list[dict]:
    """Cross-module summaries, always over every module whatever -m selected."""
    names = {s.id: s.name for s in store.roster()}
    return [summarise_student(store.root, list(modules.MODULES.values()), sid, names.get(sid, ""), now_utc()) for sid in ids]


def _refresh_summaries(store: Store, ids: list[str], whole_class: bool) -> None:
    """Rewrites the students' summary.json, and class_summary.json (from the whole roster) when asked."""
    try:
        for summary in _summaries(store, ids):
            write_summary(store.root, summary)
        if whole_class:
            write_class_summary(store.root, class_summary(_summaries(store, [s.id for s in store.roster()]), now_utc()))
    except Exception as e:  # a summary must never stop planning
        logging.exception("writing the cross-module summary failed: %s", e)


def _pending(store: Store, sid: str) -> list[str]:
    """Finished sessions not planned from yet. A session still in_progress whose file has not changed for
    STALE_SECONDS counts as finished: the game was killed before it could mark it incomplete."""
    done = set(store.profile(sid).get("processedSessions", []))
    keys = []
    for x in store.sessions(sid):
        if x.status == "in_progress":
            age = store.session_age_seconds(sid, x.sessionId)
            if age is None or age < STALE_SECONDS:
                continue
        keys.append(f"{x.sessionId}:{x.status}")
    return sorted(k for k in keys if k not in done)


def cmd_watch(args) -> None:
    """Polls the session folders; when a session is finished (ended/incomplete) and not planned from yet, re-plans."""
    stores = _stores(args)
    fn = _decide_fn(args, stores)
    failed: dict[tuple, list[str]] = {}   # (student, module) -> the pending sessions that failed; retried when they change
    print(f"watching {stores[0].root / 'students'} for {', '.join(s.module.key for s in stores)} "
          f"every {args.interval}s (Ctrl+C to stop)")
    while True:
        changed = []
        for s in stores[0].roster():
            for store in stores:
                key = (s.id, store.module.key)
                pending: list[str] = []
                try:
                    pending = _pending(store, s.id)
                    if not pending or failed.get(key) == pending:
                        continue
                    _run(store, s.id, fn, args.dry_run)
                    failed.pop(key, None)
                    if s.id not in changed:
                        changed.append(s.id)
                except Exception as e:  # keep watching the other students
                    logging.exception("planning %s / %s failed: %s", s.id, store.module.key, e)
                    failed[key] = pending
        if changed and not args.dry_run:
            _refresh_summaries(stores[0], changed, whole_class=True)
        time.sleep(args.interval)


def cmd_show(args) -> None:
    _check_id(args.student)
    for store in _stores(args):
        profile = store.profile(args.student)
        print(f"== {store.module.key}")
        if store.module.report_only:
            print(json.dumps({"mastery": profile.get("mastery"), "bands": profile.get("bands"),
                              "report": profile.get("report")}, indent=2) if profile.get("report") else "no report yet")
            continue
        plan = store.plan(args.student)
        print(json.dumps({"mastery": profile.get("mastery"), "bands": profile.get("bands"),
                          "lastPlans": profile.get("plans", [])[-3:]}, indent=2))
        print(plan.to_json() if plan else "no plan yet")


def cmd_summary(args) -> None:
    store = Store(_root(args), next(iter(modules.MODULES.values())))
    ids = [s.id for s in store.roster()] if args.all else [args.student]
    if not ids or ids == [None]:
        sys.exit("Give a student id or --all (and make sure roster.json lists students).")
    if not args.all:
        _check_id(args.student)
    summaries = _summaries(store, ids)
    for s in summaries:
        where = "(dry run)" if args.dry_run else write_summary(store.root, s)
        o = s["overall"]
        print(f"\n== {s['studentId']} ({s['name']}): {o['modulesPlayed']} modules played, overall {o['mastery']} "
              f"({o['band']}) -> {where}")
        for key, e in s["modules"].items():
            if e["played"]:
                weak = f", needs work: {', '.join(e['needsWork'])}" if e["needsWork"] else ""
                print(f"   {key}: {e['mastery']} ({e['band']}), {e['sessions']} session(s){weak}")
        for t in o["crossModuleWeaknesses"]:
            sk = s["skills"][t]
            print(f"   weak across modules: {sk['title']} ({', '.join(sk['weakIn'])})")
        print(f"   teacher: {s['teacherNote']}")
    if args.all and not args.dry_run:
        print("wrote", write_class_summary(store.root, class_summary(summaries, now_utc())))


def cmd_export(args) -> None:
    """Every module's sessions (whatever -m selected) as research CSVs, without student names."""
    root = _root(args)
    out = Path(args.out) if args.out else root / "research_export"
    for path in research_export(root, list(modules.MODULES.values()), out, args.pseudonymise):
        print("wrote", path)


def cmd_modules(args) -> None:
    for m in modules.MODULES.values():
        kind = "; report only" if m.report_only else ""
        print(f"{m.key}: {m.title} ({m.levels} levels; concepts {', '.join(m.concepts)}{kind})")


def cmd_demo(args) -> None:
    for store in _stores(args):
        for path in write_demo(store):
            print("wrote", path)


def write_demo(store: Store) -> list[Path]:
    """Writes the module's made-up students: a session each, and their roster entries."""
    demo = store.module.demo()
    if not demo:
        return []
    paths = []
    roster_path = store.root / "roster.json"
    roster = json.loads(roster_path.read_text(encoding="utf-8-sig")) if roster_path.exists() else {"students": []}
    for sid, d in demo.items():
        if not any(s.get("id") == sid for s in roster["students"]):
            roster["students"].append({"id": sid, "name": d["name"], "grade": 9})
        log = {"schema": 1, "module": store.module.key, "sessionId": "20260101T090000Z", "studentId": sid,
               "studentName": d["name"], "planId": f"{sid}-default", "startedUtc": "2026-01-01T09:00:00Z",
               "endedUtc": "2026-01-01T09:20:00Z", "seconds": 1200, "startLevel": 0, **d["session"]}
        folder = store.sessions_dir(sid)
        folder.mkdir(parents=True, exist_ok=True)
        path = folder / f"{log['sessionId']}.json"
        path.write_text(json.dumps(log, indent=2), encoding="utf-8")
        paths.append(path)
    roster_path.parent.mkdir(parents=True, exist_ok=True)
    roster_path.write_text(json.dumps(roster, indent=2), encoding="utf-8")
    paths.append(roster_path)
    return paths


def main(argv=None) -> None:
    load_dotenv(AGENT_DIR / ".env")
    p = argparse.ArgumentParser(prog="tutor_agent", description="Personalisation agent for the VR physics modules.")
    p.add_argument("--data", help="StudentData folder")
    p.add_argument("-m", "--module", action="append", help="module key (repeatable); default: every module")
    p.add_argument("--no-llm", action="store_true", help="use the rule-based planner only")
    p.add_argument("--dry-run", action="store_true", help="do not write plan.json / profile.json")
    p.add_argument("-v", "--verbose", action="store_true")
    sub = p.add_subparsers(dest="cmd", required=True)
    sp = sub.add_parser("plan"); sp.add_argument("student", nargs="?"); sp.add_argument("--all", action="store_true"); sp.set_defaults(fn=cmd_plan)
    sw = sub.add_parser("watch"); sw.add_argument("--interval", type=float, default=5.0); sw.set_defaults(fn=cmd_watch)
    ss = sub.add_parser("show"); ss.add_argument("student"); ss.set_defaults(fn=cmd_show)
    sm = sub.add_parser("summary"); sm.add_argument("student", nargs="?"); sm.add_argument("--all", action="store_true"); sm.set_defaults(fn=cmd_summary)
    se = sub.add_parser("export"); se.add_argument("--out"); se.add_argument("--pseudonymise", action="store_true"); se.set_defaults(fn=cmd_export)
    sub.add_parser("modules").set_defaults(fn=cmd_modules)
    sub.add_parser("demo").set_defaults(fn=cmd_demo)
    args = p.parse_args(argv)
    logging.basicConfig(level=logging.INFO if args.verbose else logging.WARNING, format="%(levelname)s %(message)s")
    args.fn(args)