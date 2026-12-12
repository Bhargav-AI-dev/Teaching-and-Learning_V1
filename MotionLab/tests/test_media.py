"""Gameplay recordings (stored under the student's ID) and the live view, with Unity's files written by the test."""
import http.client
import json
import re
import socket
import unittest
from pathlib import Path

from tests.fakes import Lab
from tests.test_api import Client, checkin

REC_NAME = re.compile(r"^\d{8}-\d{6}_session(\d+)\.mp4$")


def raw_get(port, path, headers=None):
    """GET returning (status, headers dict, body bytes) without decoding the body."""
    c = http.client.HTTPConnection("127.0.0.1", port, timeout=10)
    c.request("GET", path, headers={"Host": f"127.0.0.1:{port}", **(headers or {})})
    r = c.getresponse()
    body = r.read()
    c.close()
    return r.status, {k.lower(): v for k, v in r.getheaders()}, body


class EditorLab(unittest.TestCase):
    def setUp(self):
        self.lab = Lab(editor=True)
        self.c = Client(self.lab.serve())
        self.port = self.lab.server.port
        self.vid = checkin(self.c, 1)[1]["visit"]["visit_id"]
        self.c.post("/api/students/student_01/concepts", {"moduleIds": ["direction_origin"]})

    def tearDown(self):
        self.lab.close()

    def request_json(self):
        return json.loads((self.lab.unity.dir / "request.json").read_text(encoding="utf-8"))

    def launch(self, vid=None):
        return self.c.post("/api/vr/launch", {"visitId": vid or self.vid, "moduleId": "direction_origin"})[1]

    def session(self, sid):
        return self.c.get(f"/api/sessions/{sid}")[1]["session"]


class RecordingRequest(EditorLab):
    def test_student_launch_asks_unity_to_record_into_the_students_folder(self):
        sid = self.launch()["sessionId"]
        req = self.request_json()
        path = Path(req["recordingPath"])
        self.assertTrue(path.is_absolute())
        base = (self.lab.student_data / "students" / "student_01" / "recordings" / "direction_origin").resolve()
        self.assertEqual(path.parent, base)
        m = REC_NAME.match(path.name)
        self.assertIsNotNone(m, path.name)
        self.assertEqual((int(m.group(1)), req["sessionId"], req["studentId"]), (sid, sid, "student_01"))
        self.assertEqual((req["recordingFps"], req["recordingMaxWidth"]), (30, 1280))
        self.assertEqual(Path(req["studentDataRoot"]), self.lab.student_data.resolve())   # Unity checks containment in it
        self.assertEqual((req["liveView"], req["liveFps"], req["liveWidth"]), (True, 10, 960))
        s = self.session(sid)
        self.assertEqual((s["recording_status"], s["recording_path"]), ("requested", str(path)))

    def test_guest_launch_records_nothing_but_can_be_watched(self):
        st, r = self.c.post("/api/vr/launch", {"moduleId": "direction_origin"})
        self.assertEqual((st, r["sessionId"]), (202, None))
        req = self.request_json()
        self.assertEqual((req["recordingPath"], req["sessionId"], req["studentId"], req["liveView"]), ("", 0, "", True))

    def test_launch_that_never_plays_is_marked_not_recorded(self):
        import datetime as dt
        import sqlite3
        sid = self.launch()["sessionId"]
        con = sqlite3.connect(self.lab.data_dir / "study.sqlite3")
        old = (dt.datetime.now().astimezone() - dt.timedelta(hours=1)).isoformat(timespec="seconds")
        con.execute("UPDATE launch_attempts SET requested_at = ?", (old,))
        con.commit()
        con.close()
        self.lab.service.poll_pending()                                # Unity never answered: timeout
        s = self.session(sid)
        self.assertEqual((s["launch_status"], s["recording_status"]), ("failed", "off"))
        self.assertIn("Not recorded", s["recording_message"])

    def test_settings_switch_recording_and_live_view_off(self):
        self.lab.service.settings.record_gameplay = False
        self.lab.service.settings.live_view = False
        sid = self.launch()["sessionId"]
        req = self.request_json()
        self.assertEqual((req["recordingPath"], req["liveView"]), ("", False))
        self.assertIsNone(self.session(sid)["recording_status"])


