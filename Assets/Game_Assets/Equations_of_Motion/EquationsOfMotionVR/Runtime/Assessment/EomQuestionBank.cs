using System.Collections.Generic;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Picks one question per equation family: the canonical question first, then unseen equivalents.</summary>
    public sealed class EomQuestionBank
    {
        readonly List<EomQuestionDefinition> questions;
        readonly EomVariantHistory history;

        public EomQuestionBank(List<EomQuestionDefinition> questions, EomVariantHistory history)
        {
            this.questions = questions; this.history = history;
        }

        public List<EomQuestionDefinition> ForFamily(EomEquationId f)
        {
            var l = new List<EomQuestionDefinition>();
            foreach (var q in questions) if (q.family == f) l.Add(q);
            return l;
        }

        public EomQuestionDefinition Find(string id)
        {
            foreach (var q in questions) if (q.id == id) return q;
            return null;
        }

        /// <summary>Round 0 uses the canonical (first) question of each family; later rounds draw unseen ones.</summary>
        public List<EomQuestionDefinition> Draw(int round)
        {
            var set = new List<EomQuestionDefinition>();
            foreach (var f in new[] { EomEquationId.VelocityTime, EomEquationId.DisplacementTime, EomEquationId.VelocityDisplacement })
            {
                var pool = ForFamily(f);
                if (pool.Count == 0) continue;
                string key = "question-" + f;
                if (round == 0) { history.MarkUsed(key, pool[0].id); set.Add(pool[0]); continue; }
                var ids = new List<string>();
                foreach (var q in pool) ids.Add(q.id);
                set.Add(Find(history.Next(key, ids)));
            }
            return set;
        }
    }
}