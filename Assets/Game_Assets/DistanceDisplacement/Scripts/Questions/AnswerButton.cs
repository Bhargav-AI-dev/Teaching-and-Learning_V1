using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace DistanceDisplacement
{
    /// <summary>
    /// Anything the learner can select: a signpost arrow, an answer row or a panel button. XR ray/poke/grip,
    /// mouse click and keyboard all end up in Press(), which forwards (command, index) to the game manager.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class AnswerButton : MonoBehaviour
    {
        public enum Look { Normal, Selected, Correct, Wrong, Disabled }

        public DDGameManager game;
        public string command;
        public int index;
        public TMP_Text label;
        public Renderer face;
        public LineRenderer outline;
        [Tooltip("Signpost arrows keep their own red/blue/green; only the outline and size react.")]
        public bool keepFaceColor;
        public Color normalColor = new Color(0.106f, 0.165f, 0.302f);
        public Color hoverColor = new Color(0.16f, 0.27f, 0.5f);
        public Color selectedColor = new Color(0.184f, 0.435f, 0.878f);
        public Color correctColor = new Color(0.247f, 0.639f, 0.302f);
        public Color wrongColor = new Color(0.95f, 0.6f, 0.15f);
        public Color disabledColor = new Color(0.12f, 0.14f, 0.2f);
        public bool interactable = true;
        public Look look;

        XRSimpleInteractable xr;
        bool hovered;
        float lastPress = -10f;
        Vector3 baseScale;
        MaterialPropertyBlock block;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public bool Hovered => hovered;

        void Awake() { baseScale = transform.localScale; }

        void OnEnable()
        {
            xr = GetComponent<XRSimpleInteractable>();
            xr.selectEntered.AddListener(OnSelect);
            xr.hoverEntered.AddListener(OnHoverIn);
            xr.hoverExited.AddListener(OnHoverOut);
            Refresh();
        }

        void OnDisable()
        {
            if (xr == null) return;
            xr.selectEntered.RemoveListener(OnSelect);
            xr.hoverEntered.RemoveListener(OnHoverIn);
            xr.hoverExited.RemoveListener(OnHoverOut);
            hovered = false;
        }

        void OnSelect(SelectEnterEventArgs args)
        {
            if (!Press()) return;
            var haptics = args?.interactorObject?.transform.GetComponentInParent<HapticImpulsePlayer>();
            if (haptics != null) haptics.SendHapticImpulse(0.3f, 0.05f);
            else DDXRRigSetup.Haptic(0.3f, 0.05f);
        }

        void OnHoverIn(HoverEnterEventArgs args) { SetHovered(true); }
        void OnHoverOut(HoverExitEventArgs args) { SetHovered(xr != null && xr.isHovered); }

        public bool Press()
        {
            if (!interactable || !isActiveAndEnabled || Time.unscaledTime - lastPress < 0.25f) return false;
            lastPress = Time.unscaledTime;
            if (game != null) game.OnButton(this);
            return true;
        }

        public void SetHovered(bool on) { hovered = on; Refresh(); }

        public void SetLook(Look value) { look = value; Refresh(); }

        public void SetInteractable(bool on) { interactable = on; Refresh(); }

        public void SetText(string text) { if (label != null) label.text = text; }

        public void Refresh()
        {
            if (baseScale == Vector3.zero) baseScale = transform.localScale;
            bool live = interactable && hovered;
            if (face != null && !keepFaceColor)
            {
                if (block == null) block = new MaterialPropertyBlock();
                face.GetPropertyBlock(block);
                var c = look == Look.Selected ? selectedColor : look == Look.Correct ? correctColor : look == Look.Wrong ? wrongColor
                    : look == Look.Disabled ? disabledColor : live ? hoverColor : normalColor;
                block.SetColor(BaseColorId, c);
                face.SetPropertyBlock(block);
            }
            if (keepFaceColor) transform.localScale = baseScale * (live ? 1.08f : look == Look.Selected ? 1.05f : 1f);
            if (outline != null)
            {
                var oc = look == Look.Selected ? new Color(0.36f, 0.62f, 1f) : look == Look.Correct ? new Color(0.45f, 0.9f, 0.5f)
                    : look == Look.Wrong ? new Color(1f, 0.7f, 0.25f) : live ? new Color(1f, 0.92f, 0.4f) : new Color(0.18f, 0.25f, 0.4f);
                outline.startColor = outline.endColor = oc;
                outline.enabled = look != Look.Normal || live || !keepFaceColor;
                float w = look == Look.Selected || look == Look.Correct || look == Look.Wrong || live ? 0.008f : 0.003f;
                outline.widthMultiplier = keepFaceColor ? w * 3f : w;
            }
        }
    }
}
