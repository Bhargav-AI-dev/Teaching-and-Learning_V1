"""Talking to the Quest over ADB: finding adb, choosing the headset, checking an app is installed, launching it.

Every command is an argument list run without a shell, with a timeout. The runner is injectable so tests can
stand in for adb.
"""
import glob
import os
import re
import shutil
import subprocess
import time
from dataclasses import dataclass, field
from pathlib import Path
from typing import Callable

from .config import ACTIVITY_RE, PACKAGE_RE, SERIAL_RE


@dataclass
class RunResult:
    returncode: int
    stdout: str
    stderr: str


Runner = Callable[[list, float], RunResult]   # (argv, timeout seconds) -> result; raises subprocess.TimeoutExpired


def subprocess_runner(argv: list, timeout: float) -> RunResult:
    flags = subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0
    p = subprocess.run(argv, capture_output=True, text=True, encoding="utf-8", errors="replace",
                       timeout=timeout, creationflags=flags)
    return RunResult(p.returncode, p.stdout or "", p.stderr or "")


class AdbError(Exception):
    """A launch problem the operator can act on. code is stable for the UI; message is plain language."""

    def __init__(self, code: str, message: str, detail: str = ""):
        super().__init__(message)
        self.code, self.message, self.detail = code, message, detail


MESSAGES = {
    "adb_not_found": "ADB was not found on this laptop. Install Android platform-tools or the Unity Android module, "
                     "or set adbPath in config/settings.json.",
    "headset_disconnected": "No headset found. Connect the Quest to this laptop with the USB cable and make sure it is switched on.",
    "configured_headset_missing": "The headset set in config/settings.json (questSerial {serial}) is not connected. "
                                  "Connect it with the USB cable, or clear questSerial to use whichever single headset is connected.",
    "headset_unauthorized": "The headset is connected but has not allowed USB debugging from this laptop. Put the headset on, "
                            "choose Allow on the USB debugging prompt (tick \u201cAlways allow from this computer\u201d), then retry.",
    "headset_offline": "The headset is connected but not responding (offline). Unplug the USB cable, plug it back in, then retry.",
    "multiple_devices": "More than one Android device is connected ({serials}). Unplug the others, or set questSerial in config/settings.json.",
    "module_not_configured": "This lesson has no verified package and activity in the module manifest yet, so it cannot be launched.",
    "apk_not_installed": "{label} is not installed on the headset (package {package}). Install the lesson APK, then retry.",
    "launch_failed": "The headset did not open {label}. {reason}",
    "adb_timeout": "The headset did not answer in time. Check the USB cable and that the headset is awake, then retry.",
    "adb_failed": "ADB could not talk to the headset. {reason}",
}


def msg(code: str, **kw) -> str:
    return MESSAGES[code].format(**kw)


def find_adb(configured: str = "") -> str | None:
    """configured adbPath, then adb on PATH, then ANDROID_HOME / ANDROID_SDK_ROOT, then Unity's bundled adb.exe (newest editor)."""
    if configured:
        return configured if Path(configured).is_file() else None
    on_path = shutil.which("adb")
    if on_path:
        return on_path
    exe = "adb.exe" if os.name == "nt" else "adb"
    for var in ("ANDROID_HOME", "ANDROID_SDK_ROOT"):
        root = os.environ.get(var)
        if root and (Path(root) / "platform-tools" / exe).is_file():
            return str(Path(root) / "platform-tools" / exe)
    patterns = [
        r"C:\Program Files\Unity\Hub\Editor\*\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe",
        r"C:\Program Files\Unity*\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe",
    ]
    found = sorted({p for pat in patterns for p in glob.glob(pat)}, reverse=True)
    return found[0] if found else None


def find_unity_build_tool(name: str) -> str | None:
    """aapt.exe etc. from Unity's bundled Android SDK (newest build-tools of the newest editor)."""
    if shutil.which(name):
        return shutil.which(name)
    pat = rf"C:\Program Files\Unity\Hub\Editor\*\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\build-tools\*\{name}.exe"
    found = sorted(glob.glob(pat), reverse=True)
    return found[0] if found else None