class RecordingReport(EditorLab):
    def record(self, sid):
        rec = json.loads((self.lab.student_data / "students" / "student_01" / "motionlab.json").read_text(encoding="utf-8"))
        return next(s for v in rec["visits"] for s in v["sessions"] if s["sessionId"] == sid)

    def test_recording_then_saved_is_stored_on_the_session_and_in_motionlab_json(self):
        sid = self.launch()["sessionId"]
        self.lab.unity_records("recording")
        self.lab.service.poll_recording()
        self.assertEqual(self.session(sid)["recording_status"], "recording")
        path = Path(self.request_json()["recordingPath"])
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(b"\0" * 2048)
        self.lab.unity_records("saved", bytes=2048, endedUnix=1796900100, message="Saved.")
        self.lab.service.poll_recording()
        s = self.session(sid)
        self.assertEqual((s["recording_status"], s["recording_bytes"], s["recording_path"]), ("saved", 2048, str(path)))
        entry = self.record(sid)
        self.assertEqual((entry["recording"]["status"], entry["recording"]["sizeBytes"]), ("saved", 2048))
        self.assertEqual([r["file"] for r in entry["recordings"]], [path.name])

    def test_stale_report_from_an_earlier_launch_is_not_put_on_a_newer_session(self):
        first = self.launch()["sessionId"]
        old = self.lab.unity_records("saved", bytes=10)                 # recording.json of the first launch
        vid2 = checkin(self.c, 2)[1]["visit"]["visit_id"]
        self.c.post("/api/students/student_02/concepts", {"moduleIds": ["direction_origin"]})
        second = self.launch(vid2)["sessionId"]
        self.lab.service.poll_recording()                               # recording.json still describes the first launch
        self.assertEqual(self.session(second)["recording_status"], "requested")
        self.assertEqual(self.session(first)["recording_status"], "saved")
        # A report naming the new request but another session, or an earlier request of the same session, is ignored.
        new_req = self.request_json()
        self.lab.unity_records("saved", request={**new_req, "sessionId": first}, bytes=5)
        self.lab.service.poll_recording()
        self.assertEqual((self.session(first)["recording_bytes"], self.session(second)["recording_status"]), (10, "requested"))
        self.launch()                                                    # first session launched again: a newer attempt
        self.lab.unity_records("failed", request={"id": old["requestId"], "sessionId": first, "studentId": "student_01",
                                                  "recordingPath": old["path"]})
        self.lab.service.poll_recording()
        self.assertEqual(self.session(first)["recording_status"], "requested")

    def test_report_of_a_replaced_launch_is_kept_in_its_own_file(self):
        first = self.launch()["sessionId"]
        first_req = self.request_json()
        self.lab.unity_records("recording")
        self.lab.service.poll_recording()
        vid2 = checkin(self.c, 2)[1]["visit"]["visit_id"]
        self.c.post("/api/students/student_02/concepts", {"moduleIds": ["direction_origin"]})
        second = self.launch(vid2)["sessionId"]
        # Unity finishes the first video after the second launch already owns recording.json.
        self.lab.unity_records("recording")
        self.lab.unity_records("saved", request=first_req, latest=False, bytes=99)
        self.lab.service.poll_recording()
        self.assertEqual((self.session(first)["recording_status"], self.session(first)["recording_bytes"]), ("saved", 99))
        self.assertEqual(self.session(second)["recording_status"], "recording")

    def test_recording_is_failed_when_unity_stops_without_finishing(self):
        sid = self.launch()["sessionId"]
        self.lab.unity_reports("playing", vr=True)
        self.lab.service.poll_pending()
        self.lab.unity_records("recording")
        self.lab.unity_heartbeat(playing=True)
        self.lab.service.poll_recording()
        self.assertEqual(self.session(sid)["recording_status"], "recording")
        self.lab.unity_heartbeat(age_seconds=60)                     # the Editor closed or crashed
        self.lab.service.poll_recording()                             # starts the grace period
        self.assertEqual(self.session(sid)["recording_status"], "recording")
        self.lab.service._not_playing_since -= self.lab.service.recording_stale_seconds + 1
        self.lab.service.poll_recording()
        s = self.session(sid)
        self.assertEqual((s["recording_status"], s["recording_message"]), ("failed", "Unity stopped before the video was finished."))
        self.assertEqual(self.record(sid)["recording"]["status"], "failed")   # motionlab.json follows
        # A final "saved" report that arrives later still wins.
        self.lab.unity_records("saved", bytes=1234)
        self.lab.service.poll_recording()
        self.assertEqual(self.session(sid)["recording_status"], "saved")

    def test_launch_still_waiting_for_unity_is_not_failed(self):
        sid = self.launch()["sessionId"]                              # Unity closed: a cold start can take minutes
        self.lab.service.poll_recording()
        self.lab.service._not_playing_since -= self.lab.service.recording_stale_seconds + 1
        self.lab.service.poll_recording()
        self.assertEqual(self.session(sid)["recording_status"], "requested")

    def test_path_outside_the_students_recordings_is_ignored(self):
        sid = self.launch()["sessionId"]
        req = self.request_json()
        for bad in (str(self.lab.tmp / "elsewhere.mp4"), str(self.lab.student_data / "students" / "student_02" / "recordings" / "x.mp4"),
                    req["recordingPath"][:-4] + ".exe"):
            self.lab.unity_records("saved", path=bad)
            self.lab.service.poll_recording()
            self.assertEqual(self.session(sid)["recording_status"], "requested", bad)


