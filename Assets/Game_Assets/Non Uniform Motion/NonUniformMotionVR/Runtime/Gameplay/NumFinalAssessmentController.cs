using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Exactly three questions, one at a time, answer order shuffled; the correct answer is revealed only
    /// after each submission. The score routes 3 / 2 / 0-1.</summary>
    public sealed class NumFinalAssessmentController
    {
        readonly List<NumQuestionDefinition> questions = new List<NumQuestionDefinition>();
        readonly List<bool> results = new List<bool>();

        public int Index { get; private set; }
        public int Count => questions.Count;
        public int Score { get; private set; }
        public bool Finished => Index >= questions.Count;
        public NumQuestionDefinition Current => Finished ? null : questions[Index];
        public IReadOnlyList<bool> Results => results;

        public NumFinalAssessmentController(IList<NumQuestionDefinition> source, int seed)
        {
            var rng = new System.Random(seed);
            foreach (var q in source) questions.Add(q.Shuffled(rng));
        }

        /// <summary>Submits an answer to the current question. Returns whether it was correct.</summary>
        public bool Submit(int choice)
        {
            if (Finished) return false;
            var q = questions[Index];
            bool ok = choice >= 0 && choice < q.choices.Count && q.choices[choice].correct;
            results.Add(ok);
            if (ok) Score++;
            return ok;
        }

        public void Advance() { if (!Finished) Index++; }

        public NumRouteDestination Destination => NumSceneRouter.Route(Score);
    }
}