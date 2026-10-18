using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Realistic 3D push button: bevelled bezel, raised cap that sinks when pressed, hover lift and rim highlight.
    /// Pressed by a controller ray + trigger, a mouse click, or a keyboard shortcut handled by the router.
    /// The button faces -Z; the cap sinks toward +Z.
    /// </summary>
    public sealed class ArPushButtonInteractable : MonoBehaviour, ArIControlInteractable
    {
        public Transform cap;
        public Renderer capRenderer;
        public Renderer rimRenderer;
        public TMP_Text label;
        public float pressDepth = 0.012f;
        public float hoverLift = 0.004f;
        public float returnSeconds = 0.14f;
        public Color capColor = Color.white;
        public Color rimColor = new Color(0.55f, 0.62f, 0.75f);
        public Color hoverRimColor = new Color(1f, 0.85f, 0.2f);
        public ArHapticFeedbackService haptics;
        public string buttonId = string.Empty;

        Vector3 capRest;
        bool captured;
        float pressTimer;
        bool hovered;
        bool selected;
        bool enabledState = true;
        MaterialPropertyBlock block;

        public event Action<ArPushButtonInteractable> Pressed;
        /// <summary>Raised by any button press (click sound).</summary>
        public static event Action<ArPushButtonInteractable> AnyPressed;

        public Transform Anchor { get { return transform; } }
        public bool Interactable { get { return enabledState && isActiveAndEnabled; } }
        public bool IsGrabbed { get { return false; } }
        public bool IsHovered { get { return hovered; } }
        public bool IsSelected { get { return selected; } }
        public int PressCount { get; private set; }

        /// <summary>Current cap depression (0 = at rest) in metres, for tests and visuals.</summary>
        public float CapDepth
        {
            get { return captured && cap != null ? Mathf.Max(0f, cap.localPosition.z - capRest.z) : 0f; }
        }

        void Awake() { Capture(); ApplyColors(); }

        void Capture()
        {
            if (captured || cap == null) return;
            capRest = cap.localPosition;
            captured = true;
        }

        public void SetLabel(string text)
        {
            if (label != null && label.text != text) label.text = text;
        }

        public void SetInteractable(bool value)
        {
            enabledState = value;
            ApplyColors();
        }

        public void SetSelected(bool value)
        {
            selected = value;
            ApplyColors();
        }

        public void SetColors(Color newCap, Color newRim)
        {
            capColor = newCap; rimColor = newRim;
            ApplyColors();
        }

        void ApplyColors()
        {
            if (block == null) block = new MaterialPropertyBlock();
            Color cc = enabledState ? capColor : Color.Lerp(capColor, Color.gray, 0.6f);
            if (selected) cc = Color.Lerp(cc, Color.white, 0.25f);
            if (capRenderer != null) { capRenderer.GetPropertyBlock(block); block.SetColor("_BaseColor", cc); capRenderer.SetPropertyBlock(block); }
            if (rimRenderer != null)
            {
                rimRenderer.GetPropertyBlock(block);
                block.SetColor("_BaseColor", hovered && enabledState ? hoverRimColor : (selected ? hoverRimColor * 0.8f : rimColor));
                rimRenderer.SetPropertyBlock(block);
            }
        }

        public void OnHoverBegin() { hovered = true; ApplyColors(); }
        public void OnHoverEnd() { hovered = false; ApplyColors(); }

        public void OnPressed()
        {
            if (!Interactable) return;
            PressCount++;
            pressTimer = returnSeconds;
            if (haptics != null) haptics.Click(1);
            if (AnyPressed != null) AnyPressed(this);
            if (Pressed != null) Pressed(this);
        }

        // buttons are not grabbed
        public void OnGrabBegin(Vector3 handWorldPoint, int handIndex) { }
        public void OnGrabUpdate(Vector3 handWorldPoint) { }
        public void OnGrabEnd() { }
        public float DistanceToHandle(Vector3 worldPoint) { return Vector3.Distance(transform.position, worldPoint); }

        void Update()
        {
            if (cap == null) return;
            Capture();
            if (pressTimer > 0f) pressTimer -= Time.unscaledDeltaTime;
            float target = 0f;
            if (pressTimer > 0f || selected) target = pressDepth * (pressTimer > 0f ? 1f : 0.5f);
            else if (hovered && enabledState) target = -hoverLift;
            var p = cap.localPosition;
            float desiredZ = capRest.z + target;
            p.z = Mathf.MoveTowards(p.z, desiredZ, Time.unscaledDeltaTime * pressDepth * 14f);
            cap.localPosition = p;
        }
    }
}
