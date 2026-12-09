using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>
    /// The final check's questions by concept, the same ids, concepts and answers as StudentData/uniform_motion/
    /// question_bank.json (keep the two in step). Slot 1 checks constant_velocity, slot 2 travel_time, slot 3
    /// future_position. The scene's three quiz assets are each slot's standard question; the alternates here are what a
    /// retake or a student's plan can ask instead.
    /// </summary>
    public static class UniformQuizBank
    {
        public static readonly string[] SlotConcepts = { "constant_velocity", "travel_time", "future_position" };
        public static readonly string[] StandardIds = { "UM_Quiz_Q1_UniformMotion", "UM_Quiz_Q2_Displacement", "UM_Quiz_Q3_FuturePosition" };

        public sealed class Entry
        {
            public string id, concept, prompt;
            public string[] options, misconceptions;
            public int correct;
        }

        public static readonly Entry[] Alternates =
        {
            E("UM_Quiz_CV_EqualSteps", "constant_velocity", "A cart moves 3 m every second, always to the right. What kind of motion is this?", 0,
                new[] { "Uniform motion", "Accelerated motion", "At rest" },
                new[] { "", "Thinks any motion means speeding up.", "Confuses steady motion with being at rest." }),
            E("UM_Quiz_CV_Steps", "constant_velocity", "A ball's positions after each second are 0 m, 2 m, 4 m and 7 m. Is its motion uniform?", 1,
                new[] { "Yes, it keeps moving forward", "No, the last step is longer", "Yes, every step is 2 m" },
                new[] { "Thinks any forward motion is uniform.", "", "Did not check every step: the last one is 3 m." }),
            E("UM_Quiz_CV_Circle", "constant_velocity", "A toy train runs round a circular track at a steady 2 m/s. Is its velocity constant?", 1,
                new[] { "Yes, the speed never changes", "No, its direction keeps changing", "Yes, every lap is the same" },
                new[] { "Confuses constant speed with constant velocity.", "", "Thinks a repeating path means constant velocity." }),
            E("UM_Quiz_TT_Time", "travel_time", "A target moves at 3 m/s. How long does it take to move 12 m?\n<size=80%><color=#3FD8F0>Hint: time t = distance d ÷ speed v</color></size>", 0,
                new[] { "4 s", "36 s", "15 s" },
                new[] { "", "Multiplied distance by speed instead of dividing.", "Added the numbers instead of dividing." }),
            E("UM_Quiz_TT_Distance", "travel_time", "A ball rolls at 2.5 m/s for 4 s. How far does it go?", 1,
                new[] { "6.5 m", "10 m", "1.6 m" },
                new[] { "Added speed and time instead of multiplying.", "", "Divided instead of multiplying (d = v × t)." }),
            E("UM_Quiz_TT_Speed", "travel_time", "A target covers 9 m in 1.5 s at a steady speed. What is its speed?", 1,
                new[] { "13.5 m/s", "6 m/s", "7.5 m/s" },
                new[] { "Multiplied instead of dividing (v = d ÷ t).", "", "Subtracted the time from the distance." }),
            E("UM_Quiz_FP_Forward", "future_position", "A target starts at 1 m and moves at +3 m/s for 2 s. Where does it end up?\n<size=80%><color=#3FD8F0>Hint: end position x = start x<sub>0</sub> + v × t</color></size>", 1,
                new[] { "6 m", "7 m", "4 m" },
                new[] { "Forgot the starting position.", "", "Added the speed to the start but forgot the time." }),
            E("UM_Quiz_FP_Negative", "future_position", "A target starts at 8 m and moves at −2 m/s for 3 s. Where does it end up?", 0,
                new[] { "2 m", "14 m", "6 m" },
                new[] { "", "Ignored the minus sign: a negative velocity moves back toward 0 m.", "Counted only one second of motion." }),
            E("UM_Quiz_FP_Reach", "future_position", "A target starts at 3 m and moves at +1.5 m/s. When does it reach 9 m?", 1,
                new[] { "6 s", "4 s", "2 s" },
                new[] { "Divided 9 m by the speed and forgot it started at 3 m.", "", "Divided the starting position by the speed." }),
        };

        static Entry E(string id, string concept, string prompt, int correct, string[] options, string[] misconceptions)
        {
            return new Entry { id = id, concept = concept, prompt = prompt, correct = correct, options = options, misconceptions = misconceptions };
        }

        static readonly Dictionary<string, UniformQuizQuestion> made = new Dictionary<string, UniformQuizQuestion>();

        /// <summary>A question id's concept ("" when unknown).</summary>
        public static string ConceptOf(string id)
        {
            int s = Array.IndexOf(StandardIds, id);
            if (s >= 0) return SlotConcepts[s];
            foreach (var e in Alternates) if (e.id == id) return e.concept;
            return "";
        }

        public static bool Knows(string id) => ConceptOf(id).Length > 0;

        /// <summary>An alternate as a quiz question (made once, never saved).</summary>
        public static UniformQuizQuestion Question(Entry e)
        {
            if (made.TryGetValue(e.id, out var q) && q != null) return q;
            q = ScriptableObject.CreateInstance<UniformQuizQuestion>();
            q.hideFlags = HideFlags.DontSave;
            q.name = e.id;
            q.prompt = e.prompt;
            q.options = (string[])e.options.Clone();
            q.correctIndex = e.correct;
            q.misconceptions = (string[])e.misconceptions.Clone();
            made[e.id] = q;
            return q;
        }

        /// <summary>A slot's questions: its standard one first, then the alternates of its concept.</summary>
        public static List<UniformQuizQuestion> Pool(UniformQuizQuestion[] standard, int slot)
        {
            var pool = new List<UniformQuizQuestion>();
            if (standard != null && slot < standard.Length && standard[slot] != null) pool.Add(standard[slot]);
            foreach (var e in Alternates) if (e.concept == SlotConcepts[slot]) pool.Add(Question(e));
            return pool;
        }

        /// <summary>
        /// One question per slot. The first check of a session asks the plan's question for the slot's concept, else the
        /// standard one. A retake asks a question not asked yet this session, and once all were asked any but the one
        /// just asked.
        /// </summary>
        public static UniformQuizQuestion[] Pick(UniformQuizQuestion[] standard, IList<string> planned, ICollection<string> asked,
            ICollection<string> last, System.Random rng)
        {
            bool first = asked == null || asked.Count == 0;
            var picked = new UniformQuizQuestion[SlotConcepts.Length];
            for (int s = 0; s < picked.Length; s++)
            {
                var pool = Pool(standard, s);
                if (pool.Count == 0) continue;
                UniformQuizQuestion q = null;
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
