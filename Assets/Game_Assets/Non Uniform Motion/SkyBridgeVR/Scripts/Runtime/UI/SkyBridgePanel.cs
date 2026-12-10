using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Base of every world-space panel: one canvas object shown or hidden as a whole.</summary>
    public abstract class SkyBridgePanel : MonoBehaviour
    {
        public bool IsVisible => gameObject.activeSelf;

        public virtual void Hide() { if (gameObject.activeSelf) gameObject.SetActive(false); }

        protected void Open() { if (!gameObject.activeSelf) gameObject.SetActive(true); }

        protected static void Set(TMPro.TMP_Text text, string value)
        {
            if (text != null && text.text != value) text.text = value;
        }

        protected static void Visible(Component c, bool on)
        {
            if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
        }
    }
}
