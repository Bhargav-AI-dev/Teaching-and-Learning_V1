using System;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>A floor disc the learner points at and presses to teleport there. Works with the XR ray and the mouse.</summary>
    public sealed class ArTeleportPoint : MonoBehaviour, ArIControlInteractable
    {
        public ArPlayerLocomotion locomotion;
        public Renderer discRenderer;
        public Renderer ringRenderer;
        public string pointName = string.Empty;
        public Color idleColor = new Color(0.25f, 0.85f, 0.95f, 0.45f);
        public Color hoverColor = new Color(1f, 0.85f, 0.2f, 0.7f);

        MaterialPropertyBlock block;
        bool hovered;

        public event Action<ArTeleportPoint> Used;
        public int UseCount { get; private set; }

        public Transform Anchor { get { return transform; } }
        public bool Interactable { get { return isActiveAndEnabled && locomotion != null && locomotion.Settings != null && locomotion.Settings.TeleportAllowed; } }
        public bool IsGrabbed { get { return false; } }
        public bool IsHovered { get { return hovered; } }

        void Awake() { Paint(); }

        void Paint()
        {
            if (block == null) block = new MaterialPropertyBlock();
            Color c = hovered ? hoverColor : idleColor;
            foreach (var r in new[] { discRenderer, ringRenderer })
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", r == ringRenderer ? new Color(c.r, c.g, c.b, 0.95f) : c);
                r.SetPropertyBlock(block);
            }
        }

        public void OnHoverBegin() { hovered = true; Paint(); }
        public void OnHoverEnd() { hovered = false; Paint(); }

        public void OnPressed()
        {
            if (!Interactable) return;
            UseCount++;
            locomotion.TeleportTo(transform.position, true);
            if (Used != null) Used(this);
        }

        public void OnGrabBegin(Vector3 handWorldPoint, int handIndex) { }
        public void OnGrabUpdate(Vector3 handWorldPoint) { }
        public void OnGrabEnd() { }
        public float DistanceToHandle(Vector3 worldPoint) { return Vector3.Distance(transform.position, worldPoint); }

        /// <summary>Shows or hides the discs (they are hidden when only smooth walking is chosen).</summary>
        public void SetShown(bool shown) { if (gameObject.activeSelf != shown) gameObject.SetActive(shown); }
    }
}