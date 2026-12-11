using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// XR controllers to router pointers (actions created in code, no global input edits). Trigger presses buttons /
    /// pulls blocks / fires; grip grabs nearby blocks; A = confirm, X = hint, B/Y = pause, left stick click = recover
    /// blocks, right stick click = recenter (stick movement is EomThumbstickLocomotion). Head and controller poses come from
    /// tracked pose drivers and are never overridden.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class EomXRInputBridge : MonoBehaviour
    {
        public EomInputRouter router;
        public Transform leftController;
        public Transform rightController;

        static readonly string[] Hands = { "LeftHand", "RightHand" };
        readonly InputAction[] trigger = new InputAction[2];
        readonly InputAction[] grip = new InputAction[2];
        readonly InputAction[] primary = new InputAction[2];
        readonly InputAction[] secondary = new InputAction[2];
        readonly InputAction[] stickClick = new InputAction[2];
        readonly bool[] prevTrigger = new bool[2];
        readonly bool[] prevGrip = new bool[2];

        void OnEnable()
        {
            for (int h = 0; h < 2; h++)
            {
                string d = "<XRController>{" + Hands[h] + "}/";
                trigger[h] = Make("EomTrigger" + h, d + "trigger", "Axis");
                grip[h] = Make("EomGrip" + h, d + "grip", "Axis");
                primary[h] = Make("EomPrimary" + h, d + "primaryButton", "Button");
                secondary[h] = Make("EomSecondary" + h, d + "secondaryButton", "Button");
                stickClick[h] = Make("EomStickClick" + h, d + "thumbstickClicked", "Button");
            }
        }

        static InputAction Make(string name, string binding, string expected)
        {
            var a = new InputAction(name, InputActionType.Value, binding, expectedControlType: expected);
            a.Enable();
            return a;
        }

        void OnDisable()
        {
            foreach (var set in new[] { trigger, grip, primary, secondary, stickClick })
                for (int i = 0; i < set.Length; i++) if (set[i] != null) { set[i].Disable(); set[i].Dispose(); set[i] = null; }
        }

        public static bool ControllerPresent(int hand) { return hand == 0 ? XRController.leftHand != null : XRController.rightHand != null; }

        public static bool XrActive()
        {
            return UnityEngine.XR.XRSettings.isDeviceActive || ControllerPresent(0) || ControllerPresent(1);
        }

        /// <summary>Pointer state from explicit values (shared with tests).</summary>
        public static EomPointerState Build(int hand, Transform controller, float triggerValue, float gripValue, bool prevT, bool prevG, bool present)
        {
            bool t = triggerValue > 0.6f, g = gripValue > 0.6f;
            return new EomPointerState
            {
                Active = present && controller != null,
                IsMouse = false,
                Slot = hand,
                Origin = controller != null ? controller.position : Vector3.zero,
                Direction = controller != null ? controller.forward : Vector3.forward,
                GripPosition = controller != null ? controller.position : Vector3.zero,
                Trigger = t, TriggerDown = t && !prevT, TriggerUp = !t && prevT,
                Grip = g, GripDown = g && !prevG, GripUp = !g && prevG
            };
        }

        void Update()
        {
            if (router == null) return;
            router.XrMode = XrActive();
            for (int h = 0; h < 2; h++)
            {
                bool present = ControllerPresent(h);
                float t = trigger[h] != null ? trigger[h].ReadValue<float>() : 0f;
                float g = grip[h] != null ? grip[h].ReadValue<float>() : 0f;
                var p = Build(h, h == 0 ? leftController : rightController, t, g, prevTrigger[h], prevGrip[h], present);
                prevTrigger[h] = p.Trigger; prevGrip[h] = p.Grip;
                router.SetPointer(h, p);
                if (!present) continue;
                if (primary[h] != null && primary[h].WasPressedThisFrame()) router.Raise(h == 1 ? EomCommand.Confirm : EomCommand.Hint);
                if (secondary[h] != null && secondary[h].WasPressedThisFrame()) router.Raise(EomCommand.PauseToggle);
                if (stickClick[h] != null && stickClick[h].WasPressedThisFrame()) router.Raise(h == 0 ? EomCommand.Recover : EomCommand.Recenter);
            }
        }
    }
}