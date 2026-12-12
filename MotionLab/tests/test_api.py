"""End-to-end over HTTP with a scripted adb: check-in, concepts per student, launch, retries, completion, export, guards."""
import csv
import datetime as dt
import http.client
import json
import sqlite3
import threading
import unittest
from pathlib import Path
from urllib.parse import urlparse

from tests.fakes import AM_ERROR, PILOT_PKG, QUEST, FakeAdb, Lab

TODAY = dt.date.today().isoformat()


class Client:
    def __init__(self, base):
        u = urlparse(base)
        self.host, self.port = u.hostname, u.port

    def req(self, method, path, body=None, headers=None, raw=None):
        c = http.client.HTTPConnection(self.host, self.port, timeout=10)
        h = {"Host": f"127.0.0.1:{self.port}"}
        data = raw
        if body is not None:
            data = json.dumps(body).encode()
            h["Content-Type"] = "application/json"
        h.update(headers or {})
        c.request(method, path, body=data, headers=h)
        r = c.getresponse()
        text = r.read().decode()
        c.close()
        try:
            return r.status, json.loads(text)
        except json.JSONDecodeError:
            return r.status, text

    def get(self, path, **kw):
        return self.req("GET", path, **kw)

    def post(self, path, body, **kw):
        return self.req("POST", path, body, **kw)


def checkin(client, number=1, date=TODAY, place="IIIT"):
    return client.post("/api/checkin", {"studentNumber": number, "visitDate": date, "place": place})


class Base(unittest.TestCase):
    def setUp(self):
        self.fake = FakeAdb()
        self.lab = Lab(self.fake)
        self.c = Client(self.lab.serve())

    def tearDown(self):
        self.lab.close()

    def db_rows(self, sql):
        con = sqlite3.connect(self.lab.data_dir / "study.sqlite3")
        try:
            return con.execute(sql).fetchall()
        finally:
            con.close()

    def visit_with_pilot(self, number=1):
        """Checks a student in and fixes the pilot concept for them; returns the visit id."""
        vid = checkin(self.c, number)[1]["visit"]["visit_id"]
        self.c.post(f"/api/students/student_{number:02d}/concepts", {"moduleIds": ["direction_origin"]})
        return vid

    def launch(self, vid, module="direction_origin"):
        return self.c.post("/api/vr/launch", {"visitId": vid, "moduleId": module})


class CheckIn(Base):
    def test_operator_chosen_number_becomes_student_id(self):
        st, body = checkin(self.c, 7)
        self.assertEqual(st, 201)
        self.assertEqual((body["visit"]["student_id"], body["studentWasNew"]), ("student_07", True))
        self.assertEqual(body["visit"]["place"], "IIIT")

    def test_existing_number_is_a_returning_student_with_a_new_visit(self):
        checkin(self.c, 3, date="2026-11-20")
        st, body = checkin(self.c, 3)
        self.assertEqual((st, body["studentWasNew"], body["visitWasNew"]), (201, False, True))
        self.assertEqual(self.db_rows("SELECT COUNT(*) FROM students")[0][0], 1)
        self.assertEqual(self.db_rows("SELECT COUNT(*) FROM visits")[0][0], 2)

    def test_same_student_day_and_place_reuses_the_visit(self):
        a = checkin(self.c, 5)[1]["visit"]["visit_id"]
        st, body = checkin(self.c, 5)
        self.assertEqual((st, body["visit"]["visit_id"], body["visitWasNew"]), (200, a, False))
        self.assertEqual(self.db_rows("SELECT COUNT(*) FROM visits")[0][0], 1)

    def test_place_and_corrected_date_are_stored(self):
        _, body = checkin(self.c, 2, date="2026-11-20", place="  IIIT   Sri City ")
        self.assertEqual((body["visit"]["visit_date"], body["visit"]["place"]), ("2026-11-20", "IIIT Sri City"))

    def test_status_gives_laptop_date_and_default_place(self):
        _, s = self.c.get("/api/status")
        self.assertEqual((s["today"], s["defaultPlace"]), (TODAY, "IIIT"))

    def test_invalid_input_is_rejected_without_saving(self):
        for over in ({"number": 0}, {"number": "4"}, {"number": 4.5}, {"number": True}, {"number": 1_000_000},
                     {"date": "2026-02-30"}, {"date": "24/11/2026"}, {"place": ""}, {"place": "x" * 61}):
            st, _ = checkin(self.c, **over)
            self.assertEqual(st, 400, over)
        self.assertEqual(self.db_rows("SELECT COUNT(*) FROM students")[0][0], 0)

    def test_concurrent_double_submit_makes_one_visit(self):
        port = self.lab.server.port
        threads = [threading.Thread(target=lambda: checkin(Client(f"http://127.0.0.1:{port}"), 9)) for _ in range(6)]
        for t in threads:
            t.start()
        for t in threads:
            t.join()
        self.assertEqual(self.db_rows("SELECT COUNT(*) FROM students")[0][0], 1)
        self.assertEqual(self.db_rows("SELECT COUNT(*) FROM visits")[0][0], 1)

    def test_no_name_or_age_column_exists(self):
        cols = {r[1] for t in ("students", "visits", "sessions", "launch_attempts") for r in self.db_rows(f"PRAGMA table_info({t})")}
        self.assertFalse({"name", "student_name", "age", "age_years"} & cols)


