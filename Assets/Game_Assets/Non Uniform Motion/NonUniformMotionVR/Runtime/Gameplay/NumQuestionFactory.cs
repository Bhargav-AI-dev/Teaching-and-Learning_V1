using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Builds questions from recorded evidence (never from authored numbers).</summary>
    public static class NumQuestionFactory
    {
        public static string TrendWord(NumSpeedTrend t)
        {
            return t == NumSpeedTrend.Increasing ? "increased" : t == NumSpeedTrend.Decreasing ? "decreased" : "stayed about the same";
        }

        public static string GraphWord(NumSpeedTrend t)
        {
            return t == NumSpeedTrend.Increasing ? "Rising" : t == NumSpeedTrend.Decreasing ? "Falling" : "Approximately flat";
        }

        public static NumQuestionDefinition SpeedTrend(string id, string prompt, NumSpeedTrend actual, string why)
        {
            return new NumQuestionDefinition(id, prompt, why,
                new NumAnswerChoice("Speed increased", actual == NumSpeedTrend.Increasing, "The numbers on the dashboard and the cards went down, so the speed did not increase."),
                new NumAnswerChoice("Speed decreased", actual == NumSpeedTrend.Decreasing, "Compare the first and last readings: the speed got larger, not smaller."),
                new NumAnswerChoice("Speed stayed the same", actual == NumSpeedTrend.Constant, "If speed stayed the same, the graph would be flat and the one-second markers evenly spaced. They were not."));
        }

        public static NumQuestionDefinition GraphShape(string id, string prompt, NumSpeedTrend actual, string why)
        {
            return new NumQuestionDefinition(id, prompt, why,
                new NumAnswerChoice("Rising line", actual == NumSpeedTrend.Increasing, "The graph rises only when the numerical speed rises. Here the speed went down."),
                new NumAnswerChoice("Approximately flat line", actual == NumSpeedTrend.Constant, "A flat speed-time line means unchanged speed. The recorded speed changed here."),
                new NumAnswerChoice("Falling line", actual == NumSpeedTrend.Decreasing, "The graph falls only when the numerical speed falls. Here the speed went up."));
        }

        /// <summary>"Which checkpoint was fastest/slowest?" with the recorded checkpoints as choices.</summary>
        public static NumQuestionDefinition ExtremeCheckpoint(string id, IList<NumCheckpointResult> cps, bool fastest, string why)
        {
            int target = fastest ? NumVelocityAnalyzer.IndexOfMaxSpeed(cps) : NumVelocityAnalyzer.IndexOfMinSpeed(cps);
            var q = new NumQuestionDefinition { id = id, explanation = why, prompt = fastest ? "Which checkpoint had the HIGHEST speed?" : "Which checkpoint had the LOWEST speed?" };
            for (int i = 0; i < cps.Count; i++)
            {
                string feedback = fastest
                    ? $"{cps[i].title} read {NumAnswerEvaluator.FormatSpeed(cps[i].Speed)}, which is not the highest reading."
                    : $"{cps[i].title} read {NumAnswerEvaluator.FormatSpeed(cps[i].Speed)}, which is not the lowest reading.";
                q.choices.Add(new NumAnswerChoice(cps[i].title.Replace("\n", " "), i == target, feedback));
            }
            return q;
        }

        public static NumQuestionDefinition EqualDistances(string id, string why)
        {
            return new NumQuestionDefinition(id, "Did equal one-second intervals cover equal distances along the climb?", why,
                new NumAnswerChoice("Unequal distances: the markers got closer, so the motion is non-uniform", true, ""),
                new NumAnswerChoice("Equal distances: so the motion is uniform", false, "Look at the one-second markers: their gaps shrink on the climb. Unequal distances in equal times means non-uniform motion."),
                new NumAnswerChoice("Equal distances, but the speed still changed", false, "If speed changes, the distance covered each second must change too. The marker gaps shrank."));
        }

        public static NumQuestionDefinition IntervalClassification(string id, string sectionName, NumSpeedTrend actual)
        {
            var q = GraphShape(id, $"On the graph, the interval for <b>{sectionName}</b> was...", actual,
                $"The recorded speed {TrendWord(actual)} through {sectionName}, so that part of the graph is {GraphWord(actual).ToLowerInvariant()}.");
            return q;
        }

        public static NumQuestionDefinition VelocityAtConstantSpeed(float speed)
        {
            string s = NumAnswerEvaluator.FormatSpeed(speed);
            return new NumQuestionDefinition("velocity_turn",
                $"The coaster stayed close to {s} while its direction changed. Did its velocity change?",
                "Velocity has a size (speed) and a direction. The direction arrow turned, so the velocity changed even though the speed hardly changed.",
                new NumAnswerChoice("Yes, because velocity includes direction", true, ""),
                new NumAnswerChoice("No, because the speed stayed the same", false, "A turn can change velocity while speed remains constant: velocity includes direction."),
                new NumAnswerChoice("Only if the speed number changes", false, "The speed number measures size only. Direction is part of velocity too, and it changed in the turn."));
        }

        public static NumQuestionDefinition ReduceChoices(NumQuestionDefinition q, System.Random rng)
        {
            if (q.choices.Count <= 2) return q;
            var r = new NumQuestionDefinition { id = q.id, prompt = q.prompt, explanation = q.explanation };
            int ci = q.CorrectIndex;
            var wrong = new List<int>();
            for (int i = 0; i < q.choices.Count; i++) if (i != ci) wrong.Add(i);
            int keep = wrong[rng.Next(wrong.Count)];
            for (int i = 0; i < q.choices.Count; i++) if (i == ci || i == keep) r.choices.Add(q.choices[i]);
            return r;
        }
    }
}