@dataclass
class Device:
    serial: str
    state: str                 # device, unauthorized, offline, no permissions, ...
    model: str = ""
    product: str = ""

    @property
    def authorized(self) -> bool:
        return self.state == "device"

    def to_dict(self) -> dict:
        return {"serial": self.serial, "state": self.state, "model": self.model, "product": self.product}


_DEVICE_FIELD = re.compile(r"^(usb|product|model|device|transport_id):")


def parse_devices(out: str) -> list[Device]:
    devices = []
    for line in out.splitlines():
        line = line.strip()
        if not line or line.startswith("List of devices") or line.startswith("*"):
            continue
        parts = line.split()
        if len(parts) < 2:
            continue
        serial = parts[0]
        # The state can be two words ("no permissions"); key:value pairs follow.
        rest = parts[1:]
        state_words = []
        while rest and not _DEVICE_FIELD.match(rest[0]):
            state_words.append(rest.pop(0))
        info = dict(p.split(":", 1) for p in rest if ":" in p)
        devices.append(Device(serial, " ".join(state_words) or "unknown",
                              info.get("model", "").replace("_", " "), info.get("product", "")))
    return devices


@dataclass
class LaunchResult:
    serial: str
    component: str
    output: str
    already_running: bool = False
    total_ms: int | None = None
    warnings: list = field(default_factory=list)


class Adb:
    def __init__(self, path: str | None, runner: Runner = subprocess_runner, timeout: float = 10.0, launch_timeout: float = 30.0):
        self.path, self.runner, self.timeout, self.launch_timeout = path, runner, timeout, launch_timeout

    def _run(self, args: list, timeout: float | None = None) -> RunResult:
        if not self.path:
            raise AdbError("adb_not_found", msg("adb_not_found"))
        try:
            return self.runner([self.path, *args], timeout or self.timeout)
        except subprocess.TimeoutExpired:
            raise AdbError("adb_timeout", msg("adb_timeout"))
        except OSError as e:
            raise AdbError("adb_not_found", msg("adb_not_found"), str(e))

    def devices(self) -> list[Device]:
        r = self._run(["devices", "-l"])
        if r.returncode != 0:
            raise AdbError("adb_failed", msg("adb_failed", reason=(r.stderr or r.stdout).strip()[:300]))
        return parse_devices(r.stdout)

    def select_device(self, configured_serial: str = "", devices: list[Device] | None = None) -> Device:
        """The configured headset, or the only authorized device. Raises AdbError with the operator-facing reason."""
        devices = self.devices() if devices is None else devices
        if configured_serial:
            match = next((d for d in devices if d.serial == configured_serial), None)
            if match is None:
                raise AdbError("configured_headset_missing", msg("configured_headset_missing", serial=configured_serial))
            return self._require_authorized(match)
        ready = [d for d in devices if d.authorized]
        if len(ready) == 1:
            return ready[0]
        if len(ready) > 1:
            raise AdbError("multiple_devices", msg("multiple_devices", serials=", ".join(d.serial for d in ready)))
        if not devices:
            raise AdbError("headset_disconnected", msg("headset_disconnected"))
        if len(devices) > 1:
            raise AdbError("multiple_devices", msg("multiple_devices", serials=", ".join(d.serial for d in devices)))
        return self._require_authorized(devices[0])

    @staticmethod
    def _require_authorized(d: Device) -> Device:
        if d.authorized:
            return d
        if d.state == "unauthorized":
            raise AdbError("headset_unauthorized", msg("headset_unauthorized"))
        if d.state == "offline":
            raise AdbError("headset_offline", msg("headset_offline"))
        raise AdbError("headset_unauthorized", msg("headset_unauthorized"), f"device state: {d.state}")

    def installed_packages(self, serial: str) -> set[str]:
        _check_serial(serial)
        r = self._run(["-s", serial, "shell", "pm", "list", "packages"])
        if r.returncode != 0:
            raise AdbError("adb_failed", msg("adb_failed", reason=(r.stderr or r.stdout).strip()[:300]))
        return {line.strip()[len("package:"):] for line in r.stdout.splitlines() if line.strip().startswith("package:")}

    def is_installed(self, serial: str, package: str) -> bool:
        _check_serial(serial)
        _check_component(package, None)
        r = self._run(["-s", serial, "shell", "pm", "path", package])
        return r.returncode == 0 and any(l.strip().startswith("package:") for l in r.stdout.splitlines())

    def launch(self, serial: str, package: str, activity: str, label: str = "the lesson") -> LaunchResult:
        """adb -s <serial> shell am start -W -n <package>/<activity>; raises AdbError('launch_failed') unless Android reports success."""
        _check_serial(serial)
        _check_component(package, activity)
        component = f"{package}/{activity}"
        started = time.monotonic()
        r = self._run(["-s", serial, "shell", "am", "start", "-W", "-n", component], self.launch_timeout)
        out = (r.stdout + ("\n" + r.stderr if r.stderr.strip() else "")).strip()
        return parse_am_start(out, r.returncode, serial, component, label, int((time.monotonic() - started) * 1000))

    def resolve_launcher_activity(self, serial: str, package: str) -> str | None:
        """The installed app's launchable activity, as Android itself resolves it (no guessing)."""
        _check_serial(serial)
        _check_component(package, None)
        for extra in (["-c", "android.intent.category.LAUNCHER"], ["-c", "com.oculus.intent.category.VR"], []):
            r = self._run(["-s", serial, "shell", "cmd", "package", "resolve-activity", "--brief",
                           "-a", "android.intent.action.MAIN", *extra, package])
            comp = parse_resolve_activity(r.stdout, package)
            if comp:
                return comp
        return None


