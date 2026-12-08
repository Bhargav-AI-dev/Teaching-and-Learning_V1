// SpeedPlayTests: PlayMode validation of Speed.unity (V-03 uniform motion, V-04 texture lock, V-05 bins count once,
// V-06 missed/dropped, V-07 grab fix + re-join, V-15 AutoPlayer playthrough with no console errors, V-16 desktop mode).
// Each test loads the scene fresh; results are appended to Work/Speed/playmode-results.txt for the validator.
// PlayerPrefs for this game are saved before and restored after, so the player's progress is never lost.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SpeedParcelSort.Tests
{
    public class SpeedPlayTests
    {
        const string ScenePath = "Assets/Scenes/Speed.unity";
        static readonly string[] PrefKeys = { "Unlocked", "Seated", "Best.L1", "Best.L2", "Best.L3", "Stars.L1", "Stars.L2", "Stars.L3" };
        readonly Dictionary<string, int> savedPrefs = new Dictionary<string, int>();
        readonly List<string> issues = new List<string>();
        GameManager gm;

        static string ResultsPath
        {
            get
            {
                string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).Replace('\\', '/');
                int i = root.IndexOf("/Work/Speed/BuildProject", System.StringComparison.OrdinalIgnoreCase);
                string main = i >= 0 ? root.Substring(0, i) : root;
                return Path.Combine(main, "Work/Speed/playmode-results.txt");
            }
        }

        static void Report(string id, bool pass, string detail)
        {
            File.AppendAllText(ResultsPath, id + "\t" + (pass ? "PASS" : "FAIL") + "\t" + detail + "\n");
        }

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert || type == LogType.Warning)
            {
                bool ours = (stack != null && stack.Contains("SpeedParcelSort")) || msg.Contains("SpeedParcelSort") || type == LogType.Exception;
                if (ours) issues.Add(type + ": " + msg);
            }
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            foreach (var k in PrefKeys) savedPrefs[k] = PlayerPrefs.GetInt(GameManager.PrefsPrefix + k, int.MinValue);
            PlayerPrefs.DeleteKey(GameManager.PrefsPrefix + "Unlocked");
            PlayerPrefs.DeleteKey(GameManager.PrefsPrefix + "Seated");
            issues.Clear();
            Application.logMessageReceived += OnLog;
            Time.timeScale = 1f;
            global::TeachingAndLearning.StudentData.CurrentStudent.Set(null);   // a guest: no student prompt, nothing logged
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("Speed");
#endif
            yield return null;
            yield return null;
            gm = GameManager.Instance;
            Assert.IsNotNull(gm, "GameManager missing");
            var swi = Object.FindAnyObjectByType<PlatformModeSwitcher>(FindObjectsInactive.Include);
            swi.mode = PlatformModeSwitcher.Mode.Desktop;   // the bot and physics checks drive the mouse hand
            swi.Apply(PlatformModeSwitcher.Mode.Desktop);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= OnLog;
            Time.timeScale = 1f;
            foreach (var kv in savedPrefs)
            {
                if (kv.Value == int.MinValue) PlayerPrefs.DeleteKey(GameManager.PrefsPrefix + kv.Key);
                else PlayerPrefs.SetInt(GameManager.PrefsPrefix + kv.Key, kv.Value);
            }
            PlayerPrefs.Save();
            yield return null;
        }

        IEnumerator GoToRun(int level)
        {
            gm.Unlock(level);
            gm.Flow.Fire(FlowEvent.Menu);
            yield return null;
            gm.Flow.Fire(level == 2 ? FlowEvent.SelectLevel2 : FlowEvent.SelectLevel3);
            yield return null;
            gm.PressStart();
            float t = 0f;
            var target = level == 2 ? FlowState.L2Run : FlowState.L3Run;
            while (gm.Flow.State != target && t < 6f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(target, gm.Flow.State);
        }

        // ---------------- V-03 ----------------
        [UnityTest]
        public IEnumerator V03_UniformMotionAtEverySpeed()
        {
            Time.timeScale = 4f;
            var belt = gm.beltCenter;
            belt.spawnEnabled = false;
            string detail = "";
            bool ok = true;
            foreach (var vd in SpeedMath.Speeds)
            {
                float v = (float)vd;
                belt.Clear();
                belt.SetRunning(false);
                belt.SetSpeed(v);
                belt.SetRunning(true);
                var p = belt.Spawn(ParcelColor.Blue, BeltKinematics.TestParcelZ);
                p.silent = true;
                double tA = -1, tB = -1, prevZ = belt.LocalZ(p) - 0.14, prevT = Time.fixedTimeAsDouble;
                float guard = 0f;
                while (tB < 0 && guard < 40f)
                {
                    yield return new WaitForFixedUpdate();
                    guard += Time.fixedDeltaTime;
                    double z = belt.LocalZ(p) - 0.14, t = Time.fixedTimeAsDouble;
                    if (tA < 0 && prevZ > 4.5 && z <= 4.5) tA = prevT + (prevZ - 4.5) / (prevZ - z) * (t - prevT);
                    if (tB < 0 && prevZ > 2.5 && z <= 2.5) tB = prevT + (prevZ - 2.5) / (prevZ - z) * (t - prevT);
                    prevZ = z; prevT = t;
                }
                double el = tB - tA, expect = 2.0 / v;
                bool pass = tA >= 0 && tB >= 0 && System.Math.Abs(el - expect) <= 0.02;
                ok &= pass;
                detail += SpeedMath.Mps(v) + " m/s: " + el.ToString("0.000") + " s (expect " + expect.ToString("0.000") + ")  ";
            }
            // drift over 60 s of game time
            belt.Clear();
            belt.SetSpeed(1.0f);
            double d0 = belt.Distance, t0 = Time.fixedTimeAsDouble;
            Time.timeScale = 20f;
            while (Time.fixedTimeAsDouble - t0 < 60.0) yield return new WaitForFixedUpdate();
            double drift = (belt.Distance - d0) - 1.0 * (Time.fixedTimeAsDouble - t0);
            ok &= System.Math.Abs(drift) < 1e-6;
            detail += " drift over 60 s: " + drift.ToString("E2") + " m";
            Report("V-03", ok, detail);
            Assert.IsTrue(ok, detail);
        }

        // ---------------- V-04 ----------------
        [UnityTest]
        public IEnumerator V04_ChevronsLockedToParcel()
        {
            var belt = gm.beltCenter;
            belt.spawnEnabled = false;
            belt.Clear();
            belt.SetSpeed(0.6f);
            belt.SetRunning(true);
            var p = belt.Spawn(ParcelColor.Blue, 7.5);
            p.silent = true;
            yield return new WaitForSeconds(0.3f);
            float phase0 = p.transform.position.z + (float)belt.surface.CurrentDistance;
            double d0 = belt.surface.CurrentDistance; float t0 = Time.time;
            float maxDev = 0f;
            while (Time.time - t0 < 5f)
            {
                yield return null;
                float ph = p.transform.position.z + (float)belt.surface.CurrentDistance;
                maxDev = Mathf.Max(maxDev, Mathf.Abs(ph - phase0));
            }
            double scrollSpeed = (belt.surface.CurrentDistance - d0) / (Time.time - t0);
            bool ok = maxDev < 0.006f && System.Math.Abs(scrollSpeed - 0.6) / 0.6 < 0.01;
            string detail = "scroll speed " + scrollSpeed.ToString("0.0000") + " m/s vs 0.6; chevron-under-parcel deviation over 5 s " + (maxDev * 1000f).ToString("0.0") + " mm";
            Report("V-04", ok, detail);
            Assert.IsTrue(ok, detail);
        }

        Parcel MakeParcel(ParcelColor c, ConveyorBelt origin)
        {
            var p = gm.pool.Get(c);
            p.originBelt = origin; p.originSpeed = origin.speed;
            p.state = ParcelState.Resting;
            p.rb.isKinematic = false;
            return p;
        }

        // ---------------- V-05 ----------------
        [UnityTest]
        public IEnumerator V05_BinsCountOnce()
        {
            yield return GoToRun(2);
            var led = gm.sorting.Ledger;
            SortBin blue = null;
            foreach (var b in gm.director.binsLevel2.GetComponentsInChildren<SortBin>()) if (b.color == ParcelColor.Blue) blue = b;
            Vector3 inside = blue.trigger.transform.TransformPoint(blue.trigger.center);

            var held = MakeParcel(ParcelColor.Blue, gm.beltLeft);
            held.BeginHold(1, false);
            held.rb.position = inside; held.transform.position = inside;
            yield return new WaitForSeconds(0.5f);
            bool heldNotCounted = led.Correct == 0;
            held.Release(Vector3.zero, true);
            yield return new WaitForSeconds(1.0f);
            bool countedOnce = led.Correct == 1;

            var wrong = MakeParcel(ParcelColor.Red, gm.beltRight);
            wrong.BeginHold(1, false);
            wrong.rb.position = inside + Vector3.up * 0.2f; wrong.transform.position = inside + Vector3.up * 0.2f;
            wrong.Release(Vector3.zero, true);
            yield return new WaitForSeconds(1.2f);
            bool wrongOnce = led.Wrong == 1 && led.Correct == 1;
            bool ok = heldNotCounted && countedOnce && wrongOnce;
            string detail = "held-inside counted? " + !heldNotCounted + "; correct=" + led.Correct + " wrong=" + led.Wrong + " score=" + led.Score;
            Report("V-05", ok, detail);
            Assert.IsTrue(ok, detail);
        }

        // ---------------- V-06 ----------------
        [UnityTest]
        public IEnumerator V06_MissedAndDroppedOnce()
        {
            yield return GoToRun(2);
            var led = gm.sorting.Ledger;
            gm.beltLeft.spawnEnabled = false; gm.beltRight.spawnEnabled = false;
            gm.beltLeft.Clear(); gm.beltRight.Clear();
            gm.beltLeft.Spawn(ParcelColor.Blue, 0.40);
            yield return new WaitForSeconds(1.5f);
            bool missedOnce = led.Missed == 1;
            var d = MakeParcel(ParcelColor.Blue, gm.beltLeft);
            d.BeginHold(1, false);
            d.transform.position = new Vector3(1.6f, 0.3f, 0.2f); d.rb.position = d.transform.position;
            d.Release(Vector3.zero, true);
            yield return new WaitForSeconds(3.0f);
            bool droppedOnce = led.Missed == 2;
            bool ok = missedOnce && droppedOnce;
            string detail = "missed after belt end: " + (missedOnce ? 1 : led.Missed) + "; after floor rest 1.5 s: total " + led.Missed + "; score " + led.Score;
            Report("V-06", ok, detail);
            Assert.IsTrue(ok, detail);
        }

        // ---------------- V-07 ----------------
        [UnityTest]
        public IEnumerator V07_GrabFixThrowAndRejoin()
        {
            yield return GoToRun(2);
            gm.beltLeft.spawnEnabled = false; gm.beltRight.spawnEnabled = false;
            // XR path: select a kinematic belt parcel with a direct interactor, release, expect a dynamic body
            var belt = gm.beltLeft;
            belt.Clear();
            var p = belt.Spawn(ParcelColor.Blue, 1.0);
            var manager = Object.FindAnyObjectByType<XRInteractionManager>();
            var handGo = new GameObject("TestHand");
            handGo.transform.position = p.transform.position;
            handGo.AddComponent<SphereCollider>().isTrigger = true;
            var interactor = handGo.AddComponent<XRDirectInteractor>();
            yield return null;
            var grab = p.GetComponent<ParcelGrabInteractable>();
            manager.SelectEnter((IXRSelectInteractor)interactor, (UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)grab);
            yield return new WaitForFixedUpdate();
            bool heldState = p.state == ParcelState.Held && p.belt == null;
            manager.SelectExit((IXRSelectInteractor)interactor, (UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)grab);
            yield return new WaitForFixedUpdate();
            bool dynamicAfter = !p.rb.isKinematic && p.state == ParcelState.Flying;
            Object.Destroy(handGo);

            // desktop path: grab with the mouse hand, throw with velocity, it flies
            var mh = gm.mouseHand;
            mh.SetVirtual(true);
            var q = gm.beltRight.Spawn(ParcelColor.Red, 1.0);
            gm.beltRight.SetRunning(false);
            mh.SnapTo(q.transform.position + Vector3.up * 0.1f);
            yield return null;
            bool grabbed = mh.TryGrab();
            mh.SnapTo(new Vector3(0.9f, 1.6f, 1.2f));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            mh.ReleaseHeld();
            q.rb.linearVelocity = new Vector3(0f, 2f, 1.5f);
            yield return new WaitForFixedUpdate();
            bool flies = !q.rb.isKinematic && q.rb.linearVelocity.magnitude > 1f && q.state == ParcelState.Flying;
            gm.beltRight.SetRunning(true);

            // landing on a belt re-joins it
            gm.beltRight.Clear();
            var r = MakeParcel(ParcelColor.Red, gm.beltLeft);
            r.BeginHold(1, false);
            r.transform.position = new Vector3(0.38f, 1.5f, 3.0f); r.rb.position = r.transform.position;
            r.Release(Vector3.zero, true);
            yield return new WaitForSeconds(1.5f);
            bool rejoined = r.state == ParcelState.OnBelt && r.belt == gm.beltRight;
            string rinfo = " (state " + r.state + ", belt " + (r.belt ? r.belt.name : "none") + ", pos " + r.transform.position.ToString("F2") + ")";
            mh.SetVirtual(false);
            bool ok = heldState && dynamicAfter && grabbed && flies && rejoined;
            string detail = "XR select leaves belt " + heldState + ", dynamic after release " + dynamicAfter + "; mouse grab " + grabbed + ", flies " + flies + "; landed parcel re-joined right belt " + rejoined + rinfo;
            Report("V-07", ok, detail);
            Assert.IsTrue(ok, detail);
        }

        // ---------------- V-16 ----------------
        [UnityTest]
        public IEnumerator V16_VRFirstModeSwitching()
        {
            var sw = Object.FindAnyObjectByType<PlatformModeSwitcher>(FindObjectsInactive.Include);
            bool xrRunning = PlatformModeSwitcher.XRDisplayRunning();
            sw.mode = PlatformModeSwitcher.Mode.Auto;
            var auto = sw.Decide();
            bool batch = Application.isBatchMode;
            bool autoOk = xrRunning ? auto == PlatformModeSwitcher.Mode.XR : auto == (batch ? PlatformModeSwitcher.Mode.Desktop : PlatformModeSwitcher.Mode.Simulator);
            bool simOk = sw.simulator != null;
            if (!batch) { sw.Apply(auto); yield return null; simOk &= sw.xrOrigin.activeSelf && !sw.desktopRig.activeSelf; }
            // optional mouse mode still works: click a speed button with the mouse hand
            sw.mode = PlatformModeSwitcher.Mode.Desktop;
            sw.Apply(PlatformModeSwitcher.Mode.Desktop);
            yield return null;
            bool desktop = sw.desktopRig.activeInHierarchy && !sw.xrOrigin.activeSelf && (sw.simulator == null || !sw.simulator.activeSelf);
            gm.Flow.Fire(FlowEvent.Skip);
            yield return null;
            gm.mouseHand.SetVirtual(true);
            gm.mouseHand.PressButton(gm.speedPanel.buttons[2]);
            yield return null;
            bool clicked = Mathf.Abs(gm.beltCenter.speed - 1.2f) < 1e-3f && gm.Flow.State == FlowState.L1Setup;
            gm.mouseHand.SetVirtual(false);
            sw.Apply(PlatformModeSwitcher.Mode.XR);
            yield return null;
            bool xrOn = sw.xrOrigin.activeSelf && !sw.desktopRig.activeSelf;
            bool ok = autoOk && simOk && desktop && clicked && xrOn;
            string detail = "headset running: " + xrRunning + "; Auto chose " + auto + (batch ? " (batch run: simulator present " + simOk + ", not started headless)" : " (XR Origin + simulator active: " + simOk + ")") + "; mouse mode rig on, XR off: " + desktop + "; mouse click on speed 12 set 1.2 m/s: " + clicked + "; XR mode turns the XR Origin on: " + xrOn;
            Report("V-16", ok, detail);
            Assert.IsTrue(ok, detail);
        }
        // ---------------- V-15 ----------------
        [UnityTest, Timeout(900000)]
        public IEnumerator V15_AutoPlayerFullRun()
        {
            Time.timeScale = 3f;
            var bot = Object.FindAnyObjectByType<AutoPlayer>(FindObjectsInactive.Include);
            bot.maxSeconds = 330f;
            bot.Begin();
            float start = Time.time;
            while (!bot.Done && Time.time - start < 340f) yield return null;
            Time.timeScale = 1f;
            var reached = gm.Flow.State;
            bool finished = reached == FlowState.L3Results || reached == FlowState.FinalResults;
            bool ok = finished && issues.Count == 0;
            string detail = "game time " + (Time.time - start).ToString("0") + " s, final state " + reached + ", sorted by bot " + bot.Sorted + ", SpeedParcelSort errors/warnings " + issues.Count +
                            (issues.Count > 0 ? " first: " + issues[0] : "");
            Report("V-15", ok, detail);
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(ResultsPath), "autoplayer-log.txt"), bot.Log + "\n" + string.Join("\n", issues));
            Assert.IsTrue(ok, detail + "\n" + bot.Log);
        }
    }
}