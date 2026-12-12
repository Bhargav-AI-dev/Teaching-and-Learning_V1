"""Launching lessons in the Unity Editor on this PC, with the Unity gateway's files written by the test."""
import ctypes
import datetime as dt
import json
import os
import sqlite3
import unittest

from tests.fakes import Lab
from tests.test_api import Client, checkin

SCENE = "Assets/Scenes/Direction_Origin.unity"


def hold_exclusive(path):
    """Opens path with no sharing, the way a running Unity Editor holds Temp/UnityLockfile. Returns the handle."""
    k32 = ctypes.windll.kernel32
    k32.CreateFileW.restype = ctypes.c_void_p
    h = k32.CreateFileW(str(path), 0x40000000, 0, None, 4, 0x80, None)   # GENERIC_WRITE, no share, OPEN_ALWAYS
    assert h not in (None, ctypes.c_void_p(-1).value), "could not lock the file"
    return h


class Launcher(unittest.TestCase):
    def setUp(self):
        self.lab = Lab(editor=True)
        self.u = self.lab.unity

    def tearDown(self):
        self.lab.close()

    def test_closed_editor_is_started_with_the_project(self):
        self.assertEqual(self.u.state()["code"], "unity_closed")
        r = self.u.request(SCENE)
        self.assertTrue(r["startedEditor"])
        self.assertEqual(self.lab.started, [[self.u.editor, "-projectPath", str(self.u.project)]])
        req = json.loads((self.u.dir / "request.json").read_text(encoding="utf-8"))
        self.assertEqual((req["id"], req["scene"]), (r["requestId"], SCENE))

    def test_running_editor_is_not_started_again(self):
        self.lab.unity_heartbeat()
        self.assertEqual(self.u.state()["code"], "unity_ready")
        self.assertFalse(self.u.request(SCENE)["startedEditor"])
        self.assertEqual(self.lab.started, [])

    def test_stale_heartbeat_and_leftover_lockfile_mean_closed(self):
        self.lab.unity_heartbeat(age_seconds=60)
        (self.u.project / "Temp").mkdir()
        (self.u.project / "Temp" / "UnityLockfile").write_text("", encoding="utf-8")
        self.assertEqual(self.u.state()["code"], "unity_closed")

    @unittest.skipUnless(os.name == "nt", "Windows file locking")
    def test_locked_project_without_heartbeat_is_busy_and_not_started_twice(self):
        (self.u.project / "Temp").mkdir()
        h = hold_exclusive(self.u.project / "Temp" / "UnityLockfile")
        try:
            self.assertEqual(self.u.state()["code"], "unity_busy")
            self.assertFalse(self.u.request(SCENE)["startedEditor"])
            self.assertEqual(self.lab.started, [])
        finally:
            ctypes.windll.kernel32.CloseHandle(ctypes.c_void_p(h))

    def test_missing_editor(self):
        self.u.editor = None
        self.assertEqual(self.u.state()["code"], "unity_not_found")
        with self.assertRaises(FileNotFoundError):
            self.u.request(SCENE)

    def test_only_scenes_inside_assets(self):
        for bad in ("Assets/../secret.unity", "C:/x.unity", "Assets/Scenes/Missing.unity", "Assets/Scenes/Direction_Origin.txt", ""):
            with self.assertRaises(ValueError, msg=bad):
                self.u.request(bad)


