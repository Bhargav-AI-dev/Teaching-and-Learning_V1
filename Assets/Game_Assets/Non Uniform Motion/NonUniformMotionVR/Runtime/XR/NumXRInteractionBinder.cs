using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.InputSystem.XR.Haptics;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// OpenXR controllers through Input System actions created by this lesson: trigger + ray = press buttons and
    /// answers, grip = hold the safety handles, primary (A/X) = start/confirm, secondary (B/Y) = pause / comfort,
    /// right stick click = recenter, left stick click = large graph. Moderate haptic pulses with an intensity scale.
    /// </summary>
    public sealed class NumXRInteractionBinder : NumInputSource
    {
        public Transform leftController;
        public Transform rightController;
        public LineRenderer rayLine;
        public Transform rayHitMarker;
        public GameObject[] xrVisuals = new GameObject[0];
        public float rayIdleLength = 6f;
        [Range(0f, 1f)] public float hapticIntensity = 0.5f;

        InputAction triggerL, triggerR, gripL, gripR, primary, secondary, stickL, stickR, menu;
        bool pressed, rightPointer = true;

        public override bool IsXR => true;

        public override bool Available
        {
            get
            {
                if (leftController == null || rightController == null) return false;
                try
                {
                    if (UnityEngine.XR.XRSettings.isDeviceActive) return true;
                }
                catch { }
                return InputSystem.GetDevice<XRHMD>() != null;
            }
        }

        public override bool PointerAvailable => PointerHand != null;
        public Transform PointerHand => rightPointer ? rightController : leftController;
        public override Ray PointerRay => PointerHand != null ? new Ray(PointerHand.position, PointerHand.forward) : default;
        public override bool PointerPressed => pressed;

        static InputAction Button(string name, string binding)
        {
            var a = new InputAction(name, InputActionType.Button, binding);
            return a;
        }

        void OnEnable()
        {
            triggerL = Button("NUM TriggerL", "<XRController>{LeftHand}/{TriggerButton}");
            triggerR = Button("NUM TriggerR", "<XRController>{RightHand}/{TriggerButton}");
            gripL = Button("NUM GripL", "<XRController>{LeftHand}/{GripButton}");
            gripR = Button("NUM GripR", "<XRController>{RightHand}/{GripButton}");
            primary = Button("NUM Primary", "<XRController>{RightHand}/{PrimaryButton}");
            primary.AddBinding("<XRController>{LeftHand}/{PrimaryButton}");
            secondary = Button("NUM Secondary", "<XRController>{RightHand}/{SecondaryButton}");
            secondary.AddBinding("<XRController>{LeftHand}/{SecondaryButton}");
            stickL = Button("NUM StickL", "<XRController>{LeftHand}/{Primary2DAxisClick}");
            stickR = Button("NUM StickR", "<XRController>{RightHand}/{Primary2DAxisClick}");
            menu = Button("NUM Menu", "<XRController>{LeftHand}/{MenuButton}");
            foreach (var a in All()) a.Enable();
        }

        void OnDisable()
        {
            foreach (var a in All()) if (a != null) { a.Disable(); a.Dispose(); }
        }

        IEnumerable<InputAction> All()
        {
            yield return triggerL; yield return triggerR; yield return gripL; yield return gripR;
            yield return primary; yield return secondary; yield return stickL; yield return stickR; yield return menu;
        }

        public override void SetActiveMode(bool active)
        {
            foreach (var v in xrVisuals) if (v != null) v.SetActive(active);
            if (rayLine != null) rayLine.enabled = active;
            if (rayHitMarker != null) rayHitMarker.gameObject.SetActive(false);
        }

        static bool Down(InputAction a) { return a != null && a.WasPressedThisFrame(); }

        public override void Poll(List<NumInteractionCommand> commands)
        {
            bool l = Down(triggerL), r = Down(triggerR);
            if (l) rightPointer = false;
            if (r) rightPointer = true;
            pressed = l || r;
            if (Down(primary)) commands.Add(NumInteractionCommand.StartConfirm);
            if (Down(secondary) || Down(menu)) commands.Add(NumInteractionCommand.Pause);
            if (Down(stickR)) commands.Add(NumInteractionCommand.Recenter);
            if (Down(stickL)) commands.Add(NumInteractionCommand.ToggleGraph);
        }

        public override bool GripHeld(bool left)
        {
            var a = left ? gripL : gripR;
            return a != null && a.IsPressed();
        }

        public override void ShowPointer(bool hit, Vector3 point, bool interactable)
        {
            var hand = PointerHand;
            if (rayLine == null || hand == null) return;
            Vector3 start = hand.position;
            Vector3 end = hit ? point : start + hand.forward * rayIdleLength;
            rayLine.SetPosition(0, start);
            rayLine.SetPosition(1, end);
            Color c = interactable ? new Color(0.3f, 1f, 0.55f, 0.9f) : new Color(1f, 1f, 1f, 0.45f);
            rayLine.startColor = c;
            rayLine.endColor = new Color(c.r, c.g, c.b, 0.1f);
            if (rayHitMarker != null)
            {
                if (rayHitMarker.gameObject.activeSelf != hit) rayHitMarker.gameObject.SetActive(hit);
                if (hit) rayHitMarker.position = end;
            }
        }

        public override void Pulse(bool left, float amplitude, float duration)
        {
            if (hapticIntensity <= 0f) return;
            var device = left ? XRController.leftHand : XRController.rightHand;
            if (device == null) return;
            var command = SendHapticImpulseCommand.Create(0, Mathf.Clamp01(amplitude * hapticIntensity), duration);
            device.ExecuteCommand(ref command);
        }
    }
}