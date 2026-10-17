using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>World-space button made of primitives + TextMeshPro, pressed by the left ray or the mouse.</summary>
    public sealed class VelocityUIButton : VelocityPointerTarget
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] TMP_Text label;
        [SerializeField] Renderer background;
        [SerializeField] Color normalColor = new Color(0.16f, 0.45f, 0.85f);
        [SerializeField] Color selectedColor = new Color(0.95f, 0.7f, 0.1f);
        [SerializeField] Color disabledColor = new Color(0.25f, 0.27f, 0.3f);
        [SerializeField] Color correctColor = new Color(0.2f, 0.75f, 0.3f);
        [SerializeField] Color wrongColor = new Color(0.85f, 0.2f, 0.15f);

        bool interactable = true;
        bool selected;
        int mark; // 0 none, 1 correct, -1 wrong
        MaterialPropertyBlock block;

        public event Action Pressed;

        public override bool IsInteractable => isActiveAndEnabled && interactable;
        public string Label => label != null ? label.text : string.Empty;

        public bool Interactable
        {
            get => interactable;
            set { interactable = value; Refresh(); }
        }

        public bool Selected
        {
            get => selected;
            set { selected = value; Refresh(); }
        }

        public void Configure(TMP_Text text, Renderer back, Color normal)
        {
            label = text; background = back; normalColor = normal; Refresh();
        }

        public void SetLabel(string text) { if (label != null) label.text = text; }

        public void SetMark(int value) { mark = value; Refresh(); }

        protected override void OnEnable() { base.OnEnable(); Refresh(); }

        public override void Press()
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
            if (label != null) label.alpha = interactable || mark != 0 || selected ? 1f : 0.45f;
        }
    }
}