using System;
using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Picks the concept question for a heart: distinct within the level session, the level's preferred ids first,
    /// never the question asked just before (also across levels), options shuffled. One submission per question.
    /// </summary>
    public sealed class SkyBridgeRecoveryQuestionController
    {
        readonly List<SkyBridgeQuestionDefinition> bank;
        readonly Random random;
        readonly HashSet<string> usedInSession = new HashSet<string>();
        readonly List<string> preferred = new List<string>();
        string lastAsked;

        public SkyBridgeShuffledQuestion Current { get; private set; }
        public int Slot { get; private set; } = -1;
        public bool Submitted { get; private set; }
        public int SubmittedIndex { get; private set; } = -1;

        public SkyBridgeRecoveryQuestionController(IEnumerable<SkyBridgeQuestionDefinition> questions, int seed)
        {
            bank = new List<SkyBridgeQuestionDefinition>();
            foreach (var q in questions) if (q != null) bank.Add(q);
            random = new Random(seed);
        }

        /// <summary>A new level session: questions may be used again, the level's preferences apply.</summary>
        public void NewSession(IEnumerable<string> preferredIds)
        {
            usedInSession.Clear();
            preferred.Clear();
            if (preferredIds != null) preferred.AddRange(preferredIds);
            Current = null;
            Slot = -1;
        }

        /// <summary>The question for the given heart slot, or null when the bank is exhausted for this session.</summary>
        public SkyBridgeShuffledQuestion Ask(int slot)
        {
            var pool = new List<SkyBridgeQuestionDefinition>();
            foreach (var id in preferred)
                foreach (var q in bank)
                    if (q.questionId == id && !usedInSession.Contains(id) && id != lastAsked) pool.Add(q);
            if (pool.Count == 0)
                foreach (var q in bank)
                    if (!usedInSession.Contains(q.questionId) && q.questionId != lastAsked) pool.Add(q);
            if (pool.Count == 0)
                foreach (var q in bank)
                    if (!usedInSession.Contains(q.questionId)) pool.Add(q);
            if (pool.Count == 0) { Current = null; return null; }
            var pick = pool[random.Next(pool.Count)];
            usedInSession.Add(pick.questionId);
            lastAsked = pick.questionId;
            Current = new SkyBridgeShuffledQuestion(pick, random);
            Slot = slot;
            Submitted = false;
            SubmittedIndex = -1;
            return Current;
        }

        /// <summary>Judges the chosen option once. Returns null for a duplicate or stale submission.</summary>
        public bool? Submit(int displayIndex, SkyBridgeShuffledQuestion question)
        {
            if (Current == null || Submitted || !ReferenceEquals(question, Current)) return null;
            if (displayIndex < 0 || displayIndex >= Current.options.Length) return null;
            Submitted = true;
            SubmittedIndex = displayIndex;
            return Current.IsCorrect(displayIndex);
        }
    }
}
