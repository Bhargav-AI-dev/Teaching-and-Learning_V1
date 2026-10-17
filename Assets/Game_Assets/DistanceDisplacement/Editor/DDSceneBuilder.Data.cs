using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DistanceDisplacement.Editor
{
    public static partial class DDSceneBuilder
    {
        const string DataPath = Root + "/Data";

        /// <summary>
        /// Creates the level and question assets the first time. Later builds keep any edits made in the
        /// Inspector (pass -ddResetData in batch mode to regenerate them from code).
        /// </summary>
        static void BuildData(DDGameManager game)
        {
            bool reset = Environment.GetCommandLineArgs().Contains("-ddResetData");
            Directory.CreateDirectory(DataPath + "/Levels");
            Directory.CreateDirectory(DataPath + "/Questions");
            var scoring = Asset<DDScoringConfig>(DataPath + "/Questions/ScoringConfig.asset", reset, s => { });
            game.score.config = scoring;

            var qRoute = Q("Q_L1_Route", reset, "Which path has the smallest distance?", new[] { "Path A (Left)", "Path B (Middle)", "Path C (Right)" }, 1, scoring.l1CorrectPrediction, new[]
            {
                "Path A curves out to the side, so it is longer: 20 m.",
                "Correct! Path B goes straight to the cabin: only 15 m.",
                "Path C bends around the pond, so it is the longest: 25 m.",
            });
            var qL2 = Q("Q_L2_Displacement", reset, "When you reach the flag, what will your DISPLACEMENT be?", new[] { "20 m", "12 m", "4 m", "0 m" }, 1, scoring.l2DisplacementPrediction, new[]
            {
                "20 m is the DISTANCE along the path. Displacement is the straight line from start to flag: 12 m.",
                "Correct! The flag is 12 m from the gate in a straight line, even though the path is 20 m.",
                "4 m is only one side of the detour. The straight line from the gate to the flag is 12 m.",
                "0 m would mean you finish where you started. The flag is 12 m away from the gate.",
            });
            var qBigger = Q("Q_L2_Bigger", reset, "Can displacement ever be bigger than distance?", new[] { "Yes, sometimes", "No, never", "Only on curved paths" }, 1, scoring.l2QuizQuestion, new[]
            {
                "No. The straight line is the shortest way between two points, so displacement can never be bigger than distance.",
                "Correct! A straight line is the shortest route, so displacement is never bigger than distance.",
                "Curves make the DISTANCE longer, not the displacement. Displacement is never bigger than distance.",
            });
            var qEqual = Q("Q_L2_Equal", reset, "When are distance and displacement equal?", new[] { "Walking in a straight line without turning back", "Walking in a circle", "Going out and coming back", "Never" }, 0, scoring.l2QuizQuestion, new[]
            {
                "Correct! Only on a straight line in one direction does the path match the straight line from start to end.",
                "A circle brings you back to the start: lots of distance but zero displacement.",
                "Out and back gives distance 2x but displacement 0. They are not equal.",
                "They can be equal: when you walk in a straight line without turning back.",
            });
            var qDist = Q("Q_L3_Distance", reset, "When you get back home, what will your total DISTANCE be?", new[] { "0 m", "20 m", "40 m" }, 2, scoring.l3PartialCorrect, new[]
            {
                "Distance never goes back to zero: every step adds to it. 20 m out + 20 m back = 40 m.",
                "20 m is only the way out. Walking back adds another 20 m: 40 m.",
                "Correct! 20 m out + 20 m back = 40 m of distance.",
            });
            var qDisp = Q("Q_L3_Displacement", reset, "When you get back home, what will your DISPLACEMENT be?", new[] { "0 m", "20 m", "40 m" }, 0, scoring.l3PartialCorrect, new[]
            {
                "Correct! You end exactly where you started, so the straight line from start to finish is 0 m.",
                "20 m is your displacement at the flag. Back home, start and finish are the same place: 0 m.",
                "40 m is the distance. Displacement only compares start and finish, which are the same: 0 m.",
            });

            var l1 = Level("L1_ShortestRoute", reset, 0, "Choose the Shortest Route", "Choose the Shortest Route",
                "Three paths reach the same destination.\nPredict which has the smallest distance.",
                new[] { "Look at the Three Paths", "Predict the Shortest Distance", "Find Out the Answer" },
                Eye1, 0f, S1, new[] { "L1_A", "L1_B", "L1_C" }, new[] { qRoute }, new Dictionary<string, string>
                {
                    { "intro", "Welcome! Distance is the total length of the path you actually walk. Press Start." },
                    { "introBoard", "Get ready to predict!" },
                    { "introInfo", "Distance = the total length of the path you travel." },
                    { "observe", "Three paths reach the same cabin. Look at each one." },
                    { "observeBoard", "Look at paths A, B and C. Each one glows when you look at it." },
                    { "predict", "Which path has the smallest distance? Point at an arrow on the signpost, or choose on the panel." },
                    { "locked", "Prediction locked: Path {0}. Now let's measure it!" },
                    { "walk", "Walk along Path {0} to the cabin. Watch the distance stones." },
                    { "marker", "You have travelled {0} metres." },
                    { "arrive", "You reached the cabin! Look at the map board." },
                    { "banner", "Path B is the shortest route (smallest distance)." },
                    { "reveal", "Path B is the shortest route: 15 m. A is 20 m and C is 25 m." },
                    { "insight", "All three paths start and end at the same places, so they have the SAME displacement (15 m). Only the distance differs." },
                    { "bonusDone", "Bonus! You also walked Path {0}: {1} m. Same start, same end: displacement still 15 m." },
                });
            var l2 = Level("L2_AroundTheRock", reset, 1, "Around the Rock", "Around the Rock",
                "Distance follows the path you walk.\nDisplacement is the straight line from start to finish.",
                new[] { "Walk Around the Rock", "Predict the Displacement", "Distance vs Displacement" },
                S2, 0f, S2, new[] { "L2_Detour" }, new[] { qL2, qBigger, qEqual }, new Dictionary<string, string>
                {
                    { "brief", "A big rock and a pond block the straight way. Walk the path around the rock to the blue flag." },
                    { "briefBoard", "Orange stones = DISTANCE along the path. Blue arrow = DISPLACEMENT." },
                    { "walk", "Watch both: the stones count your path, the blue arrow points straight back to the gate." },
                    { "marker", "You have travelled {0} metres." },
                    { "freeze", "Stop! Before you reach the flag, make a prediction." },
                    { "resume", "Now walk on to the blue flag." },
                    { "resumeBoard", "Keep walking to the flag. Watch the blue arrow." },
                    { "arrive", "The stones follow your path: 20 metres. The arrow ignores the path and joins start to finish: 12 metres." },
                    { "banner", "Distance 20 m   |   Displacement 12 m" },
                });
            var l3 = Level("L3_ReturnHome", reset, 2, "Return Home", "Return Home",
                "Walk out to the flag and back home.\nDistance keeps growing. What happens to displacement?",
                new[] { "Walk Out to the Flag", "Predict Back Home", "Distance vs Displacement" },
                S3, 0f, S3, new[] { "L3_Out", "L3_Return" }, new[] { qDist, qDisp }, new Dictionary<string, string>
                {
                    { "out", "Walk out along the path to the red flag, 20 metres away." },
                    { "outBoard", "Distance and displacement both grow on the way out." },
                    { "marker", "You have travelled {0} metres." },
                    { "turn", "Turn around! New stones are rising for the way back. Distance stones never reset." },
                    { "bothCorrect", "Both predictions correct! +{0}" },
                    { "partial", "One part was right (+{0}). Watch the numbers on the way back." },
                    { "back", "Walk back home along the same path." },
                    { "backBoard", "Distance keeps growing. The blue arrow shrinks." },
                    { "pair", "Distance {0} metres. Displacement {1} metres." },
                    { "final", "You travelled 40 metres, but you ended where you started. So your displacement is zero." },
                    { "banner", "Distance 40 m   |   Displacement 0 m" },
                    { "complete", "Lesson complete! Total score {0}. Replay to beat it." },
                    { "completeBoard", "Great work!" },
                });
            game.levels = new[] { l1, l2, l3 };
            Log("Data: 3 levels, " + game.levels.Sum(l => l.questions.Length) + " questions, scoring config");
        }

        static T Asset<T>(string path, bool reset, Action<T> init) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null && !reset) return a;
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
            init(a);
            EditorUtility.SetDirty(a);
            return a;
        }

        static DDQuestionData Q(string id, bool reset, string prompt, string[] options, int correct, int points, string[] explanations)
        {
            return Asset<DDQuestionData>(DataPath + "/Questions/" + id + ".asset", reset, q =>
            {
                q.questionId = id; q.prompt = prompt; q.options = options; q.correctIndex = correct; q.points = points; q.explanations = explanations;
            });
        }

        static DDLevelData Level(string file, bool reset, int index, string levelName, string title, string subtitle, string[] steps, Vector3 start, float yaw, Vector3 origin, string[] pathIds, DDQuestionData[] questions, Dictionary<string, string> lines)
        {
            return Asset<DDLevelData>(DataPath + "/Levels/" + file + ".asset", reset, l =>
            {
                l.levelIndex = index; l.levelName = levelName; l.title = title; l.subtitle = subtitle; l.stepTitles = steps;
                l.startPosition = start; l.startYaw = yaw; l.startPitch = 12f; l.displacementOrigin = origin; l.pathIds = pathIds; l.markerSpacing = 5f;
                l.questions = questions;
                l.voiceLines = lines.Select(kv => new DDVoiceLine { key = kv.Key, text = kv.Value }).ToArray();
            });
        }
    }
}
