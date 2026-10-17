using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// Creates the config assets (game config, physics, three levels, three variants each) and tunes every variant
    /// with the real <see cref="NumRideSimulation"/>: lift release point, brake strength and checkpoint/gate positions
    /// are solved so the measured values land near the authoring targets. Labels are never hard-coded; the measured
    /// values are stored with the variant and checked by the validator.
    /// </summary>
    public static class NumConfigAssetBuilder
    {
        public const string ConfigPath = NumEditorPaths.Config + "/NUM_GameConfig.asset";
        public const string PhysicsPath = NumEditorPaths.Config + "/NUM_PhysicsSettings.asset";

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
            return a;
        }

        public struct Trace { public List<float> t, d, v; }

        public static Trace RunTrace(NumRideSimulation sim, float maxSeconds = 200f)
        {
            var tr = new Trace { t = new List<float>(), d = new List<float>(), v = new List<float>() };
            tr.t.Add(sim.State.time); tr.d.Add(sim.State.distance); tr.v.Add(sim.State.speed);
            int max = Mathf.CeilToInt(maxSeconds / sim.FixedStep);
            for (int i = 0; i < max && !sim.Finished; i++)
            {
                sim.Step(null, out _);
                tr.t.Add(sim.State.time); tr.d.Add(sim.State.distance); tr.v.Add(sim.State.speed);
            }
            return tr;
        }

        static float SpeedAt(Trace tr, float d)
        {
            for (int i = 1; i < tr.d.Count; i++) if (tr.d[i] >= d) { float span = tr.d[i] - tr.d[i - 1]; float k = span > 1e-6f ? (d - tr.d[i - 1]) / span : 1f; return Mathf.Lerp(tr.v[i - 1], tr.v[i], k); }
            return tr.v.Count > 0 ? tr.v[tr.v.Count - 1] : 0f;
        }

        static float TimeAt(Trace tr, float d)
        {
            for (int i = 1; i < tr.d.Count; i++) if (tr.d[i] >= d) { float span = tr.d[i] - tr.d[i - 1]; float k = span > 1e-6f ? (d - tr.d[i - 1]) / span : 1f; return Mathf.Lerp(tr.t[i - 1], tr.t[i], k); }
            return tr.t.Count > 0 ? tr.t[tr.t.Count - 1] : 0f;
        }

        static float DistanceAtTime(Trace tr, float t)
        {
            for (int i = 1; i < tr.t.Count; i++) if (tr.t[i] >= t) { float k = (t - tr.t[i - 1]) / Mathf.Max(1e-6f, tr.t[i] - tr.t[i - 1]); return Mathf.Lerp(tr.d[i - 1], tr.d[i], k); }
            return tr.d[tr.d.Count - 1];
        }

        /// <summary>First distance after <paramref name="from"/> where speed crosses the target (falling or rising).</summary>
        static float Crossing(Trace tr, float from, float target, bool falling)
        {
            for (int i = 1; i < tr.d.Count; i++)
            {
                if (tr.d[i] < from) continue;
                bool hit = falling ? tr.v[i] <= target : tr.v[i] >= target;
                if (hit)
                {
                    float dv = tr.v[i] - tr.v[i - 1];
                    float k = Mathf.Abs(dv) > 1e-6f ? Mathf.Clamp01((target - tr.v[i - 1]) / dv) : 1f;
                    return Mathf.Lerp(tr.d[i - 1], tr.d[i], k);
                }
            }
            return -1f;
        }

        static float LowestPointBetween(NumTrackPath path, float a, float b)
        {
            float best = a, y = float.MaxValue;
            for (float d = a; d <= b; d += NumTrackPath.Resolution) { float h = path.Evaluate(d).position.y; if (h < y) { y = h; best = d; } }
            return best;
        }

        static NumCheckpointDefinition Cp(string id, string title, float d, Color c) { return new NumCheckpointDefinition { id = id, title = title, distance = d, color = c }; }

        public static NumGameConfig BuildAll(NumTrackPath main, NumTrackPath l1Path, NumTrackPath l3Path, StringBuilder report)
        {
            NumEditorPaths.EnsureFolder(NumEditorPaths.Config);
            var physics = LoadOrCreate<NumPhysicsSettings>(PhysicsPath);
            physics.gravity = 9.81f; physics.fixedStep = 0.02f; physics.sampleRateHz = 10;
            physics.rollingResistance = 0.118f; physics.dragCoefficient = 0.0015f; physics.controlledResponse = 1.6f;
            physics.controlledMaxAcceleration = 15f; physics.safetyMinimumSpeed = 1.2f; physics.speedTolerance = 0.6f;
            physics.directionRateTolerance = 6f; physics.minimumInterval = 0.8f; physics.maxBankDegrees = 22f; physics.maxComfortAcceleration = 12f;
            EditorUtility.SetDirty(physics);

            var l1 = Level(1, "LEVEL 1 \u2022 BRIDGE, RISE AND DROP", "Ride the bridge, the sudden rise and the 5-second high-speed drop, then climb to a stop.");
            var l2 = Level(2, "LEVEL 2 \u2022 THE BIG RIDE", "Ride the lift, the crest, the big drop, the brake zone, the curve and the other hill.");
            var l3 = Level(3, "LEVEL 3 \u2022 VERY TOP, VERY BOTTOM, STEADY", "Launch to the very top, plunge to the very bottom, then ride the steady run.");
            l1.variants.Clear(); l2.variants.Clear(); l3.variants.Clear();
            report.AppendLine($"Level 1 course {l1Path.Length:0.0} m, Level 2 (main) course {main.Length:0.0} m, Level 3 course {l3Path.Length:0.0} m");
            l1.variants.Add(TuneL1(l1Path, physics, "L1-A", "Setup A", 5.0f, 0.118f, NumCourseDesign.Blue, report));
            l1.variants.Add(TuneL1(l1Path, physics, "L1-B", "Setup B", 5.6f, 0.125f, NumCourseDesign.Cyan, report));
            l1.variants.Add(TuneL1(l1Path, physics, "L1-C", "Setup C", 4.5f, 0.110f, NumCourseDesign.Violet, report));
            float crest = main.HighestPointBetween(main.KnotDistance("liftEnd"), main.KnotDistance("dsA"));
            float bottom = LowestPointBetween(main, main.KnotDistance("dsA"), main.KnotDistance("brake1"));
            float hillTop = main.HighestPointBetween(main.KnotDistance("dip"), main.KnotDistance("hill2"));
            l2.variants.Add(TuneL2(main, physics, "L2-A", "Setup A", 8f, 2f, 4f, 10f, 0.118f, NumCourseDesign.Green, crest, bottom, hillTop, report));
            l2.variants.Add(TuneL2(main, physics, "L2-B", "Setup B", 8.5f, 2.5f, 4.5f, 10.5f, 0.112f, NumCourseDesign.Cyan, crest, bottom, hillTop, report));
            l2.variants.Add(TuneL2(main, physics, "L2-C", "Setup C", 7.5f, 2.2f, 4.2f, 11f, 0.124f, NumCourseDesign.Orange, crest, bottom, hillTop, report));
            l3.variants.Add(TuneL3(l3Path, physics, "L3-A", "Setup A", 10f, 0.118f, NumCourseDesign.Green, report));
            l3.variants.Add(TuneL3(l3Path, physics, "L3-B", "Setup B", 10.5f, 0.112f, NumCourseDesign.Orange, report));
            l3.variants.Add(TuneL3(l3Path, physics, "L3-C", "Setup C", 9f, 0.122f, NumCourseDesign.Purple, report));
            foreach (var l in new[] { l1, l2, l3 }) EditorUtility.SetDirty(l);

            var config = LoadOrCreate<NumGameConfig>(ConfigPath);
            config.physics = physics;
            config.levels = new List<NumLevelDefinition> { l1, l2, l3 };
            config.finalQuestions = FinalQuestions();
            if (config.nextTopicSceneName == null) config.nextTopicSceneName = "";
            config.progressKey = "TeachingAndLearning.NonUniformMotionVR.Progress.v2";
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            return config;
        }

        static NumLevelDefinition Level(int n, string title, string objective)
        {
            var l = LoadOrCreate<NumLevelDefinition>($"{NumEditorPaths.Config}/NUM_Level{n}.asset");
            l.levelNumber = n; l.title = title; l.objective = objective;
            l.predictionPrompt = "Choose the distance between gates (sub-level A) or the time between markers (sub-level B).";
            l.predictionChoices = new List<string> { "5 m / 1 s", "10 m / 2 s", "20 m / 3 s" };
            l.correctPredictionIndex = 0;
            l.controlsHint = "";
            return l;
        }

        static NumLevelVariant Variant(string id, int level, string setup, Color accent)
        {
            var v = LoadOrCreate<NumLevelVariant>($"{NumEditorPaths.Config}/NUM_Variant_{id}.asset");
            v.variantId = id; v.level = level; v.setupName = setup; v.accentColor = accent;
            v.checkpoints = new List<NumCheckpointDefinition>();
            v.holdBrakeLength = 14f;
            v.gateStartDistance = v.gateEndDistance = 0f;
            v.velocityQuestionDistance = -1f;
            return v;
        }

        static float SolveLiftEnd(NumTrackPath path, NumPhysicsSettings ph, NumLevelVariant v, float crest, float target)
        {
            float lo = path.KnotDistance("lift1"), hi = path.KnotDistance("mid") - 0.5f;
            for (int it = 0; it < 40; it++)
            {
                float mid = (lo + hi) * 0.5f;
                v.liftEndDistance = mid;
                var tr = RunTrace(new NumRideSimulation(path, ph, v, 0f, crest + 1f, 0f, false));
                float vc = tr.d[tr.d.Count - 1] >= crest ? SpeedAt(tr, crest) : 0f;
                if (vc < target) lo = mid; else hi = mid;
            }
            float centre = (lo + hi) * 0.5f, best = centre, err = float.MaxValue;
            for (float d = centre - 0.4f; d <= centre + 0.4f; d += 0.01f)
            {
                v.liftEndDistance = d;
                var tr = RunTrace(new NumRideSimulation(path, ph, v, 0f, crest + 1f, 0f, false));
                float vc = tr.d[tr.d.Count - 1] >= crest ? SpeedAt(tr, crest) : 0f;
                if (Mathf.Abs(vc - target) < err) { err = Mathf.Abs(vc - target); best = d; }
            }
            return best;
        }

        /// <summary>Solves the launch speed so the cart crosses the top at <paramref name="topSpeed"/>.</summary>
        static float SolveLaunch(NumTrackPath path, NumPhysicsSettings ph, NumLevelVariant v, float top, float topSpeed)
        {
            float lo = 8f, hi = 45f;
            for (int it = 0; it < 40; it++)
            {
                v.liftSpeed = (lo + hi) * 0.5f;
                var tr = RunTrace(new NumRideSimulation(path, ph, v, 0f, top + 1f, 0f, false));
                float vt = tr.d[tr.d.Count - 1] >= top ? SpeedAt(tr, top) : 0f;
                if (vt < topSpeed) lo = v.liftSpeed; else hi = v.liftSpeed;
            }
            return (lo + hi) * 0.5f;
        }

        static NumLevelVariant TuneL1(NumTrackPath path, NumPhysicsSettings ph, string id, string setup, float launch, float rolling, Color accent, StringBuilder report)
        {
            var v = Variant(id, 1, setup, accent);
            v.liftSpeed = launch; v.rollingResistance = rolling; v.dragCoefficient = ph.dragCoefficient; v.brakeDeceleration = 0f;
            v.liftEndDistance = path.KnotDistance("l1_bridgeEnd") - 4f;
            v.startDistance = 0f; v.endDistance = path.Length - 0.5f; v.startSpeed = 0f; v.holdAtEnd = true;
            v.measureStartDistance = v.liftEndDistance; v.measureEndDistance = v.endDistance - 1f;
            float top = path.HighestPointBetween(v.liftEndDistance, path.Length);
            float bottom = LowestPointBetween(path, top, path.Length);
            v.liftSpeed = SolveLaunch(path, ph, v, top, launch);
            v.checkpoints.Add(Cp(NumUphillLevelController.Bridge, "Bridge", v.liftEndDistance + 2f, NumCourseDesign.Grey));
            v.checkpoints.Add(Cp(NumUphillLevelController.Top, "Top of Rise", top, NumCourseDesign.Cyan));
            v.checkpoints.Add(Cp(NumUphillLevelController.Bottom, "Bottom of Drop", bottom, NumCourseDesign.Orange));
            v.checkpoints.Add(Cp(NumUphillLevelController.Climb, "Final Climb", (bottom + v.endDistance) * 0.5f, NumCourseDesign.Purple));
            v.expectedTrend = $"launch {v.liftSpeed:0.0} m/s on the bridge, about {launch:0.#} m/s at the top, ~5 s drop speeding up, climb to a stop (~15 s)";
            Measure(path, ph, v, report);
            return v;
        }

        static NumLevelVariant TuneL2(NumTrackPath path, NumPhysicsSettings ph, string id, string setup, float lift, float crestTarget, float climbTarget, float curveTarget, float rolling, Color accent, float crest, float bottom, float hillTop, StringBuilder report)
        {
            var v = Variant(id, 2, setup, accent);
            v.liftSpeed = lift; v.rollingResistance = rolling; v.dragCoefficient = ph.dragCoefficient;
            v.startDistance = path.KnotDistance("lift0") - 4f; v.endDistance = path.KnotDistance("hill2") + 28f; v.startSpeed = 0f; v.holdAtEnd = true; v.holdBrakeLength = 30f;
            v.liftEndDistance = SolveLiftEnd(path, ph, v, crest, crestTarget);
            float apex = path.KnotDistance("cvApex");
            float lo = 0f, hi = 12f;
            for (int it = 0; it < 30; it++)
            {
                v.brakeDeceleration = (lo + hi) * 0.5f;
                var tq = RunTrace(new NumRideSimulation(path, ph, v, v.startDistance, apex + 1f, 0f, false));
                if (SpeedAt(tq, apex) > curveTarget) lo = v.brakeDeceleration; else hi = v.brakeDeceleration;
            }
            v.brakeDeceleration = (lo + hi) * 0.5f;
            var tr = RunTrace(new NumRideSimulation(path, ph, v, v.startDistance, apex + 1f, 0f, false));
            float climb = Crossing(tr, v.liftEndDistance + 1f, climbTarget, true);
            if (climb < 0f || climb >= crest - 0.5f) climb = (v.liftEndDistance + crest) * 0.5f;
            v.measureStartDistance = v.liftEndDistance; v.measureEndDistance = v.endDistance - 1f;
            v.checkpoints.Add(Cp(NumDownhillLevelController.Climb, "Climbing Uphill", climb, NumCourseDesign.Blue));
            v.checkpoints.Add(Cp(NumDownhillLevelController.Crest, "Top of Hill", crest, NumCourseDesign.Cyan));
            v.checkpoints.Add(Cp(NumDownhillLevelController.Downhill, "Going Downhill", bottom - 2f, NumCourseDesign.BrakeRed));
            v.checkpoints.Add(Cp(NumDownhillLevelController.Curve, "Curve/Turn", apex, NumCourseDesign.Green));
            v.checkpoints.Add(Cp(NumDownhillLevelController.Hill, "Another Hill", hillTop, NumCourseDesign.Purple));
            v.expectedTrend = $"slows on the climb, speeds up on the drop, slows in the brake zone, about {curveTarget:0.#} m/s in the curve (~20 s)";
            Measure(path, ph, v, report);
            return v;
        }

        static NumLevelVariant TuneL3(NumTrackPath path, NumPhysicsSettings ph, string id, string setup, float launch, float rolling, Color accent, StringBuilder report)
        {
            var v = Variant(id, 3, setup, accent);
            v.liftSpeed = launch; v.rollingResistance = rolling; v.dragCoefficient = ph.dragCoefficient; v.brakeDeceleration = 0f;
            v.liftEndDistance = path.KnotDistance("l3_launchEnd") - 2f;
            v.startDistance = 0f; v.endDistance = path.Length - 0.5f; v.startSpeed = 0f; v.holdAtEnd = true;
            v.measureStartDistance = v.liftEndDistance; v.measureEndDistance = v.endDistance - 1f;
            float top = path.HighestPointBetween(v.liftEndDistance, path.Length);
            float bottom = LowestPointBetween(path, top, path.KnotDistance("l3_r1"));
            v.liftSpeed = SolveLaunch(path, ph, v, top, launch);
            float s0 = path.KnotDistance("l3_steady0"), s1 = path.KnotDistance("l3_steady1");
            v.checkpoints.Add(Cp(NumComplexRideLevelController.Bridge, "Bridge", v.liftEndDistance + 2f, NumCourseDesign.Grey));
            v.checkpoints.Add(Cp(NumComplexRideLevelController.Top, "Very Top", top, NumCourseDesign.Cyan));
            v.checkpoints.Add(Cp(NumComplexRideLevelController.Bottom, "Very Bottom", bottom, NumCourseDesign.Orange));
            v.checkpoints.Add(Cp(NumComplexRideLevelController.Steady, "Steady Run", (s0 + s1) * 0.5f, NumCourseDesign.Green));
            v.expectedTrend = $"launch {v.liftSpeed:0.0} m/s, about {launch:0.#} m/s at the very top (slowest), fastest at the very bottom, about constant on the steady run (~21 s)";
            Measure(path, ph, v, report);
            return v;
        }
        /// <summary>Simulates the full variant, stores the measured values and runs the acceptance rules.</summary>
        public static void Measure(NumTrackPath path, NumPhysicsSettings ph, NumLevelVariant v, StringBuilder report)
        {
            var run = new NumRideSimulation(path, ph, v).RunToEnd();
            v.measuredCheckpointSpeeds = new float[v.checkpoints.Count];
            for (int i = 0; i < v.checkpoints.Count; i++) { var c = run.Checkpoint(v.checkpoints[i].id); v.measuredCheckpointSpeeds[i] = c != null ? c.Speed : -1f; }
            v.measuredDuration = run.finalSample.time;
            v.measuredMaxSpeed = 0f; v.measuredMinSpeed = float.MaxValue;
            foreach (var s in run.samples) { v.measuredMaxSpeed = Mathf.Max(v.measuredMaxSpeed, s.speed); if (s.distance > v.startDistance + 1f && s.distance < v.endDistance - 1f) v.measuredMinSpeed = Mathf.Min(v.measuredMinSpeed, s.speed); }
            v.measuredMaxAcceleration = run.maxAcceleration;
            var problems = NumVariantRules.Check(path, ph, v, run);
            v.validated = problems.Count == 0;
            var sb = new StringBuilder();
            sb.Append($"{v.variantId}: lift {v.liftSpeed:0.0} m/s released at {v.liftEndDistance:0.0} m, rolling {v.rollingResistance:0.000}, brake {v.brakeDeceleration:0.00} m/s2; checkpoints ");
            for (int i = 0; i < v.checkpoints.Count; i++) sb.Append($"{v.checkpoints[i].title}={v.measuredCheckpointSpeeds[i]:0.00} ");
            sb.Append($"; duration {v.measuredDuration:0.0} s, max {v.measuredMaxSpeed:0.0} m/s, max |a| {v.measuredMaxAcceleration:0.0} m/s2 -> {(v.validated ? "VALID" : "REJECTED: " + string.Join("; ", problems))}");
            v.validationNote = sb.ToString();
            report.AppendLine(v.validationNote);
            EditorUtility.SetDirty(v);
        }

        static List<NumQuestionDefinition> FinalQuestions()
        {
            // fallback questions (used only when a level has no recorded readings); normally built from the learner's data
            return new List<NumQuestionDefinition>
            {
                new NumQuestionDefinition("final_L1", "In Level 1, equal 10 m gaps took different times (short on the drop, long at the top). What kind of motion was it?",
                    "Equal distances in unequal times means the speed changed: non-uniform motion.",
                    new NumAnswerChoice("Non-uniform: equal distances took unequal times", true),
                    new NumAnswerChoice("Uniform: every gap was the same distance", false),
                    new NumAnswerChoice("The cart was at rest between the gates", false)),
                new NumQuestionDefinition("final_L2", "In Level 2, where did one 1-second interval cover the greatest distance?",
                    "The speed was highest at the bottom of the big drop, so one second covered the most distance there.",
                    new NumAnswerChoice("On the big drop", true),
                    new NumAnswerChoice("Climbing to the crest", false),
                    new NumAnswerChoice("On the lift", false)),
                new NumQuestionDefinition("final_L3", "In Level 3's steady run, every second covered about the same distance. During the steady run the motion was...",
                    "Equal distances in equal times means constant speed: uniform motion during the steady run.",
                    new NumAnswerChoice("Uniform: equal distances in equal times", true),
                    new NumAnswerChoice("Speeding up", false),
                    new NumAnswerChoice("Slowing down", false))
            };
        }    }
}