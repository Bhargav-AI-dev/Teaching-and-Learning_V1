using TMPro;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>The "9. EQUATIONS OF MOTION" title board.</summary>
    public sealed class EomTitlePresenter : MonoBehaviour
    {
        public TMP_Text title;
        public TMP_Text subtitle;

        public void SetSubtitle(string text) { if (subtitle != null) subtitle.text = text; }
    }
}