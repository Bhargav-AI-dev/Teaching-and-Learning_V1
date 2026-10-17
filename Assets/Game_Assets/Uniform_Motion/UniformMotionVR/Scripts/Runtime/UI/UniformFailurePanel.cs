using TMPro;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Attempt evidence after a miss: learner value, actual value, error and the substituted equation,
    /// with WATCH ATTEMPT and CONTINUE TO NEW CHALLENGE.</summary>
    public sealed class UniformFailurePanel : UniformModalPanel
    {
        [SerializeField] internal TMP_Text hintText;

        public void ShowFailure(string title, string evidence, string hint)
        {
            Show(title, evidence, "CONTINUE TO NEW CHALLENGE", "WATCH ATTEMPT");
            if (hintText != null) hintText.text = hint;
        }
    }
}