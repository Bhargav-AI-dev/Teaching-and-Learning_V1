using System.Collections;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DistanceDisplacement.NumberSmash.Tests
{
    /// <summary>
    /// Desktop smoke test of the built scene (no headset): loads it, steps frames, checks singletons, then drives Level 1 end to
    /// end with the stick override and desktop taps. Unhandled exceptions fail the test (LogAssert).
    /// </summary>
    public sealed class NSSceneSmokeTests
    {
        const string ScenePath = "Assets/Scenes/Distance_And_Displacement.unity";

        /// <summary>
        /// VRLaunch's VrSimulatorGate would switch on the XRI Device Simulator (no headset in batchmode). Its sample UI throws without
        /// a keyboard device, which is unrelated to this scene, so the gate is told a headset is present (as VRLaunch's own PlayMode
        /// tests do). Done by reflection: this feature has no compile-time dependency on VRLaunch.
        /// </summary>
        static System.Reflection.FieldInfo GateOverride()
        {
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType("TeachingAndLearning.VRLaunch.VrSimulatorGate");
                if (t != null) return t.GetField("HeadsetOverride", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            }
            return null;
        }

        [SetUp]
        public void SetUp()
        {
            var f = GateOverride();
            if (f != null) f.SetValue(null, (System.Func<bool>)(() => true));
            // play as a guest: no "WHO IS PLAYING?" panel, nothing written to StudentData
            TeachingAndLearning.StudentData.CurrentStudent.Set(null);
        }

        [TearDown]
        public void TearDown()
        {
            var f = GateOverride();
            if (f != null) f.SetValue(null, null);
        }

        static IEnumerator Load()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return null;
#endif
            for (int i = 0; i < 10; i++) yield return null;
        }

        static int Active<T>() where T : Behaviour
        {
            int n = 0;
            foreach (var b in Object.FindObjectsByType<T>(FindObjectsInactive.Exclude)) if (b.isActiveAndEnabled) n++;
            return n;
        }

        [UnityTest]
        public IEnumerator SceneLoadsWithSingleCameraListenerAndEventSystem()
        {
            yield return Load();
            Assert.AreEqual(1, Active<Camera>(), "one active camera");
            Assert.AreEqual(1, Active<AudioListener>(), "one active AudioListener");
            Assert.AreEqual(1, Active<EventSystem>(), "one active EventSystem");
            Assert.AreEqual(1, Object.FindObjectsByType<XROrigin>(FindObjectsInactive.Include).Length, "one XR Origin");
            var manager = Object.FindAnyObjectByType<NSGameManager>();
            Assert.IsNotNull(manager);
            Assert.That(manager.State == NSGameState.Intro || manager.State == NSGameState.Instructions, "guest: Level 1 starts with its intro");
            Assert.AreEqual(NSTrackGeometry.StationCount, Object.FindObjectsByType<NSNumberGlass>(FindObjectsInactive.Include).Length);
            for (int i = 0; i < 30; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator UntrackedHeadsetUsesDesktopFallback()
        {
            yield return Load();
            var manager = Object.FindAnyObjectByType<NSGameManager>();
            Assert.IsNotNull(manager);
            if (manager.xr.HeadTracked()) Assert.Ignore("A headset is tracking: desktop fallback not applicable.");
            Assert.IsTrue(manager.xr.DesktopMode, "no tracked headset -> desktop fallback");
            var eye = manager.xr.Head.position;
            Assert.AreEqual(manager.xr.fallbackEyeHeight, eye.y, 0.05f, "eye at standing height, not on the floor");
            foreach (var s in manager.sensors) Assert.AreEqual(s.Active, s.padVisual.gameObject.activeSelf, "the glove is shown only while its controller pose is valid");
            yield return WaitFor(() => manager.instructions.IsOpen, 8f);
            Assert.IsTrue(manager.instructions.IsOpen && manager.instructions.root.gameObject.activeInHierarchy, "Level 1 intro pop-up visible");
            var toPopup = manager.instructions.root.position - manager.xr.Head.position; toPopup.y = 0f;
            var fwd = manager.xr.Head.forward; fwd.y = 0f;
            Assert.Greater(Vector3.Dot(toPopup.normalized, fwd.normalized), 0.9f, "the pop-up is in front of the learner");
            Assert.IsNotNull(manager.infoBoard, "how-to-play board exists");
            Assert.IsNotNull(manager.desktopControls);
            Assert.IsTrue(manager.locomotion.keyboardEnabled, "W/S keys enabled in desktop mode");
        }

        /// <summary>
        /// Level 1 end to end in desktop mode: the intro stays until OK (no timer), the walk starts right after it (no
        /// countdown), the HUD stays live while walking, a wrong window is refused with a gentle hint, the measurement
        /// question hides the numbers and answers a wrong option with its hint, and the right answer opens the reveal.
        /// </summary>
        [UnityTest]
        public IEnumerator LevelOneFlow()
        {
            yield return Load();
            var manager = Object.FindAnyObjectByType<NSGameManager>();
            Assert.IsNotNull(manager);
            if (!manager.xr.DesktopMode) Assert.Ignore("A headset is tracking: this test punches with the desktop tap.");
            var popup = manager.instructions;
            yield return WaitFor(() => popup.IsOpen, 8f);
            Assert.IsTrue(popup.IsOpen, "Level 1 intro pop-up is shown");
            Assert.AreEqual("Level 1: Distance", popup.Title);
            StringAssert.Contains("window 15", popup.Task);
            StringAssert.Contains("Odometer", popup.Body);
            var eye = manager.xr.Head.position;
            var toPopup = popup.root.position - eye; toPopup.y = 0f;
            Assert.AreEqual(popup.distance, toPopup.magnitude, 0.05f, "pop-up placed in front of the learner");
            var popupAt = popup.root.position;
            yield return new WaitForSeconds(8.5f);   // longer than the old 7 s auto-close
            Assert.IsTrue(popup.IsOpen, "the pop-up stays until OK");
            Assert.AreEqual(NSGameState.Instructions, manager.State, "nothing starts before OK");
            Assert.Less(Vector3.Distance(popupAt, popup.root.position), 0.001f, "world-fixed (not head-locked)");
            popup.okButton.onClick.Invoke();
            Assert.IsFalse(popup.IsOpen, "OK closes the pop-up");
            yield return null;
            Assert.AreEqual(NSGameState.TravelAndSmash, manager.State, "the walk starts right after OK (no countdown)");
            Assert.AreEqual("l1_walk", manager.Level.Trial.Id);
            Assert.AreEqual("Go to window 15 and PUNCH it", manager.hud.taskText.text);

            // stop at window 10 on the way: punching it is refused gently, the task stays
            manager.locomotion.StickOverride = 1f;
            yield return WaitFor(() => manager.Tracker.U >= 10 - 1e-9, 20f);
            manager.locomotion.StickOverride = null;
            yield return null;
            manager.ReportDesktopTap(Glass(manager, 10));
            StringAssert.Contains("Not this one", manager.hud.hintText.text);
            StringAssert.Contains("window 15", manager.hud.hintText.text);
            Assert.IsFalse(Glass(manager, 10).IsBroken);

            // on to window 15: the odometer and the blue arrow stay live
            manager.locomotion.StickOverride = 1f;
            yield return WaitFor(() => manager.Tracker.U >= 15 - 1e-9, 20f);
            for (int i = 0; i < 20; i++) yield return null;      // keep pushing: must not overshoot the anchor
            manager.locomotion.StickOverride = null;
            Assert.AreEqual(15, manager.Tracker.U, 1e-6, "stopped exactly at window 15");
            yield return null;
            Assert.AreEqual("Odometer (distance): 15 m", manager.hud.distanceText.text);
            Assert.AreEqual("Blue arrow (displacement): 15 m West", manager.hud.displacementText.text);

            manager.ReportDesktopTap(Glass(manager, 15));
            Assert.IsTrue(Glass(manager, 15).IsBroken, "window 15 smashed");
            Assert.AreEqual("Go to window 5 and PUNCH it", manager.hud.taskText.text);

            // back to window 5 (the stick follows the guide arrow)
            manager.locomotion.StickOverride = 1f;
            yield return WaitFor(() => manager.Tracker.U <= 5 + 1e-9, 20f);
            for (int i = 0; i < 20; i++) yield return null;
            manager.locomotion.StickOverride = null;
            Assert.AreEqual(25, manager.Tracker.Distance, 1e-6, "walking back added 10 m");
            manager.ReportDesktopTap(Glass(manager, 5));
            Assert.IsTrue(manager.Level.IsComplete);

            // the measurement question: numbers hidden, wrong option -> its hint, right option -> the reveal
            yield return WaitFor(() => manager.dialog.IsOpen, 5f);
            Assert.AreEqual(NSGameState.Answer, manager.State);
            StringAssert.Contains("How much distance did you travel?", manager.dialog.bodyText.text);
            yield return null;
            Assert.AreEqual("Odometer (distance): ?", manager.hud.distanceText.text, "the answer is not on screen");
            manager.dialog.buttons[1].onClick.Invoke();          // 10 m
            yield return WaitFor(() => manager.dialog.IsOpen, 2f);
            StringAssert.Contains("only the walk back", manager.dialog.bodyText.text, "the option's hint, then try again");
            manager.dialog.buttons[3].onClick.Invoke();          // 25 m
            yield return WaitFor(() => popup.IsOpen, 2f);
            Assert.AreEqual(NSGameState.Result, manager.State);
            StringAssert.Contains("15 m + 10 m = <b>25 m</b>", popup.Body);
            yield return null;
            Assert.AreEqual("Odometer (distance): 25 m", manager.hud.distanceText.text, "the numbers come back in the reveal");
            popup.okButton.onClick.Invoke();
            yield return WaitFor(() => manager.dialog.IsOpen, 2f);
            StringAssert.Contains("did your distance go down", manager.dialog.bodyText.text, "then the concept question");
            manager.dialog.buttons[1].onClick.Invoke();
            yield return WaitFor(() => popup.IsOpen, 2f);
            Assert.AreEqual(NSGameState.NextLevel, manager.State);
            Assert.AreEqual("Level 1: Distance complete!", popup.Title);
            Assert.AreEqual("1 / 2", manager.Progress.ScoreText(1), "one question right first try");
        }

        static NSNumberGlass Glass(NSGameManager manager, int label) { return manager.stations[NSLevelData.W(label)].glass; }

        static IEnumerator WaitFor(System.Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }
    }
}
