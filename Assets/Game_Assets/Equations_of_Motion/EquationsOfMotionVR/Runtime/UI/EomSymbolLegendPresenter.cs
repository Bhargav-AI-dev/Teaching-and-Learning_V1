using TMPro;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Optional symbol-definition help card (u, v, a, t, s and the constant-acceleration condition).</summary>
    public sealed class EomSymbolLegendPresenter : MonoBehaviour
    {
        public GameObject card;
        public TMP_Text body;
        public bool Visible { get { return card != null && card.activeSelf; } }

        public static string Text()
        {
            return "u  initial velocity (m/s)\nv  final velocity (m/s)\na  constant acceleration (m/s\u00b2)\nt  time (s)\ns  displacement (m)\n\n" + EomEquationDefinition.Condition;
        }

        public void SetVisible(bool on)
        {
            if (body != null) body.text = Text();
            if (card != null) card.SetActive(on);
        }

        public void Toggle() { SetVisible(!Visible); }
    }
}