class Concepts(Base):
    def test_concepts_are_fixed_per_student(self):
        checkin(self.c, 1)
        checkin(self.c, 2)
        st, r = self.c.post("/api/students/student_01/concepts", {"moduleIds": ["speed", "direction_origin", "speed"]})
        self.assertEqual(st, 200)
        self.assertEqual(r["student"]["concepts"], ["direction_origin", "speed"])   # manifest order, no duplicates
        self.c.post("/api/students/student_02/concepts", {"moduleIds": ["velocity"]})
        self.assertEqual(self.c.get("/api/students/student_01")[1]["student"]["concepts"], ["direction_origin", "speed"])
        self.assertEqual(self.c.get("/api/students/student_02")[1]["student"]["concepts"], ["velocity"])
        self.c.post("/api/students/student_01/concepts", {"moduleIds": []})
        self.assertEqual(self.c.get("/api/students/student_01")[1]["student"]["concepts"], [])

    def test_concepts_carry_over_to_later_visits(self):
        checkin(self.c, 1, date="2026-11-20")
        self.c.post("/api/students/student_01/concepts", {"moduleIds": ["speed"]})
        checkin(self.c, 1)
        self.assertEqual(self.c.get("/api/students/student_01")[1]["student"]["concepts"], ["speed"])

    def test_bad_concept_requests(self):
        checkin(self.c, 1)
        self.assertEqual(self.c.post("/api/students/student_01/concepts", {"moduleIds": ["nope"]})[0], 400)
        self.assertEqual(self.c.post("/api/students/student_01/concepts", {"moduleIds": "speed"})[0], 400)
        self.assertEqual(self.c.post("/api/students/student_99/concepts", {"moduleIds": []})[0], 404)


