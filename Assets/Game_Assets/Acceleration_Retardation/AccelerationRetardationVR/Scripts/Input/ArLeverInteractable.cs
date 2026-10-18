using System;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// A console lever that rotates about its local X axis. Directly grabbed by an XR hand (grip) or dragged with the mouse.
    /// Pulling toward the learner increases the value. Visible neutral / start / safe-band / maximum detents give haptic
    /// ticks and a magnetic snap; a sticky mode lets keyboard users land exactly on a detent.
    /// </summary>
    public sealed class ArLeverInteractable : MonoBehaviour, ArIControlInteractable
    {
        public const float StartThreshold = 0.08f;

        [Header("Geometry")]
        public Transform pivot;
        public Transform handle;
        public Renderer[] highlightRenderers = new Renderer[0];
        /// <summary>Angle (degrees about local X) at the rest end (forward). Pulling back moves toward <see cref="pulledAngle"/>.</summary>
        public float restAngle = 28f;
        public float pulledAngle = -28f;
        public float grabRadius = 0.28f;

        [Header("Behaviour")]
        public ArLeverMode mode = ArLeverMode.Unidirectional;
        public float[] detents = { 0f, 1f };
        public float snapWindow = 0.02f;
        public float strongSnapWindow = 0.05f;
        public bool strongDetents;
        [Range(0.5f, 2f)] public float sensitivity = 1f;
        public float stickyHoldSeconds = 0.28f;
        public ArHapticFeedbackService haptics;
        public string leverName = "Lever";

        float value;
        bool grabbed;
        int grabHand = -1;
        float grabAngleOffset;
        int lastDetent = -1;
        float stickyTimer;
        int stickyIndex = -1;
        bool wasPastStart;
        bool hovered;
        MaterialPropertyBlock block;

        public event Action<float> ValueChanged;
        public event Action<int> DetentEntered;
        public event Action PulledPastStart;
        public event Action<bool> GrabChanged;

        public float Value { get { return value; } }
        public bool IsGrabbed { get { return grabbed; } }
        public int GrabHand { get { return grabHand; } }
        public Transform Anchor { get { return handle != null ? handle : transform; } }
        public bool Interactable { get { return isActiveAndEnabled; } }
        public bool IsHovered { get { return hovered; } }
        public float ActiveSnapWindow { get { return strongDetents ? strongSnapWindow : snapWindow; } }

        void Reset() { pivot = transform; }

        void Awake()
        {
            if (pivot == null) pivot = transform;
            ApplyVisual();
        }

        // ------------------------------------------------------------------ value <-> angle
        public float AngleForValue(float v)
        {
            if (mode == ArLeverMode.Bidirectional)
            {
                float mid = (restAngle + pulledAngle) * 0.5f;
                return mid + (pulledAngle - mid) * Mathf.Clamp(v, -1f, 1f);
            }
            return Mathf.Lerp(restAngle, pulledAngle, Mathf.Clamp01(v));
        }

        float ValueForAngle(float angle)
        {
            if (mode == ArLeverMode.Bidirectional)
            {
                float mid = (restAngle + pulledAngle) * 0.5f;
                return Mathf.Clamp((angle - mid) / (pulledAngle - mid), -1f, 1f);
            }
            return Mathf.Clamp01((angle - restAngle) / (pulledAngle - restAngle));
        }

        float MinValue { get { return mode == ArLeverMode.Bidirectional ? -1f : 0f; } }

        public void ApplyVisual()
        {
            if (pivot != null) pivot.localRotation = Quaternion.Euler(AngleForValue(value), 0f, 0f);
        }

        /// <summary>Sets the lever mode (resets to the neutral / rest position).</summary>
        public void SetMode(ArLeverMode newMode, float[] newDetents)
        {
            mode = newMode;
            detents = newDetents;
            SetValue(0f, false);
            lastDetent = IndexOfDetent(0f);
            wasPastStart = false;
        }

        /// <summary>Sets the value directly (clamped). Optionally raises events.</summary>
        public void SetValue(float v, bool raise = true)
        {
            float clamped = Mathf.Clamp(v, MinValue, 1f);
            bool changed = !Mathf.Approximately(clamped, value);
            value = clamped;
            ApplyVisual();
            if (!changed) return;
            if (raise && ValueChanged != null) ValueChanged(value);
            if (value > StartThreshold && !wasPastStart) { wasPastStart = true; if (PulledPastStart != null) PulledPastStart(); }
            else if (value <= StartThreshold) wasPastStart = false;
        }

        public void ResetLever() { SetValue(0f); stickyTimer = 0f; stickyIndex = -1; }

        int IndexOfDetent(float v)
        {
            if (detents == null) return -1;
            for (int i = 0; i < detents.Length; i++) if (Mathf.Abs(detents[i] - v) <= ActiveSnapWindow) return i;
            return -1;
        }

        void CheckDetent()
        {
            int idx = IndexOfDetent(value);
            if (idx != lastDetent)
            {
                lastDetent = idx;
                if (idx >= 0)
                {
                    if (grabbed) value = detents[idx];
                    ApplyVisual();
                    if (DetentEntered != null) DetentEntered(idx);
                    if (haptics != null && grabHand >= 0) haptics.Detent(grabHand);
                }
            }
            else if (idx >= 0 && grabbed)
            {
                value = detents[idx];
                ApplyVisual();
            }
        }

        // ------------------------------------------------------------------ keyboard / thumbstick / accessibility input
        /// <summary>Moves the lever by a signed rate (value units per second). Detents are sticky so a tap can land exactly on them.</summary>
        public void ApplyRate(float rate, float dt)
        {
            if (grabbed || Mathf.Approximately(rate, 0f)) return;
            if (stickyTimer > 0f) { stickyTimer -= dt; return; }
            float prev = value;
            float next = Mathf.Clamp(prev + rate * sensitivity * dt, MinValue, 1f);
            if (detents != null)
            {
                for (int i = 0; i < detents.Length; i++)
                {
                    float d = detents[i];
                    bool crossed = (prev - d) * (next - d) < 0f || Mathf.Abs(next - d) < 1e-4f;
                    if (crossed && i != stickyIndex)
                    {
                        next = d; stickyIndex = i; stickyTimer = stickyHoldSeconds;
                        if (DetentEntered != null) DetentEntered(i);
                        if (haptics != null) haptics.Detent(1);
                        break;
                    }
                }
                if (stickyIndex >= 0 && Mathf.Abs(next - detents[stickyIndex]) > 0.06f) stickyIndex = -1;
            }
            SetValue(next);
            lastDetent = IndexOfDetent(value);
        }

        // ------------------------------------------------------------------ ArIControlInteractable
        public float DistanceToHandle(Vector3 worldPoint) { return Vector3.Distance(Anchor.position, worldPoint); }

        public void OnHoverBegin() { hovered = true; SetHighlight(true); }
        public void OnHoverEnd() { hovered = false; SetHighlight(grabbed); }
        public void OnPressed() { }

        float HandAngle(Vector3 handWorldPoint)
        {
            Transform parent = pivot.parent != null ? pivot.parent : transform;
            Vector3 local = parent.InverseTransformPoint(handWorldPoint) - pivot.localPosition;
            return Mathf.Atan2(local.z, local.y) * Mathf.Rad2Deg;
        }

        public void OnGrabBegin(Vector3 handWorldPoint, int handIndex)
        {
            grabbed = true;
            grabHand = handIndex;
            grabAngleOffset = AngleForValue(value) - HandAngle(handWorldPoint);
            SetHighlight(true);
            if (haptics != null) haptics.Click(handIndex);
            if (GrabChanged != null) GrabChanged(true);
        }

        public void OnGrabUpdate(Vector3 handWorldPoint)
        {
            if (!grabbed) return;
            float handAngle = HandAngle(handWorldPoint);
            float angle = AngleForValue(value);
            float target = grabAngleOffset + handAngle;
            // sensitivity scales how far the lever follows the hand
            float scaled = angle + (target - angle) * sensitivity;
            float lo = Mathf.Min(restAngle, pulledAngle), hi = Mathf.Max(restAngle, pulledAngle);
            scaled = Mathf.Clamp(scaled, lo, hi);
            float v = ValueForAngle(scaled);
            if (!Mathf.Approximately(v, value))
            {
                value = v;
                ApplyVisual();
                CheckDetent();
                if (ValueChanged != null) ValueChanged(value);
                if (value > StartThreshold && !wasPastStart) { wasPastStart = true; if (PulledPastStart != null) PulledPastStart(); }
                else if (value <= StartThreshold) wasPastStart = false;
            }
            else CheckDetent();
        }

        public void OnGrabEnd()
        {
            grabbed = false;
            SetHighlight(hovered);
            if (GrabChanged != null) GrabChanged(false);
            grabHand = -1;
        }

        void SetHighlight(bool on)
        {
            if (highlightRenderers == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            for (int i = 0; i < highlightRenderers.Length; i++)
            {
                var r = highlightRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_EmissionColor", on ? new Color(0.9f, 0.8f, 0.25f) * 0.9f : Color.black);
                r.SetPropertyBlock(block);
                if (on) r.sharedMaterial.EnableKeyword("_EMISSION");
            }
        }
    }
}