class Recordings(EditorLab):
    DATA = bytes(range(256)) * 40                                      # 10240 bytes

    def setUp(self):
        super().setUp()
        self.dir = self.lab.student_data / "students" / "student_01" / "recordings" / "direction_origin"
        self.dir.mkdir(parents=True)
        (self.dir / "20261211-101500_session1.mp4").write_bytes(self.DATA)
        (self.dir / "20261211-111500_session2.mp4").write_bytes(b"x" * 5)
        (self.dir / "notes.txt").write_text("not a video", encoding="utf-8")
        self.url = "/api/recordings/student_01/direction_origin/20261211-101500_session1.mp4"

    def test_list(self):
        st, body = self.c.get("/api/students/student_01/recordings")
        self.assertEqual(st, 200)
        recs = body["recordings"]
        self.assertEqual([r["file"] for r in recs], ["20261211-111500_session2.mp4", "20261211-101500_session1.mp4"])
        r = recs[1]
        self.assertEqual((r["moduleId"], r["sizeBytes"], r["sessionId"], r["url"]), ("direction_origin", 10240, 1, self.url))
        self.assertTrue(r["createdAt"].startswith("2026-12-11T10:15:00"))
        self.assertEqual(self.c.get("/api/students/student_99/recordings")[0], 404)

    def test_whole_file_and_ranges(self):
        st, h, body = raw_get(self.port, self.url)
        self.assertEqual((st, h["content-type"], h["accept-ranges"], body), (200, "video/mp4", "bytes", self.DATA))
        st, h, body = raw_get(self.port, self.url, {"Range": "bytes=0-99"})
        self.assertEqual((st, h["content-range"], body), (206, "bytes 0-99/10240", self.DATA[:100]))
        st, h, body = raw_get(self.port, self.url, {"Range": "bytes=10000-"})
        self.assertEqual((st, h["content-range"], body), (206, "bytes 10000-10239/10240", self.DATA[10000:]))
        st, h, body = raw_get(self.port, self.url, {"Range": "bytes=-100"})
        self.assertEqual((st, body), (206, self.DATA[-100:]))
        st, h, body = raw_get(self.port, self.url, {"Range": "bytes=5000-999999"})
        self.assertEqual((st, h["content-range"], len(body)), (206, "bytes 5000-10239/10240", 5240))
        st, h, _ = raw_get(self.port, self.url, {"Range": "bytes=20000-"})
        self.assertEqual((st, h["content-range"]), (416, "bytes */10240"))
        st, _, body = raw_get(self.port, self.url, {"Range": "bytes=0-1,5-9"})   # several ranges: whole file
        self.assertEqual((st, len(body)), (200, 10240))
        self.assertIn("media-src 'self'", h["content-security-policy"])

    def test_huge_range_numbers_are_ignored(self):
        st, _, body = raw_get(self.port, self.url, {"Range": "bytes=" + "1" * 5000 + "-"})
        self.assertEqual((st, len(body)), (200, 10240))
        st, _, body = raw_get(self.port, self.url, {"Range": "bytes=-" + "9" * 19})
        self.assertEqual((st, len(body)), (200, 10240))
        self.assertEqual(self.c.get("/api/status")[0], 200)                  # the server is fine

    def test_cross_site_embedding_is_refused(self):
        for site in ("cross-site", "same-site"):
            self.assertEqual(raw_get(self.port, self.url, {"Sec-Fetch-Site": site})[0], 403, site)
            self.assertEqual(raw_get(self.port, "/api/live/stream", {"Sec-Fetch-Site": site})[0], 403, site)
        for site in ("same-origin", "none"):
            self.assertEqual(raw_get(self.port, self.url, {"Sec-Fetch-Site": site})[0], 200, site)

    def test_traversal_and_bad_names_are_404(self):
        secret = self.lab.student_data / "students" / "student_01" / "motionlab.json"
        self.assertTrue(secret.exists())
        for path in ("/api/recordings/student_01/direction_origin/..%2f..%2fmotionlab.json",
                     "/api/recordings/student_01/../motionlab.json",
                     "/api/recordings/student_01/direction_origin/../../motionlab.json",
                     "/api/recordings/student_01/direction_origin/notes.txt",
                     "/api/recordings/student_01/direction_origin/20261211-101500_session9.mp4",
                     "/api/recordings/student_1/direction_origin/20261211-101500_session1.mp4",
                     "/api/recordings/student_01/Direction_Origin/20261211-101500_session1.mp4",
                     "/api/recordings/student_01/direction_origin/20261211-101500_session1.mp4.mp4",
                     "/api/recordings/..%5c..%5cdata/direction_origin/20261211-101500_session1.mp4"):
            self.assertEqual(raw_get(self.port, path)[0], 404, path)

    def test_recording_in_progress_is_marked(self):
        sid = self.launch()["sessionId"]
        path = Path(self.request_json()["recordingPath"])
        path.write_bytes(b"partial")
        self.lab.unity_heartbeat(playing=True)
        self.lab.unity_records("recording")
        recs = {r["file"]: r for r in self.c.get("/api/students/student_01/recordings")[1]["recordings"]}
        self.assertTrue(recs[path.name]["recording"])
        self.assertEqual(recs[path.name]["sessionId"], sid)
        self.assertFalse(recs["20261211-101500_session1.mp4"]["recording"])


