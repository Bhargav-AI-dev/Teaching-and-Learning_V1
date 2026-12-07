using System.Collections.Generic;

namespace DistanceDisplacement.NumberSmash
{
    public enum NSStepKind
    {
        /// <summary>Stop at the anchor and physically punch this station's window.</summary>
        Smash,
        /// <summary>Station 0's protected home window, enabled as a target only when this step is current.</summary>
        HomeSmash
    }

    /// <summary>One required stop. AnchorU is unwrapped metres (80 = window 0 reached after a full lap).</summary>
    public readonly struct NSTargetStep
    {
        public readonly int StationId;
        public readonly double AnchorU;
        public readonly NSStepKind Kind;

        public NSTargetStep(int stationId, double anchorU, NSStepKind kind = NSStepKind.Smash)
        {
            StationId = stationId;
            AnchorU = anchorU;
            Kind = kind;
        }
    }

    /// <summary>
    /// One WALK: punch these windows in order. A walk either starts fresh at START (new odometer and arrow) or
    /// <see cref="Continues"/> the previous walk of the same level (Level 3 tier 1: on from window 40 round to START, the
    /// odometer keeps counting). Ids are shared with the question bank ("challenge") and the tutor agent (models.py
    /// CHALLENGES; a level run is logged with variantId = its walks joined by '+').
    /// </summary>
    public sealed class NSTrialDefinition
    {
        public string Id;
        public int Level;
        /// <summary>The task in one plain sentence (pop-up "YOUR TASK").</summary>
        public string Task;
        public double StartU;
        public bool Continues;
        public NSTargetStep[] Steps = new NSTargetStep[0];
        /// <summary>Measured from START at the end of the walk (computed from the anchors).</summary>
        public double ExpectedDistance;
        public double ExpectedDisplacementX;
        public double ExpectedDisplacementZ;

        public double ExpectedDisplacementMagnitude { get { return NSDirectionUtil.Magnitude(ExpectedDisplacementX, ExpectedDisplacementZ); } }

        /// <summary>Stations of all steps in order (the green highlight set).</summary>
        public List<int> TargetStations()
        {
            var list = new List<int>();
            foreach (var s in Steps) list.Add(s.StationId);
            return list;
        }
    }

    /// <summary>A walk, the measurement questions asked right after it, and the reveal that follows them.</summary>
    public sealed class NSLevelPart
    {
        public NSTrialDefinition Walk;
        /// <summary>Bank ids, asked in order after the walk (multiple choice, retry with a hint until right).</summary>
        public string[] Questions = new string[0];
        /// <summary>Reveal lines: the orange path ("15 m + 10 m = 25 m") and/or the blue arrow ("10 m West").</summary>
        public bool RevealDistance = true;
        public bool RevealArrow = true;
        /// <summary>One closing sentence on the reveal pop-up.</summary>
        public string RevealNote = "";
    }

    /// <summary>
    /// One of the three levels as played: intro pop-up (concept + OK), the walk(s) of its TIER with their measurement
    /// questions and reveals, the concept question, then the level-complete pop-up.
    /// </summary>
    public sealed class NSLevelDef
    {
        public int Number;
        /// <summary>1 easy (the original lesson), 2 medium, 3 hard: picks the walk(s) and their measurement questions.</summary>
        public int Tier = 1;
        /// <summary>"Level 1: Distance".</summary>
        public string Title;
        /// <summary>Short topic ("Distance") for the HUD and the summary.</summary>
        public string Topic;
        /// <summary>The concept, in plain words (intro pop-up body).</summary>
        public string Intro;
        public NSLevelPart[] Parts;
        /// <summary>The concept question asked after the last reveal (the plan's pick, else the level's default).</summary>
        public string ConceptQuestion;
        /// <summary>What was learnt, on the level-complete pop-up.</summary>
        public string Learnt;

        /// <summary>The logged variantId: the walks joined by '+' ("l1_walk_2", "l3_far+l3_lap").</summary>
        public string VariantId
        {
            get
            {
                var ids = new List<string>();
                foreach (var p in Parts) ids.Add(p.Walk.Id);
                return string.Join("+", ids);
            }
        }

        public IEnumerable<string> MeasurementQuestionIds()
        {
            foreach (var p in Parts) foreach (var q in p.Questions) yield return q;
        }

        public IEnumerable<string> QuestionIds()
        {
            foreach (var q in MeasurementQuestionIds()) yield return q;
            yield return ConceptQuestion;
        }
    }

