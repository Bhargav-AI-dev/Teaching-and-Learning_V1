"""Reading a lesson's real package and launch activity from a built APK (aapt) or from the installed app (adb)."""
import datetime as dt
import hashlib
import re
from pathlib import Path

from .adb import Runner, subprocess_runner

_PKG = re.compile(r"^package: name='([^']+)'", re.M)
_LAUNCHABLE = re.compile(r"^launchable-activity: name='([^']+)'", re.M)


def parse_badging(out: str) -> tuple[str | None, str | None]:
    pkg = _PKG.search(out)
    act = _LAUNCHABLE.search(out)
    return (pkg.group(1) if pkg else None, act.group(1) if act else None)


def parse_xmltree_main_activity(out: str) -> str | None:
    """The first <activity> (or activity-alias) whose intent-filter has action MAIN, from `aapt dump xmltree`."""
    current, depth_of = None, None
    for line in out.splitlines():
        depth = len(line) - len(line.lstrip())
        s = line.strip()
        if s.startswith("E: activity") or s.startswith("E: activity-alias"):
            current, depth_of = None, depth
            continue
        if depth_of is not None and depth <= depth_of and s.startswith("E: "):
            depth_of = None
        if depth_of is not None:
            m = re.search(r'A: android:(?:name|targetActivity)\(0x[0-9a-f]+\)="([^"]+)"', s)
            if m and current is None:
                current = m.group(1)
            if '"android.intent.action.MAIN"' in s and current:
                return current
    return None


def inspect_apk(apk: Path, aapt: str, runner: Runner = subprocess_runner) -> dict:
    apk = Path(apk).resolve()
    if not apk.is_file():
        raise FileNotFoundError(apk)
    r = runner([aapt, "dump", "badging", str(apk)], 60)
    package, activity = parse_badging(r.stdout)
    how = "aapt dump badging (launchable-activity)"
    if package and not activity:
        r2 = runner([aapt, "dump", "xmltree", str(apk), "AndroidManifest.xml"], 60)
        activity = parse_xmltree_main_activity(r2.stdout)
        how = "aapt dump xmltree (activity with action MAIN)"
    if not package or not activity:
        raise ValueError(f"could not read package/activity from {apk.name}: {(r.stderr or r.stdout).strip()[:300]}")
    if activity.startswith("."):
        activity = package + activity
    sha = hashlib.sha256(apk.read_bytes()).hexdigest()
    return {"package": package, "activity": activity, "verifiedFrom": {
        "source": "apk", "file": apk.name, "sha256": sha, "method": how,
        "inspectedAt": dt.datetime.now().astimezone().isoformat(timespec="seconds")}}
