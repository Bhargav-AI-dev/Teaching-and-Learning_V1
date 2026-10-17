using System;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>One answer option. <see cref="feedback"/> names the misconception behind a wrong option.</summary>
    [Serializable]
    public sealed class NumAnswerChoice
    {
        public string text;
        public bool correct;
        public string feedback;

        public NumAnswerChoice() { }

        public NumAnswerChoice(string text, bool correct, string feedback = "")
        {
            this.text = text;
            this.correct = correct;
            this.feedback = feedback;
        }
    }
}