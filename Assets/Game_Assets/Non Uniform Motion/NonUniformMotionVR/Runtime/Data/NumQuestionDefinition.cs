using System;
using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>A multiple-choice question. Exactly one choice is correct.</summary>
    [Serializable]
    public sealed class NumQuestionDefinition
    {
        public string id;
        public string prompt;
        public List<NumAnswerChoice> choices = new List<NumAnswerChoice>();
        public string explanation;

        public NumQuestionDefinition() { }

        public NumQuestionDefinition(string id, string prompt, string explanation, params NumAnswerChoice[] options)
        {
            this.id = id;
            this.prompt = prompt;
            this.explanation = explanation;
            choices.AddRange(options);
        }

        public int CorrectIndex
        {
            get
            {
                for (int i = 0; i < choices.Count; i++) if (choices[i].correct) return i;
                return -1;
            }
        }

        public string Validate()
        {
            if (string.IsNullOrEmpty(prompt)) return $"question {id} has no prompt";
            if (choices.Count < 2) return $"question {id} has fewer than 2 choices";
            int n = 0;
            var seen = new HashSet<string>();
            foreach (var c in choices)
            {
                if (c.correct) n++;
                if (!seen.Add(c.text)) return $"question {id} repeats choice '{c.text}'";
            }
            return n == 1 ? null : $"question {id} has {n} correct choices";
        }

        /// <summary>Returns a copy with the choices shuffled deterministically.</summary>
        public NumQuestionDefinition Shuffled(Random rng)
        {
            var q = new NumQuestionDefinition { id = id, prompt = prompt, explanation = explanation };
            q.choices.AddRange(choices);
            for (int i = q.choices.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var t = q.choices[i]; q.choices[i] = q.choices[j]; q.choices[j] = t;
            }
            return q;
        }
    }
}