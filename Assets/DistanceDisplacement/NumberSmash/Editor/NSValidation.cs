using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace DistanceDisplacement.NumberSmash.Editor
{
    /// <summary>Static checks of the built scene and the level data (no Play Mode needed).</summary>
    public static class NSValidation
    {
        public sealed class Report
        {
            public readonly List<string> Errors = new List<string>();
            public readonly List<string> Warnings = new List<string>();
            public readonly List<string> Passed = new List<string>();
            public bool Ok { get { return Errors.Count == 0; } }
            public string Summary
            {
                get { return (Ok ? "VALID" : "INVALID") + ": " + Passed.Count + " checks passed, " + Errors.Count + " errors, " + Warnings.Count + " warnings."; }
            }

            public string Full()
            {
                var sb = new StringBuilder(Summary).Append('\n');
                foreach (var e in Errors) sb.Append("ERROR: ").Append(e).Append('\n');
                foreach (var w in Warnings) sb.Append("WARNING: ").Append(w).Append('\n');
                foreach (var p in Passed) sb.Append("ok: ").Append(p).Append('\n');
                return sb.ToString();
            }
        }

        [MenuItem("Tools/Distance And Displacement/Number Smash/Validate Scene", priority = 11)]
        public static void ValidateMenu()
        {
            var active = EditorSceneManager.GetActiveScene();
            if (active.path != NSSceneBuilder.ScenePath)
            {
                if (!EditorUtility.DisplayDialog("Number Smash", "Open " + NSSceneBuilder.ScenePath + " to validate it?", "Open", "Cancel")) return;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(NSSceneBuilder.ScenePath, OpenSceneMode.Single);
            }
            var report = Run(true);
            EditorUtility.DisplayDialog("Number Smash validation", report.Summary + (report.Ok ? "" : "\n\n" + string.Join("\n", report.Errors)), "OK");
        }

        /// <summary>
        /// Batchmode entry: opens the scene, validates, logs "[Number Smash validation] VALID/INVALID ..." and exits non-zero on failure.
        /// </summary>
        public static void ValidateFromCommandLine()
        {
            int code = 0;
            try
            {
                EditorSceneManager.OpenScene(NSSceneBuilder.ScenePath, OpenSceneMode.Single);
                var report = Run(true);
                Debug.Log("[Number Smash validation] RESULT " + report.Summary);
                if (!report.Ok) code = 2;
            }
            catch (System.Exception e)
            {
                Debug.LogError("[Number Smash validation] FAILED: " + e);
                code = 1;
            }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static void Check(Report r, bool condition, string what)
        {
            if (condition) r.Passed.Add(what); else r.Errors.Add(what);
        }

        static List<T> All<T>() where T : Object
        {
            return new List<T>(Object.FindObjectsByType<T>(FindObjectsInactive.Include));
        }

        public static Report Run(bool log)
        {
            var r = new Report();
            ValidateLevelData(r);
            ValidateScene(r);
            if (log)
            {
                if (r.Ok) Debug.Log("[Number Smash validation] " + r.Full());
                else Debug.LogError("[Number Smash validation] " + r.Full());
            }
            return r;
        }

        // ------------------------------------------------------------------ data
        static void ValidateLevelData(Report r)
        {
            Check(r, NSTrackGeometry.StationCount * NSTrackGeometry.StationSpacing == NSTrackGeometry.Perimeter, "Perimeter = stations x spacing");
            bool labels = true;
            for (int i = 0; i < NSTrackGeometry.StationCount; i++)
                if (NSTrackGeometry.Label(i) != (int)System.Math.Round(i * NSTrackGeometry.StationSpacing) || NSTrackGeometry.StationForLabel(NSTrackGeometry.Label(i)) != i) labels = false;
            Check(r, labels, "Window labels are their positions in metres from START (0, 5 ... 75)");

            // exactly three levels with three walk tiers each; every walk's anchors sit on their stations and give the
            // expected outcome, and every measurement question's right option is that outcome
            Check(r, NSLevelData.LevelCount == 3 && NSLevelData.Level(3) != null && NSLevelData.Level(4) == null, "Exactly three levels");
            var bank = NSQuestionBank.Defaults();
            for (int l = 1; l <= NSLevelData.LevelCount; l++)
            {
                var variants = new HashSet<string>();
                for (int tier = 1; tier <= NSLevelData.TierCount; tier++)
                {
                    var def = NSLevelData.Level(l, tier, null);
                    variants.Add(def.VariantId);
                    var tracker = new NSJourneyTracker();
                    foreach (var part in def.Parts)
                    {
                        var t = part.Walk;
                        bool stepsOk = t.Steps != null && t.Steps.Length > 0 && t.Level == l && NSLevelData.TierOf(t.Id) == tier;
                        if (stepsOk)
                            foreach (var st in t.Steps)
                                if (!NSTrackGeometry.IsValidStation(st.StationId) || NSTrackGeometry.DistanceToStation(st.AnchorU, st.StationId) > 1e-9) stepsOk = false;
                        Check(r, stepsOk, t.Id + " (tier " + tier + "): every stop anchor is on its station");
                        // simulate the guided walk through the anchors (a continuing walk keeps the odometer) and compare
                        if (!t.Continues) tracker.Reset(t.StartU);
                        else stepsOk &= System.Math.Abs(tracker.U - t.StartU) < 1e-9;
                        foreach (var st in t.Steps) tracker.MoveTo(st.AnchorU);
                        var snap = tracker.Snapshot;
                        bool outcome = stepsOk && System.Math.Abs(snap.Distance - t.ExpectedDistance) < 1e-6
                                       && System.Math.Abs(snap.DisplacementX - t.ExpectedDisplacementX) < 1e-6
                                       && System.Math.Abs(snap.DisplacementZ - t.ExpectedDisplacementZ) < 1e-6;
                        foreach (var id in part.Questions)
                        {
                            var q = bank.Get(id);
                            outcome &= q != null && q.challenge == t.Id && q.difficulty == tier
                                       && System.Math.Abs(q.distance - snap.Distance) < 0.05 && System.Math.Abs(q.displacement - snap.DisplacementMagnitude) < 0.05;
                        }
                        Check(r, outcome, t.Id + ": walk gives distance " + t.ExpectedDistance + " m, displacement " +
                              NSDirectionUtil.Describe(t.ExpectedDisplacementX, t.ExpectedDisplacementZ) + ", as its questions say");
                    }
                    var missing = new List<string>();
                    foreach (var id in def.QuestionIds()) { var q = bank.Get(id); if (q == null || q.level != l) missing.Add(id); }
                    Check(r, missing.Count == 0, def.Title + " tier " + tier + ": every question is in the built-in bank" + (missing.Count > 0 ? " (missing " + string.Join(", ", missing) + ")" : ""));
                }
                Check(r, variants.Count == NSLevelData.TierCount, "Level " + l + ": three different walks (tiers 1-3)");
                int pool = 0;
                var difficulties = new HashSet<int>();
                foreach (var q in bank.Questions)
                    if (NSPlanLoader.IsConceptQuestion(bank, q.id, l)) { pool++; difficulties.Add(q.difficulty); }
                Check(r, pool >= 3 && difficulties.Count == 3 && NSPlanLoader.IsConceptQuestion(bank, NSLevelData.DefaultConceptQuestion[l - 1], l),
                    "Level " + l + ": concept question pool covers difficulty 1-3 and holds the default " + NSLevelData.DefaultConceptQuestion[l - 1]);
            }
            Check(r, NSDirectionUtil.Describe(10, 0) == "10 m West" && NSDirectionUtil.CompassWord(20, 20) == "South-West",
                "Compass convention: START -> window 20 runs West (window 10 = 10 m West, window 40 = South-West)");

            bool bankOk = bank.Questions.Count == NSQuestionBankDefaults.Create().Count;
            foreach (var q in NSQuestionBankDefaults.Create()) foreach (var e in NSQuestionBank.Errors(q)) { bankOk = false; r.Errors.Add("question bank: " + e); }
            Check(r, bankOk, "Built-in question bank is valid (" + bank.Questions.Count + " questions)");

            // StudentData's copy, when present, must match the game's ids
            string path = TeachingAndLearning.StudentData.StudentDataStore.BankPath(NSQuestionBank.ModuleKey);
            if (System.IO.File.Exists(path))
            {
                var file = TeachingAndLearning.StudentData.StudentDataStore.ReadJson<NSBankFile>(path);
                int bad = 0;
                if (file != null && file.questions != null)
                    foreach (var q in file.questions)
                    {
                        var d = bank.Get(q.id);
                        if (NSQuestionBank.Errors(q).Count > 0 || d == null || d.prompt != q.prompt || d.correct != q.correct
                            || string.Join("|", d.options) != string.Join("|", q.options) || d.level != q.level || d.difficulty != q.difficulty
                            || d.challenge != q.challenge || d.concept != q.concept || string.Join("|", d.optionFeedback) != string.Join("|", q.optionFeedback)) bad++;
                    }
                Check(r, file != null && file.questions != null && bad == 0 && file.questions.Count == bank.Questions.Count, "StudentData question bank matches the game (" + path + ")");
            }
            else r.Warnings.Add("No StudentData question bank at " + path + ": the game uses its built-in copy");
        }

        // ------------------------------------------------------------------ scene
        static void ValidateScene(Report r)
        {
            var scene = EditorSceneManager.GetActiveScene();
            Check(r, scene.path == NSSceneBuilder.ScenePath, "Active scene is " + NSSceneBuilder.ScenePath);

            var stations = All<NSStation>();
            Check(r, stations.Count == NSTrackGeometry.StationCount, "Exactly " + NSTrackGeometry.StationCount + " stations (found " + stations.Count + ")");
            var ids = new HashSet<int>();
            bool coordsOk = true, glassOk = true, unique = true;
            foreach (var st in stations)
            {
                if (!ids.Add(st.StationId)) unique = false;
                var expected = NSTrackGeometry.StationPosition(st.StationId);
                if ((st.transform.position - expected).sqrMagnitude > 1e-8f) { coordsOk = false; r.Errors.Add("Station " + st.StationId + " at " + st.transform.position + " expected " + expected); }
                var g = st.glass;
                if (g == null) { glassOk = false; r.Errors.Add("Station " + st.StationId + " has no window"); continue; }
                if (g.StationId != st.StationId) { glassOk = false; r.Errors.Add("Window id " + g.StationId + " under station " + st.StationId); }
                var col = g.hitCollider;
                if (col == null || !col.isTrigger || col.gameObject != g.gameObject) { glassOk = false; r.Errors.Add("Window " + g.StationId + " needs a trigger BoxCollider on its root"); }
                if (g.gameObject.layer != NSSceneBuilder.GlassLayer) { glassOk = false; r.Errors.Add("Window " + g.StationId + " is not on the Ignore Raycast layer"); }
                if (g.GetComponentInChildren<Rigidbody>(true) != null) { glassOk = false; r.Errors.Add("Window " + g.StationId + " must not have a rigidbody"); }
                if (g.GetComponentInChildren<XRBaseInteractable>(true) != null) { glassOk = false; r.Errors.Add("Window " + g.StationId + " must not be an XR interactable"); }
            }
            for (int i = 0; i < NSTrackGeometry.StationCount; i++) if (!ids.Contains(i)) unique = false;
            Check(r, unique, "Station IDs 0.." + (NSTrackGeometry.StationCount - 1) + " are unique and complete");
            Check(r, coordsOk, "Station anchors match the exact square coordinates");
            Check(r, glassOk, "Every window: matching id, trigger collider, Ignore Raycast layer, no rigidbody, not interactable");

            Check(r, All<Camera>().Count == 1, "Exactly one camera (found " + All<Camera>().Count + ")");
            Check(r, All<AudioListener>().Count == 1, "Exactly one AudioListener (found " + All<AudioListener>().Count + ")");
            Check(r, All<EventSystem>().Count == 1, "Exactly one EventSystem");
            Check(r, All<XRUIInputModule>().Count == 1, "EventSystem uses the XR UI Input Module");
            Check(r, All<XRInteractionManager>().Count == 1, "Exactly one XR Interaction Manager");
            Check(r, All<XROrigin>().Count == 1, "Exactly one XR Origin");

            foreach (var c in All<Canvas>())
            {
                bool ok = c.renderMode == RenderMode.WorldSpace && c.GetComponent<TrackedDeviceGraphicRaycaster>() != null;
                if (!ok) r.Errors.Add("Canvas '" + c.name + "' must be world space with a TrackedDeviceGraphicRaycaster");
            }
            r.Passed.Add("Canvases checked for world space + tracked raycaster");

            var sensors = All<NSControllerStrikeSensor>();
            int left = 0, right = 0;
            foreach (var s in sensors)
            {
                if (s.isLeft) left++; else right++;
                if (s.rigRoot == null || s.manager == null) r.Errors.Add("Strike sensor " + s.name + " missing rig root or manager");
                if (s.radius < 0.04f || s.radius > 0.12f) r.Warnings.Add("Strike sensor radius outside 0.06-0.10 m guidance: " + s.radius);
                if (s.tipOffset + s.gripExtension > 0.2f) r.Errors.Add("Smash pad reaches more than 0.2 m beyond the controller");
            }
            Check(r, left == 1 && right == 1, "One strike sensor per controller");

            var managers = All<NSGameManager>();
            Check(r, managers.Count == 1, "Exactly one NSGameManager");
            if (managers.Count == 1) CheckReferences(r, managers[0]);

            var pools = All<NSShardPool>();
            Check(r, pools.Count == 1 && pools[0].shardMesh != null && pools[0].shardMaterial != null, "Shard pool with mesh and material");
            Check(r, All<NSPortal>().Count == 1, "One portal");
            ValidateLayout(r, stations);
        }

        /// <summary>The checks that catch a stale or mis-laid scene: version stamp, labels, window stands, kiosk, HUD.</summary>
        static void ValidateLayout(Report r, List<NSStation> stations)
        {
            var stamps = All<NSSceneVersion>();
            Check(r, stamps.Count == 1 && stamps[0].builtVersion == NSSceneVersion.Current,
                "Scene version stamp is v" + NSSceneVersion.Current + (stamps.Count == 1 ? " (found v" + stamps[0].builtVersion + ")" : " (found " + stamps.Count + " stamps)"));

            // exactly one floor label per station, saying "<metres> m", lying flat
            int labels = 0;
            bool labelsOk = true;
            foreach (var st in stations)
            {
                var found = new List<TMPro.TextMeshPro>();
                foreach (var t in st.GetComponentsInChildren<TMPro.TextMeshPro>(true))
                    if (t.name == "Floor label") found.Add(t);
                labels += found.Count;
                if (found.Count != 1) { labelsOk = false; r.Errors.Add("Station " + st.StationId + " has " + found.Count + " floor labels"); continue; }
                string want = NSTrackGeometry.Label(st.StationId) + " m";
                if (found[0].text != want) { labelsOk = false; r.Errors.Add("Station " + st.StationId + " floor label '" + found[0].text + "' expected '" + want + "'"); }
                if (Vector3.Dot(found[0].transform.forward, Vector3.down) < 0.99f) { labelsOk = false; r.Errors.Add("Station " + st.StationId + " floor label is not lying flat face-up"); }
                if (Mathf.Abs(found[0].transform.position.y) > 0.05f) { labelsOk = false; r.Errors.Add("Station " + st.StationId + " floor label is not on the floor"); }
            }
            Check(r, labelsOk && labels == NSTrackGeometry.StationCount, "One flat floor label per station (\"15 m\"), " + labels + " total");

            // windows float: no stand/pad/column under them, bottom edge well clear of the floor, over the walkway, hover motion set up
            bool floatOk = true;
            foreach (var st in stations)
            {
                if (st.glass == null) { floatOk = false; continue; }
                if (st.transform.Find("Window stand") != null) { floatOk = false; r.Errors.Add("Station " + st.StationId + " still has a window stand (windows must float)"); }
                var g = st.glass.transform.position;
                if (Mathf.Abs(g.y - NSComfortOptions.StandingGlassHeight) > 0.05f) { floatOk = false; r.Errors.Add("Window " + st.StationId + " centre at " + g.y.ToString("0.00") + " m (expected " + NSComfortOptions.StandingGlassHeight + ")"); }
                if (g.y - NSStation.GlassHalfHeight - st.glass.bobAmplitude < 0.4f) { floatOk = false; r.Errors.Add("Window " + st.StationId + " bottom edge too close to the floor to read as floating"); }
                if (st.glass.visualRoot == null || st.glass.visualRoot == st.glass.transform) { floatOk = false; r.Errors.Add("Window " + st.StationId + " needs a separate visual child to bob"); }
                if (st.glass.bobAmplitude <= 0f || st.glass.bobAmplitude > 0.1f || st.glass.swayDegrees > 3f) { floatOk = false; r.Errors.Add("Window " + st.StationId + " hover motion out of range"); }
                var col = st.glass.hitCollider;
                if (col != null && col.size.y < 0.98f + 2f * st.glass.bobAmplitude - 0.001f) { floatOk = false; r.Errors.Add("Window " + st.StationId + " collider does not cover the bob range"); }
                float lateral = Vector3.Distance(new Vector3(g.x, 0f, g.z), NSTrackGeometry.StationPosition(st.StationId));
                if (lateral > NSTrackGeometry.LaneHalfWidth) { floatOk = false; r.Errors.Add("Window " + st.StationId + " floats off the walkway (" + lateral + " m from the centreline)"); }
            }
            Check(r, floatOk, "Every window floats at punch height over the walkway (no stand), gentle bob covered by its collider");

            // kiosk cards centred about 1.4 m above the floor, kiosk 2-3 m from the learner at START
            var kiosks = All<NSKiosk>();
            if (kiosks.Count == 1 && kiosks[0].root != null)
            {
                var k = kiosks[0];
                bool cardsOk = true;
                foreach (var c in k.root.GetComponentsInChildren<Canvas>(true))
                {
                    float y = c.transform.position.y - k.root.position.y;
                    if (Mathf.Abs(y - NSSceneBuilder.KioskCentreY) > 0.1f) { cardsOk = false; r.Errors.Add("Kiosk card '" + c.name + "' centred at " + y.ToString("0.00") + " m (expected ~" + NSSceneBuilder.KioskCentreY + ")"); }
                }
                Check(r, cardsOk, "Kiosk cards are centred at ~" + NSSceneBuilder.KioskCentreY + " m");
                var start = NSKiosk.PositionFor(0.0, 1, k.ahead, k.inward, 0f);
                float d = new Vector2(start.x, start.z).magnitude;
                Check(r, d >= 2f && d <= 3f, "Kiosk stands " + d.ToString("0.00") + " m from the learner at START (2-3 m)");
                Check(r, k.missionCanvas != null && k.dialog != null && k.dialog.buttons != null && k.dialog.buttons.Length == 4,
                    "Kiosk mission card shares its slot with the 4-option question panel");
            }
            else Check(r, false, "Exactly one question kiosk");

            // the pop-up: one, world-fixed (not in the head-following group), wired, closes ONLY on OK, re-showable
            var popups = All<NSInstructionPopup>();
            bool popupOk = popups.Count == 1;
            if (popupOk)
            {
                var p = popups[0];
                var problems = new List<string>();
                if (p.root == null || p.group == null || p.titleText == null || p.bodyText == null || p.taskText == null || p.taskGroup == null || p.okButton == null || p.okLabel == null)
                    problems.Add("missing root/canvas group/texts/task block/OK button");
                if (p.root != null && (p.root.GetComponent<Canvas>() == null || p.root.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>() == null))
                    problems.Add("window is not a world canvas with a tracked raycaster");
                if (p.GetComponentInParent<NSLazyFollow>(true) != null) problems.Add("it must not be head-locked (it is under the lazy-follow UI group)");
                if (p.root != null && p.root.gameObject == p.gameObject) problems.Add("component must sit on an always-active holder, not on the window it hides");
                if (p.root != null && p.root.Find("Panel/Timer track") != null) problems.Add("still has a timer bar (pop-ups stay until OK)");
                if (p.head == null) problems.Add("no head (eye camera) assigned");
                if (p.distance < 1.6f || p.distance > 2.0f) problems.Add("spawns " + p.distance + " m ahead (expected 1.6-2.0)");
                if (kiosks.Count == 1 && kiosks[0].popup != p) problems.Add("kiosk does not know the pop-up (two displays could compete)");
                var managers = All<NSGameManager>();
                if (managers.Count == 1 && managers[0].instructions != p) problems.Add("NSGameManager.instructions is not this pop-up");
                var pauses = All<NSPauseMenu>();
                if (pauses.Count != 1 || pauses[0].repeatButton == null) problems.Add("pause menu has no 'Repeat instructions' button");
                foreach (var e in problems) r.Errors.Add("Pop-up: " + e);
                popupOk = problems.Count == 0;
            }
            Check(r, popupOk, "Pop-up exists, is world-fixed and wired (OK button only, no timer, pause 'Repeat instructions')");

            // compass: START -> 20 (+X) is West; the plaza letters and the W <- -> E sign agree
            var arena = GameObject.Find("NumberSmash_Root/Arena");
            var centre = arena != null ? arena.transform.Find("Blocked centre (lawn + compass, scenery only)") : null;
            var west = centre != null ? centre.Find("Compass W") : null;
            var east = centre != null ? centre.Find("Compass E") : null;
            var sign = arena != null ? arena.transform.Find("Compass sign (W <- -> E)") : null;
            // the sign's text runs from W (world +X, the reader's left) to E: its local right points to world -X
            bool compassOk = west != null && east != null && west.position.x > east.position.x && sign != null
                             && Vector3.Dot(sign.right, Vector3.left) > 0.99f;
            Check(r, compassOk, "Compass plaza and the W <- -> E sign put West along START -> window 20 (+X)");

            // small HUD at the lower edge of the view
            var huds = All<NSHUD>();
            bool hudOk = huds.Count == 1;
            if (hudOk)
            {
                var t = huds[0].transform;
                hudOk = t.localScale.x <= 0.0007f && t.localPosition.y < -0.3f;
                if (!hudOk) r.Errors.Add("HUD is too big or too central (scale " + t.localScale.x + ", local y " + t.localPosition.y + ")");
            }
            Check(r, hudOk, "HUD is small and below the central view");
        }

        /// <summary>Every serialized UnityEngine.Object field on the manager must be assigned.</summary>
        static void CheckReferences(Report r, NSGameManager m)
        {
            bool ok = true;
            foreach (var f in typeof(NSGameManager).GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                if (typeof(Object).IsAssignableFrom(f.FieldType))
                {
                    var v = f.GetValue(m) as Object;
                    bool optional = f.Name == "infoBoard" || f.Name == "desktopControls";   // created at runtime when missing
                    if (v == null && optional) r.Warnings.Add("NSGameManager." + f.Name + " not in the scene yet (created at runtime; re-run Build Scene to save it)");
                    else if (v == null) { ok = false; r.Errors.Add("NSGameManager." + f.Name + " is not assigned"); }
                }
                else if (f.FieldType.IsArray && typeof(Object).IsAssignableFrom(f.FieldType.GetElementType()))
                {
                    var arr = f.GetValue(m) as System.Array;
                    if (arr == null || arr.Length == 0) { ok = false; r.Errors.Add("NSGameManager." + f.Name + " is empty"); continue; }
                    foreach (var e in arr) if (e as Object == null) { ok = false; r.Errors.Add("NSGameManager." + f.Name + " has an empty slot"); break; }
                }
            }
            Check(r, ok, "NSGameManager references are all assigned");
            if (m.stations != null && m.stations.Length == NSTrackGeometry.StationCount)
            {
                bool order = true;
                for (int i = 0; i < m.stations.Length; i++) if (m.stations[i] == null || m.stations[i].StationId != i) order = false;
                Check(r, order, "NSGameManager.stations[i] is station i");
            }
        }
    }
}
