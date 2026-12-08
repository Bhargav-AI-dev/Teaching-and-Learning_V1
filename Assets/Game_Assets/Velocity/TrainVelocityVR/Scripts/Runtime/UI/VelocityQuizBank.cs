using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// The final check's questions by concept, the same ids, concepts and answers as StudentData/velocity/
    /// question_bank.json (keep the two in step). Slot i checks <see cref="VelocityPlanLoader.Concepts"/>[i]. The scene's
    /// three quiz assets are each slot's standard question; the alternates here are what a retake or a student's plan can
    /// ask instead.
    /// </summary>
    public static class VelocityQuizBank
    {
        public static readonly string[] StandardIds = { "Q1_SameDirection", "Q2_PerpendicularDirections", "Q3_OppositeDirections" };

        public sealed class Entry
        {
            public string id, concept, prompt, explanation;
            public string[] choices;
            public int correct;
        }

        public static readonly Entry[] Alternates =
        {
            E("V_Same_Faster", "same_direction", "Two trains head east over the same 200 m. Train A takes 10 s and Train B takes 20 s. Which train has the greater velocity?", 0,
                new[] { "Train A", "Train B", "They are equal" },
                "Same distance in less time: Train A, 200 / 10 = 20 m/s east."),
            E("V_Same_CatchUp", "same_direction", "Train A moves east at 25 m/s behind Train B, which moves east at 15 m/s. How quickly does Train A close the gap?", 1,
                new[] { "40 m/s", "10 m/s", "25 m/s" },
                "Same direction: subtract the velocities, 25 - 15 = 10 m/s."),
            E("V_Same_Equal", "same_direction", "Train A goes 150 m east in 5 s. Train B goes 90 m east in 3 s. How do their velocities compare?", 2,
                new[] { "Train A is faster", "Train B is faster", "They are equal" },
                "150 / 5 = 30 m/s east and 90 / 3 = 30 m/s east: the same velocity."),
            E("V_Diff_NorthSouth", "different_direction", "One train moves north at 20 m/s and another moves south at 20 m/s. Do they have the same velocity?", 1,
                new[] { "Yes, the speeds are equal", "No, the directions differ", "Only on the same track" },
                "Velocity includes direction: 20 m/s north is not the same as 20 m/s south."),
            E("V_Diff_Describe", "different_direction", "Which of these describes a velocity, not just a speed?", 1,
                new[] { "30 m/s", "30 m/s east", "30 m" },
                "A velocity needs a speed and a direction: 30 m/s east."),
            E("V_Diff_Turn", "different_direction", "A train keeps a steady 15 m/s but turns from heading east to heading north. Did its velocity change?", 1,
                new[] { "No, its speed stayed 15 m/s", "Yes, its direction changed", "Only if it slowed down" },
                "A change of direction changes the velocity, even at the same speed."),
            E("V_Opp_Gap", "opposite_direction", "Train A moves east at 15 m/s and Train B moves west toward it at 5 m/s. How quickly does the gap between them close?", 1,
                new[] { "10 m/s", "20 m/s", "15 m/s" },
                "Opposite directions: add the speeds, 15 + 5 = 20 m/s."),
            E("V_Opp_Meet", "opposite_direction", "Two trains 600 m apart head toward each other at 10 m/s and 20 m/s. When do they meet?", 0,
                new[] { "20 s", "60 s", "30 s" },
                "They close at 10 + 20 = 30 m/s, so they meet after 600 / 30 = 20 s."),
            E("V_Opp_Apart", "opposite_direction", "Two trains leave the same station, one east at 12 m/s and one west at 8 m/s. How far apart are they after 10 s?", 1,
                new[] { "40 m", "200 m", "120 m" },
                "Moving apart in opposite directions: (12 + 8) x 10 = 200 m."),
        };

        static Entry E(string id, string concept, string prompt, int correct, string[] choices, string explanation)
        {
            return new Entry { id = id, concept = concept, prompt = prompt, correct = correct, choices = choices, explanation = explanation };
        }

        static readonly Dictionary<string, VelocityQuizQuestion> made = new Dictionary<string, VelocityQuizQuestion>();

        /// <summary>A question id's concept ("" when unknown).</summary>
        public static string ConceptOf(string id)
        {
            int s = Array.IndexOf(StandardIds, id);
            if (s >= 0) return VelocityPlanLoader.Concepts[s];
            foreach (var e in Alternates) if (e.id == id) return e.concept;
            return "";
        }

        public static bool Knows(string id) => ConceptOf(id).Length > 0;

        /// <summary>An alternate as a quiz question (made once, never saved).</summary>
        public static VelocityQuizQuestion Question(Entry e)
        {
            if (made.TryGetValue(e.id, out var q) && q != null) return q;
            q = ScriptableObject.CreateInstance<VelocityQuizQuestion>();
            q.hideFlags = HideFlags.DontSave;
            q.name = e.id;
            q.prompt = e.prompt;
            q.choices = (string[])e.choices.Clone();
            q.correctIndex = e.correct;
            q.explanation = e.explanation;
            made[e.id] = q;
            return q;
        }

        /// <summary>A slot's questions: its standard one first, then the alternates of its concept.</summary>
        public static List<VelocityQuizQuestion> Pool(VelocityQuizQuestion[] standard, int slot)
        {
            var pool = new List<VelocityQuizQuestion>();
            if (standard != null && slot < standard.Length && standard[slot] != null) pool.Add(standard[slot]);
            foreach (var e in Alternates) if (e.concept == VelocityPlanLoader.Concepts[slot]) pool.Add(Question(e));
            return pool;
        }

        /// <summary>
        /// One question per slot. The first check of a session asks the plan's question for the slot's concept, else the
        /// standard one. A retake asks a question not asked yet this session, and once all were asked any but the one
        /// just asked.
        /// </summary>
        public static VelocityQuizQuestion[] Pick(VelocityQuizQuestion[] standard, IList<string> planned, ICollection<string> asked,
            ICollection<string> last, System.Random rng)
        {
            bool first = asked == null || asked.Count == 0;
            var picked = new VelocityQuizQuestion[VelocityPlanLoader.Concepts.Length];
            for (int s = 0; s < picked.Length; s++)
            {
                var pool = Pool(standard, s);
                if (pool.Count == 0) continue;
                VelocityQuizQuestion q = null;
                if (first)
                {
                    if (planned != null) q = pool.Find(p => planned.Contains(p.name));
                    if (q == null) q = pool[0];
                }
                else
                {
                    var fresh = pool.FindAll(p => !asked.Contains(p.name));
                    if (fresh.Count == 0) fresh = pool.FindAll(p => last == null || !last.Contains(p.name));
                    if (fresh.Count == 0) fresh = pool;
                    q = fresh[rng.Next(fresh.Count)];
                }
                picked[s] = q;
            }
            return picked;
        }
    }
}
