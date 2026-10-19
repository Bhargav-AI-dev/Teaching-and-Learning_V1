using TMPro;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Gallery board texts: problem, round counter, feedback.</summary>
    public sealed class EomGalleryPresenter : MonoBehaviour
    {
        public TMP_Text problem;
        public TMP_Text round;
        public TMP_Text feedback;

        public void SetProblem(string text) { if (problem != null) problem.text = text; }
        public void SetRound(int n, int total) { if (round != null) round.text = "ROUND " + n + " / " + total; }
        public void SetFeedback(string text, Color c) { if (feedback != null) { feedback.text = text; feedback.color = c; } }
    }
}