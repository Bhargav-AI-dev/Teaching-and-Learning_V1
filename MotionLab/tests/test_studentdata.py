"""Students are named student_01, student_02 … and each gets StudentData/students/<id>/ with Motion Lab's record."""
import datetime as dt
import json
import unittest

from motionlab.db import student_id
from tests.fakes import Lab
from tests.test_api import TODAY, Client, checkin

LATER = (dt.date.today() + dt.timedelta(days=10)).isoformat()   # a later visit, whatever today is


class StudentIds(unittest.TestCase):
    def test_format(self):
        self.assertEqual([student_id(n) for n in (1, 2, 9, 10, 99, 100, 1234)],
                         ["student_01", "student_02", "student_09", "student_10", "student_99", "student_100", "student_1234"])


class StudentFolders(unittest.TestCase):
    def setUp(self):
        self.lab = Lab(editor=True)
        self.c = Client(self.lab.serve())

    def tearDown(self):
        self.lab.close()

    def record(self, sid):
        return json.loads((self.lab.student_data / "students" / sid / "motionlab.json").read_text(encoding="utf-8"))

    def test_check_in_creates_folder_roster_entry_and_record(self):
        roster = self.lab.student_data / "roster.json"
        roster.parent.mkdir(parents=True)
        roster.write_text(json.dumps({"students": [{"id": "s01", "name": "Student 1"}]}), encoding="utf-8")
        st, body = checkin(self.c, 1)
        self.assertEqual((st, body["visit"]["student_id"]), (201, "student_01"))
        self.assertTrue(body["visit"]["studentFolder"].endswith("student_01"))
        self.assertTrue((self.lab.student_data / "students" / "student_01").is_dir())
        ids = [s["id"] for s in json.loads(roster.read_text(encoding="utf-8"))["students"]]
        self.assertEqual(ids, ["s01", "student_01"])               # existing entries kept, student added once
        checkin(self.c, 1, date=LATER)
        self.assertEqual([s["id"] for s in json.loads(roster.read_text(encoding="utf-8"))["students"]], ["s01", "student_01"])
        rec = self.record("student_01")
        self.assertEqual(rec["studentId"], "student_01")
        self.assertEqual([(v["date"], v["place"]) for v in rec["visits"]], [(TODAY, "IIIT"), (LATER, "IIIT")])

    def test_record_follows_concepts_launch_and_completion(self):
        vid = checkin(self.c, 3)[1]["visit"]["visit_id"]
        self.c.post("/api/students/student_03/concepts", {"moduleIds": ["direction_origin"]})
        self.assertEqual([c["moduleId"] for c in self.record("student_03")["concepts"]], ["direction_origin"])
        sid = self.c.post("/api/vr/launch", {"visitId": vid, "moduleId": "direction_origin"})[1]["sessionId"]
        req = json.loads((self.lab.unity.dir / "request.json").read_text(encoding="utf-8"))
        self.assertEqual(req["studentId"], "student_03")          # Unity records under this student's folder
        self.assertEqual(self.record("student_03")["visits"][0]["sessions"][0]["launchStatus"], "starting")
        self.lab.unity_reports("playing", vr=True)
        self.lab.service.poll_pending()
        self.assertEqual(self.record("student_03")["visits"][0]["sessions"][0]["launchStatus"], "launched")
        self.c.post(f"/api/sessions/{sid}/completion", {"status": "completed", "note": ""})
        self.assertEqual(self.record("student_03")["visits"][0]["sessions"][0]["studyStatus"], "completed")

    def test_folder_problem_is_reported_but_check_in_is_kept(self):
        (self.lab.student_data).mkdir(parents=True)
        (self.lab.student_data / "roster.json").write_text("{ not json", encoding="utf-8")
        st, body = checkin(self.c, 4)
        self.assertEqual(st, 201)                                  # saved in the database regardless
        self.assertIsNone(body["visit"]["studentFolder"])
        self.assertIn("roster.json", body["visit"]["studentFolderError"])
        _, s = self.c.get("/api/status")
        self.assertFalse(s["studentData"]["ok"])
        self.assertIn("roster.json", s["studentData"]["error"])


if __name__ == "__main__":
    unittest.main()