class EditorLaunchFlow(unittest.TestCase):
    def setUp(self):
        self.lab = Lab(editor=True)
        self.c = Client(self.lab.serve())
        self.vid = checkin(self.c, 1)[1]["visit"]["visit_id"]
        self.c.post("/api/students/student_01/concepts", {"moduleIds": ["direction_origin", "speed"]})

    def tearDown(self):
        self.lab.close()

    def launch(self, module="direction_origin"):
        return self.c.post("/api/vr/launch", {"visitId": self.vid, "moduleId": module})

    def session(self, sid):
        return self.c.get(f"/api/sessions/{sid}")[1]["session"]

    def test_status_reports_unity_and_scene_availability(self):
        _, s = self.c.get("/api/status")
        self.assertEqual((s["target"], s["headset"]["code"]), ("editor", "unity_closed"))
        by = {m["id"]: m["availability"] for m in s["modules"]}
        self.assertEqual((by["direction_origin"], by["speed"]), ("available", "unavailable"))   # only the pilot scene exists here

    def test_launch_starts_unity_then_settles_when_play_mode_is_reported(self):
        st, r = self.launch()
        self.assertEqual((st, r["code"], r["startedEditor"]), (202, "starting", True))
        self.assertEqual(self.session(r["sessionId"])["launch_status"], "starting")
        req = json.loads((self.lab.unity.dir / "request.json").read_text(encoding="utf-8"))
        self.assertTrue(req["requireVr"])                         # never accept a flat-screen run by default
        self.lab.unity_reports("playing", "The lesson is running in VR.", vr=True, headset="Oculus Quest 3")
        self.lab.service.poll_pending()
        s = self.session(r["sessionId"])
        self.assertEqual(s["launch_status"], "launched")
        self.assertIn("running in VR on Oculus Quest 3", s["attempts"][-1]["message"])
        self.assertEqual(self.lab.started.__len__(), 1)
        self.assertEqual(self.lab.service.adb.runner.calls, [])   # no ADB in editor mode

    def test_unity_failure_and_retry_reuse_the_session(self):
        sid = self.launch()[1]["sessionId"]
        self.lab.unity_reports("failed", "Cancelled in Unity: the open scene has unsaved changes.")
        self.lab.service.poll_pending()
        s = self.session(sid)
        self.assertEqual((s["launch_status"], s["last_error_code"]), ("failed", "unity_failed"))
        self.assertIn("unsaved changes", s["last_error"])
        self.lab.unity_heartbeat()                                # Unity is open now: no second start
        st, r = self.c.post("/api/vr/launch", {"sessionId": sid})
        self.assertEqual((st, r["sessionId"], r["startedEditor"]), (202, sid, False))
        self.lab.unity_reports("playing")
        self.lab.service.poll_pending()
        self.assertEqual(self.session(sid)["launch_status"], "launched")
        self.assertEqual(len(self.lab.started), 1)

    def test_no_headset_on_link_is_a_failed_launch(self):
        sid = self.launch()[1]["sessionId"]
        self.lab.unity_reports("failed", "No Quest was found on Quest Link, so the lesson would only show on the PC screen.")
        self.lab.service.poll_pending()
        s = self.session(sid)
        self.assertEqual((s["launch_status"], s["last_error_code"]), ("failed", "unity_failed"))
        self.assertIn("Quest Link", s["last_error"])

    def test_screen_runs_allowed_only_when_configured(self):
        self.lab.service.settings.editor_require_vr = False
        self.launch()
        self.assertFalse(json.loads((self.lab.unity.dir / "request.json").read_text(encoding="utf-8"))["requireVr"])

    def test_timeout(self):
        sid = self.launch()[1]["sessionId"]
        con = sqlite3.connect(self.lab.data_dir / "study.sqlite3")
        old = (dt.datetime.now().astimezone() - dt.timedelta(hours=1)).isoformat(timespec="seconds")
        con.execute("UPDATE launch_attempts SET requested_at = ?", (old,))
        con.commit()
        con.close()
        self.lab.service.poll_pending()
        s = self.session(sid)
        self.assertEqual((s["launch_status"], s["last_error_code"]), ("failed", "unity_timeout"))

    def test_newer_launch_replaces_a_waiting_one(self):
        first = self.launch()[1]
        second = self.launch()[1]
        attempts = self.session(first["sessionId"])["attempts"]
        self.assertEqual([(a["outcome"], a["error_code"]) for a in attempts], [("failed", "unity_replaced"), ("pending", None)])
        self.assertEqual(second["sessionId"], first["sessionId"])

    def test_scene_missing_is_refused(self):
        st, r = self.launch("speed")
        self.assertEqual((st, r["code"]), (409, "scene_not_found"))
        self.assertEqual(self.lab.started, [])


if __name__ == "__main__":
    unittest.main()
