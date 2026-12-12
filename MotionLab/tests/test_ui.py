"""Clicks the real pages in headless Edge/Chrome against a scripted adb. Skipped when no browser is installed."""
import datetime as dt
import html
import json
import re
import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path

from tests.fakes import QUEST, FakeAdb, Lab

BROWSERS = [r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", r"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
            r"C:\Program Files\Google\Chrome\Application\chrome.exe"]
BROWSER = next((b for b in BROWSERS if Path(b).is_file()), None)
UI_DIR = Path(__file__).resolve().parent / "ui"


@unittest.skipUnless(BROWSER, "no Edge or Chrome installed")
class PagesInBrowser(unittest.TestCase):
    def setUp(self):
        self.fake = FakeAdb()
        self.lab = Lab(self.fake)
        self.base = self.lab.serve(extra_static={"/__test__/": UI_DIR})
        self.profile = tempfile.mkdtemp(prefix="motionlab-browser-")

    def tearDown(self):
        self.lab.close()
        shutil.rmtree(self.profile, ignore_errors=True)

    def run_page(self, scenario):
        cmd = [BROWSER, "--headless=new", "--disable-gpu", "--no-first-run", "--no-default-browser-check",
               f"--user-data-dir={self.profile}", "--virtual-time-budget=20000", "--dump-dom",
               f"{self.base}/__test__/harness.html?scenario={scenario}"]
        p = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=90)
        m = re.search(r"RESULT:(\{.*?\})</pre>", p.stdout, re.S)
        self.assertIsNotNone(m, f"no result from browser for {scenario}: {p.stdout[-500:]} {p.stderr[-500:]}")
        report = json.loads(html.unescape(m.group(1)))
        self.assertTrue(report.get("ok"), f"{scenario}: {report}")
        return report

    def test_checkin_assign_concepts_and_launch(self):
        r = self.run_page("checkin")
        self.assertEqual((r["defaultDate"], r["defaultPlace"]), (dt.date.today().isoformat(), "IIIT"))
        self.assertEqual(r["hint"], "New student: student_07 will be created.")
        self.assertTrue(r["disabledWhilePending"])
        self.assertEqual(r["url"], "/operator?student=student_07&visit=1")
        self.assertEqual(r["conceptsTitle"], "Concepts for student_07")
        self.assertIn("IIIT", r["visitTitle"])
        self.assertIn("No concepts fixed yet", r["visitHint"])
        self.assertEqual(r["visits"], 1)                          # the double click made one visit

        r = self.run_page("returning-hint")
        self.assertTrue(r["hint"].startswith("Returning: student_07, 1 earlier visit"), r["hint"])

        r = self.run_page("assign-launch")
        self.assertEqual(r["saved"], "Saved: 2 concepts for student_07.")
        self.assertTrue(r["speedLaunchDisabled"])                 # Speed has no configured APK
        self.assertEqual((r["banner"], r["launch"]), ("Direction & Origin opened on the headset", "Launched"))
        self.assertIn("Launch again", r["buttons"])
        self.assertEqual(r["sessions"], 1)
        self.assertEqual(len(self.fake.launches()), 1)

    def test_live_view_placeholder_and_recordings(self):
        self.run_page("checkin")
        folder = self.lab.student_data / "students" / "student_07" / "recordings" / "direction_origin"
        folder.mkdir(parents=True)
        (folder / "20261211-101500_session1.mp4").write_bytes(bytes(4096))
        r = self.run_page("live-recordings")
        self.assertIn("Quest mode", r["livePlaceholder"])         # this Lab launches on the Quest: no live view
        self.assertTrue(r["liveImgHidden"] and r["fullDisabled"] and r["recBadgeHidden"])
        self.assertEqual(r["recordingsTitle"], "Recordings for student_07")
        self.assertEqual(len(r["recordings"]), 1)
        self.assertIn("Direction & Origin", r["recordings"][0])
        self.assertEqual(r["videoSrc"], "/api/recordings/student_07/direction_origin/20261211-101500_session1.mp4")

    def test_unauthorized_then_retry_reuses_session(self):
        self.run_page("checkin")
        self.fake.devices = [(QUEST, "unauthorized", "")]
        r = self.run_page("assign-launch")
        self.assertEqual((r["banner"], r["launch"]), ("Headset not authorized", "Launch failed"))
        self.assertIn("Retry launch", r["buttons"])

        self.fake.devices = [(QUEST, "device", "Quest_3")]       # operator accepts the USB debugging prompt
        r = self.run_page("retry")
        self.assertEqual((r["launch"], r["sessions"], r["attempts"]), ("Launched", 1, 2))


if __name__ == "__main__":
    unittest.main()
