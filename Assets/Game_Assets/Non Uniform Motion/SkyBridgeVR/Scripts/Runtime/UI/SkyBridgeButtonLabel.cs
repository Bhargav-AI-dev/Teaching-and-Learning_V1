using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>A uGUI button with its label and base colour, so views can relabel, recolour and disable it clearly
    /// (disabled buttons are greyed and say so through their label, never by colour alone).</summary>
    public sealed class SkyBridgeButtonLabel : MonoBehaviour
    {
        public Button button;
        public TMP_Text label;
        public Image background;
        public Color baseColor = new Color(0.14f, 0.3f, 0.56f, 1f);

        public void SetText(string text) { if (label != null && label.text != text) label.text = text; }

        public void SetInteractable(bool on)
        {
            if (button != null) button.interactable = on;
            if (background != null) background.color = on ? baseColor : SkyBridgeTheme.ButtonDisabled;
            if (label != null) label.alpha = on ? 1f : 0.55f;
        }

        public void SetColor(Color c)
        {
            if (background != null) background.color = c;
        }

        public void SetVisible(bool on) { if (gameObject.activeSelf != on) gameObject.SetActive(on); }
    }
}
