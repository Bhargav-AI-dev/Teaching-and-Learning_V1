using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using L = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionLayout;
using MF = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionMaterialFactory;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>Creates (idempotently) the settings, the three level definitions, six validated variants per level
    /// and exactly three quiz questions. Invalid data stops the build before anything is saved into the scene.</summary>
    public static class UniformMotionDataFactory
    {
        static string Data => UniformMotionSourceAssetCatalog.FeatureRoot + "/Data";

        public sealed class Result
        {
            public UniformMotionGameSettings settings;
            public UniformMotionLevelDefinition[] levels = new UniformMotionLevelDefinition[3];
            public UniformQuizQuestion[] quiz = new UniformQuizQuestion[3];
            public List<string> errors = new List<string>();
            public string table = "";
        }

        static T Load<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            MF.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        /// <summary>Lane geometry used to validate a variant (same numbers the scene uses).</summary>
        public static UniformLaneGeometry Lane(float depthOffset, bool reversed)
        {
            float z = L.RailDepth + depthOffset;
            Vector3 left = new Vector3(-L.RailLength * 0.5f, L.LaneHeight, z);
            return reversed ? new UniformLaneGeometry(L.Muzzle, left + Vector3.right * L.RailLength, Vector3.left, L.RailLength)
                            : new UniformLaneGeometry(L.Muzzle, left, Vector3.right, L.RailLength);
        }

        public static Result Build()
        {
            var r = new Result();
            var s = Load<UniformMotionGameSettings>(Data + "/Settings/UniformMotionGameSettings.asset");
            s.railLength = L.RailLength;
            s.laneHeight = L.LaneHeight;
            s.ballRadius = L.BallRadius;
            s.targetFaceRadius = L.FaceRadius;
            EditorUtility.SetDirty(s);
            r.settings = s;

            r.levels[0] = Level(UniformMotionLevelId.Level1StationaryTargets, "UM_Level01_StationaryTargets",
                "LEVEL 1 \u2014 STATIONARY TARGETS", "LEVEL 1",
                "Hit <color=#FFC928>stationary</color> targets.",
                "Red", MF.Hex(0xE2352B), MF.Hex(0x1E88E5), "LEVEL 1 COMPLETE",
                "The guided ball moved in a straight line at constant speed.\nTravel time = distance / speed.");
            r.levels[1] = Level(UniformMotionLevelId.Level2ConstantVelocity, "UM_Level02_ConstantVelocity",
                "LEVEL 2 \u2014 CONSTANT-SPEED TARGETS", "LEVEL 2",
                "Hit targets <color=#FFC928>moving</color>\nat <color=#FFC928>constant speed.</color>",
                "Blue", MF.Hex(0x2463D8), MF.Hex(0xF28C1E), "LEVEL 2 COMPLETE",
                "The target covered equal distances in equal times.\nIts speed and direction stayed constant, so its velocity was constant.");
            r.levels[2] = Level(UniformMotionLevelId.Level3FutureInterception, "UM_Level03_FutureInterception",
                "LEVEL 3 \u2014 FUTURE POSITION", "LEVEL 3",
                "Hit a target at a\nspecified <color=#FFC928>future\nposition.</color>",
                "Yellow", MF.Hex(0xF5C518), MF.Hex(0x2DB84B), "LEVEL 3 COMPLETE",
                "Displacement is d = vt.\nFuture position is x = x<sub>0</sub> + vt.\nThe ball and target met because they reached the same position at the same time.");

            var l1 = new List<UniformMotionChallengeVariant>
            {
                V1("L1_A", 6f, 3f, new[] { 2f, 18f, 0.5f, 3f }, 0f, 0),
                V1("L1_B", 8f, 4f, new[] { 2f, 32f, 0.5f, 3f }, -3f, 1),
                V1("L1_C", 10.5f, 3.5f, new[] { 3f, 14f, 0.33f, 4f }, 3f, 2),
                V1("L1_D", 10f, 5f, new[] { 2f, 50f, 0.5f, 3f }, 2f, 0),
                V1("L1_E", 7.5f, 2.5f, new[] { 3f, 10f, 0.33f, 2f }, -2f, 1),
                V1("L1_F", 12f, 6f, new[] { 2f, 18f, 0.5f, 3f }, 1f, 2)
            };
            var l2 = new List<UniformMotionChallengeVariant>
            {
                VR("L2_A", UniformMotionLevelId.Level2ConstantVelocity, 4f, 2f, 2f, 3f, false, 0, 0f),
                VR("L2_B", UniformMotionLevelId.Level2ConstantVelocity, 8f, -2f, 2f, 3f, false, 1, 0.5f),
                VR("L2_C", UniformMotionLevelId.Level2ConstantVelocity, 1f, 1.5f, 2f, 4f, false, 2, -0.5f),
                VR("L2_D", UniformMotionLevelId.Level2ConstantVelocity, 9f, -1f, 2f, 4f, false, 0, 0.5f),
                VR("L2_E", UniformMotionLevelId.Level2ConstantVelocity, 2f, 2.5f, 2f, 3f, false, 1, -0.5f),
                VR("L2_F", UniformMotionLevelId.Level2ConstantVelocity, 11f, -3f, 2f, 3f, false, 2, 0f)
            };
            var l3 = new List<UniformMotionChallengeVariant>
            {
                VR("L3_A", UniformMotionLevelId.Level3FutureInterception, 2f, 2f, 0f, 3f, false, 0, 0f),
                VR("L3_B", UniformMotionLevelId.Level3FutureInterception, 1f, 3f, 0f, 2f, false, 1, 0.5f),
                VR("L3_C", UniformMotionLevelId.Level3FutureInterception, 8f, -2f, 0f, 3f, true, 2, 0f),
                VR("L3_D", UniformMotionLevelId.Level3FutureInterception, 3f, 1f, 0f, 4f, false, 0, -0.5f),
                VR("L3_E", UniformMotionLevelId.Level3FutureInterception, 10f, -1.5f, 0f, 4f, false, 1, 0f),
                VR("L3_F", UniformMotionLevelId.Level3FutureInterception, 0.5f, 2.5f, 0f, 4f, true, 2, 0.5f)
            };
            var all = new[] { l1, l2, l3 };
            var table = new StringBuilder();
            table.AppendLine("| ID | Level | Inputs | Correct result | Layout |");
            table.AppendLine("|---|---|---|---|---|");
            for (int i = 0; i < 3; i++)
            {
                foreach (var v in all[i])
                {
                    UniformMotionChallengeValidator.Validate(v, s, Lane(v.railDepthOffset, v.rulerReversed), r.errors);
                    if (v.IsLevel1) table.AppendLine("| " + v.id + " | 1 | d = " + v.distance + " m, v = " + v.ballSpeed + " m/s, choices " + string.Join(" / ", System.Array.ConvertAll(v.timeOptions, x => x + " s")) + " | t = " + v.CorrectTime + " s | slot shift " + v.slotYawOffset + " deg, props " + v.layoutIndex + " |");
                    else table.AppendLine("| " + v.id + " | " + v.level.Number() + " | x0 = " + v.x0 + " m, v = " + v.velocity + " m/s, " + (v.level == UniformMotionLevelId.Level2ConstantVelocity ? "observe " + v.observeSeconds + " s, " : "") + "T = " + v.horizon + " s | d = " + v.Displacement + " m, x = " + v.CorrectPosition + " m | rail z " + (L.RailDepth + v.railDepthOffset) + " m" + (v.rulerReversed ? ", ruler reversed" : "") + ", props " + v.layoutIndex + " |");
                }
                r.levels[i].variants = all[i];
                EditorUtility.SetDirty(r.levels[i]);
            }
            r.table = table.ToString();

            r.quiz[0] = Q("UM_Quiz_Q1_UniformMotion", "Uniform motion in a straight line means the object...\n<size=80%><color=#3FD8F0>Hint: think of the equal steps you saw on the ruler.</color></size>",
                new[] { "Covers equal distances in equal times, in one direction", "Moves along a curved path", "Gets faster every second" }, 0,
                new[] { "", "Confuses constant speed with constant velocity (direction changes on a curve).", "Confuses uniform motion with acceleration." });
            r.quiz[1] = Q("UM_Quiz_Q2_Displacement", "A target moves at 2 m/s for 3 s. How far does it move?\n<size=80%><color=#3FD8F0>Hint: distance d = speed v \u00D7 time t</color></size>",
                new[] { "5 m", "6 m", "1.5 m" }, 1,
                new[] { "Adds v + t instead of multiplying.", "", "Divides t by v instead of multiplying." });
            r.quiz[2] = Q("UM_Quiz_Q3_FuturePosition", "A target starts at 2 m and moves at +2 m/s for 3 s. Where does it end up?\n<size=80%><color=#3FD8F0>Hint: end position x = start x<sub>0</sub> + v \u00D7 t</color></size>",
                new[] { "6 m", "8 m", "3 m" }, 1,
                new[] { "Gives the distance moved (vt) and forgets the start x0.", "", "Uses the time instead of the distance." });
            AssetDatabase.SaveAssets();
            return r;
        }

        static UniformMotionLevelDefinition Level(UniformMotionLevelId id, string file, string title, string badge, string objective, string ball, Color ballColor, Color accent, string completeTitle, string completeText)
        {
            var d = Load<UniformMotionLevelDefinition>(Data + "/Levels/" + file + ".asset");
            d.id = id;
            d.title = title;
            d.badge = badge;
            d.objective = objective;
            d.ballName = ball;
            d.ballColor = ballColor;
            d.accent = accent;
            d.successesRequired = 3;
            d.completeTitle = completeTitle;
            d.completeText = completeText;
            EditorUtility.SetDirty(d);
            return d;
        }

        static UniformMotionChallengeVariant V1(string id, float d, float v, float[] options, float slotShift, int layout)
        {
            var a = Load<UniformMotionChallengeVariant>(Data + "/Variants/UM_Variant_" + id + ".asset");
            a.id = id;
            a.level = UniformMotionLevelId.Level1StationaryTargets;
            a.distance = d;
            a.ballSpeed = v;
            a.timeOptions = options;
            a.slotYawOffset = slotShift;
            a.layoutIndex = layout;
            EditorUtility.SetDirty(a);
            return a;
        }

        static UniformMotionChallengeVariant VR(string id, UniformMotionLevelId level, float x0, float v, float observe, float T, bool reversed, int layout, float depth)
        {
            var a = Load<UniformMotionChallengeVariant>(Data + "/Variants/UM_Variant_" + id + ".asset");
            a.id = id;
            a.level = level;
            a.x0 = x0;
            a.velocity = v;
            a.observeSeconds = observe;
            a.horizon = T;
            a.rulerReversed = reversed;
            a.layoutIndex = layout;
            a.railDepthOffset = depth;
            EditorUtility.SetDirty(a);
            return a;
        }

        static UniformQuizQuestion Q(string file, string prompt, string[] options, int correct, string[] misconceptions)
        {
            var q = Load<UniformQuizQuestion>(Data + "/Quiz/" + file + ".asset");
            q.prompt = prompt;
            q.options = options;
            q.correctIndex = correct;
            q.misconceptions = misconceptions;
            EditorUtility.SetDirty(q);
            return q;
        }
    }
}