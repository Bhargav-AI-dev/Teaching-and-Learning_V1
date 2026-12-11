using System;
using System.Collections.Generic;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>A problem family with its title, concept and the bank of equivalent variants used for first attempts and retries.</summary>
    [Serializable]
    public sealed class EomProblemDefinition
    {
        public EomProblemFamily family;
        public string title = string.Empty;
        public string concept = string.Empty;
        public List<EomProblemVariant> variants = new List<EomProblemVariant>();
        /// <summary>Planned problems (EomPlanLoader): a wrong answer brings the next one in list order instead of a random unseen one.</summary>
        [NonSerialized] public bool ordered;

        /// <summary>The id after <paramref name="id"/> in list order, wrapping round.</summary>
        public string NextAfter(string id)
        {
            int i = variants.FindIndex(v => v.id == id);
            return variants[(i + 1) % variants.Count].id;
        }

        public EomProblemVariant Find(string id)
        {
            foreach (var v in variants) if (v.id == id) return v;
            return null;
        }

        public List<string> Ids()
        {
            var l = new List<string>();
            foreach (var v in variants) l.Add(v.id);
            return l;
        }
    }
}