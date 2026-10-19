using TMPro;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Shows the CC BY 4.0 credits generated from the GLB metadata.</summary>
    public sealed class EomCreditsPresenter : MonoBehaviour
    {
        public TMP_Text text;
        public EomGameConfig config;

        void Start() { Apply(); }

        public void Apply() { if (text != null && config != null) text.text = config.creditsText; }
    }
}