using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace DistanceDisplacement.Editor
{
    /// <summary>Tools/Distance And Displacement/3. Validate: logs PASS/FAIL for every done-criterion to Work/DistanceDisplacement/validation.log.</summary>
    public static class DDValidation
    {
        const string LogPath = DDSceneBuilder.WorkPath + "/validation.log";
        static readonly List<string> lines = new List<string>();
        static int fails;
        static int errorsSeen;

        static void Pass(string m) { lines.Add("PASS  " + m); }
        static void Fail(string m) { lines.Add("FAIL  " + m); fails++; }
        static void Check(bool ok, string m) { if (ok) Pass(m); else Fail(m); }
        static void Info(string m) { lines.Add("      " + m); }

        [MenuItem("Tools/Distance And Displacement/3. Validate", priority = 3)]
        public static void ValidateMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            RunEditChecks();
            EditorUtility.DisplayDialog("Distance And Displacement", (fails == 0 ? "All edit-mode checks PASS." : fails + " check(s) FAILED.") + "\nSee " + LogPath + "\nUse '3b. Play-through check' for the state machine run.", "OK");
        }

        public static void BatchValidate()
        {
            try { RunEditChecks(); EditorApplication.Exit(fails == 0 ? 0 : 2); }
            catch (Exception e) { File.WriteAllText(DDSceneBuilder.WorkPath + "/validate-error.txt", e.ToString()); EditorApplication.Exit(1); }
        }

        static void OnLog(string msg, string stack, LogType type) { if (type == LogType.Error || type == LogType.Exception) { errorsSeen++; lines.Add("      console error: " + msg); } }

        public static void RunEditChecks()
        {
            lines.Clear(); fails = 0; errorsSeen = 0;
            Application.logMessageReceived += OnLog;
            try
            {
                lines.Add("Distance And Displacement validation " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                var scene = EditorSceneManager.OpenScene(DDSceneBuilder.ScenePath);
                Check(scene.IsValid(), "Scene opens: " + DDSceneBuilder.ScenePath);
                SceneContents();
                PathChecks();
                MarkerChecks();
                SimulatedWalks();
                QuestionChecks();
                PerformanceChecks();
                NoChangeChecks();
                Check(errorsSeen == 0, "No console errors during validation (" + errorsSeen + ")");
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
                lines.Add(fails == 0 ? "RESULT: ALL PASS" : "RESULT: " + fails + " FAIL");
                Directory.CreateDirectory(DDSceneBuilder.WorkPath);
                File.WriteAllLines(LogPath, lines);
                Debug.Log("[DD validate] " + string.Join("\n", lines));
            }
        }

        static void SceneContents()
        {
            int missing = 0, pink = 0;
            var roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var root in roots)
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                    var r = t.GetComponent<Renderer>();
                    if (r == null) continue;
                    foreach (var m in r.sharedMaterials)
                        if (m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader" || !m.shader.isSupported) { pink++; if (pink < 6) Info("bad material on " + t.name); }
                }
            Check(missing == 0, "No missing scripts (" + missing + ")");
            Check(pink == 0, "No missing/pink materials (" + pink + ")");
            var game = UnityEngine.Object.FindAnyObjectByType<DDGameManager>(FindObjectsInactive.Include);
            Check(game != null && game.levels.Length == 3 && game.levels.All(l => l != null), "Game manager with 3 level data assets");
            Check(game != null && game.signpostArrows.Length == 3 && game.signpostArrows.All(a => a != null && a.GetComponent<Collider>() != null), "Signpost arrows A/B/C are selectable");
            Check(UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None).All(c => c.renderMode == RenderMode.WorldSpace), "No screen-space UI (VR-safe)");
        }

        static DDPath P(string id) => UnityEngine.Object.FindObjectsByType<DDPath>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(p => p.pathId == id);

        static void PathChecks()
        {
            foreach (var (id, len) in new[] { ("L1_A", 20f), ("L1_B", 15f), ("L1_C", 25f), ("L2_Detour", 20f), ("L3_Out", 20f), ("L3_Return", 20f) })
            {
                var p = P(id);
                if (p == null) { Fail("Path " + id + " exists"); continue; }
                p.Rebuild();
                Check(Mathf.Abs(p.Length - len) <= 0.05f, "Path " + id + " length " + p.Length.ToString("0.000") + " m (target " + len + " +/- 0.05)");
            }
            var a = P("L1_A"); var b = P("L1_B"); var c = P("L1_C");
            bool shared = (a.Start - b.Start).magnitude < 0.01f && (c.Start - b.Start).magnitude < 0.01f && (a.End - b.End).magnitude < 0.01f && (c.End - b.End).magnitude < 0.01f;
            Check(shared, "A, B, C share start S1 and end E1");
            foreach (var p in new[] { a, b, c }) Check(Mathf.Abs((p.End - p.Start).magnitude - 15f) <= 0.05f, "Path " + p.letter + " displacement " + (p.End - p.Start).magnitude.ToString("0.000") + " m (15)");
            Check(b.Length < a.Length && a.Length < c.Length, "B < A < C");
            var l2 = P("L2_Detour");
            Check(Mathf.Abs((l2.End - l2.Start).magnitude - 12f) <= 0.05f, "Level 2 end displacement " + (l2.End - l2.Start).magnitude.ToString("0.000") + " m (12)");
            var back = P("L3_Return");
            Check((back.End - P("L3_Out").Start).magnitude < 0.01f && Mathf.Approximately(back.arcOffset, 20f), "Level 3 return path ends at home and continues at 20 m");
        }

        static void MarkerChecks()
        {
            foreach (var s in UnityEngine.Object.FindObjectsByType<PathMarkerSpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var p = s.path; p.Rebuild();
                bool ok = s.markers.Count > 0;
                foreach (var m in s.markers)
                {
                    float arc = p.Project(m.transform.position, out _) + p.arcOffset;
                    if (Mathf.Abs(arc - m.arcValue) > 0.05f || Mathf.Abs(m.arcValue / 5f - Mathf.Round(m.arcValue / 5f)) > 0.001f) { ok = false; Info(p.pathId + " stone " + m.arcValue + " sits at arc " + arc.ToString("0.000")); }
                }
                Check(ok, "Stones on " + p.pathId + " at arc multiples of 5 m: " + string.Join(", ", s.markers.Select(m => m.arcValue)));
            }
            var ret = UnityEngine.Object.FindObjectsByType<PathMarkerSpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(s => s.path.pathId == "L3_Return");
            Check(ret != null && ret.markers.Select(m => m.arcValue).SequenceEqual(new[] { 25f, 30f, 35f, 40f }), "Level 3 return stones are 25, 30, 35, 40");
        }

        /// <summary>A scripted head walks each path at 1.4 m/s (72 Hz) with head-bob and tracking jitter; the trackers must ignore both.</summary>
        static (float distance, float displacement, bool monotonic) Walk(Vector3 start, params DDPath[] legs)
        {
            var go = new GameObject("validation walker");
            try
            {
                var odo = go.AddComponent<OdometerTracker>();
                var disp = go.AddComponent<DisplacementTracker>();
                var rng = new System.Random(1);
                Vector3 Head(Vector3 p, float t) => p + new Vector3((float)(rng.NextDouble() - 0.5) * 0.008f, 1.6f + Mathf.Sin(t * 11f) * 0.03f, (float)(rng.NextDouble() - 0.5) * 0.008f);
                odo.Begin(Head(start, 0f)); disp.start = start;
                float last = 0f, t = 0f; bool mono = true;
                foreach (var leg in legs)
                    for (float s = 0f; ; s += 1.4f / 72f)
                    {
                        bool end = s >= leg.Length;
                        var h = Head(leg.PointAt(Mathf.Min(s, leg.Length)), t += 1f / 72f);
                        odo.Feed(h); disp.Measure(h);
                        if (odo.Distance < last) mono = false; last = odo.Distance;
                        if (end) break;
                    }
                return (odo.Distance, disp.Magnitude, mono);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        static void SimulatedWalks()
        {
            foreach (var id in new[] { "L1_A", "L1_B", "L1_C" })
            {
                var p = P(id); var r = Walk(p.Start, p);
                Check(Mathf.Abs(r.distance - p.Length) <= 0.3f && Mathf.Abs(r.displacement - 15f) <= 0.1f && r.monotonic, "Simulated walk " + id + ": distance " + r.distance.ToString("0.00") + ", displacement " + r.displacement.ToString("0.00"));
            }
            var l2 = P("L2_Detour"); var w2 = Walk(l2.Start, l2);
            Check(Mathf.Abs(w2.distance - 20f) <= 0.3f && Mathf.Abs(w2.displacement - 12f) <= 0.1f && w2.monotonic, "Simulated walk L2: distance " + w2.distance.ToString("0.00") + " (20 +/- 0.3), displacement " + w2.displacement.ToString("0.00") + " (12 +/- 0.1), never decreases");
            var o = P("L3_Out"); var w3 = Walk(o.Start, o, P("L3_Return"));
            Check(Mathf.Abs(w3.distance - 40f) <= 0.5f && Mathf.Abs(w3.displacement) <= 0.1f && w3.monotonic, "Simulated walk L3: distance " + w3.distance.ToString("0.00") + " (40 +/- 0.5), displacement " + w3.displacement.ToString("0.00") + " (0 +/- 0.1), never decreases");
        }

        static void QuestionChecks()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<DDGameManager>(FindObjectsInactive.Include);
            foreach (var q in game.levels.SelectMany(l => l.questions))
            {
                string problem = q.Problem();
                Check(problem == null, "Question " + q.questionId + " has exactly one correct answer (" + q.options[Mathf.Clamp(q.correctIndex, 0, q.options.Length - 1)] + ")" + (problem != null ? ": " + problem : ""));
            }
            var reach = DDGameFlow.Reachable();
            var all = Enum.GetValues(typeof(DDGameState)).Cast<DDGameState>().ToList();
            Check(all.All(reach.Contains), "Every state is reachable in the transition table (" + reach.Count + "/" + all.Count + ")");
            if (File.Exists(DDSceneBuilder.WorkPath + "/play-validation.log"))
                foreach (var l in File.ReadAllLines(DDSceneBuilder.WorkPath + "/play-validation.log").Where(l => l.StartsWith("PASS") || l.StartsWith("FAIL"))) Info("play-through: " + l);
        }

        static void PerformanceChecks()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<DDGameManager>(FindObjectsInactive.Include);
            var cam = game.head.GetComponent<Camera>();
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            long tris = 0; int draws = 0; float tanHalf = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            var counted = new HashSet<Renderer>();
            foreach (var group in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None))
            {
                var lods = group.GetLODs();
                float size = group.size * group.transform.lossyScale.x;
                float dist = Vector3.Distance(cam.transform.position, group.transform.TransformPoint(group.localReferencePoint));
                float rel = size / (2f * Mathf.Max(0.01f, dist) * tanHalf);
                int chosen = -1;
                for (int i = 0; i < lods.Length; i++) if (rel >= lods[i].screenRelativeTransitionHeight) { chosen = i; break; }
                for (int i = 0; i < lods.Length; i++) foreach (var r in lods[i].renderers) if (r != null) { counted.Add(r); if (i == chosen && GeometryUtility.TestPlanesAABB(planes, r.bounds)) Add(r, ref tris, ref draws); }
            }
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (!counted.Contains(r) && r.enabled && r.gameObject.activeInHierarchy && ((cam.cullingMask >> r.gameObject.layer) & 1) == 1 && GeometryUtility.TestPlanesAABB(planes, r.bounds)) Add(r, ref tris, ref draws);
            Check(tris <= 500000, "Start-pose triangles " + tris + " (<= 500k)");
            Check(draws <= 150, "Start-pose draw calls (renderer x submesh, before batching) " + draws + " (<= 150)");
            int realtime = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.enabled && l.lightmapBakeType != LightmapBakeType.Baked);
            Check(realtime == 1, "One realtime light (" + realtime + ")");
            int lodGroups = UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Length;
            Info("LODGroups in scene: " + lodGroups);
        }

        static void Add(Renderer r, ref long tris, ref int draws)
        {
            Mesh m = r is MeshRenderer ? r.GetComponent<MeshFilter>()?.sharedMesh : null;
            if (m != null) { tris += DDMeshTools.TriangleCount(m); draws += m.subMeshCount; }
            else draws += 1;
        }

        static void NoChangeChecks()
        {
            string before = DDSceneBuilder.WorkPath + "/hashes-before.json";
            if (!File.Exists(before)) { Info("NO-CHANGE CHECK skipped (no hashes-before.json in this project copy)"); return; }
            var json = File.ReadAllText(before);
            var exts = new HashSet<string> { ".cs", ".unity", ".prefab", ".asset", ".mat" };
            var now = new Dictionary<string, string>();
            var present = new HashSet<string>();
            using (var sha = SHA256.Create())
                foreach (var file in Directory.GetFiles("Assets", "*", SearchOption.AllDirectories))
                {
                    var path = file.Replace('\\', '/');
                    if (!exts.Contains(Path.GetExtension(path).ToLowerInvariant()) || path.StartsWith(DDSceneBuilder.Root + "/") || path == DDSceneBuilder.ScenePath) continue;
                    string h = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
                    now[path] = h; present.Add(h);
                }
            int total = 0, same = 0, moved = 0, changed = 0;
            foreach (Match m in Regex.Matches(json, "\"([^\"]+)\":\\s*\"([0-9a-f]{64})\""))
            {
                total++;
                string path = m.Groups[1].Value.Replace("\\/", "/"), h = m.Groups[2].Value;
                if (now.TryGetValue(path, out var cur) && cur == h) same++;
                else if (present.Contains(h)) moved++;
                else { changed++; if (changed < 12) Info("differs or missing: " + path); }
            }
            Info("Pre-existing files: " + total + " (" + same + " unchanged in place, " + moved + " identical content at a new path)");
            Check(total > 0 && changed == 0, "NO-CHANGE CHECK: " + changed + " of " + total + " pre-existing files differ" + (changed > 0 ? " (compare with git status before this work: files the user edited also count)" : ""));
        }
        // ------------------------------------------------------------------ play-through (all states, scripted bot)
        const string PlayLog = DDSceneBuilder.WorkPath + "/play-validation.log";
        static DDGameManager game;
        static double deadline;
        static int routeChoices, bonusTaken;
        static readonly List<string> play = new List<string>();
        static bool previousOptionsEnabled; static EnterPlayModeOptions previousOptions;
        static bool started; static List<DDGameState> snapVisited = new List<DDGameState>(); static List<string> snapIllegal = new List<string>(); static string snapScore = ""; static float snapDrop;
        static float l2Distance = -1, l2Displacement = -1, l3Distance = -1, l3Displacement = -1, l2Odo = -1, l3Odo = -1;

        [MenuItem("Tools/Distance And Displacement/3b. Play-through check", priority = 4)]
        public static void PlayMenu() { BatchPlayChecks(); }

        public static void BatchPlayChecks()
        {
            if ((Environment.GetEnvironmentVariable("DD_EXPERIMENT") ?? "").Contains("empty")) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); else EditorSceneManager.OpenScene(DDSceneBuilder.ScenePath);
            var bot = new GameObject("DD Test Bot (validation only)").AddComponent<DDTestBot>();
            bot.reportPath = PlayLog;
            bot.quitWhenDone = false;
            string exp = Environment.GetEnvironmentVariable("DD_EXPERIMENT") ?? "";
            if (exp.Contains("nocam")) foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) c.enabled = false;
            if (exp.Contains("novol")) foreach (var v in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Include)) v.enabled = false;
            if (exp.Contains("noxr")) foreach (var x in UnityEngine.Object.FindObjectsByType<DDXRRigSetup>(FindObjectsInactive.Include)) x.enabled = false;
            if (exp.Contains("nogame")) foreach (var g in UnityEngine.Object.FindObjectsByType<DDGameManager>(FindObjectsInactive.Include)) g.enabled = false;
            if (exp.Contains("norig")) foreach (var x in UnityEngine.Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>(FindObjectsInactive.Include)) x.gameObject.SetActive(false);
            Debug.Log("[DD bot] experiment '" + exp + "'");
            DDTestBot.Finished = false; DDTestBot.AnyFail = false;
            botPrevEnabled = EditorSettings.enterPlayModeOptionsEnabled; botPrevOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            botDeadline = EditorApplication.timeSinceStartup + 1200;
            botPlayed = false;
            EditorApplication.update += KeepAlive;
            EditorApplication.isPlaying = true;
        }

        static bool botPrevEnabled, botPlayed; static EnterPlayModeOptions botPrevOptions; static double botDeadline;

        /// <summary>Keeps the batch editor ticking while the bot plays, then stops Play Mode and exits.</summary>
        static void KeepAlive()
        {
            if (EditorApplication.isPlaying) botPlayed = true;
            if (EditorApplication.isPlaying && (DDTestBot.Finished || EditorApplication.timeSinceStartup > botDeadline)) { EditorApplication.isPlaying = false; return; }
            if (!botPlayed || EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorApplication.update -= KeepAlive;
            EditorSettings.enterPlayModeOptionsEnabled = botPrevEnabled; EditorSettings.enterPlayModeOptions = botPrevOptions;
            if (!DDTestBot.Finished) File.WriteAllText(PlayLog, "FAIL  play-through did not finish (timeout)");
            if (Application.isBatchMode) EditorApplication.Exit(DDTestBot.Finished && !DDTestBot.AnyFail ? 0 : 2);
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying) { if (started || EditorApplication.timeSinceStartup > deadline) Finish(); return; }
            if (game == null)
            {
                game = UnityEngine.Object.FindAnyObjectByType<DDGameManager>();
                if (game == null) return;
                started = true; game.autoWalk = true; game.fastWaits = true; Time.timeScale = 5f;
                Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) play.Add("      error: " + m); };
            }
            if (game.State == DDGameState.L2_Result && l2Distance < 0) { l2Distance = game.hud.ShownDistance; l2Displacement = game.hud.ShownDisplacement; l2Odo = game.LastWalkOdometer; }
            if (game.State == DDGameState.L3_Result && l3Distance < 0) { l3Distance = game.hud.ShownDistance; l3Displacement = game.hud.ShownDisplacement; l3Odo = game.LastWalkOdometer; }
            Snapshot();
            if (EditorApplication.timeSinceStartup > deadline) { play.Add("FAIL  timed out in state " + game.State); EditorApplication.isPlaying = false; return; }
            if (!game.WaitingForInput) return;
            var e = game.Expected;
            if (e.Contains("replaygame")) { EditorApplication.isPlaying = false; return; }
            if (e.Contains("route")) { game.Command("route", 0); routeChoices++; return; }    // predicts A (wrong) on purpose to exercise feedback
            if (e.Contains("answer"))
            {
                var q = game.board.Current;
                int choice = q.questionId == "Q_L2_Displacement" ? 0 : q.correctIndex;   // one wrong answer to test the explanation path
                game.Command("answer", choice); return;
            }
            if (e.Contains("bonus") && bonusTaken == 0) { bonusTaken++; game.Command("bonus"); return; }
            if (e.Contains("next")) { game.Command("next"); return; }
            if (e.Contains("continue")) { game.Command("continue"); return; }
        }

        static void Snapshot()
        {
            snapVisited = game.visited.ToList(); snapIllegal = game.illegalTransitions.ToList(); snapDrop = game.MaxShownDistanceDrop;
            snapScore = "Final score " + game.score.Total + " (L1 " + game.score.score[0] + "/" + game.score.maximum[0] + ", L2 " + game.score.score[1] + "/" + game.score.maximum[1] + ", L3 " + game.score.score[2] + "/" + game.score.maximum[2] + ")";
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            Time.timeScale = 1f;
            EditorSettings.enterPlayModeOptionsEnabled = previousOptionsEnabled; EditorSettings.enterPlayModeOptions = previousOptions;
            var lines2 = new List<string> { "Play-through " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") };
            void C(bool ok, string m) => lines2.Add((ok ? "PASS  " : "FAIL  ") + m);
            var visited = new HashSet<DDGameState>(snapVisited);
            var all = Enum.GetValues(typeof(DDGameState)).Cast<DDGameState>().ToList();
            C(all.All(visited.Contains), "All states visited in play: " + visited.Count + "/" + all.Count + (all.All(visited.Contains) ? "" : " missing " + string.Join(",", all.Where(s => !visited.Contains(s)))));
            C(started && snapIllegal.Count == 0, "No illegal transitions" + (snapIllegal.Count > 0 ? ": " + string.Join("; ", snapIllegal) : ""));
            C(Mathf.Abs(l2Distance - 20f) < 0.05f && Mathf.Abs(l2Displacement - 12f) < 0.05f, "Level 2 arrival HUD: distance " + l2Distance + " m, displacement " + l2Displacement + " m");
            C(Mathf.Abs(l2Odo - 20f) <= 0.3f, "Level 2 odometer (auto-walk) " + l2Odo.ToString("0.00") + " m (20 +/- 0.3)");
            C(Mathf.Abs(l3Distance - 40f) < 0.05f && Mathf.Abs(l3Displacement) < 0.05f, "Level 3 result HUD: distance " + l3Distance + " m, displacement " + l3Displacement + " m");
            C(Mathf.Abs(l3Odo - 40f) <= 0.5f, "Level 3 odometer (auto-walk) " + l3Odo.ToString("0.00") + " m (40 +/- 0.5)");
            C(started && snapDrop <= 0f, "Shown distance never decreased");
            if (game != null) lines2.Add("      Final score " + game.score.Total + " (L1 " + game.score.score[0] + "/" + game.score.maximum[0] + ", L2 " + game.score.score[1] + "/" + game.score.maximum[1] + ", L3 " + game.score.score[2] + "/" + game.score.maximum[2] + ")");
            lines2.AddRange(play);
            File.WriteAllLines(PlayLog, lines2);
            Debug.Log("[DD play] " + string.Join("\n", lines2));
            if (Application.isBatchMode) EditorApplication.Exit(lines2.Any(l => l.StartsWith("FAIL")) ? 2 : 0);
        }
    }
}