class LaunchFlow(Base):
    def test_successful_launch_creates_one_session(self):
        vid = self.visit_with_pilot()
        st, r = self.launch(vid)
        self.assertEqual((st, r["ok"], r["serial"]), (200, True, QUEST))
        self.assertEqual(self.fake.launches()[0][-1], f"{PILOT_PKG}/com.unity3d.player.UnityPlayerGameActivity")
        s = self.c.get(f"/api/sessions/{r['sessionId']}")[1]["session"]
        self.assertEqual((s["student_id"], s["place"], s["launch_status"], s["study_status"]), ("student_01", "IIIT", "launched", "pending"))

    def test_concept_not_fixed_for_student_cannot_launch(self):
        vid = checkin(self.c, 1)[1]["visit"]["visit_id"]
        st, r = self.launch(vid)
        self.assertEqual(st, 400)
        self.assertIn("not one of student_01's concepts", r["errors"]["moduleId"])
        self.assertEqual(self.fake.launches(), [])

    def test_missing_apk_then_retry_reuses_session(self):
        vid = self.visit_with_pilot()
        self.fake.installed = set()
        st, r = self.launch(vid)
        self.assertEqual((st, r["code"]), (409, "apk_not_installed"))
        self.assertEqual(self.fake.launches(), [])
        sid = r["sessionId"]
        self.assertEqual(self.c.get(f"/api/sessions/{sid}")[1]["session"]["launch_status"], "failed")

        self.fake.installed = {PILOT_PKG}
        st, r = self.launch(vid)                                   # launch again from the visit...
        self.assertEqual((r["ok"], r["sessionId"]), (True, sid))
        st, r = self.c.post("/api/vr/launch", {"sessionId": sid})   # ...or retry by session id
        self.assertTrue(r["ok"])
        self.assertEqual(self.db_rows("SELECT COUNT(*) FROM sessions")[0][0], 1)
        self.assertEqual(self.db_rows(f"SELECT outcome FROM launch_attempts WHERE session_id={sid} ORDER BY attempt_id"),
                         [("failed",), ("launched",), ("launched",)])

    def test_headset_problems(self):
        vid = self.visit_with_pilot()
        cases = [([(QUEST, "unauthorized", "")], "headset_unauthorized"), ([], "headset_disconnected"),
                 ([(QUEST, "offline", "")], "headset_offline"),
                 ([(QUEST, "device", "Quest_3"), ("R58M00", "device", "Galaxy")], "multiple_devices")]
        for devices, code in cases:
            self.fake.devices = devices
            st, r = self.launch(vid)
            self.assertEqual((st, r["code"]), (409, code))
            if code == "headset_unauthorized":
                self.assertIn("Allow", r["message"])
        self.assertEqual(self.db_rows("SELECT COUNT(*) FROM sessions")[0][0], 1)

    def test_android_launch_failure(self):
        vid = self.visit_with_pilot()
        self.fake.am = AM_ERROR
        st, r = self.launch(vid)
        self.assertEqual((st, r["code"]), (502, "launch_failed"))
        self.assertIn("does not exist", r["message"])

    def test_failed_retry_after_success_does_not_downgrade(self):
        vid = self.visit_with_pilot()
        self.launch(vid)
        self.fake.devices = []
        sid = self.launch(vid)[1]["sessionId"]
        s = self.c.get(f"/api/sessions/{sid}")[1]["session"]
        self.assertEqual((s["launch_status"], s["launch_attempts"]), ("launched", 2))

    def test_module_id_only_launch(self):
        st, r = self.c.post("/api/vr/launch", {"moduleId": "direction_origin"})
        self.assertEqual((st, r["ok"], r["sessionId"]), (200, True, None))

    def test_launch_requests_are_validated(self):
        vid = self.visit_with_pilot()
        self.assertEqual(self.c.post("/api/vr/launch", {"sessionId": 999})[0], 404)
        self.assertEqual(self.c.post("/api/vr/launch", {"visitId": 999, "moduleId": "direction_origin"})[0], 404)
        self.assertEqual(self.c.post("/api/vr/launch", {"visitId": vid})[0], 400)
        self.assertEqual(self.c.post("/api/vr/launch", {"moduleId": "com.evil/.X"})[0], 400)
        self.assertEqual(self.c.post("/api/vr/launch", {"sessionId": "1"})[0], 400)
        self.c.post("/api/students/student_01/concepts", {"moduleIds": ["speed"]})
        self.assertEqual(self.launch(vid, "speed")[1]["code"], "module_not_configured")
        self.assertEqual(self.fake.launches(), [])

    def test_status_marks_lessons(self):
        by = {m["id"]: m for m in self.c.get("/api/status")[1]["modules"]}
        self.assertEqual((by["direction_origin"]["availability"], by["speed"]["availability"]), ("available", "unavailable"))
        self.fake.installed = set()
        pilot = next(m for m in self.c.get("/api/status")[1]["modules"] if m["id"] == "direction_origin")
        self.assertEqual((pilot["availability"], pilot["reason"]), ("unavailable", "APK not installed on headset"))