class LiveStatus(EditorLab):
    def status(self):
        st, body = self.c.get("/api/live/status")
        self.assertEqual(st, 200)
        return body

    def test_unity_closed_not_playing_no_frame_stale_and_live(self):
        s = self.status()
        self.assertEqual((s["available"], s["fps"]), (False, 10))
        self.assertIn("not open", s["reason"])
        self.lab.unity_heartbeat(playing=False)
        self.assertIn("not playing", self.status()["reason"])
        self.lab.unity_heartbeat(playing=True)
        self.assertIn("first picture", self.status()["reason"])
        self.lab.unity_live_frame(seq=4, age_ms=10_000)
        s = self.status()
        self.assertFalse(s["available"])
        self.assertIn("No new picture", s["reason"])
        self.lab.unity_live_frame(seq=5)
        s = self.status()
        self.assertEqual((s["available"], s["playing"], s["seq"]), (True, True, 5))
        self.assertLess(s["ageMs"], 3000)

    def test_recording_badge_data(self):
        self.launch()
        self.lab.unity_heartbeat(playing=True)
        self.lab.unity_records("recording", startedUnix=1796900000)
        rec = self.status()["recording"]
        self.assertEqual((rec["state"], rec["studentId"], rec["moduleId"], rec["startedUnix"]),
                         ("recording", "student_01", "direction_origin", 1796900000))
        self.lab.unity_heartbeat(playing=False)                     # Unity left Play mode without a final report
        self.assertEqual(self.status()["recording"]["state"], "off")

    def test_switched_off(self):
        self.lab.service.settings.live_view = False
        self.lab.unity_heartbeat(playing=True)
        self.lab.unity_live_frame()
        s = self.status()
        self.assertFalse(s["available"])
        self.assertIn("switched off", s["reason"])
        self.assertEqual(raw_get(self.port, "/api/live/stream")[0], 409)


