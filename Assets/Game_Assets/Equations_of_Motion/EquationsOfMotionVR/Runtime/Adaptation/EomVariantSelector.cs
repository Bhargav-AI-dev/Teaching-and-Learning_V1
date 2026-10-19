using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Scene-facing wrapper around <see cref="EomVariantHistory"/>: picks problem variants, layouts and question IDs.</summary>
    public sealed class EomVariantSelector : MonoBehaviour
    {
        [SerializeField] EomVariantHistory history = new EomVariantHistory();

        public EomVariantHistory History { get { return history; } set { history = value ?? new EomVariantHistory(); } }

        public void SetSeed(int seed) { history.seed = seed; }

        public string Next(string key, IList<string> ids) { return history.Next(key, ids); }

        public void MarkUsed(string key, string id) { history.MarkUsed(key, id); }

        public string Last(string key) { return history.Last(key); }

        /// <summary>Next Level 1 layout id (0 is the first-attempt layout; retries draw from 1..count-1).</summary>
        public int NextLayout(int count)
        {
            var ids = new List<string>();
            for (int i = 1; i < Mathf.Max(2, count); i++) ids.Add(i.ToString());
            return int.Parse(history.Next("layout", ids));
        }
    }
}