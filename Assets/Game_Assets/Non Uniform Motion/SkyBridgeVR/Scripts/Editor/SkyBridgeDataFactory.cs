using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// Writes the lesson data assets from the specification tables: 3 levels, 12 variants (§10), the 8 recovery
    /// questions (R1–R8), exactly 3 final questions (§11) and the settings. Re-running updates the same assets.
    /// Every variant is validated before it is saved; an invalid row aborts with the reasons.
    /// </summary>
    public static class SkyBridgeDataFactory
    {
        public sealed class Bundle
        {
            public SkyBridgeSettings settings;
            public SkyBridgeLevelDefinition[] levels = new SkyBridgeLevelDefinition[3];
            public List<SkyBridgeQuestionDefinition> recovery = new List<SkyBridgeQuestionDefinition>();
            public SkyBridgeQuestionDefinition[] final = new SkyBridgeQuestionDefinition[3];
        }

        static readonly Color Cyan = new Color(0.25f, 0.85f, 1f), Amber = new Color(1f, 0.68f, 0.18f),
                              Teal = new Color(0.18f, 0.9f, 0.72f), Violet = new Color(0.72f, 0.46f, 1f);

        [MenuItem("Tools/Sky Bridge/Create or Update Data")]
        public static Bundle Build()
        {
            foreach (var d in new[] { SkyBridgeEditorPaths.Levels, SkyBridgeEditorPaths.Variants, SkyBridgeEditorPaths.Questions, SkyBridgeEditorPaths.SettingsDir })
                SkyBridgeEditorPaths.Ensure(d);
            var bundle = new Bundle();

            bundle.settings = Asset<SkyBridgeSettings>(SkyBridgeEditorPaths.SettingsDir + "/SB_Settings.asset");
            bundle.settings.fallEffect = true;   // free fall on a collapse by default; the pause menu switches to fade only
            bundle.settings.intervalStripSeconds = 1.2f;

            var l1 = Asset<SkyBridgeLevelDefinition>(SkyBridgeEditorPaths.Levels + "/SB_Level1.asset");
            l1.levelNumber = 1; l1.title = "First Crossing"; l1.targetDistance = 20; l1.targetTime = 15; l1.fixCount = 2; l1.existingCount = 1;
            l1.objective = "Cross the broken sky bridge to the glowing portal, 20 m from the start line. Every span lasts 5 s. The first span is intact; two links are missing.";
            l1.learningGoal = "Unequal distances in equal 5-second intervals; d = v × t with small numbers.";
            l1.completionExplanation = "Each interval lasted 5 seconds, but the distances were different. Your journey was non-uniform.";
            l1.equalDistanceNote = "The same distance takes less time at a higher average speed: equal distances in unequal times also mean non-uniform motion.";
            l1.uniformStretchNote = "";
            l1.comparisonDistance = 2f;
            l1.workedExample = "This example is <b>not</b> one of your links.\n\nAverage speed  v = 2 m/s\nCrossing time  t = 2 s\n\n" +
                               "d = v × t = 2 m/s × 2 s = <b>4 m</b>\n\nAt each gap, use that gap's own speed and time.";
            l1.focusTip = "Every span lasts 5 s. Compare how far you travel in each one.";
            l1.preferredRecoveryQuestions = new[] { "R1", "R2" };
            l1.variants = new[]
            {
                // 20 m in 15 s: three 5 s spans at 0.8–2 m/s
                Variant("L1-A", 1, 5f, new[] { 4f, 6f, 10f }, new[] { 1 }, Cyan, "Cyan"),
                Variant("L1-B", 1, 5f, new[] { 6f, 10f, 4f }, new[] { 1 }, Amber, "Amber"),
                Variant("L1-C", 1, 5f, new[] { 8f, 4f, 8f }, new[] { 1 }, Teal, "Teal"),
                Variant("L1-D", 1, 5f, new[] { 4f, 8f, 8f }, new[] { 1 }, Violet, "Violet"),
            };

            // Levels 2 and 3 keep speeds of 1–3 m/s (comfortable gliding in VR): six 5 s spans, 30 s of motion
            var l2 = Asset<SkyBridgeLevelDefinition>(SkyBridgeEditorPaths.Levels + "/SB_Level2.asset");
            l2.levelNumber = 2; l2.title = "Skyway Repair"; l2.targetDistance = 40; l2.targetTime = 30; l2.fixCount = 4; l2.existingCount = 2;
            l2.objective = "A longer skyway above the clouds: 40 m in 30 s of motion. Every span lasts 5 s. Two spans are intact; four links are missing.";
            l2.learningGoal = "The same formula again; equal distances at different speeds; a uniform stretch inside a non-uniform journey.";
            l2.completionExplanation = "Every interval lasted 5 seconds, but the distances were not all equal, so the whole journey was non-uniform.";
            l2.uniformStretchNote = "Where neighbouring spans had the same length in the same time, that stretch was uniform – yet the whole 40 m journey was still non-uniform.";
            l2.equalDistanceNote = "A distance of 5 m takes 2.5 s at 2 m/s but 5 s at 1 m/s (a part of a span, not a whole span).";
            l2.comparisonDistance = 5f;
            l2.workedExample = "";
            l2.focusTip = "Look for neighbouring spans with the same length: a uniform stretch inside a non-uniform journey.";
            l2.preferredRecoveryQuestions = new[] { "R3", "R4", "R7" };
            l2.variants = new[]
            {
                Variant("L2-A", 2, 5f, new[] { 5f, 10f, 5f, 10f, 5f, 5f }, new[] { 1, 5 }, Cyan, "Cyan"),
                Variant("L2-B", 2, 5f, new[] { 10f, 5f, 5f, 5f, 10f, 5f }, new[] { 1, 4 }, Amber, "Amber"),
                Variant("L2-C", 2, 5f, new[] { 5f, 5f, 10f, 5f, 5f, 10f }, new[] { 2, 5 }, Teal, "Teal"),
                Variant("L2-D", 2, 5f, new[] { 5f, 10f, 10f, 5f, 5f, 5f }, new[] { 1, 6 }, Violet, "Violet"),
            };

            var l3 = Asset<SkyBridgeLevelDefinition>(SkyBridgeEditorPaths.Levels + "/SB_Level3.asset");
            l3.levelNumber = 3; l3.title = "Portal of Motion"; l3.targetDistance = 60; l3.targetTime = 30; l3.fixCount = 6; l3.existingCount = 0;
            l3.objective = "Reach the Portal of Motion: 60 m in 30 s of motion. Every span lasts 5 s. Six links are missing and none are intact.";
            l3.learningGoal = "Apply d = v × t repeatedly and use the evidence to classify the motion.";
            l3.completionExplanation = "Six equal 5 s intervals with different distances: the larger the distance in the same time, the greater the average speed. The journey was non-uniform.";
            l3.uniformStretchNote = "";
            l3.equalDistanceNote = "Compare an equal distance at the slowest and fastest speeds: the faster interval covers it in less time.";
            l3.comparisonDistance = 5f;
            l3.workedExample = "";
            l3.focusTip = "A larger distance in the same 5 s means a greater average speed.";
            l3.preferredRecoveryQuestions = new[] { "R5", "R6", "R8" };
            l3.variants = new[]
            {
                Variant("L3-A", 3, 5f, new[] { 5f, 10f, 15f, 10f, 5f, 15f }, new int[0], Cyan, "Cyan"),
                Variant("L3-B", 3, 5f, new[] { 10f, 15f, 5f, 5f, 15f, 10f }, new int[0], Amber, "Amber"),
                Variant("L3-C", 3, 5f, new[] { 15f, 5f, 10f, 10f, 15f, 5f }, new int[0], Teal, "Teal"),
                Variant("L3-D", 3, 5f, new[] { 10f, 5f, 15f, 15f, 5f, 10f }, new int[0], Violet, "Violet"),
            };
            bundle.levels = new[] { l1, l2, l3 };

            var errors = new List<string>();
            foreach (var l in bundle.levels) { errors.AddRange(SkyBridgeVariantValidator.ValidateLevel(l, bundle.settings.maxSpeed)); EditorUtility.SetDirty(l); }
            if (errors.Count > 0) throw new System.InvalidOperationException("Sky Bridge data invalid:\n" + string.Join("\n", errors));

            bundle.recovery.Add(Q("R1", "non_uniform_motion", "Which describes non-uniform motion?", "Unequal distances in equal time intervals",
                new[] { "Equal distances in equal time intervals throughout", "The object stays at rest throughout" },
                "Non-uniform motion covers unequal distances in equal time intervals."));
            bundle.recovery.Add(Q("R2", "non_uniform_motion", "A traveller covers 2 m, 4 m and 3 m in successive 1 s intervals. What is the motion?", "Non-uniform",
                new[] { "Uniform", "At rest" }, "The distances in equal 1 s intervals differ, so the motion is non-uniform."));
            bundle.recovery.Add(Q("R3", "equal_distance_unequal_time", "A traveller covers 4 m in 1 s, then another 4 m in 2 s. What does this show?", "Non-uniform motion",
                new[] { "Constant speed throughout", "No motion" }, "Equal distances taking unequal times is also non-uniform motion."));
            bundle.recovery.Add(Q("R4", "average_speed", "A traveller covers 1 m and then 3 m, each in 1 s. Which interval is faster on average?", "The 3 m interval",
                new[] { "The 1 m interval", "Both have the same average speed" }, "More distance in the same time means a greater average speed."));
            bundle.recovery.Add(Q("R5", "uniform_stretch", "Can a non-uniform journey include a constant-speed stretch?", "Yes",
                new[] { "No", "Only if total distance is zero" }, "A journey can have a uniform stretch and still be non-uniform overall."));
            bundle.recovery.Add(Q("R6", "totals_not_enough", "Two travellers finish 10 m in 5 s. Must both have moved uniformly?", "No, individual interval distances may differ",
                new[] { "Yes, always", "Yes, if they start together" }, "Equal totals do not prove uniform motion; the interval distances can differ."));
            bundle.recovery.Add(Q("R7", "equal_distance_unequal_time", "Two equal 5 m sections take 2 s and 5 s. Which has greater average speed?", "The 2 s section",
                new[] { "The 5 s section", "Both are equal" }, "The same distance in less time means a greater average speed."));
            bundle.recovery.Add(Q("R8", "uniform_stretch", "Distances are 2 m, 2 m, 5 m in equal consecutive intervals. Is the whole trip uniform?", "No",
                new[] { "Yes, because two intervals match", "Yes, because the intervals have equal time" },
                "One interval differs, so the whole trip is non-uniform even though two intervals match."));

            bundle.final[0] = Q("final_L1", "non_uniform_motion", "You travel 2 m, 3 m and 5 m, each in 5 s. What type of motion is this?", "Non-uniform motion",
                new[] { "Uniform motion", "At rest" }, "Unequal distances in equal times: non-uniform motion.", "Final");
            bundle.final[1] = Q("final_L2", "equal_distance_unequal_time", "Two equal 4 m sections take 2 s and 4 s. Which statement is true?", "The motion is non-uniform overall",
                new[] { "The motion is uniform because the distances match", "The average speed in both sections is equal" },
                "Equal distances in unequal times: the speeds differ, so the motion is non-uniform.", "Final");
            bundle.final[2] = Q("final_L3", "uniform_stretch", "A traveller covers 2 m, 2 m, then 5 m in three equal intervals, at constant speed within each interval. How should the full journey be classified?",
                "Non-uniform overall, with an initial uniform stretch", new[] { "Uniform overall", "Entirely at rest" },
                "The first two intervals form a uniform stretch, but the whole journey is non-uniform.", "Final");

            EditorUtility.SetDirty(bundle.settings);
            AssetDatabase.SaveAssets();
            return bundle;
        }

        static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static SkyBridgeVariantDefinition Variant(string id, int level, float dt, float[] d, int[] existing, Color accent, string accentName)
        {
            var v = Asset<SkyBridgeVariantDefinition>(SkyBridgeEditorPaths.Variants + "/SB_Variant_" + id + ".asset");
            v.variantId = id; v.levelNumber = level; v.spanDuration = dt; v.distances = d; v.existingSpans = existing;
            v.accent = accent; v.accentName = accentName;
            EditorUtility.SetDirty(v);
            return v;
        }

        static SkyBridgeQuestionDefinition Q(string id, string concept, string prompt, string correct, string[] distractors, string feedback, string folder = "Recovery")
        {
            SkyBridgeEditorPaths.Ensure(SkyBridgeEditorPaths.Questions + "/" + folder);
            var q = Asset<SkyBridgeQuestionDefinition>(SkyBridgeEditorPaths.Questions + "/" + folder + "/SB_Q_" + id + ".asset");
            q.questionId = id; q.concept = concept; q.prompt = prompt; q.correctAnswer = correct; q.distractors = distractors; q.feedback = feedback;
            EditorUtility.SetDirty(q);
            return q;
        }
    }
}