class SettingsFile(unittest.TestCase):
    def load(self, raw):
        import contextlib
        import io
        import tempfile
        from motionlab.config import Settings
        with tempfile.TemporaryDirectory() as d:
            path = Path(d) / "settings.json"
            path.write_text(json.dumps(raw), encoding="utf-8")
            out = io.StringIO()
            with contextlib.redirect_stdout(out):
                return Settings.load(path), out.getvalue()

    def test_defaults(self):
        s, _ = self.load({})
        self.assertEqual((s.record_gameplay, s.recording_fps, s.recording_max_width, s.live_view, s.live_view_fps,
                          s.live_view_width), (True, 30, 1280, True, 10, 960))

    def test_only_real_booleans_switch_features(self):
        s, _ = self.load({"recordGameplay": False, "liveView": False})
        self.assertEqual((s.record_gameplay, s.live_view), (False, False))
        s, warning = self.load({"recordGameplay": "false", "liveView": 0, "editorRequireVr": "no"})
        self.assertEqual((s.record_gameplay, s.live_view, s.editor_require_vr), (True, True, True))   # defaults, not truthiness
        self.assertIn("recordGameplay must be true or false", warning)

    def test_numbers_are_range_checked(self):
        for raw in ({"recordingFps": 0}, {"liveViewFps": 100}, {"recordingMaxWidth": "1280"}, {"liveViewWidth": 960.5}):
            with self.assertRaises(ValueError, msg=raw):
                self.load(raw)


class Migration(unittest.TestCase):
    def test_older_database_gets_the_recording_columns_and_keeps_its_rows(self):
        import shutil
        import sqlite3
        import tempfile
        from motionlab.db import SCHEMA, Database
        tmp = Path(tempfile.mkdtemp(prefix="motionlab-migrate-"))
        try:
            path = tmp / "study.sqlite3"
            con = sqlite3.connect(path)                     # schema 2 as shipped before recordings existed
            con.executescript(SCHEMA)
            con.execute("INSERT INTO meta(key, value) VALUES ('schema_version', '2')")
            con.execute("INSERT INTO students VALUES ('student_01', 1, '2026-11-24T10:00:00+05:30')")
            con.execute("INSERT INTO visits(student_id, visit_date, place, created_at) VALUES ('student_01', '2026-11-24', 'IIIT', 'x')")
            con.execute("INSERT INTO sessions(visit_id, student_id, module_id, created_at) VALUES (1, 'student_01', 'speed', 'x')")
            con.commit()
            con.close()
            db = Database(path)
            s = db.get_session(1)
            self.assertEqual((s["module_id"], s["recording_status"], s["recording_path"]), ("speed", None, None))
            self.assertTrue(db.set_recording(1, "C:/x.mp4", "saved", 10, "ok"))
            self.assertFalse(db.set_recording(1, "C:/x.mp4", "saved", 10, "ok"))   # unchanged: no rewrite
            self.assertEqual(db.get_session(1)["recording_bytes"], 10)
        finally:
            shutil.rmtree(tmp, ignore_errors=True)


