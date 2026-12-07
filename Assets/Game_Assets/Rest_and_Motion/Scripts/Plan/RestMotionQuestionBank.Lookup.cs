namespace TeachingAndLearning.RestAndMotion
{
    /// <summary>The concept questions asked after Level 3 (the generated half, RestMotionQuestionBank.cs, holds them).
    /// Each has 3 options for the pop-up's three answer buttons.</summary>
    public static partial class RestMotionQuestionBank
    {
        public sealed class Entry
        {
            public string id, concept, misconception, prompt, explanation;
            public int difficulty, correct;
            public string[] options;
        }

        static Entry Q(string id, string concept, int difficulty, string misconception, string prompt, string[] options, int correct, string explanation)
        {
            return new Entry { id = id, concept = concept, difficulty = difficulty, misconception = misconception, prompt = prompt,
                               options = options, correct = correct, explanation = explanation };
        }

        /// <summary>The question with this id, or null.</summary>
        public static Entry Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var q in All) if (q.id == id) return q;
            return null;
        }
    }
}
