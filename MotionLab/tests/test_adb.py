import unittest

from motionlab.adb import Adb, AdbError, parse_devices, parse_resolve_activity
from motionlab.config import ACTIVITY_RE, PACKAGE_RE
from motionlab.inspect_apk import parse_badging, parse_xmltree_main_activity
from tests.fakes import AM_ERROR, PILOT_ACT, PILOT_PKG, QUEST, FakeAdb


def adb(fake):
    return Adb("adb.exe", runner=fake)


class DeviceSelection(unittest.TestCase):
    def code(self, fake, serial=""):
        with self.assertRaises(AdbError) as cm:
            adb(fake).select_device(serial)
        return cm.exception.code

    def test_single_authorized_device_is_selected(self):
        d = adb(FakeAdb()).select_device()
        self.assertEqual((d.serial, d.model), (QUEST, "Quest 3"))

    def test_no_device(self):
        self.assertEqual(self.code(FakeAdb(devices=[])), "headset_disconnected")

    def test_unauthorized(self):
        self.assertEqual(self.code(FakeAdb(devices=[(QUEST, "unauthorized", "")])), "headset_unauthorized")

    def test_offline(self):
        self.assertEqual(self.code(FakeAdb(devices=[(QUEST, "offline", "")])), "headset_offline")

    def test_two_authorized_devices_are_not_auto_selected(self):
        self.assertEqual(self.code(FakeAdb(devices=[(QUEST, "device", "Quest_3"), ("PHONE1", "device", "Pixel")])), "multiple_devices")

    def test_one_authorized_plus_one_unauthorized_selects_the_authorized(self):
        d = adb(FakeAdb(devices=[(QUEST, "device", "Quest_3"), ("PHONE1", "unauthorized", "")])).select_device()
        self.assertEqual(d.serial, QUEST)

    def test_configured_serial_wins_over_others(self):
        d = adb(FakeAdb(devices=[("PHONE1", "device", "Pixel"), (QUEST, "device", "Quest_3")])).select_device(QUEST)
        self.assertEqual(d.serial, QUEST)

    def test_configured_serial_missing(self):
        self.assertEqual(self.code(FakeAdb(), "OTHERSERIAL"), "configured_headset_missing")

    def test_configured_serial_unauthorized(self):
        self.assertEqual(self.code(FakeAdb(devices=[(QUEST, "unauthorized", "")]), QUEST), "headset_unauthorized")

    def test_adb_missing(self):
        with self.assertRaises(AdbError) as cm:
            Adb(None).devices()
        self.assertEqual(cm.exception.code, "adb_not_found")

    def test_parse_devices_two_word_state(self):
        d = parse_devices("List of devices attached\nABC\tno permissions (user in plugdev); see [http://x]\n")
        self.assertEqual(d[0].state, "no permissions (user in plugdev); see [http://x]")
        self.assertFalse(d[0].authorized)


class Launch(unittest.TestCase):
    def test_exact_argument_list(self):
        fake = FakeAdb()
        r = adb(fake).launch(QUEST, PILOT_PKG, PILOT_ACT)
        self.assertEqual(fake.launches(), [["-s", QUEST, "shell", "am", "start", "-W", "-n", f"{PILOT_PKG}/{PILOT_ACT}"]])
        self.assertEqual(r.total_ms, 1834)

    def test_android_error_is_a_failure_even_with_exit_code_0(self):
        with self.assertRaises(AdbError) as cm:
            adb(FakeAdb(am=AM_ERROR)).launch(QUEST, PILOT_PKG, PILOT_ACT)
        self.assertEqual(cm.exception.code, "launch_failed")
        self.assertIn("does not exist", cm.exception.message)

    def test_timeout(self):
        with self.assertRaises(AdbError) as cm:
            adb(FakeAdb(am="timeout")).launch(QUEST, PILOT_PKG, PILOT_ACT)
        self.assertEqual(cm.exception.code, "adb_timeout")

    def test_already_running_is_success(self):
        out = "Starting: Intent { cmp=a.b/c.D }\nWarning: Activity not started, intent has been delivered to currently running top-most instance.\nStatus: ok\nComplete\n"
        r = adb(FakeAdb(am=out)).launch(QUEST, PILOT_PKG, PILOT_ACT)
        self.assertTrue(r.already_running)

    def test_unsafe_names_never_reach_adb(self):
        fake = FakeAdb()
        for pkg, act in [("com.x;reboot", "A"), ("com.x", "A$(reboot)"), ("com.x", "A B"), ("com.x", "a/b")]:
            with self.assertRaises(AdbError):
                adb(fake).launch(QUEST, pkg, act)
        self.assertEqual(fake.launches(), [])

    def test_installed_check(self):
        a = adb(FakeAdb())
        self.assertTrue(a.is_installed(QUEST, PILOT_PKG))
        self.assertFalse(a.is_installed(QUEST, "com.example.notthere"))


class Inspection(unittest.TestCase):
    def test_badging(self):
        out = ("package: name='com.iiits.tl.directionorigin' versionCode='1' versionName='0.1.0'\n"
               "sdkVersion:'29'\nlaunchable-activity: name='com.unity3d.player.UnityPlayerGameActivity'  label='' icon=''\n")
        self.assertEqual(parse_badging(out), ("com.iiits.tl.directionorigin", "com.unity3d.player.UnityPlayerGameActivity"))

    def test_xmltree_fallback(self):
        out = """N: android=http://schemas.android.com/apk/res/android
  E: manifest (line=2)
    A: package="com.a.b" (Raw: "com.a.b")
    E: application (line=10)
      E: activity (line=12)
        A: android:name(0x01010003)="com.unity3d.player.UnityPlayerGameActivity" (Raw: "x")
        E: intent-filter (line=20)
          E: action (line=21)
            A: android:name(0x01010003)="android.intent.action.MAIN" (Raw: "android.intent.action.MAIN")
"""
        self.assertEqual(parse_xmltree_main_activity(out), "com.unity3d.player.UnityPlayerGameActivity")

    def test_resolve_activity(self):
        out = "priority=0 preferredOrder=0\ncom.a.b/.Main\n"
        self.assertEqual(parse_resolve_activity(out, "com.a.b"), "com.a.b.Main")

    def test_name_rules(self):
        self.assertTrue(PACKAGE_RE.match("com.iiits.tl.speed"))
        self.assertFalse(PACKAGE_RE.match("speed"))
        self.assertTrue(ACTIVITY_RE.match("com.unity3d.player.UnityPlayerGameActivity"))
        self.assertFalse(ACTIVITY_RE.match("Outer$Inner"))


if __name__ == "__main__":
    unittest.main()