class Guards(Base):
    def test_cross_site_requests_are_refused(self):
        self.assertEqual(self.c.req("POST", "/api/vr/launch", raw=b'{"moduleId":"direction_origin"}',
                                    headers={"Content-Type": "text/plain"})[0], 415)
        self.assertEqual(self.c.post("/api/vr/launch", {"moduleId": "direction_origin"}, headers={"Origin": "http://evil.example"})[0], 403)
        self.assertEqual(self.c.get("/api/status", headers={"Host": "evil.example:80"})[0], 421)
        self.assertEqual(self.fake.launches(), [])

    def test_static_files_cannot_escape_public(self):
        self.assertEqual(self.c.get("/../motionlab/db.py")[0], 404)
        self.assertEqual(self.c.get("/%2e%2e/config/settings.json")[0], 404)
        st, page = self.c.get("/")
        self.assertEqual(st, 200)
        self.assertIn("Check in", page)

    def test_server_is_loopback_only(self):
        self.assertEqual(self.lab.server.server_address[0], "127.0.0.1")


class CompletionAndExport(Base):
    def test_completion_is_separate_from_launch(self):
        sid = self.launch(self.visit_with_pilot())[1]["sessionId"]
        st, r = self.c.post(f"/api/sessions/{sid}/completion", {"status": "completed", "note": "finished"})
        self.assertEqual((st, r["session"]["study_status"], r["session"]["completion_source"]), (200, "completed", "operator"))
        self.assertEqual(len(self.c.get("/api/sessions?status=completed")[1]["sessions"]), 1)

    def test_filters(self):
        for n, d, p in ((1, TODAY, "IIIT"), (2, "2026-11-01", "IIIT"), (1, "2026-11-02", "School A")):
            vid = checkin(self.c, n, date=d, place=p)[1]["visit"]["visit_id"]
            self.c.post(f"/api/students/student_{n:02d}/concepts", {"moduleIds": ["direction_origin"]})
            self.launch(vid)
        self.assertEqual(len(self.c.get("/api/sessions?studentId=student_01")[1]["sessions"]), 2)
        self.assertEqual(len(self.c.get("/api/sessions?date=2026-11-01")[1]["sessions"]), 1)
        self.assertEqual(len(self.c.get("/api/sessions?place=School%20A")[1]["sessions"]), 1)
        self.assertEqual(len(self.c.get("/api/sessions?moduleId=direction_origin&status=launched")[1]["sessions"]), 3)

    def test_csv_export_goes_to_data_exports(self):
        sid = self.launch(self.visit_with_pilot())[1]["sessionId"]
        self.c.post(f"/api/sessions/{sid}/completion", {"status": "incomplete", "note": "=HYPERLINK(1)"})
        st, r = self.c.post("/api/exports", {})
        self.assertEqual(st, 201)
        self.assertEqual(Path(r["path"]).parent, self.lab.data_dir / "exports")
        with open(r["path"], newline="", encoding="utf-8") as f:
            rows = list(csv.DictReader(f))
        self.assertEqual((rows[0]["student_id"], rows[0]["place"], rows[0]["study_status"]), ("student_01", "IIIT", "incomplete"))
        self.assertEqual(rows[0]["completion_note"], "'=HYPERLINK(1)")   # not run as a spreadsheet formula

    def test_export_can_drop_student_ids(self):
        self.lab.service.study.export_include_student_id = False
        self.launch(self.visit_with_pilot())
        self.assertNotIn("student_id", self.c.post("/api/exports", {})[1]["columns"])


if __name__ == "__main__":
    unittest.main()
