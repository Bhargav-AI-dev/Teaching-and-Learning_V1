using UnityEngine;
using UnityEngine.InputSystem;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// XR input: trigger presses buttons through a controller ray, grip grabs levers directly, the left thumbstick walks, the right
    /// thumbstick up/down steps the velocity dial (brake in Level 3) and left/right aligns the landing, primary = confirm, secondary = pause.
    /// Actions are created in code (no sample assets). Pose comes from the tracked controller transforms.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class ArXRInputBridge : MonoBehaviour
    {
        public ArControlInputRouter router;
        public Transform leftController;
        public Transform rightController;
        public float thumbstickDeadZone = 0.2f;

        InputAction[] trigger = new InputAction[2];
        InputAction[] grip = new InputAction[2];
        InputAction[] thumb = new InputAction[2];
        InputAction[] primary = new InputAction[2];
        InputAction[] secondary = new InputAction[2];
        bool[] prevTrigger = new bool[2];
        bool[] prevGrip = new bool[2];
        int dialLatch;

        static readonly string[] Hands = { "LeftHand", "RightHand" };

        void OnEnable()
        {
            for (int h = 0; h < 2; h++)
            {
                string d = "<XRController>{" + Hands[h] + "}/";
                trigger[h] = Make("Trigger" + h, d + "trigger", "Axis");
                grip[h] = Make("Grip" + h, d + "grip", "Axis");
                thumb[h] = Make("Thumb" + h, d + "thumbstick", "Vector2");
                primary[h] = Make("Primary" + h, d + "primaryButton", "Button");
                secondary[h] = Make("Secondary" + h, d + "secondaryButton", "Button");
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
            foreach (var set in new[] { trigger, grip, thumb, primary, secondary })
                for (int i = 0; i < set.Length; i++) { if (set[i] != null) { set[i].Disable(); set[i].Dispose(); set[i] = null; } }
        }

        /// <summary>True when an XR controller device is present for the hand.</summary>
        public bool ControllerPresent(int hand)
        {
            return hand == 0 ? UnityEngine.InputSystem.XR.XRController.leftHand != null : UnityEngine.InputSystem.XR.XRController.rightHand != null;
        }

        /// <summary>Builds the pointer state from explicit values (shared by the polling path and tests).</summary>
        public static ArPointerState BuildPointer(int hand, Transform controller, float triggerValue, float gripValue, bool prevTriggerDown, bool prevGripDown, bool present)
        {
            bool t = triggerValue > 0.6f, g = gripValue > 0.6f;
            return new ArPointerState
            {
                Active = present && controller != null,
                IsMouse = false,
                Hand = hand,
                Origin = controller != null ? controller.position : Vector3.zero,
                Direction = controller != null ? controller.forward : Vector3.forward,
                Pressed = t,
                PressedThisFrame = t && !prevTriggerDown,
                PressReleasedThisFrame = !t && prevTriggerDown,
                GripPressed = g,
                GripPressedThisFrame = g && !prevGripDown,
                GripReleasedThisFrame = !g && prevGripDown
            };
        }

        void Update()
        {
            if (router == null) return;
            float stickPrimary = 0f, stickLateral = 0f;
            Vector2 walk = Vector2.zero;
            for (int h = 0; h < 2; h++)
            {
                bool present = ControllerPresent(h);
                float t = trigger[h] != null ? trigger[h].ReadValue<float>() : 0f;
                float g = grip[h] != null ? grip[h].ReadValue<float>() : 0f;
                var p = BuildPointer(h, h == 0 ? leftController : rightController, t, g, prevTrigger[h], prevGrip[h], present);
                prevTrigger[h] = p.Pressed; prevGrip[h] = p.GripPressed;
                router.SetPointer(h, p);
                if (!present) continue;

                Vector2 s = thumb[h] != null ? thumb[h].ReadValue<Vector2>() : Vector2.zero;
                if (h == 1 && Mathf.Abs(s.y) > thumbstickDeadZone) stickPrimary = s.y;
                if (h == 1 && Mathf.Abs(s.x) > thumbstickDeadZone) stickLateral = s.x;
                if (h == 0) walk = s;
                if (primary[h] != null && primary[h].WasPressedThisFrame()) router.Raise(ArControlAction.StartConfirm);
                if (secondary[h] != null && secondary[h].WasPressedThisFrame()) router.Raise(ArControlAction.PauseToggle);
            }
            if (ControllerPresent(0) || ControllerPresent(1))
            {
                router.SetAxes(stickPrimary, 0f, stickLateral);
                router.SetMove(walk);
                // one dial step per flick of the right thumbstick
                int dir = stickPrimary > 0.7f ? 1 : (stickPrimary < -0.7f ? -1 : 0);
                if (dir != 0 && dir != dialLatch) router.Raise(dir > 0 ? ArControlAction.DialUp : ArControlAction.DialDown);
                if (Mathf.Abs(stickPrimary) < 0.4f) dialLatch = 0; else if (dir != 0) dialLatch = dir;
            }
        }
    }
}
