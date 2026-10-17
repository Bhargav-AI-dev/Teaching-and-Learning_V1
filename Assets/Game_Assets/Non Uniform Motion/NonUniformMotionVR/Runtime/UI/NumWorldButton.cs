using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Physical push button: a raised bevelled cap (lit) in a dark bezel with a light rim. Hover lights the rim
    /// yellow; pressing sinks the cap 1 cm and springs back with a click; a chosen answer stays half pressed; correct /
    /// wrong answers turn cap and rim green / red. Pressed by the XR ray trigger or the mouse.
    /// </summary>
    public sealed class NumWorldButton : NumPointerTarget
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>Raised for every press of any button (used for the procedural click sound).</summary>
        public static event Action<NumWorldButton> AnyPressed;

        public TMP_Text label;
        public Renderer background;
        public Transform cap;
        public Renderer rim;
        [Tooltip("How far the cap travels when pressed, metres.")]
        public float pressDepth = 0.01f;
        public Color normalColor = new Color(0.12f, 0.5f, 0.88f);
        public Color disabledColor = new Color(0.27f, 0.29f, 0.34f);
        public Color correctColor = new Color(0.18f, 0.7f, 0.3f);
        public Color wrongColor = new Color(0.86f, 0.22f, 0.16f);
        public Color selectedColor = new Color(0.98f, 0.74f, 0.12f);
        public Color rimIdle = new Color(0.55f, 0.62f, 0.75f);
        public Color rimHover = new Color(1f, 0.86f, 0.25f);

        bool interactable = true;
        int mark;
        bool selected;
        float pressTime = -10f;
        float capBaseZ;
        bool baseKnown;
        MaterialPropertyBlock block;

        public event Action Pressed;
        public int PressCount { get; private set; }

        public override bool IsInteractable => isActiveAndEnabled && interactable;
        public bool Interactable { get => interactable; set { interactable = value; Refresh(); if (!value) SetHovered(false); } }
        public bool Selected { get => selected; set { selected = value; Refresh(); } }
        public string Text => label != null ? label.text : "";
        /// <summary>Current press-in depth of the cap (0 = up), metres.</summary>
        public float CapDepth { get; private set; }

        public void SetLabel(string text) { if (label != null) label.text = text; }
        public void SetMark(int value) { mark = value; Refresh(); }
        public void SetColor(Color c) { normalColor = c; Refresh(); }
        public void SetVisible(bool v) { if (gameObject.activeSelf != v) gameObject.SetActive(v); }
        public void ClearListeners() { Pressed = null; }

        void Awake() { KnowBase(); }

        void KnowBase()
        {
            if (baseKnown || cap == null) return;
            capBaseZ = cap.localPosition.z;
            baseKnown = true;
        }

        void OnEnable() { pressTime = -10f; Refresh(); Animate(); }

        public override void Press()
        {
            if (!IsInteractable) return;
            PressCount++;
            pressTime = Time.unscaledTime;
            AnyPressed?.Invoke(this);
            Pressed?.Invoke();
        }

        protected override void OnHoverChanged() { Refresh(); }

        void Update()
        {
            Animate();
            // idle invitation: the rim breathes while the button is waiting to be pressed
            if (interactable && mark == 0 && !selected && !Hovered && rim != null)
            {
                float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f + transform.position.y * 4f);
                Color c = Color.Lerp(rimIdle, Color.white, k * 0.55f); c.a = 1f;
                Tint(rim, c);
            }
            float targetScale = Hovered && interactable ? 1.05f : 1f;
            if (cap != null && Mathf.Abs(cap.localScale.x - targetScale) > 1e-3f)
                cap.localScale = Vector3.one * Mathf.MoveTowards(cap.localScale.x, targetScale, Time.unscaledDeltaTime * 1.2f);
        }

        void Animate()
        {
            if (cap == null) return;
            KnowBase();
            float t = Time.unscaledTime - pressTime;
            float press = t < 0.06f ? t / 0.06f : t < 0.2f ? 1f - (t - 0.06f) / 0.14f : 0f;
            float hold = selected || mark != 0 ? 0.5f : 0f;
            float depth = Mathf.Max(Mathf.Clamp01(press), hold) * pressDepth;
            if (Mathf.Abs(depth - CapDepth) < 1e-5f) return;
            CapDepth = depth;
            var p = cap.localPosition;
            cap.localPosition = new Vector3(p.x, p.y, capBaseZ + depth); // +Z = into the board
        }

        void Tint(Renderer r, Color c)
        {
            if (r == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            r.SetPropertyBlock(block);
        }

        void Refresh()
        {
            Color c = mark > 0 ? correctColor : mark < 0 ? wrongColor : !interactable ? disabledColor : selected ? selectedColor : normalColor;
            Tint(background, c);
            Color rc = mark > 0 ? correctColor * 1.25f : mark < 0 ? wrongColor * 1.25f : Hovered ? rimHover : selected ? selectedColor : interactable ? rimIdle : disabledColor;
            rc.a = 1f;
            Tint(rim, rc);
            if (label != null) label.alpha = interactable || mark != 0 ? 1f : 0.55f;
        }
    }
}