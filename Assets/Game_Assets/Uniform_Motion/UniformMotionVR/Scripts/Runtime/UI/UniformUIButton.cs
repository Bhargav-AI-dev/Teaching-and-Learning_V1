using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>World-space button (primitive mesh + TextMeshPro) pressed by the XR ray trigger or a mouse click.</summary>
    public sealed class UniformUIButton : UniformPointerTarget
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] internal TMP_Text label;
        [SerializeField] internal Renderer background;
        [SerializeField] internal Color normalColor = new Color(0.16f, 0.45f, 0.85f);
        [SerializeField] internal Color selectedColor = new Color(0.98f, 0.74f, 0.12f);
        [SerializeField] internal Color disabledColor = new Color(0.27f, 0.29f, 0.34f);
        [SerializeField] internal Color correctColor = new Color(0.2f, 0.72f, 0.3f);
        [SerializeField] internal Color wrongColor = new Color(0.85f, 0.22f, 0.16f);

        bool interactable = true;
        bool selected;
        int mark;
        MaterialPropertyBlock block;

        public event Action Pressed;

        public override bool IsInteractable => isActiveAndEnabled && interactable;
        public string Label => label != null ? label.text : string.Empty;
        public bool Selected { get => selected; set { selected = value; Refresh(); } }
        public bool Interactable { get => interactable; set { interactable = value; Refresh(); if (!value) SetHovered(false); } }

        public void SetLabel(string text) { if (label != null) label.text = text; }
        public void SetMark(int value) { mark = value; Refresh(); }
        public void SetVisible(bool visible) { if (gameObject.activeSelf != visible) gameObject.SetActive(visible); }

        protected override void OnEnable() { base.OnEnable(); Refresh(); }

        public override void Press(Vector3 hitPoint) { Press(); }

        public void Press()
        {
            if (!IsInteractable) return;
            Pressed?.Invoke();
        }

        void Refresh()
        {
            if (background == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            Color c = mark > 0 ? correctColor : mark < 0 ? wrongColor : !interactable ? disabledColor : selected ? selectedColor : normalColor;
            background.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            background.SetPropertyBlock(block);
            if (label != null) label.alpha = interactable || mark != 0 || selected ? 1f : 0.5f;
        }
    }
}