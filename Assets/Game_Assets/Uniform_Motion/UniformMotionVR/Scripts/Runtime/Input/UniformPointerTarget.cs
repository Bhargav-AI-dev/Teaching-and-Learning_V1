using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Anything the XR ray or the mouse can point at and press. Colliders register themselves once, so a
    /// pointer hit is resolved by dictionary lookup instead of a component search.</summary>
    public abstract class UniformPointerTarget : MonoBehaviour
    {
        static readonly Dictionary<Collider, UniformPointerTarget> Registry = new Dictionary<Collider, UniformPointerTarget>();

        [SerializeField] internal Collider[] pointerColliders = new Collider[0];
        [SerializeField] internal GameObject hoverVisual;

        bool hovered;

        public virtual bool IsInteractable => isActiveAndEnabled;
        public bool IsHovered => hovered;

        protected virtual void OnEnable()
        {
            for (int i = 0; i < pointerColliders.Length; i++) if (pointerColliders[i] != null) Registry[pointerColliders[i]] = this;
        }

        protected virtual void OnDisable()
        {
            for (int i = 0; i < pointerColliders.Length; i++)
                if (pointerColliders[i] != null && Registry.TryGetValue(pointerColliders[i], out var t) && t == this) Registry.Remove(pointerColliders[i]);
            SetHovered(false);
        }

        public void SetHovered(bool value)
        {
            hovered = value;
            if (hoverVisual != null) hoverVisual.SetActive(value && IsInteractable);
        }

        /// <summary>Pressed by trigger, left click or a test; <paramref name="hitPoint"/> is where the ray hit.</summary>
        public abstract void Press(Vector3 hitPoint);

        public static bool TryResolve(Collider c, out UniformPointerTarget target)
        {
            target = null;
            return c != null && Registry.TryGetValue(c, out target) && target != null;
        }
    }
}