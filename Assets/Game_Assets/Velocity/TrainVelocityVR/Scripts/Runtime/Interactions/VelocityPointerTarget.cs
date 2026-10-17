using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Anything the left ray (XR) or the mouse ray (desktop) can press. Colliders register in a map on enable so
    /// the router resolves hits without component searches.
    /// </summary>
    public abstract class VelocityPointerTarget : MonoBehaviour
    {
        static readonly Dictionary<Collider, VelocityPointerTarget> Map = new Dictionary<Collider, VelocityPointerTarget>();

        [SerializeField] Collider[] pointerColliders = new Collider[0];
        [SerializeField] GameObject hoverIndicator;

        bool hovered;

        public bool Hovered => hovered;
        public virtual bool IsInteractable => isActiveAndEnabled;

        public static bool TryResolve(Collider collider, out VelocityPointerTarget target)
        {
            if (collider != null && Map.TryGetValue(collider, out target) && target != null && target.isActiveAndEnabled) return true;
            target = null;
            return false;
        }

        public void SetPointerColliders(Collider[] colliders, GameObject hoverObject)
        {
            pointerColliders = colliders ?? new Collider[0];
            hoverIndicator = hoverObject;
        }

        protected virtual void OnEnable()
        {
            for (int i = 0; i < pointerColliders.Length; i++) if (pointerColliders[i] != null) Map[pointerColliders[i]] = this;
            SetHovered(false);
        }

        protected virtual void OnDisable()
        {
            for (int i = 0; i < pointerColliders.Length; i++)
            {
                var c = pointerColliders[i];
                if (c != null && Map.TryGetValue(c, out var owner) && owner == this) Map.Remove(c);
            }
            hovered = false;
        }

        public void SetHovered(bool value)
        {
            hovered = value;
            if (hoverIndicator != null && hoverIndicator.activeSelf != (value && IsInteractable)) hoverIndicator.SetActive(value && IsInteractable);
        }

        /// <summary>Pointer press (trigger / left click). Implementations route through the flow controller.</summary>
        public abstract void Press();
    }
}