using System.Collections.Generic;

namespace DistanceDisplacement
{
    /// <summary>Every state of the three-level lesson, in play order.</summary>
    public enum DDGameState
    {
        Intro,
        L1_Observe, L1_Predict, L1_Walk, L1_Reveal,
        L2_Brief, L2_Walk, L2_Predict, L2_Result, L2_Quiz,
        L3_Out, L3_Predict, L3_Back, L3_Result,
        Complete
    }

    /// <summary>The allowed transitions. The game manager refuses any other move, and validation checks that every state is reachable.</summary>
    public static class DDGameFlow
    {
        public static readonly Dictionary<DDGameState, DDGameState[]> Next = new Dictionary<DDGameState, DDGameState[]>
        {
            { DDGameState.Intro, new[] { DDGameState.L1_Observe } },
            { DDGameState.L1_Observe, new[] { DDGameState.L1_Predict } },
            { DDGameState.L1_Predict, new[] { DDGameState.L1_Walk } },
            { DDGameState.L1_Walk, new[] { DDGameState.L1_Reveal } },
            // Reveal can send the learner on a bonus walk, replay the level or go on to Level 2.
            { DDGameState.L1_Reveal, new[] { DDGameState.L1_Walk, DDGameState.L1_Observe, DDGameState.L2_Brief } },
            { DDGameState.L2_Brief, new[] { DDGameState.L2_Walk } },
            { DDGameState.L2_Walk, new[] { DDGameState.L2_Predict, DDGameState.L2_Result } },
            { DDGameState.L2_Predict, new[] { DDGameState.L2_Walk } },
            { DDGameState.L2_Result, new[] { DDGameState.L2_Quiz } },
            { DDGameState.L2_Quiz, new[] { DDGameState.L2_Brief, DDGameState.L3_Out } },
            { DDGameState.L3_Out, new[] { DDGameState.L3_Predict } },
            { DDGameState.L3_Predict, new[] { DDGameState.L3_Back } },
            { DDGameState.L3_Back, new[] { DDGameState.L3_Result } },
            { DDGameState.L3_Result, new[] { DDGameState.L3_Out, DDGameState.Complete } },
            { DDGameState.Complete, new[] { DDGameState.Intro, DDGameState.L1_Observe } },
        };

        public static bool Allowed(DDGameState from, DDGameState to)
        {
            return Next.TryGetValue(from, out var targets) && System.Array.IndexOf(targets, to) >= 0;
        }

        /// <summary>States reachable from Intro by following the transition table.</summary>
        public static HashSet<DDGameState> Reachable()
        {
            var seen = new HashSet<DDGameState> { DDGameState.Intro };
            var open = new Queue<DDGameState>(seen);
            while (open.Count > 0)
                foreach (var next in Next[open.Dequeue()])
                    if (seen.Add(next)) open.Enqueue(next);
            return seen;
        }

        public static int LevelOf(DDGameState state)
        {
            if (state >= DDGameState.L1_Observe && state <= DDGameState.L1_Reveal) return 0;
            if (state >= DDGameState.L2_Brief && state <= DDGameState.L2_Quiz) return 1;
            if (state >= DDGameState.L3_Out && state <= DDGameState.L3_Result) return 2;
            return -1;
        }
    }
}