    /// <summary>
    /// THE LESSON: always three levels. Each level has three walks (TIERS, mirrored in the agent's models.py CHALLENGES):
    /// tier 1 is the original lesson, 2 medium, 3 hard. The tutor agent's plan (NSPlan) picks each level's tier and its
    /// concept question; without a plan every level plays tier 1 with its default concept question. Window numbers are
    /// positions in metres along the track from START (NSTrackGeometry.Label). Compass: START -> window 20 runs WEST,
    /// 20 -> 40 SOUTH (NSDirectionUtil). The question texts live in the question bank (Tools~/make_bank.py -> StudentData
    /// + NSQuestionBankDefaults.cs); this file decides when each one is asked.
    /// </summary>
    public static class NSLevelData
    {
        public const int LevelCount = 3;
        public const int TierCount = 3;

        /// <summary>Station index of a window label (metres from START).</summary>
        public static int W(int labelMetres) { return NSTrackGeometry.StationForLabel(labelMetres); }

        static NSTargetStep Step(int labelMetres, double anchorU) { return new NSTargetStep(W(labelMetres), anchorU); }
        static NSTargetStep Step(int labelMetres) { return Step(labelMetres, labelMetres); }

        public const string ToolsText =
            "<color=#FFA035><b>Odometer</b></color> = a counter of every metre you walk (like the one in a car).\n" +
            "<color=#52CCFF><b>Blue arrow</b></color> = a straight line from START to where you are now.";

        /// <summary>The concept question each level asks without a plan (the original lesson).</summary>
        public static readonly string[] DefaultConceptQuestion = { "l1_q_back", "l2_q_lap", "l3_q_rule" };

        sealed class LevelInfo
        {
            public string Title, Topic, Intro, Learnt;
            public NSLevelPart[][] Tiers;   // [tier - 1]
        }

        static readonly LevelInfo[] Levels = Build();

        /// <summary>The original lesson's level (tier 1, default concept question).</summary>
        public static NSLevelDef Level(int number) { return Level(number, 1, null); }

        /// <summary>A level at a tier (clamped to 1-3) with a concept question (null/empty = the level's default).</summary>
        public static NSLevelDef Level(int number, int tier, string conceptQuestion)
        {
            if (number < 1 || number > LevelCount) return null;
            var info = Levels[number - 1];
            int t = ClampTier(tier);
            return new NSLevelDef
            {
                Number = number, Tier = t, Title = info.Title, Topic = info.Topic, Intro = info.Intro, Learnt = info.Learnt,
                Parts = info.Tiers[t - 1],
                ConceptQuestion = string.IsNullOrEmpty(conceptQuestion) ? DefaultConceptQuestion[number - 1] : conceptQuestion
            };
        }

        public static int ClampTier(int tier) { return tier < 1 ? 1 : tier > TierCount ? TierCount : tier; }

        /// <summary>Every walk of every level and tier.</summary>
        public static IEnumerable<NSTrialDefinition> All()
        {
            foreach (var l in Levels) foreach (var tier in l.Tiers) foreach (var p in tier) yield return p.Walk;
        }

        public static NSTrialDefinition Challenge(string id)
        {
            foreach (var t in All()) if (t.Id == id) return t;
            return null;
        }

        /// <summary>The tier a walk belongs to (1-3), or 0 for an unknown id.</summary>
        public static int TierOf(string walkId)
        {
            foreach (var l in Levels)
                for (int t = 0; t < l.Tiers.Length; t++)
                    foreach (var p in l.Tiers[t]) if (p.Walk.Id == walkId) return t + 1;
            return 0;
        }

        static NSLevelPart Part(NSTrialDefinition walk, string note, bool arrow, params string[] questions)
        {
            return new NSLevelPart { Walk = walk, Questions = questions, RevealArrow = arrow, RevealNote = note };
        }

