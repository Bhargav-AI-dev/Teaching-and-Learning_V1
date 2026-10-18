using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>
    /// Persists the authored mission data as ScriptableObject assets under Data/ (catalog, 3 definitions, 14 variants, accessibility defaults)
    /// and prevalidates every variant by simulation. Existing assets keep their GUID and are refreshed in place.
    /// </summary>
    public static class ArMissionDataFactory
    {
        public sealed class VariantCheck
        {
            public string Id;
            public string Description;
            public double Answer;
            public double TargetHeight, FinalHeight;
            public double ContactSpeed, ContactOffset, ContactTilt;
            public bool Reachable;
            public bool OnlyAnswerSucceeds;
            public string Outcome;
        }

        public sealed class BuildResult
        {
            public ArRocketMissionCatalog Catalog;
            public ArAccessibilitySettings Accessibility;
            public List<VariantCheck> Checks = new List<VariantCheck>();
            public bool AllValid;
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        static void Refresh<T>(T target, T source) where T : ScriptableObject
        {
            EditorUtility.CopySerialized(source, target);
            EditorUtility.SetDirty(target);
        }

        public static BuildResult Build()
        {
            ArEditorPaths.EnsureFolder(ArEditorPaths.Data);
            ArEditorPaths.EnsureFolder(ArEditorPaths.Settings);
            var result = new BuildResult();

            var fresh = ArMissionDefaults.CreateCatalog();
            var catalog = LoadOrCreate<ArRocketMissionCatalog>(ArEditorPaths.CatalogAsset);
            var defs = new List<ArRocketMissionDefinition>();
            var keep = new HashSet<string>();
            foreach (var d in fresh.levels)
            {
                string defPath = ArEditorPaths.Data + "/ArMission_Level" + d.level + ".asset";
                var def = LoadOrCreate<ArRocketMissionDefinition>(defPath);
                var variants = new List<ArRocketMissionVariant>();
                foreach (var v in d.variants)
                {
                    string vPath = ArEditorPaths.Data + "/ArVariant_" + v.variantId + ".asset";
                    keep.Add(vPath);
                    var asset = LoadOrCreate<ArRocketMissionVariant>(vPath);
                    Refresh(asset, v);
                    variants.Add(asset);
                }
                Refresh(def, d);
                def.variants = variants;
                EditorUtility.SetDirty(def);
                defs.Add(def);
            }
            catalog.levels = defs;
            EditorUtility.SetDirty(catalog);

            var accFresh = ArMissionDefaults.CreateAccessibilityDefaults();
            var acc = LoadOrCreate<ArAccessibilitySettings>(ArEditorPaths.AccessibilityAsset);
            Refresh(acc, accFresh);

            foreach (var d in fresh.levels) { foreach (var v in d.variants) Object.DestroyImmediate(v); Object.DestroyImmediate(d); }
            Object.DestroyImmediate(fresh); Object.DestroyImmediate(accFresh);

            // remove variant assets from older builds that are no longer part of the catalog
            foreach (var guid in AssetDatabase.FindAssets("t:ArRocketMissionVariant", new[] { ArEditorPaths.Data }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!keep.Contains(path)) AssetDatabase.DeleteAsset(path);
            }
            string oldQuiz = ArEditorPaths.Data + "/ArQuizBank.asset";
            if (AssetDatabase.LoadMainAssetAtPath(oldQuiz) != null) AssetDatabase.DeleteAsset(oldQuiz);

            AssetDatabase.SaveAssets();
            result.Catalog = catalog; result.Accessibility = acc;
            result.AllValid = Validate(catalog, result.Checks);
            return result;
        }

        /// <summary>
        /// Simulates every variant. Level 1: exactly the dial value 2h/t succeeds (a multiple of 10, on the dial). Level 2: the answer is a multiple of
        /// 10, every wrong dial value raises the alert and has a recovery speed on the dial, and the fix reaches the target. Level 3: a competent run
        /// lands, doing nothing fails with a defined outcome.
        /// </summary>
        public static bool Validate(ArRocketMissionCatalog catalog, List<VariantCheck> checks)
        {
            bool ok = true;
            foreach (var def in catalog.levels)
            {
                foreach (var v in def.variants)
                {
                    var c = new VariantCheck { Id = v.variantId, Description = v.summary, TargetHeight = v.targetHeight };
                    if (v.kind == ArMissionKind.Acceleration)
                    {
                        c.Answer = ArFreePlayRules.L1AnswerVelocity(v.targetHeight, v.durationSeconds);
                        bool good = ArFreePlayRules.IsMultipleOf(c.Answer, v.dialStep) && ArFreePlayRules.IsOnDial(c.Answer, v);
                        int winners = 0;
                        for (int pick = v.dialMin; pick <= v.dialMax; pick += v.dialStep)
                        {
                            var r = ArFreePlaySimulator.RunLaunch(v, pick);
                            bool hit = r != null && r.Success;
                            if (hit) { winners++; c.FinalHeight = r.Distance; c.Outcome = r.Outcome.ToString(); }
                            if (hit != (System.Math.Abs(pick - c.Answer) < 1e-9)) good = false;
                        }
                        c.Reachable = good && winners == 1;
                        c.OnlyAnswerSucceeds = winners == 1;
                    }
                    else if (v.kind == ArMissionKind.Cruise)
                    {
                        c.Answer = ArFreePlayRules.L2AnswerVelocity(v);
                        bool good = ArFreePlayRules.IsMultipleOf(c.Answer, v.dialStep) && ArFreePlayRules.IsOnDial(c.Answer, v)
                            && System.Math.Abs(v.hoverAltitude - ArFreePlayRules.L2HoverAltitude) < 1e-9;
                        int winners = 0;
                        for (int pick = v.dialMin; pick <= v.dialMax; pick += v.dialStep)
                        {
                            var run = ArFreePlaySimulator.RunClimb(v, pick, true);
                            bool isAnswer = System.Math.Abs(pick - c.Answer) < 1e-9;
                            if (isAnswer == run.AlertTriggered) good = false;
                            if (!run.Success) good = false;
                            if (!isAnswer && !run.RecoveryOnDial) good = false;
                            var noFix = ArFreePlaySimulator.RunClimb(v, pick, false);
                            if (!isAnswer && System.Math.Abs(noFix.FinalAltitude - v.targetHeight) <= v.heightTolerance) good = false;
                            if (isAnswer) { winners++; c.FinalHeight = run.FinalAltitude; c.Outcome = "Success"; }
                        }
                        c.Reachable = good && winners == 1;
                        c.OnlyAnswerSucceeds = winners == 1;
                    }
                    else
                    {
                        var perfect = ArMissionScriptRunner.Run(def, v, ArMissionScriptRunner.PerfectScript(def, v));
                        var idle = ArMissionScriptRunner.Run(def, v, s => ArRocketControlCommand.Idle);
                        c.Reachable = perfect.Result != null && perfect.Result.Success;
                        c.OnlyAnswerSucceeds = idle.Result != null && !idle.Result.Success && idle.Result.Outcome != ArMissionOutcome.None;
                        if (perfect.Result != null)
                        {
                            c.Outcome = perfect.Result.Outcome.ToString();
                            c.ContactSpeed = perfect.Result.ContactSpeed; c.ContactOffset = perfect.Result.ContactOffset; c.ContactTilt = perfect.Result.ContactTilt;
                        }
                    }
                    ok &= c.Reachable && c.OnlyAnswerSucceeds;
                    checks.Add(c);
                }
            }
            return ok;
        }
    }
}