using System;
using System.Collections.Generic;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Chooses the mission variant for each attempt: seeded, never the same one twice in a row, and every variant is used before any repeats.
    /// With a student's plan, a planned level plays its missions in the plan's order instead, and the rescue questions follow the plan's kinds.</summary>
    public sealed class ArMissionPicker
    {
        readonly Random rng;
        readonly Dictionary<int, List<string>> used = new Dictionary<int, List<string>>();
        readonly Dictionary<int, string> last = new Dictionary<int, string>();

        int questionTurn;

        /// <summary>The student's checked plan, or null (guest, no plan).</summary>
        public ArActivePlan plan;

        public ArMissionPicker(int seed) { rng = new Random(seed); }

        public ArRocketMissionVariant Next(ArRocketMissionDefinition def)
        {
            if (def == null || def.variants.Count == 0) throw new ArgumentException("definition has no variants");
            var planned = plan != null ? plan.Level(def.level) : null;
            if (planned != null && planned.variants.Count > 0)
            {
                string before;
                last.TryGetValue(def.level, out before);
                var v = def.Find(planned.NextVariant(before));
                if (v != null) { last[def.level] = v.variantId; return v; }
            }
            List<string> u;
            if (!used.TryGetValue(def.level, out u)) { u = new List<string>(); used[def.level] = u; }
            var pool = new List<ArRocketMissionVariant>();
            foreach (var v in def.variants) if (v != null && !u.Contains(v.variantId)) pool.Add(v);
            if (pool.Count == 0) { u.Clear(); foreach (var v in def.variants) if (v != null) pool.Add(v); }
            string prev;
            last.TryGetValue(def.level, out prev);
            if (pool.Count > 1 && prev != null) pool.RemoveAll(v => v.variantId == prev);
            var pick = pool[rng.Next(pool.Count)];
            u.Add(pick.variantId);
            last[def.level] = pick.variantId;
            return pick;
        }

        public int NextSeed() { return rng.Next(1, int.MaxValue); }

        /// <summary>The next rescue question: a random kind, or with a plan the plan's kinds in turn.</summary>
        public ArRescueQuestion NextQuestion()
        {
            int seed = NextSeed();
            if (plan == null || plan.questionKinds.Count == 0) return ArRescueQuestionBank.Create(seed);
            return ArRescueQuestionBank.Create(seed, plan.questionKinds[questionTurn++ % plan.questionKinds.Count]);
        }
    }
}