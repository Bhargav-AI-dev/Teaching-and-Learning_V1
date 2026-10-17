using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Builds the three final questions - one about each level - from the learner's own recorded gaps. When a level
    /// has no recorded data (e.g. after a restart) the authored fallback question for that level is used.
    /// </summary>
    public static class NumFinalQuestionBuilder
    {
        public const string SteadySection = "steady";

        static NumSubLevelResult Find(IList<NumSubLevelResult> results, int level, NumMeasureMode mode)
        {
            for (int i = results.Count - 1; i >= 0; i--) if (results[i].level == level && results[i].mode == mode && results[i].rows.Count >= 2) return results[i];
            return null;
        }

        public static List<NumQuestionDefinition> Build(IList<NumSubLevelResult> results, IList<NumQuestionDefinition> fallback, System.Func<string, string> sectionName)
        {
            var q = new List<NumQuestionDefinition>
            {
                Level1(results) ?? Fallback(fallback, 0),
                Level2(results, sectionName) ?? Fallback(fallback, 1),
                Level3(results) ?? Fallback(fallback, 2)
            };
            return q;
        }

        static NumQuestionDefinition Fallback(IList<NumQuestionDefinition> f, int i) { return f != null && i < f.Count ? f[i] : null; }

        /// <summary>Level 1: equal-distance gates took unequal times -> non-uniform motion.</summary>
        public static NumQuestionDefinition Level1(IList<NumSubLevelResult> results)
        {
            var a = Find(results, 1, NumMeasureMode.Distance);
            if (a != null)
            {
                float lo = a.rows[a.MinIndex(r => r.DeltaTime)].DeltaTime, hi = a.rows[a.MaxIndex(r => r.DeltaTime)].DeltaTime;
                return new NumQuestionDefinition("final_L1",
                    $"In Level 1 your gates were all <b>{a.spacing:0} m</b> apart, but the cart took from <b>{lo:0.00} s</b> to <b>{hi:0.00} s</b> per gap. What kind of motion was it?",
                    "Equal distances were covered in unequal times, so the speed kept changing: non-uniform motion.",
                    new NumAnswerChoice("Non-uniform: equal distances took unequal times", true),
                    new NumAnswerChoice("Uniform: every gap was the same distance", false, "Uniform motion needs equal distances in EQUAL times. The times were different."),
                    new NumAnswerChoice("The cart was at rest between the gates", false, "The cart moved through every gate; it was never at rest during the measured run."));
            }
            var b = Find(results, 1, NumMeasureMode.Time);
            if (b == null) return null;
            float s = b.rows[b.MinIndex(r => r.DeltaDistance)].DeltaDistance, l = b.rows[b.MaxIndex(r => r.DeltaDistance)].DeltaDistance;
            return new NumQuestionDefinition("final_L1",
                $"In Level 1 every marker was <b>{b.spacing:0} s</b> apart, but the gaps measured from <b>{s:0.0} m</b> to <b>{l:0.0} m</b>. What kind of motion was it?",
                "Equal times with unequal distances means the speed changed: non-uniform motion.",
                new NumAnswerChoice("Non-uniform: equal times covered unequal distances", true),
                new NumAnswerChoice("Uniform: the markers were equally spaced in time", false, "Uniform motion needs equal DISTANCES in equal times. The distances differed."),
                new NumAnswerChoice("The cart was at rest", false, "The cart moved between every pair of markers."));
        }

        /// <summary>Level 2: which part of the ride covered the most distance in one time interval.</summary>
        public static NumQuestionDefinition Level2(IList<NumSubLevelResult> results, System.Func<string, string> sectionName)
        {
            var b = Find(results, 2, NumMeasureMode.Time);
            if (b == null) return null;
            var best = b.rows[b.MaxIndex(r => r.DeltaDistance)];
            string Part(string id) { return id == "descent" ? "On the big drop" : id == "climb" || id == "crest" ? "Climbing to the crest" : id == "curve" ? "In the curve" : id == "brake" ? "In the brake zone" : id == "hill" ? "On the other hill" : id == "rise" ? "Rising to the curve" : "On the lift"; }
            string correct = Part(best.sectionId);
            var options = new List<string> { correct };
            foreach (var o in new[] { "On the big drop", "Climbing to the crest", "In the curve", "On the lift" }) if (!options.Contains(o) && options.Count < 3) options.Add(o);
            var q = new NumQuestionDefinition("final_L2",
                $"In Level 2 you dropped a marker every <b>{b.spacing:0} s</b>. Where did one interval cover the GREATEST distance (<b>{best.DeltaDistance:0.0} m</b>)?",
                $"The longest {b.spacing:0} s gap ({best.DeltaDistance:0.0} m) was {correct.ToLowerInvariant()}: that is where the speed was highest.");
            foreach (var o in options) q.choices.Add(new NumAnswerChoice(o, o == correct, o == correct ? "" : "Check your results board: that part did not have the longest gap."));
            return q;
        }

        /// <summary>Level 3: in the steady run equal times covered (nearly) equal distances -> uniform there.</summary>
        public static NumQuestionDefinition Level3(IList<NumSubLevelResult> results)
        {
            var r = Find(results, 3, NumMeasureMode.Time) ?? Find(results, 3, NumMeasureMode.Distance);
            if (r == null) return null;
            var steady = new List<NumGapRow>();
            foreach (var row in r.rows) if (row.sectionId == SteadySection) steady.Add(row);
            if (steady.Count == 0) return null;
            float avg = 0f; foreach (var s in steady) avg += r.mode == NumMeasureMode.Time ? s.DeltaDistance : s.DeltaTime; avg /= steady.Count;
            string reading = r.mode == NumMeasureMode.Time ? $"each <b>{r.spacing:0} s</b> covered about <b>{avg:0.0} m</b>" : $"each <b>{r.spacing:0} m</b> took about <b>{avg:0.00} s</b>";
            return new NumQuestionDefinition("final_L3",
                $"In Level 3, after the plunge, the steady run went on and {reading}. During the steady run the motion was...",
                "Equal distances in equal times means constant speed: the steady run was uniform motion (the whole ride was not).",
                new NumAnswerChoice("Uniform: equal distances in equal times", true),
                new NumAnswerChoice("Speeding up", false, "Speeding up would make later gaps longer (or quicker). They stayed about the same."),
                new NumAnswerChoice("Slowing down", false, "Slowing down would make later gaps shorter (or slower). They stayed about the same."));
        }
    }
}