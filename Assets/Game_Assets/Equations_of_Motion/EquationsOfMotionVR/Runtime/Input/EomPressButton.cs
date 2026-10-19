using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>A 3D push button pressed by an XR ray + trigger or a mouse click (same code path). Hover is neutral cyan.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class EomPressButton : MonoBehaviour
    {
        public string buttonId = string.Empty;
        public Transform cap;
        public Renderer capRenderer;
        public TMP_Text label;
        public Color baseColor = new Color(0.16f, 0.62f, 0.25f);
        public Color hoverColor = new Color(0.25f, 0.85f, 0.95f);
        public Color disabledColor = new Color(0.25f, 0.27f, 0.32f);
        public Color selectedColor = new Color(1f, 0.79f, 0.16f);
        public bool interactable = true;
        public bool allowWhilePaused;
        public bool selected;
        public UnityEvent onPressed = new UnityEvent();
        public event Action<EomPressButton> Pressed;
        public static event Action<EomPressButton, int> AnyPressed;

        public int PressCount { get; private set; }
        public bool Hovered { get; private set; }
        float anim;
        Vector3 capRest;
        bool capRestSet;
        MaterialPropertyBlock mpb;

        void Awake() { CacheRest(); Refresh(); }

        void CacheRest() { if (cap != null && !capRestSet) { capRest = cap.localPosition; capRestSet = true; } }

        public void SetHover(bool on) { if (Hovered == on) return; Hovered = on; Refresh(); }

        public void SetInteractable(bool on) { interactable = on; Refresh(); }

        public void SetSelected(bool on) { selected = on; Refresh(); }

        public void SetLabel(string text) { if (label != null) label.text = text; }

        public void SetBaseColor(Color c) { baseColor = c; Refresh(); }

        /// <summary>Attempts a press. Returns false when disabled, inactive, or paused (unless allowed while paused).</summary>
        public bool TryPress(int slot, bool paused)
        {
            if (!interactable || !isActiveAndEnabled) return false;
            if (paused && !allowWhilePaused) return false;
            PressCount++;
            anim = 0.16f;
            if (Pressed != null) Pressed(this);
            onPressed.Invoke();
            if (AnyPressed != null) AnyPressed(this, slot);
            return true;
        }

        public void Refresh()
        {
            if (capRenderer == null) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            Color c = !interactable ? disabledColor : (Hovered ? Color.Lerp(selected ? selectedColor : baseColor, hoverColor, 0.55f) : (selected ? selectedColor : baseColor));
            capRenderer.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", c);
            capRenderer.SetPropertyBlock(mpb);
        }

        void Update()
        {
            if (cap == null) return;
            CacheRest();
            if (anim > 0f) anim -= Time.unscaledDeltaTime;
            float depth = anim > 0f ? 0.012f : 0f;
            cap.localPosition = capRest + new Vector3(0f, 0f, depth);
        }
    }
}