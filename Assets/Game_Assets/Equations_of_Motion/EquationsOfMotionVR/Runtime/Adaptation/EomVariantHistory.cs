using System;
using System.Collections.Generic;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Seeded shuffle-bag state (serialisable for persistence). Unseen IDs are chosen before any repeat, the immediately
    /// previous ID is always excluded when another exists, and the bag refills only after every ID was seen.
    /// </summary>
    [Serializable]
    public sealed class EomVariantHistory
    {
        [Serializable]
        public sealed class Bag
        {
            public string key = string.Empty;
            public List<string> seen = new List<string>();
            public string last = string.Empty;
        }

        public int seed = 9;
        public int draws;
        public List<Bag> bags = new List<Bag>();

        public Bag Get(string key)
        {
            foreach (var b in bags) if (b.key == key) return b;
            var nb = new Bag { key = key };
            bags.Add(nb);
            return nb;
        }

        public string Last(string key) { return Get(key).last; }

        /// <summary>Marks an ID as used without drawing (first attempts use the canonical ID).</summary>
        public void MarkUsed(string key, string id)
        {
            var b = Get(key);
            if (!b.seen.Contains(id)) b.seen.Add(id);
            b.last = id;
        }

        public string Next(string key, IList<string> ids)
        {
            if (ids == null || ids.Count == 0) throw new ArgumentException("no variant ids for " + key);
            var b = Get(key);
            var candidates = new List<string>();
            foreach (var id in ids) if (!b.seen.Contains(id) && id != b.last) candidates.Add(id);
            if (candidates.Count == 0)
            {
                b.seen.Clear();
                foreach (var id in ids) if (id != b.last) candidates.Add(id);
                if (candidates.Count == 0) candidates.Add(ids[0]);
            }
            var rng = new Random(unchecked(seed * 486187739 + draws * 16777619 + StableHash(key)));
            draws++;
            string pick = candidates[rng.Next(candidates.Count)];
            b.seen.Add(pick);
            b.last = pick;
            return pick;
        }

        static int StableHash(string s) { unchecked { int h = 23; foreach (char ch in s) h = h * 31 + ch; return h; } }

        public void Clear() { bags.Clear(); draws = 0; }
    }
}