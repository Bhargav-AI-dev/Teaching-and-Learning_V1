"""python -m motionlab <command>

  serve                                     start the website on http://127.0.0.1:<port>
  devices                                   list ADB devices and which one Motion Lab would use
  inspect-apk <file.apk> [--module ID] [--write]
                                            read package + launch activity from a built APK
  inspect-device --package PKG [--module ID] [--write]
                                            read the launch activity of an app installed on the headset
  export                                    write the CSV export to data/exports/
"""
import argparse
import datetime as dt
import sys
import webbrowser

from . import __version__
from .adb import Adb, AdbError, find_adb, find_unity_build_tool
from .config import DATA_DIR, HOST, MANIFEST_PATH, PACKAGE_RE, Manifest, Settings, Study
from .db import Database
from .inspect_apk import inspect_apk
from .service import Service
from .studentdata import StudentDataFolder
from .unity import UnityEditorLauncher, find_unity_editor


def build_service(settings: Settings) -> Service:
    DATA_DIR.mkdir(parents=True, exist_ok=True)
    (DATA_DIR / "exports").mkdir(exist_ok=True)
    adb = Adb(find_adb(settings.adb_path), timeout=settings.adb_timeout, launch_timeout=settings.launch_timeout)
    unity = UnityEditorLauncher(settings.unity_project, find_unity_editor(settings.unity_project, settings.unity_editor_path))
    return Service(manifest=Manifest.load(), settings=settings, study=Study.load(),
                   database=Database(DATA_DIR / "study.sqlite3"), adb=adb, data_dir=DATA_DIR, unity=unity,
                   student_data=StudentDataFolder(settings.student_data))


def cmd_serve(args, settings):
    from .server import MotionLabServer
    sys.stdout.reconfigure(line_buffering=True)
    svc = build_service(settings)
    srv = MotionLabServer(svc, args.port or settings.port)
    svc.start_monitor()
    url = f"http://{HOST}:{srv.port}/"
    print(f"Motion Lab {__version__}")
    print(f"  check-in   {url}")
    print(f"  operator   {url}operator")
    print(f"  data       {DATA_DIR}")
    print(f"  students   {svc.student_data.root / 'students'}  (student_01, student_02, …)")
    if svc.editor_mode:
        print(f"  launches   Unity Editor on this PC: {svc.unity.editor or 'Unity.exe NOT FOUND'}")
        print(f"  project    {svc.unity.project}")
    else:
        ready = sum(1 for m in svc.manifest.modules if m.configured)
        print(f"  launches   Quest over ADB ({ready}/{len(svc.manifest.modules)} lessons configured in {MANIFEST_PATH})")
        print(f"  adb        {svc.adb.path or 'NOT FOUND'}")
    print("Press Ctrl+C to stop.")
    if args.open:
        webbrowser.open(url)
    try:
        srv.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        srv.server_close()


def cmd_devices(args, settings):
    adb = Adb(find_adb(settings.adb_path), timeout=settings.adb_timeout)
    print(f"adb: {adb.path or 'NOT FOUND'}")
    try:
        devices = adb.devices()
        for d in devices:
            print(f"  {d.serial:24} {d.state:14} {d.model}")
        if not devices:
            print("  (no devices)")
        d = adb.select_device(settings.quest_serial, devices)
        print(f"Motion Lab would use: {d.serial} ({d.model})")
    except AdbError as e:
        print(f"Not ready [{e.code}]: {e.message}")
        return 1
    return 0


def _write(module_id, result, write):
    print(f"package : {result['package']}")
    print(f"activity: {result['activity']}")
    if not PACKAGE_RE.match(result["package"]):
        print("Refusing: the package name is not valid.")
        return 1
    if module_id and write:
        Manifest.load().update_module(module_id, result["package"], result["activity"], result["verifiedFrom"])
        print(f"Written to {MANIFEST_PATH} for module '{module_id}'.")
    elif module_id:
        print("Dry run: add --write to save these values into the manifest.")
    return 0


def cmd_inspect_apk(args, settings):
    aapt = find_unity_build_tool("aapt")
    if not aapt:
        print("aapt was not found (Unity Android module build-tools, or Android SDK build-tools on PATH).")
        return 1
    _check_module(args.module)
    return _write(args.module, inspect_apk(args.apk, aapt), args.write)


def cmd_inspect_device(args, settings):
    _check_module(args.module)
    if not PACKAGE_RE.match(args.package):
        print("Not a valid package name.")
        return 1
    adb = Adb(find_adb(settings.adb_path), timeout=settings.adb_timeout)
    try:
        device = adb.select_device(settings.quest_serial)
        if not adb.is_installed(device.serial, args.package):
            print(f"{args.package} is not installed on {device.serial}.")
            return 1
        activity = adb.resolve_launcher_activity(device.serial, args.package)
    except AdbError as e:
        print(f"Not ready [{e.code}]: {e.message}")
        return 1
    if not activity:
        print("Android did not resolve a launch activity for that package.")
        return 1
    return _write(args.module, {"package": args.package, "activity": activity, "verifiedFrom": {
        "source": "device", "serial": device.serial, "model": device.model,
        "method": "cmd package resolve-activity (action MAIN)",
        "inspectedAt": dt.datetime.now().astimezone().isoformat(timespec="seconds")}}, args.write)


def cmd_export(args, settings):
    r = build_service(settings).export_csv()
    print(f"Wrote {r['rows']} sessions to {r['path']}")
    return 0


def _check_module(module_id):
    if module_id and Manifest.load().get(module_id) is None:
        sys.exit(f"Unknown module '{module_id}'. See {MANIFEST_PATH}.")


def main(argv=None):
    p = argparse.ArgumentParser(prog="motionlab", description="Motion Lab local study server")
    sub = p.add_subparsers(dest="cmd", required=True)
    s = sub.add_parser("serve"); s.add_argument("--port", type=int); s.add_argument("--open", action="store_true")
    sub.add_parser("devices")
    a = sub.add_parser("inspect-apk"); a.add_argument("apk"); a.add_argument("--module"); a.add_argument("--write", action="store_true")
    d = sub.add_parser("inspect-device"); d.add_argument("--package", required=True); d.add_argument("--module"); d.add_argument("--write", action="store_true")
    sub.add_parser("export")
    args = p.parse_args(argv)
    settings = Settings.load()
    handler = {"serve": cmd_serve, "devices": cmd_devices, "inspect-apk": cmd_inspect_apk,
               "inspect-device": cmd_inspect_device, "export": cmd_export}[args.cmd]
    return handler(args, settings) or 0


if __name__ == "__main__":
    sys.exit(main())