class QuestMode(unittest.TestCase):
    def test_live_view_and_recording_are_not_available(self):
        lab = Lab()
        try:
            c = Client(lab.serve())
            st, s = c.get("/api/live/status")
            self.assertEqual((st, s["available"], s["recording"]["state"]), (200, False, "off"))
            self.assertIn("Quest mode", s["reason"])
            st, body = c.get("/api/live/stream")
            self.assertEqual((st, body["code"]), (409, "live_unavailable"))
            vid = checkin(c, 1)[1]["visit"]["visit_id"]
            c.post("/api/students/student_01/concepts", {"moduleIds": ["direction_origin"]})
            r = c.post("/api/vr/launch", {"visitId": vid, "moduleId": "direction_origin"})[1]
            self.assertTrue(r["ok"])                                     # the Quest launch is unchanged
            self.assertIsNone(c.get(f"/api/sessions/{r['sessionId']}")[1]["session"]["recording_status"])
            self.assertEqual(c.get("/api/students/student_01/recordings")[1]["recordings"], [])
        finally:
            lab.close()


class LiveStream(EditorLab):
    def read_stream(self, timeout=10):
        s = socket.create_connection(("127.0.0.1", self.port), timeout=timeout)
        s.sendall(f"GET /api/live/stream HTTP/1.1\r\nHost: 127.0.0.1:{self.port}\r\n\r\n".encode())
        data = b""
        while True:
            block = s.recv(65536)
            if not block:
                break
            data += block
        s.close()
        return data

    def test_mjpeg_sends_the_frame_then_ends(self):
        self.lab.server.stream_max_seconds, self.lab.server.stream_idle_seconds = 5, 1
        jpg = self.lab.unity_live_frame(seq=1)
        data = self.read_stream()
        head, _, body = data.partition(b"\r\n\r\n")
        self.assertIn(b"200", head.split(b"\r\n")[0])
        self.assertIn(b"Content-Type: multipart/x-mixed-replace; boundary=frame", head)
        part = b"--frame\r\nContent-Type: image/jpeg\r\nContent-Length: " + str(len(jpg)).encode() + b"\r\n\r\n" + jpg + b"\r\n"
        self.assertTrue(body.startswith(part), body[:120])
        self.assertTrue(body.endswith(b"--frame--\r\n"))                  # closed cleanly after the idle limit

    def test_new_frames_are_pushed_and_disconnect_is_handled(self):
        import threading
        import time
        self.lab.server.stream_max_seconds, self.lab.server.stream_idle_seconds = 3, 3
        self.lab.unity_live_frame(seq=1)
        s = socket.create_connection(("127.0.0.1", self.port), timeout=10)
        s.sendall(f"GET /api/live/stream HTTP/1.1\r\nHost: 127.0.0.1:{self.port}\r\n\r\n".encode())
        got = b""
        while got.count(b"--frame\r\n") < 1:
            got += s.recv(65536)
        second = self.lab.unity_live_frame(seq=2, jpg=b"\xff\xd8second\xff\xd9")
        t0 = time.monotonic()
        while second not in got and time.monotonic() - t0 < 5:
            got += s.recv(65536)
        self.assertIn(second, got)
        s.close()                                                        # the operator stops watching
        self.lab.unity_live_frame(seq=3)
        time.sleep(0.5)
        self.assertEqual(self.c.get("/api/live/status")[0], 200)         # the server carries on
        self.assertLess(threading.active_count(), 50)


if __name__ == "__main__":
    unittest.main()
