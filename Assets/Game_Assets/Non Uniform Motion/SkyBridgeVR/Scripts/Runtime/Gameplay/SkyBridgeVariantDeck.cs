using System;
using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Picks a level's variants as a shuffled bag: unseen ids first, never the id just played, then a reshuffle once
    /// every id has been seen. The canonical first id can open the bag for a new learner, and a plan's order (when
    /// given) is used before the shuffle. One deck per level, kept across retries, restarts and remediation.
    /// </summary>
    public sealed class SkyBridgeVariantDeck
    {
        readonly List<string> ids;
        readonly HashSet<string> seen = new HashSet<string>();
        readonly Random random;
        readonly List<string> planned = new List<string>();

        public string Last { get; private set; }
        public bool CanonicalFirst { get; set; } = true;
        public IReadOnlyList<string> Ids => ids;
        public int SeenCount => seen.Count;

        public SkyBridgeVariantDeck(IEnumerable<string> variantIds, int seed)
        {
            ids = new List<string>(variantIds);
            if (ids.Count == 0) throw new ArgumentException("A deck needs at least one variant id.");
            random = new Random(seed);
        }

        /// <summary>Ids from a plan in play order; unknown ids are ignored.</summary>
        public void SetPlannedOrder(IEnumerable<string> order)
        {
            planned.Clear();
            if (order == null) return;
            foreach (var id in order) if (ids.Contains(id) && !planned.Contains(id)) planned.Add(id);
        }

        public string Next()
        {
            string pick = null;
            if (Last == null && seen.Count == 0 && planned.Count == 0 && CanonicalFirst) pick = ids[0];
            if (pick == null)
                foreach (var p in planned)
                    if (!seen.Contains(p) && p != Last) { pick = p; break; }
            if (pick == null)
            {
                var pool = new List<string>();
                foreach (var id in ids) if (!seen.Contains(id) && id != Last) pool.Add(id);
                if (pool.Count == 0)
                {
                    seen.Clear();
                    foreach (var id in ids) if (id != Last) pool.Add(id);
                    if (pool.Count == 0) pool.Add(ids[0]);   // a single-variant deck can only repeat
                }
                pick = pool[random.Next(pool.Count)];
            }
            seen.Add(pick);
            Last = pick;
            return pick;
        }
    }
}
