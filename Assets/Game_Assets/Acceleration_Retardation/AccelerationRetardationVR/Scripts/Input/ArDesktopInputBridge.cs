using UnityEngine;
using UnityEngine.InputSystem;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Desktop fallback: W/A/S/D walk, Space/Enter confirm, Up/Down arrows turn the velocity dial (Level 3: brake), B brake, Left/Right arrows align the landing, Escape pause,
    /// R recentre (Shift+R reset attempt), G graph, C comfort, 1-3 answers; mouse right-drag looks around, mouse points and drags.
    /// Raw device polling is separated from <see cref="Process"/> so tests can feed identical frames.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class ArDesktopInputBridge : MonoBehaviour
    {
        public ArControlInputRouter router;
        public Camera viewCamera;
        /// <summary>Pivot the desktop look rotates (child of the camera offset). Yaw/pitch are limited so the seat stays stable.</summary>
        public Transform lookPivot;
        public float lookSensitivity = 0.12f;
        public float maxYaw = 70f;
        public float maxPitch = 40f;
        public float startPitch;
        public bool disableWhenXrActive = true;

        float yaw, pitch;

        public struct Frame
        {
            public bool Up, Down, Left, Right, B;
            public bool Confirm, Pause, Recenter, Reset, Graph, Comfort, Answer1, Answer2, Answer3;
            /// <summary>Walking (x = right, y = forward).</summary>
            public Vector2 Move;
            /// <summary>One-frame dial steps.</summary>
            public bool DialUp, DialDown;
        }

        /// <summary>Seated desktop eye height above the rig origin (floor).</summary>
        public float eyeHeight = 1.6f;

        void Start() { pitch = startPitch; ApplyLook(); }

        public void ResetLook() { yaw = 0f; pitch = startPitch; ApplyLook(); }

        void ApplyLook()
        {
            if (lookPivot == null) return;
            if (XrActive())
            {
                // headset: the tracked pose already holds eye height and head rotation (VR Launch fix)
                lookPivot.localPosition = Vector3.zero;
                lookPivot.localRotation = Quaternion.identity;
                return;
            }
            lookPivot.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            lookPivot.localPosition = new Vector3(0f, eyeHeight, 0f);
        }

        /// <summary>Converts one frame of key states into router axes and actions. Edges are given as plain booleans for this frame.</summary>
        public void Process(Frame f)
        {
            if (router == null) return;
            float primary = (f.Up ? 1f : 0f) - (f.Down ? 1f : 0f);
            float lateral = (f.Right ? 1f : 0f) - (f.Left ? 1f : 0f);
            router.SetAxes(primary, f.B ? 1f : 0f, lateral);
            router.SetMove(f.Move);
            if (f.DialUp) router.Raise(ArControlAction.DialUp);
            if (f.DialDown) router.Raise(ArControlAction.DialDown);
            if (f.Confirm) router.Raise(ArControlAction.StartConfirm);
            if (f.Pause) router.Raise(ArControlAction.PauseToggle);
            if (f.Reset) router.Raise(ArControlAction.ResetAttempt);
            else if (f.Recenter) router.Raise(ArControlAction.Recenter);
            if (f.Graph) router.Raise(ArControlAction.ToggleGraph);
            if (f.Comfort) router.Raise(ArControlAction.OpenComfort);
            if (f.Answer1) router.Raise(ArControlAction.Answer1);
            if (f.Answer2) router.Raise(ArControlAction.Answer2);
            if (f.Answer3) router.Raise(ArControlAction.Answer3);
        }

        bool XrActive()
        {
            return disableWhenXrActive && UnityEngine.XR.XRSettings.isDeviceActive;
        }

        void Update()
        {
            // The headset session goes live a few seconds after Start, when the pivot still holds the desktop eye height.
            // Left there it stacks on the tracked head height and the learner floats ~1.7 m above the deck.
            if (XrActive()) { ApplyLook(); return; }
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null)
            {
                bool shift = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                var f = new Frame
                {
                    Up = kb.upArrowKey.isPressed,
                    Down = kb.downArrowKey.isPressed,
                    Left = kb.leftArrowKey.isPressed,
                    Right = kb.rightArrowKey.isPressed,
                    Move = new Vector2((kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f), (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f)),
                    DialUp = kb.upArrowKey.wasPressedThisFrame || (mouse != null && mouse.scroll.ReadValue().y > 0.5f),
                    DialDown = kb.downArrowKey.wasPressedThisFrame || (mouse != null && mouse.scroll.ReadValue().y < -0.5f),
                    B = kb.bKey.isPressed,
                    Confirm = kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame,
                    Pause = kb.escapeKey.wasPressedThisFrame,
                    Recenter = kb.rKey.wasPressedThisFrame && !shift,
                    Reset = kb.rKey.wasPressedThisFrame && shift,
                    Graph = kb.gKey.wasPressedThisFrame,
                    Comfort = kb.cKey.wasPressedThisFrame,
                    Answer1 = kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame,
                    Answer2 = kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame,
                    Answer3 = kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame
                };
                Process(f);
            }

            if (mouse != null)
            {
                // right-drag look (stable: no roll, limited range)
                if (mouse.rightButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    yaw = Mathf.Clamp(yaw + d.x * lookSensitivity, -maxYaw, maxYaw);
                    pitch = Mathf.Clamp(pitch - d.y * lookSensitivity, startPitch - maxPitch, startPitch + maxPitch);
                    ApplyLook();
                }
                if (viewCamera != null && router != null)
                {
                    Vector2 pos = mouse.position.ReadValue();
                    Ray ray = viewCamera.ScreenPointToRay(new Vector3(pos.x, pos.y, 0f));
                    var p = new ArPointerState
                    {
                        Active = pos.x >= 0 && pos.y >= 0 && pos.x <= Screen.width && pos.y <= Screen.height,
                        IsMouse = true,
                        Hand = 2,
                        Origin = ray.origin,
                        Direction = ray.direction,
                        Pressed = mouse.leftButton.isPressed,
                        PressedThisFrame = mouse.leftButton.wasPressedThisFrame,
                        PressReleasedThisFrame = mouse.leftButton.wasReleasedThisFrame,
                        GripPressed = mouse.leftButton.isPressed,
                        GripPressedThisFrame = mouse.leftButton.wasPressedThisFrame,
                        GripReleasedThisFrame = mouse.leftButton.wasReleasedThisFrame
                    };
                    router.SetPointer(2, p);
                }
            }
        }
    }
}
