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