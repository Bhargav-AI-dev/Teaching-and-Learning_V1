using System;
using System.Collections.Generic;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Everything that must survive a reload: reached level, solved IDs, layout, variant history and assessment rounds.</summary>
    [Serializable]
    public sealed class EomSessionProgress
    {
        public int version = 1;
        /// <summary>1 assembly, 2 escape, 3 gallery, 4 final assessment, 5 topic complete.</summary>
        public int level = 1;
        public int layoutId;
        public List<string> escapeSolved = new List<string>();
        public List<string> gallerySolved = new List<string>();
        public int assessmentRound;
        public int lastScore = -1;
        public bool topicComplete;
        public EomVariantHistory history = new EomVariantHistory();

        public bool MarkSolved(List<string> list, string id)
        {
            if (list.Contains(id)) return false;
            list.Add(id);
            return true;
        }

        public void ResetFrom(int fromLevel)
        {
            if (fromLevel <= 2) escapeSolved.Clear();
            if (fromLevel <= 3) gallerySolved.Clear();
            level = fromLevel;
            topicComplete = false;
        }
    }
}