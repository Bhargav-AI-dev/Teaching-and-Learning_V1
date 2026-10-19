using TMPro;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Escape-room shared feedback line (workbench / keypad / hints).</summary>
    public sealed class EomProblemPresenter : MonoBehaviour
    {
        public TMP_Text feedback;
        public TMP_Text activeCardLabel;

        public void SetFeedback(string text, Color c) { if (feedback != null) { feedback.text = text; feedback.color = c; } }

        public void SetActiveCard(int index) { if (activeCardLabel != null) activeCardLabel.text = index >= 0 ? "WORKING ON CARD " + (index + 1) : string.Empty; }
    }
}