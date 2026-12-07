using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// DESKTOP / EDITOR TESTING FALLBACK, active only while the headset is NOT tracking (NSXRBootstrap.DesktopMode); never during a
    /// tracked VR session. Gives a teacher keyboard and mouse control:
    /// W/S or Up/Down move along the track (same guided locomotion and measurement), A/D, Left/Right or right-mouse drag look around,
    /// left-click presses world-space panel buttons (a standard GraphicRaycaster is added to each canvas only in this mode), and
    /// Space or left-click on a window performs a "desktop tap", which still passes through the same proximity and order gates.
    /// </summary>
    public sealed class NSDesktopControls : MonoBehaviour
    {
        public NSXRBootstrap xr;
        public NSGameManager manager;
        public NSGuidedLocomotion locomotion;
        [Tooltip("Canvases under these roots get a mouse GraphicRaycaster in desktop mode.")]
        public Transform[] uiRoots;
        public float keyYawSpeed = 90f;
        public float mouseLookSensitivity = 0.15f;
        public float tapRange = 6f;

        readonly List<GraphicRaycaster> mouseRaycasters = new List<GraphicRaycaster>();
        bool modeApplied;
        bool appliedValue;
        GUIStyle style;

        bool Desktop { get { return xr != null && xr.DesktopMode; } }

        void Update()
        {
            bool desktop = Desktop;
            if (!modeApplied || desktop != appliedValue) ApplyMode(desktop);
            if (!desktop) return;

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            float yaw = 0f, pitch = 0f;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) yaw -= keyYawSpeed * Time.unscaledDeltaTime;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) yaw += keyYawSpeed * Time.unscaledDeltaTime;
            }
            if (mouse != null && mouse.rightButton.isPressed)
            {
                var d = mouse.delta.ReadValue();
                yaw += d.x * mouseLookSensitivity;
                pitch -= d.y * mouseLookSensitivity;
            }
            if (yaw != 0f || pitch != 0f) xr.DesktopLook(yaw, pitch);

            if (manager == null || xr.head == null) return;
            if (kb != null && kb.spaceKey.wasPressedThisFrame)
                Tap(new Ray(xr.head.transform.position, xr.head.transform.forward));
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                Tap(xr.head.ScreenPointToRay(mouse.position.ReadValue()));
        }

        void Tap(Ray ray)
        {
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, tapRange, 1 << 2, QueryTriggerInteraction.Collide)) return;
            var glass = hit.collider != null ? hit.collider.GetComponentInParent<NSNumberGlass>() : null;
            if (glass != null) manager.ReportDesktopTap(glass);
        }

        void ApplyMode(bool desktop)
        {
            modeApplied = true;
            appliedValue = desktop;
            if (locomotion != null) locomotion.keyboardEnabled = desktop;
            if (desktop) EnsureMouseRaycasters();
            foreach (var r in mouseRaycasters) if (r != null) r.enabled = desktop;
        }

        void EnsureMouseRaycasters()
        {
            if (uiRoots == null) return;
            foreach (var root in uiRoots)
            {
                if (root == null) continue;
                foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                {
                    if (canvas.renderMode != RenderMode.WorldSpace) continue;
                    if (canvas.worldCamera == null && xr != null) canvas.worldCamera = xr.head;
                    var gr = canvas.GetComponent<GraphicRaycaster>();
                    if (gr == null)
                    {
                        gr = canvas.gameObject.AddComponent<GraphicRaycaster>();
                        gr.ignoreReversedGraphics = true;
                    }
                    if (!mouseRaycasters.Contains(gr)) mouseRaycasters.Add(gr);
                }
            }
        }

        void OnGUI()
        {
            if (!Desktop) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { fontSize = 15, alignment = TextAnchor.UpperLeft, richText = true, wordWrap = true };
                style.normal.textColor = Color.white;
            }
            const string text =
                "<b>DESKTOP TEST MODE</b> (headset not tracking)\n" +
                "W/S or Up/Down: move along the track\n" +
                "A/D, Left/Right or right-mouse drag: look around\n" +
                "Left-click: press panel buttons\n" +
                "Space, or left-click a window: PUNCH it (test only; stand at its station)\n" +
                "Esc: pause / comfort menu";
            GUI.Box(new Rect(12f, 12f, 430f, 136f), text, style);
        }
    }
}
