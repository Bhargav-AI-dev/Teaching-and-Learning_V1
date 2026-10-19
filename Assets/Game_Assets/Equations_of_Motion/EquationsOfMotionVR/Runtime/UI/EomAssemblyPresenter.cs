using TMPro;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Level 1 board texts: progress counter, feedback line and per-row status. Displays typed state only.</summary>
    public sealed class EomAssemblyPresenter : MonoBehaviour
    {
        public TMP_Text progress;
        public TMP_Text feedback;
        public static readonly Color Good = new Color(0.35f, 0.95f, 0.45f);
        public static readonly Color Bad = new Color(1f, 0.62f, 0.25f);
        public static readonly Color Neutral = new Color(0.95f, 0.96f, 1f);

        public void SetProgress(int verified) { if (progress != null) progress.text = verified + "/3 EQUATIONS COMPLETE"; }

        public void SetFeedback(string text, Color c) { if (feedback != null) { feedback.text = text; feedback.color = c; } }
    }
}