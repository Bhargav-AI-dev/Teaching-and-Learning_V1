using System;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Small landing alignment stick: swings about local Z, returns to centre when released. Value -1 (left) .. +1 (right).</summary>
    public sealed class ArAlignmentStickInteractable : MonoBehaviour, ArIControlInteractable
    {
        public Transform pivot;
        public Transform handle;
        public Renderer[] highlightRenderers = new Renderer[0];
        public float maxAngle = 22f;
        public float returnRate = 4f;
        public float grabRadius = 0.22f;
        public ArHapticFeedbackService haptics;

        float value;
        bool grabbed;
        int grabHand = -1;
        bool hovered;
        float driven;
        bool hasDriven;
        float grabOffset;
        MaterialPropertyBlock block;

        public event Action<float> ValueChanged;

        public float Value { get { return value; } }
        public bool IsGrabbed { get { return grabbed; } }
        public Transform Anchor { get { return handle != null ? handle : transform; } }
        public bool Interactable { get { return isActiveAndEnabled; } }

        void Awake() { if (pivot == null) pivot = transform; ApplyVisual(); }

        void ApplyVisual() { if (pivot != null) pivot.localRotation = Quaternion.Euler(0f, 0f, -value * maxAngle); }

        public void SetValue(float v)
        {
            float c = Mathf.Clamp(v, -1f, 1f);
            if (Mathf.Approximately(c, value)) return;
            value = c;
            ApplyVisual();
            if (ValueChanged != null) ValueChanged(value);
        }

        /// <summary>Keyboard / thumbstick input drives the stick; when it returns to zero the spring takes over.</summary>
        public void Drive(float axis)
        {
            driven = Mathf.Clamp(axis, -1f, 1f);
            hasDriven = !Mathf.Approximately(driven, 0f);
        }

        void Update()
        {
            if (grabbed) return;
            if (hasDriven) { SetValue(Mathf.MoveTowards(value, driven, Time.unscaledDeltaTime * 6f)); return; }
            if (!Mathf.Approximately(value, 0f)) SetValue(Mathf.MoveTowards(value, 0f, Time.unscaledDeltaTime * returnRate));
        }

        public float DistanceToHandle(Vector3 worldPoint) { return Vector3.Distance(Anchor.position, worldPoint); }
        public void OnHoverBegin() { hovered = true; Highlight(true); }
        public void OnHoverEnd() { hovered = false; Highlight(grabbed); }
        public void OnPressed() { }

        float HandValue(Vector3 world)
        {
            Transform parent = pivot.parent != null ? pivot.parent : transform;
            Vector3 local = parent.InverseTransformPoint(world) - pivot.localPosition;
            float theta = Mathf.Atan2(-local.x, local.y) * Mathf.Rad2Deg;
            return Mathf.Clamp(-theta / maxAngle, -1f, 1f);
        }

        public void OnGrabBegin(Vector3 handWorldPoint, int handIndex)
        {
            grabbed = true; grabHand = handIndex;
            grabOffset = value - HandValue(handWorldPoint);
            Highlight(true);
            if (haptics != null) haptics.Click(handIndex);
        }

        public void OnGrabUpdate(Vector3 handWorldPoint)
        {
            if (!grabbed) return;
            SetValue(Mathf.Clamp(HandValue(handWorldPoint) + grabOffset, -1f, 1f));
        }

        public void OnGrabEnd() { grabbed = false; grabHand = -1; Highlight(hovered); }

        void Highlight(bool on)
        {
            if (highlightRenderers == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var r in highlightRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_EmissionColor", on ? new Color(0.9f, 0.8f, 0.25f) * 0.9f : Color.black);
                r.SetPropertyBlock(block);
                if (on) r.sharedMaterial.EnableKeyword("_EMISSION");
            }
        }
    }
}