def parse_resolve_activity(out: str, package: str) -> str | None:
    for line in reversed(out.strip().splitlines()):
        line = line.strip()
        if line.startswith(package + "/"):
            act = line.split("/", 1)[1]
            return package + act if act.startswith(".") else act
    return None


def parse_am_start(out: str, returncode: int, serial: str, component: str, label: str, elapsed_ms: int) -> LaunchResult:
    lines = [l.strip() for l in out.splitlines() if l.strip()]
    # "Error: ..." carries Android's reason; "Error type 3" is only its code, so it sorts last.
    errors = sorted((l for l in lines if l.startswith("Error") or "Exception" in l or l.startswith("Status: timeout")),
                    key=lambda l: not l.startswith("Error:"))
    status_ok = any(l == "Status: ok" for l in lines)
    if errors or returncode != 0 or not status_ok:
        reason = errors[0] if errors else (lines[-1] if lines else f"adb exited with code {returncode}")
        raise AdbError("launch_failed", msg("launch_failed", label=label, reason=f"Android said: {reason}"), out[:2000])
    warnings = [l for l in lines if l.startswith("Warning")]
    total = next((l.split(":", 1)[1].strip() for l in lines if l.startswith("TotalTime:")), None)
    return LaunchResult(serial, component, out[:2000],
                        already_running=any("currently running top-most instance" in w or "brought to the front" in w for w in warnings),
                        total_ms=int(total) if total and total.isdigit() else elapsed_ms, warnings=warnings)


def _check_serial(serial: str) -> None:
    if not SERIAL_RE.match(serial or ""):
        raise AdbError("adb_failed", msg("adb_failed", reason=f"invalid device serial '{serial}'"))


def _check_component(package: str, activity: str | None) -> None:
    if not PACKAGE_RE.match(package or "") or (activity is not None and not ACTIVITY_RE.match(activity)):
        raise AdbError("module_not_configured", msg("module_not_configured"))
