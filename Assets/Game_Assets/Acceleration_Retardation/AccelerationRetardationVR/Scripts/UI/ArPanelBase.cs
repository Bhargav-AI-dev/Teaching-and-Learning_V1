using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Base for the world-space popup panels: a root that is shown or hidden as a whole.</summary>
    public abstract class ArPanelBase : MonoBehaviour
    {
        public GameObject panelRoot;

        public bool IsShown { get { return panelRoot != null && panelRoot.activeSelf; } }

        public virtual void Show()
        {
            if (panelRoot != null) panelRoot.SetActive(true);
        }

        public virtual void Hide()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }
    }
}
