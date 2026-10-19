using UnityEngine;
using UnityEngine.InputSystem;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Desktop fallback (no headset): the mouse is pointer slot 2 (left click = trigger), right-drag looks around,
    /// keys raise the same commands as XR: digits . - Backspace Delete Enter for the keypad and choices, H hint,
    /// R recover + recenter, Escape pause.
    /// </summary>
    [DefaultExecutionOrder(-89)]
    public sealed class EomDesktopInputBridge : MonoBehaviour
    {
        public EomInputRouter router;
        public Camera viewCamera;
        public Transform lookPivot;
        public float eyeHeight = 1.6f;
        public float startPitch = 6f;
        public float sensitivity = 0.15f;
        float yaw, pitch;
        bool prevDown;

        void Start() { ResetView(); }

        public void ResetView() { ResetView(startPitch); }

        /// <summary>Desktop only: look straight ahead with the given pitch (a station's suggested view).</summary>
        public void ResetView(float startingPitch)
        {
            yaw = 0f; pitch = startingPitch;
            Apply();
        }

        void Apply()
        {
            if (lookPivot == null || (router != null && router.XrMode)) return;
            lookPivot.localPosition = new Vector3(0f, eyeHeight, 0f);
            lookPivot.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        static readonly Key[] DigitKeys = { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        static readonly Key[] NumpadKeys = { Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };

        void Update()
        {
            if (router == null) return;
            bool xr = router.XrMode;
            var mouse = Mouse.current;
            if (xr && lookPivot != null && (lookPivot.localPosition != Vector3.zero || lookPivot.localRotation != Quaternion.identity))
            {
                // in a headset the tracked pose already contains eye height and head rotation
                lookPivot.localPosition = Vector3.zero; lookPivot.localRotation = Quaternion.identity;
            }
            if (xr || mouse == null || viewCamera == null)
            {
                router.SetPointer(2, new EomPointerState { Active = false, IsMouse = true });
                return;
            }
            if (lookPivot != null && lookPivot.localPosition.y != eyeHeight) Apply();
            if (mouse.rightButton.isPressed)
            {
                var d = mouse.delta.ReadValue();
                yaw = Mathf.Clamp(yaw + d.x * sensitivity, -80f, 80f);
                pitch = Mathf.Clamp(pitch - d.y * sensitivity, -40f, 60f);
                Apply();
            }
            var ray = viewCamera.ScreenPointToRay(mouse.position.ReadValue());
            bool down = mouse.leftButton.isPressed;
            router.SetPointer(2, new EomPointerState
            {
                Active = true, IsMouse = true, Slot = 2, Origin = ray.origin, Direction = ray.direction, GripPosition = ray.origin,
                Trigger = down, TriggerDown = down && !prevDown, TriggerUp = !down && prevDown
            });
            prevDown = down;

            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame) router.Raise(EomCommand.PauseToggle);
            if (kb.rKey.wasPressedThisFrame) { router.Raise(EomCommand.Recover); router.Raise(EomCommand.Recenter); ResetView(); }
            if (kb.hKey.wasPressedThisFrame) router.Raise(EomCommand.Hint);
            for (int i = 0; i < 10; i++)
                if (kb[DigitKeys[i]].wasPressedThisFrame || kb[NumpadKeys[i]].wasPressedThisFrame) router.Raise(EomCommand.Digit, i);
            if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) router.Raise(EomCommand.Minus);
            if (kb.periodKey.wasPressedThisFrame || kb.numpadPeriodKey.wasPressedThisFrame) router.Raise(EomCommand.Decimal);
            if (kb.backspaceKey.wasPressedThisFrame) router.Raise(EomCommand.Backspace);
            if (kb.deleteKey.wasPressedThisFrame) router.Raise(EomCommand.Clear);
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) router.Raise(EomCommand.Submit);
            if (kb.spaceKey.wasPressedThisFrame) router.Raise(EomCommand.Confirm);
        }
    }
}