        static LevelInfo[] Build()
        {
            double side = NSTrackGeometry.SideLength;   // 20 m
            var l1 = new LevelInfo
            {
                Title = "Level 1: Distance", Topic = "Distance",
                Intro = "<b>Distance</b> = the total length of the path you walk. Every step adds to it — even steps backwards.\n\n" + ToolsText,
                Learnt = "Distance is the whole path you walk. It only ever adds up.",
                Tiers = new[]
                {
                    new[] { Part(Walk("l1_walk", 1, "Walk to window 15 and PUNCH it. Then turn back to window 5 and PUNCH it.",
                                      Step(15), Step(5)),
                                 "Walking back still added 10 m: every step counts.", false, "l1_q_distance") },
                    new[] { Part(Walk("l1_walk_2", 1, "Walk round the corner to window 25 and PUNCH it. Turn back to window 10 and PUNCH it. Then walk on to window 20 and PUNCH it.",
                                      Step(25), Step(10), Step(20, side)),
                                 "Out, back and out again: every leg added to the distance.", false, "l1_q_distance_2") },
                    new[] { Part(Walk("l1_walk_3", 1, "Walk round the corner to window 35 and PUNCH it. Turn back to window 15 and PUNCH it. Then walk on to window 25 and PUNCH it.",
                                      Step(35), Step(15), Step(25)),
                                 "Round the corner and back: every leg still added to the distance.", false, "l1_q_distance_3") }
                }
            };
            var l2 = new LevelInfo
            {
                Title = "Level 2: Displacement", Topic = "Displacement",
                Intro = "<b>Displacement</b> = how far you end up from START in a straight line, and in which direction. " +
                        "The path doesn't matter — only start and finish.\n\n" +
                        "Look at the compass sign by START:  <b>W ←   → E</b>. The first side of the track runs WEST.",
                Learnt = "Displacement is the straight line from START to where you end, with a direction.",
                Tiers = new[]
                {
                    new[] { Part(Walk("l2_walk", 2, "Walk WEST to window 20 (the corner) and PUNCH it. Then turn back EAST to window 10 and PUNCH it.",
                                      Step(20, side), Step(10)),
                                 "You walked 30 m, but you ended only 10 m from START.", true, "l2_q_displacement") },
                    new[] { Part(Walk("l2_walk_2", 2, "Walk WEST to the corner, then turn SOUTH and walk on to window 30. PUNCH it.",
                                      Step(30)),
                                 "The blue arrow cuts across the corner: shorter than the 30 m path, pointing South-West.", true, "l2_q_displacement_2") },
                    new[] { Part(Walk("l2_walk_3", 2, "Walk past the far corner to window 50 and PUNCH it. Then turn back to window 35 and PUNCH it.",
                                      Step(50), Step(35)),
                                 "You walked 65 m, but the straight line from START is only 25 m.", true, "l2_q_displacement_3") }
                }
            };
            var l3 = new LevelInfo
            {
                Title = "Level 3: Distance vs Displacement", Topic = "Distance vs Displacement",
                Intro = "Watch both: the <color=#FFA035><b>orange path</b></color> is distance, the <color=#52CCFF><b>blue arrow</b></color> is displacement.",
                Learnt = "Distance is always at least as big as displacement: the path can bend or turn back, the straight line cannot.",
                Tiers = new[]
                {
                    new[]
                    {
                        Part(Walk("l3_far", 3, "Walk along the track to window 40 (the opposite corner) and PUNCH it.", Step(40, 2 * side)),
                             "The path goes round the corner; the straight line cuts across, so it is shorter.", true,
                             "l3_q_far_distance", "l3_q_far_displacement"),
                        Part(Walk("l3_lap", 3, "Keep walking round the track to START (window 0) and PUNCH it.",
                                  new NSTargetStep(0, 4 * side, NSStepKind.HomeSmash)),
                             "A whole lap: lots of distance, but you ended where you started.", true,
                             "l3_q_lap_distance", "l3_q_lap_displacement")
                    },
                    new[] { Part(Walk("l3_walk_2", 3, "Walk round the corner to window 30 and PUNCH it. Then turn back to window 10 and PUNCH it.",
                                      Step(30), Step(10)),
                                 "50 m of path, but only 10 m from START.", true, "l3_q_distance_2", "l3_q_displacement_2") },
                    new[] { Part(Walk("l3_walk_3", 3, "Walk round the corner to window 25 and PUNCH it. Turn back to window 5 and PUNCH it. Then walk round to window 45 and PUNCH it.",
                                      Step(25), Step(5), Step(45)),
                                 "85 m of path, but the straight line from START is only 25 m.", true, "l3_q_distance_3", "l3_q_displacement_3") }
                }
            };
            var lap = l3.Tiers[0][1].Walk;
            lap.Continues = true;
            lap.StartU = 2 * side;
            Finish(lap, 2 * side, 2 * side);   // measured from START, the odometer carries on from 40 m
            return new[] { l1, l2, l3 };
        }

        static NSTrialDefinition Walk(string id, int level, string task, params NSTargetStep[] steps)
        {
            var t = new NSTrialDefinition { Id = id, Level = level, Task = task, Steps = steps };
            Finish(t, 0.0, 0.0);
            return t;
        }

        /// <summary>Expected outcome from START: the anchors walked in order (fromU, with distanceSoFar already walked).</summary>
        static void Finish(NSTrialDefinition t, double fromU, double distanceSoFar)
        {
            double u = fromU, d = distanceSoFar;
            foreach (var s in t.Steps) { d += System.Math.Abs(s.AnchorU - u); u = s.AnchorU; }
            t.ExpectedDistance = d;
            NSTrackGeometry.PointXZ(u, out double x, out double z);
            NSTrackGeometry.PointXZ(0.0, out double x0, out double z0);
            t.ExpectedDisplacementX = x - x0;
            t.ExpectedDisplacementZ = z - z0;
        }
    }
}
