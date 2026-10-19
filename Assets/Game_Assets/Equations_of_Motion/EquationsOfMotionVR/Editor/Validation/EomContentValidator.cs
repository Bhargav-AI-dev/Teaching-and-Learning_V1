using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Content + scene contract checks. Every check is recorded as PASS/FAIL with a reason.</summary>
    public static class EomContentValidator
    {
        public sealed class Result
        {
            public readonly List<string> Lines = new List<string>();
            public int Pass, Fail;
            public void Check(bool ok, string what) { if (ok) Pass++; else Fail++; Lines.Add((ok ? "PASS  " : "FAIL  ") + what); }
            public bool Ok { get { return Fail == 0; } }
        }

        static bool Near(double a, double b) { return System.Math.Abs(a - b) < 1e-9; }

        public static void CheckContent(EomGameConfig cfg, Result r)
        {
            cfg.EnsureContent();
            r.Check(EomTokenInventory.Required().Count == 21, "inventory has 21 blocks");
            var fromEq = EomTokenInventory.CountsFromEquations();
            bool same = true;
            foreach (var kv in fromEq) if (EomTokenInventory.RequiredCount(kv.Key) != kv.Value) same = false;
            r.Check(same, "inventory equals the union of the three canonical equations");
            foreach (var e in EomEquationDefinition.All)
                r.Check(EomEquationTokenValidator.Validate(e.Id, e.Canonical.Select(t => (EomTokenId?)t).ToList()).Correct, "canonical row validates: " + e.Display);
            r.Check(new[] { 6, 8, 7 }.SequenceEqual(EomEquationDefinition.All.Select(e => e.SlotCount)), "rows have 6/8/7 slots");
            foreach (var list in new[] { cfg.escapeProblems, cfg.galleryProblems })
                foreach (var def in list)
                {
                    r.Check(def.variants.Count >= 3, def.family + " has at least 3 variants");
                    foreach (var v in def.variants)
                    {
                        bool unamb = EomEquationApplicability.IsUnambiguous(v.knownMask, v.unknown);
                        r.Check(unamb, v.id + " has exactly one direct equation");
                        double ans = double.NaN; bool solved = true;
                        try { ans = EomKinematicsMath.Solve(v); } catch { solved = false; }
                        r.Check(solved && EomKinematicsMath.IsFinite(ans), v.id + " solves to a finite value (" + EomAnswerEvaluator.Format(ans) + " " + v.Unit + ")");
                        if (def.family >= EomProblemFamily.GalleryVelocity) r.Check(!(v.IsKnown(EomQuantity.A) && v.a == 0), v.id + " avoids a = 0 in a scored gallery item");
                    }
                }
            System.Func<EomProblemDefinition, double> first = d => EomKinematicsMath.Solve(d.variants[0]);
            r.Check(Near(first(cfg.Escape(EomProblemFamily.FinalVelocity)), 10), "escape A first attempt = 10 m/s");
            r.Check(Near(first(cfg.Escape(EomProblemFamily.ZeroAccelerationDisplacement)), 60), "escape B first attempt = +60 m");
            r.Check(Near(first(cfg.Escape(EomProblemFamily.UpwardMotion)), 0) && cfg.Escape(EomProblemFamily.UpwardMotion).variants[0].a == -10, "escape C first attempt = 0 m/s with a = -10");
            r.Check(Near(first(cfg.Gallery(EomProblemFamily.GalleryVelocity)), 25), "gallery A = 25 m/s");
            r.Check(Near(first(cfg.Gallery(EomProblemFamily.GalleryDisplacement)), 21), "gallery B = 21 m");
            r.Check(Near(first(cfg.Gallery(EomProblemFamily.GalleryNoTimeVelocity)), 10), "gallery C = +10 m/s");
            foreach (var f in new[] { EomEquationId.VelocityTime, EomEquationId.DisplacementTime, EomEquationId.VelocityDisplacement })
                r.Check(cfg.questions.Count(q => q.family == f) >= 3, "question bank has 3+ questions for " + f);
            foreach (var q in cfg.questions)
                r.Check(q.choices.Distinct().Count() == q.choices.Length && q.correctIndex >= 0 && q.correctIndex < q.choices.Length, q.id + " has distinct choices and a valid answer");
        }

        public static void CheckScene(Result r)
        {
            var scene = EditorSceneManager.OpenScene(EomEditorPaths.ScenePath, OpenSceneMode.Single);
            r.Check(AssetDatabase.AssetPathToGUID(EomEditorPaths.ScenePath) == EomEditorPaths.SceneGuid, "scene GUID preserved (" + EomEditorPaths.SceneGuid + ")");
            var roots = scene.GetRootGameObjects();
            r.Check(roots.Count(g => g.name == EomSceneBuilder.RootName) == 1, "exactly one " + EomSceneBuilder.RootName);
            r.Check(Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).Length == 1, "one camera");
            r.Check(Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include).Length == 1, "one audio listener");
            r.Check(Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include).Length == 1, "one EventSystem");
            r.Check(Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>(FindObjectsInactive.Include).Length == 1, "one XR Origin");
            r.Check(Object.FindObjectsByType<EomGameFlowController>(FindObjectsInactive.Include).Length == 1, "one flow controller");
            int missing = 0;
            foreach (var go in roots) foreach (var t in go.GetComponentsInChildren<Transform>(true)) missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            r.Check(missing == 0, "no missing scripts (" + missing + ")");
            var flow = Object.FindAnyObjectByType<EomGameFlowController>(FindObjectsInactive.Include);
            var problems = EomBootstrap.Check(flow);
            r.Check(problems.Count == 0, "bootstrap wiring check" + (problems.Count > 0 ? ": " + string.Join(", ", problems.ToArray()) : string.Empty));
            if (flow != null)
            {
                r.Check(flow.assembly.rows.All(x => x.sockets.Length == 8 && x.sockets.All(s => s != null)), "3 rows x 8 sockets wired");
                r.Check(flow.escape.cards.All(c => c.submitButton != null && c.selectButton != null && c.prompt != null), "3 escape cards wired");
                r.Check(flow.gallery.targets.All(t => t.plaqueText != null && t.GetComponentInChildren<Collider>() != null), "3 gallery targets with colliders");
                var blaster = Object.FindAnyObjectByType<EomBlasterController>(FindObjectsInactive.Include);
                r.Check(blaster != null && blaster.muzzle != null && blaster.visualRoot != null, "blaster has a MuzzleAnchor");
                r.Check(flow.escape.hatch != null && flow.finalExit != null && flow.escape.hatch != flow.finalExit, "intermediate hatch and final exit are separate");
                int bad = 0;
                foreach (var b in flow.assembly.blocks) { var c = b.GetComponent<BoxCollider>(); var rb = b.GetComponent<Rigidbody>(); if (c == null || rb == null || !rb.isKinematic) bad++; }
                r.Check(bad == 0, "every block has a collider and a kinematic rigidbody");
            }
            var pos = new List<string>();
            foreach (var go in roots) foreach (var tmp in go.GetComponentsInChildren<TMPro.TMP_Text>(true)) if (tmp.font == null) pos.Add(tmp.name);
            r.Check(pos.Count == 0, "every text has a font");
            bool inBuild = EditorBuildSettings.scenes.Any(s => s.path == EomEditorPaths.ScenePath);
            r.Lines.Add("INFO  scene in Build Settings: " + inBuild + " (left unchanged at the user's request)");
        }

        public static Result Run(bool scene)
        {
            var r = new Result();
            var cfg = AssetDatabase.LoadAssetAtPath<EomGameConfig>(EomContentDataBuilder.ConfigPath);
            r.Check(cfg != null, "config asset exists");
            if (cfg != null) CheckContent(cfg, r);
            foreach (var p in EomSourceAssetManifest.VerifyHashes()) r.Check(false, "source art unchanged: " + p);
            r.Check(EomSourceAssetManifest.VerifyHashes().Count == 0, "three GLB sources match their audited SHA-256");
            if (scene) CheckScene(r);
            return r;
        }
    }
}