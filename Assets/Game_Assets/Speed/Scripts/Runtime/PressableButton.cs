// PressableButton: one button usable by an XR ray (trigger), an XR poke, the desktop mouse hand and the AutoPlayer.
// It owns a collider + XRSimpleInteractable (wired by the builder), visual states (idle/hover/selected/locked/glow),
// a click sound and the button haptic (0.25 / 0.04 s).
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SpeedParcelSort
{
    public class PressableButton : MonoBehaviour
    {
        public static PressableButton DesktopHovered;

        public UnityEvent onPress = new UnityEvent();
        public bool interactable = true;
        public bool locked;
        public bool glow;
        public Graphic background;
        public Graphic outline;
        public TMP_Text label;
        public GameObject lockIcon;
        public CanvasGroup group;
        public Color idleFill = new Color(0.004f, 0.133f, 0.376f);
        public Color hoverFill = new Color(0.02f, 0.2f, 0.52f);
        public Color selectedFill = new Color(0.008f, 0.27f, 0.78f);
        public Color idleOutline = new Color(0.165f, 0.42f, 1f);
        public Color hoverOutline = new Color(0.55f, 0.8f, 1f);
        public Color selectedOutline = new Color(0.16f, 0.71f, 1f);

        public int PressCount { get; private set; }
        public bool Selected { get; private set; }
        public bool IsHovered { get { return xrHover > 0 || DesktopHovered == this; } }

        XRSimpleInteractable xr;
        int xrHover;
        float pressFlash;
        float lastPress = -10f;
        Vector3 baseScale = Vector3.one;

        protected virtual void Awake()
        {
            baseScale = transform.localScale;
            xr = GetComponent<XRSimpleInteractable>();
            if (xr != null)
            {
                xr.selectEntered.AddListener(OnXRSelect);
                xr.hoverEntered.AddListener(_ => xrHover++);
                xr.hoverExited.AddListener(_ => xrHover = Mathf.Max(0, xrHover - 1));
            }
            // VR trigger on world UI (XRUIInputModule + TrackedDeviceGraphicRaycaster) arrives as a uGUI click.
            var ui = GetComponent<Button>();
            if (ui != null) ui.onClick.AddListener(() => Press(1));
        }

        void OnXRSelect(SelectEnterEventArgs a)
        {
            int hand = a.interactorObject != null && a.interactorObject.handedness == InteractorHandedness.Left ? 0 : 1;
            Press(hand);
        }

        public bool CanPress { get { return interactable && !locked && isActiveAndEnabled && gameObject.activeInHierarchy; } }

        public virtual void Press(int hand)
        {
            if (!CanPress)
            {
                if (AudioService.Instance) AudioService.UI(AudioService.Instance.deny, 0.6f);
                return;
            }
            if (Time.unscaledTime - lastPress < 0.15f) return;   // one physical press can arrive by two XR paths
            lastPress = Time.unscaledTime;
            pressFlash = 0.18f;
            PressCount++;
            HapticsService.Pulse(hand, HapticsService.ButtonAmp, HapticsService.ButtonDur);
            if (AudioService.Instance) AudioService.UI(AudioService.Instance.click, 0.8f);
            OnPressed();
            onPress.Invoke();
        }

        protected virtual void OnPressed() { }

        public void SetSelected(bool s) { Selected = s; }
        public void SetLocked(bool l) { locked = l; }
        public void SetInteractable(bool i) { interactable = i; }
        public void SetLabel(string s) { if (label) label.text = s; }

        protected virtual void Update() { RefreshVisual(); }

        /// <summary>Applies colours/scale for the current state (also used by edit-mode reference renders).</summary>
        public virtual void RefreshVisual()
        {
            bool hov = Application.isPlaying && IsHovered && CanPress;
            if (background)
            {
                Color f = Selected ? selectedFill : (hov ? hoverFill : idleFill);
                if (pressFlash > 0f) f = Color.Lerp(f, Color.white, 0.35f);
                background.color = f;
            }
            if (outline)
            {
                Color o = Selected ? selectedOutline : (hov ? hoverOutline : idleOutline);
                if (glow) o = Color.Lerp(selectedOutline, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 6f));
                outline.color = o;
            }
            if (group) group.alpha = locked || !interactable ? 0.4f : 1f;
            if (lockIcon && lockIcon.activeSelf != locked) lockIcon.SetActive(locked);
            if (pressFlash > 0f && Application.isPlaying) pressFlash -= Time.deltaTime;
            float s = pressFlash > 0f ? 0.94f : (hov ? 1.03f : 1f);
            if (glow) s *= 1f + 0.03f * Mathf.Sin(Time.time * 6f);
            transform.localScale = baseScale * s;
        }
    }
}