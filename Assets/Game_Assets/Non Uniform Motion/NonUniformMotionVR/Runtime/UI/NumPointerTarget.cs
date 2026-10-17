using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Anything the XR ray or the mouse can hover and press (world-space buttons).</summary>
    public abstract class NumPointerTarget : MonoBehaviour
    {
        public GameObject hoverVisual;
        public bool Hovered { get; private set; }
        public abstract bool IsInteractable { get; }
        public abstract void Press();

        public void SetHovered(bool value)
        {
            Hovered = value && IsInteractable;
            if (hoverVisual != null && hoverVisual.activeSelf != Hovered) hoverVisual.SetActive(Hovered);
            OnHoverChanged();
        }

        protected virtual void OnHoverChanged() { }

        protected virtual void OnDisable() { SetHovered(false); }
    }
}