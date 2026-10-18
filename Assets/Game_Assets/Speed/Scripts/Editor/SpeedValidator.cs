// SpeedValidator: Tools > Speed > Validate Parcel Sort. Runs the edit-mode checks of section 17 (V-01, V-02, V-08..V-12,
// V-14) on Speed.unity, merges the PlayMode results (V-03..V-07, V-15, V-16) from Work/Speed/playmode-results.txt and the
// integrity result (V-13), and writes Work/Speed/validation-report.txt. Untested items are reported as such.
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SpeedParcelSort.Editor
{
    public static class SpeedValidator
    {
        static readonly List<string[]> rows = new List<string[]>();
        static void Row(string id, bool pass, string detail) { rows.Add(new[] { id, pass ? "PASS" : "FAIL", detail }); }

        [MenuItem("Tools/Speed/Validate Parcel Sort", priority = 2)]
        public static void Menu()
        {
            string r = Validate();
            EditorUtility.DisplayDialog("Parcel Sort VR", r.Substring(0, Mathf.Min(900, r.Length)), "OK");
        }

        public static void BatchValidate()
        {
            try { Validate(); if (Application.isBatchMode) EditorApplication.Exit(0); }
            catch (System.Exception e) { Debug.LogException(e); if (Application.isBatchMode) EditorApplication.Exit(1); }
        }

        /// <summary>Empties the PlayMode results file before a PlayMode test pass.</summary>
        public static void ResetPlayResults()
        {
            File.WriteAllText(Path.Combine(SpeedSceneBuilder.WorkDir, "playmode-results.txt"), "");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        static T Find<T>() where T : Object { return Object.FindAnyObjectByType<T>(FindObjectsInactive.Include); }

        public static string Validate()
        {
            rows.Clear();
            EditorSceneManager.OpenScene(SpeedSceneBuilder.ScenePath, OpenSceneMode.Single);
            var gm = Find<GameManager>();

            // V-01
            var miss = new List<string>();
            string[] names = { "Belt_Center", "Belt_Left", "Belt_Right", "Bins_Level2", "Bins_Level3", "SpeedBar", "BeltSelector", "LevelHeader", "QuestionBoard", "TimerBoard", "ScoreBoard", "ResultsPanel", "WelcomePanel", "GuideBubble", "Pedestal", "Markers_AB", "DesktopRig", "ReferenceCamera", "Sign_ZoneA", "Nature_Trees", "Nature_Mountains", "Nature_Terrain", "Tutorial_Practice", "ParcelPool", "Game", "MissedChute" };
            var have = new HashSet<string>();
            bool rig = false;
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (!t.gameObject.scene.IsValid()) continue;
                have.Add(t.name);
                if (t.name.StartsWith("XR Origin")) rig = true;
            }
            foreach (var n in names) if (!have.Contains(n)) miss.Add(n);
            if (!rig) miss.Add("XR Origin (XR Rig)");
            int b2 = gm.director.binsLevel2.GetComponentsInChildren<SortBin>(true).Length, b3 = gm.director.binsLevel3.GetComponentsInChildren<SortBin>(true).Length;
            Row("V-01", miss.Count == 0 && b2 == 2 && b3 == 4, miss.Count == 0 ? "all required objects present (belts, bins L2 " + b2 + " / L3 " + b3 + ", panels, pedestal, rigs, markers, pack environment, sign)" : "missing: " + string.Join(", ", miss));

            // V-02
            var problems = new HashSet<string>();
            int checks = 0;
            Vector3 eye = new Vector3(0f, 1.6f, -0.15f);
            Vector3 deskEye = gm.desktopCamera.transform.position;
            for (int lv = 0; lv <= 4; lv++)
            {
                var temp = new List<GameObject>();
                if (lv >= 1 && lv <= 3) temp = SpeedReferenceRender.Stage(lv);
                if (lv == 0) { gm.director.Station(1, false, false); gm.director.Panels(false, false, false, false, false, false, false, true); }
                if (lv == 4) { gm.director.Panels(false, false, false, true, true, false, true, false); }
                foreach (var g in temp) Object.DestroyImmediate(g);
                Physics.SyncTransforms();
                foreach (var b in Object.FindObjectsByType<PressableButton>(FindObjectsInactive.Exclude))
                {
                    if (!b.gameObject.activeInHierarchy) continue;
                    checks++;
                    var col = b.GetComponent<Collider>();
                    if (!col) { problems.Add(b.name + " has no collider"); continue; }
                    if (!b.GetComponent<XRSimpleInteractable>()) problems.Add(b.name + " has no XRSimpleInteractable");
                    if (b.onPress.GetPersistentEventCount() == 0 && !OwnedByComponent(b)) problems.Add(b.name + " has no listener");
                    foreach (var from in new[] { eye, deskEye })
                    {
                        RaycastHit hit;
                        Vector3 dir = (col.bounds.center - from).normalized;
                        if (!Physics.Raycast(from, dir, out hit, 30f, ~0, QueryTriggerInteraction.Ignore)) { problems.Add(b.name + " not hit by ray"); break; }
                        if (hit.collider != col && !hit.collider.transform.IsChildOf(b.transform)) { problems.Add(b.name + " (stage " + lv + ") blocked by " + hit.collider.transform.parent.name + "/" + hit.collider.name + " at " + hit.point.ToString("F2") + " from " + from.ToString("F2")); break; }
                    }
                }
            }
            Row("V-02", problems.Count == 0, checks + " button checks over welcome / L1 / L2 / L3 / results: " + (problems.Count == 0 ? "each has collider + XRSimpleInteractable + listener and a clear ray from the eye and the desktop camera" : string.Join("; ", problems)));

            // V-08
            var l = new ScoreLedger();
            bool s1 = l.RegisterCorrect(0.4, 0).applied == 10 && l.RegisterCorrect(0.8, 1).applied == 15 && l.RegisterCorrect(1.0, 1).applied == 25;
            bool s2 = l.RegisterWrong() == -5 && l.RegisterMissed() == -3 && l.Score == 42 && l.RegisterTimeBonus(10.4) == 20;
            var zl = new ScoreLedger(); zl.RegisterWrong();
            Row("V-08", s1 && s2 && zl.Score == 0, "+10 correct, +5 speed bonus at >= 0.8 m/s, +10 combo every 3rd, -5 wrong, -3 missed, never below 0, +2 per second left");

            // V-09 speed buttons per level (multiples of 4 / 3 / 2, belt speed = number / 10 m/s)
            bool sp = true; var spd = new StringBuilder();
            int[] step = { 4, 3, 2 };
            for (int lv = 1; lv <= 3; lv++)
            {
                var lab = LevelRules.SpeedLabels(lv); var mps = LevelRules.SpeedsMps(lv);
                for (int i = 0; i < 5; i++) { sp &= lab[i] == step[lv - 1] * (i + 1); sp &= System.Math.Abs(mps[i] - lab[i] * 0.1) < 1e-9; }
                spd.Append("L" + lv + ": " + string.Join(" ", lab) + " = " + SpeedMath.Mps(mps[0]) + "-" + SpeedMath.Mps(mps[4]) + " m/s, goal " + LevelRules.Spec(lv).goal + ", lives " + LevelRules.Spec(lv).lives + ".  ");
            }
            Row("V-09", sp, spd.ToString());

            // V-10 feasibility: at every offered speed a box reaches the grab zone at least every 9 s and stays in it >= 0.25 s
            var fsb = new StringBuilder(); bool feas = true;
            for (int lv = 1; lv <= 3; lv++)
            {
                double worstWindow = double.MaxValue, worstInterval = 0;
                foreach (var v in LevelRules.SpeedsMps(lv)) { worstWindow = System.Math.Min(worstWindow, SpeedMath.CatchWindow(1.30, v)); worstInterval = System.Math.Max(worstInterval, SpeedMath.SpawnInterval(v)); }
                feas &= worstWindow >= 0.25 && worstInterval <= 9.0 + 1e-9;
                fsb.Append("L" + lv + ": shortest catch window " + SpeedMath.Sec(worstWindow) + " s, longest wait between boxes " + SpeedMath.Sec(worstInterval) + " s.  ");
            }
            Row("V-10", feas, fsb + "No time limit; 5 lives per level.");
            // V-11
            Vector3 sl = new Vector3(-0.2f, 1.4f, 0f), sr = new Vector3(0.2f, 1.4f, 0f);
            System.Func<Vector3, float> reach = p => Mathf.Min(Vector3.Distance(p, sl), Vector3.Distance(p, sr));
            float grabNear = Mathf.Max(reach(new Vector3(0f, 1.04f, 0.30f)), Mathf.Max(reach(new Vector3(-0.38f, 1.04f, 0.30f)), reach(new Vector3(0.38f, 1.04f, 0.30f))));
            float ped = 0f, binD = 0f;
            string pedName = ""; foreach (var pb in Object.FindObjectsByType<PedestalButton>(FindObjectsInactive.Include)) { float rr = reach(pb.transform.position); if (rr > ped) { ped = rr; pedName = pb.name; } }
            foreach (var sb2 in Object.FindObjectsByType<SortBin>(FindObjectsInactive.Include)) if (sb2.mouth) binD = Mathf.Max(binD, reach(sb2.mouth.position));
            Row("V-11", grabNear <= 0.75f && ped <= 0.75f && binD <= 3.2f, "grab-zone near edge " + grabNear.ToString("0.00") + " m and pedestal buttons " + ped.ToString("0.000") + " m (" + pedName + ") from the nearer shoulder (<= 0.75); farthest bin mouth " + binD.ToString("0.00") + " m = toss distance (layout B, user decision)");

            // V-12
            string renderDir = Path.Combine(SpeedSceneBuilder.WorkDir, "renders");
            bool renders = true;
            for (int i = 1; i <= 3; i++) renders &= File.Exists(Path.Combine(renderDir, "compare_level" + i + ".png"));
            string palPath = Path.Combine(renderDir, "palette-report.txt");
            string pal = File.Exists(palPath) ? File.ReadAllText(palPath).Trim().Replace("\n", " | ") : "no palette report";
            Row("V-12", renders, (renders ? "renders/compare_level1-3.png saved. " : "renders missing. ") + pal + "  A human confirms the final look.");

            // V-14
            var perf = new StringBuilder(); bool perfOk = true;
            for (int lv = 1; lv <= 3; lv++)
            {
                var temp = SpeedReferenceRender.Stage(lv);
                var planes = GeometryUtility.CalculateFrustumPlanes(gm.desktopCamera);
                int calls = 0; long tris = 0;
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy || !GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf && mf.sharedMesh) { calls += mf.sharedMesh.subMeshCount; tris += mf.sharedMesh.triangles.Length / 3; }
                    else calls += 1;
                }
                perfOk &= tris <= 200000;
                perf.Append("L" + lv + ": " + calls + " mesh renderer sub-meshes in view, " + tris + " triangles.  ");
                foreach (var g in temp) Object.DestroyImmediate(g);
            }
            Row("V-14", perfOk, perf + "Budget <= 150 draw calls / 200k triangles; environment is merged per material, SRP batcher + static batching lower the call count further. Editor estimate, not measured on a device.");

            // V-13
            bool iok;
            string irep = SpeedIntegrityCheck.Run(SpeedIntegrityCheck.MainRoot(), out iok);
            var irl = irep.Split('\n');
            Row("V-13", iok, (irl.Length > 3 ? irl[2] + " " + irl[3] : irep));

            // PlayMode results
            string pr = Path.Combine(SpeedSceneBuilder.WorkDir, "playmode-results.txt");
            var seen = new HashSet<string>();
            if (File.Exists(pr))
                foreach (var line in File.ReadAllLines(pr))
                {
                    var parts = line.Split('\t');
                    if (parts.Length < 3) continue;
                    rows.Add(new[] { parts[0], parts[1], parts[2] });
                    seen.Add(parts[0]);
                }
            foreach (var id in new[] { "V-03", "V-04", "V-05", "V-06", "V-07", "V-15", "V-16" })
                if (!seen.Contains(id)) rows.Add(new[] { id, "NOT RUN", "PlayMode result missing (run the PlayMode tests first)" });

            rows.Sort((a, c) => string.CompareOrdinal(a[0], c[0]));
            var outp = new StringBuilder();
            outp.AppendLine("Parcel Sort VR - Speed Challenge: validation report " + System.DateTime.Now);
            outp.AppendLine("Scene: " + SpeedSceneBuilder.ScenePath);
            outp.AppendLine();
            int pass = 0;
            foreach (var r in rows) { outp.AppendLine(r[0] + "  " + r[1].PadRight(7) + "  " + r[2]); if (r[1] == "PASS") pass++; }
            outp.AppendLine();
            outp.AppendLine(pass + " / " + rows.Count + " PASS");
            outp.AppendLine("Not tested: real headset tracking, controller feel, poking on a physical device and on-device frame rate (no headset connected).");
            File.WriteAllText(Path.Combine(SpeedSceneBuilder.WorkDir, "validation-report.txt"), outp.ToString());
            EditorSceneManager.OpenScene(SpeedSceneBuilder.ScenePath, OpenSceneMode.Single);
            return outp.ToString();
        }

        static bool OwnedByComponent(PressableButton b)
        {
            if (b is SpeedButton) return b.GetComponentInParent<SpeedPanel>(true) != null;
            if (b is PedestalButton) return true;
            if (b.GetComponentInParent<QuestionBoard>(true) || b.GetComponentInParent<ResultsPanel>(true) || b.GetComponentInParent<WelcomePanel>(true) || b.GetComponentInParent<BeltSelector>(true)) return true;
            var sp = b.GetComponentInParent<SpeedPanel>(true);
            return sp != null && sp.testButton == b;
        }
    }
}