using UnityEngine;
using UnityEngine.InputSystem;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Desktop fallback with the same four controls as VR: Up/Down arrows speed, Left/Right arrows choose Train A/B, WASD walk (Shift run),
    /// Enter = GO/OK, R = reverse. Extras: Space = emergency brake (Level 3), Esc = pause, left click = press a
    /// button, right-drag = look around. It also places the head camera at standing eye height without a headset.
    /// </summary>
    public sealed class VelocityDesktopTrainControlInput : MonoBehaviour, IVelocityTrainControlInput
    {
        [SerializeField] Camera viewCamera;
        [Tooltip("The fixed standing point (XR Origin). The desktop eye is placed eyeLocalPosition.y above it.")]
        [SerializeField] Transform standingAnchor;
        [SerializeField] Vector3 eyeLocalPosition = new Vector3(0f, 1.6f, 0f);
        [SerializeField] float startPitch = 14f;
        [SerializeField] float lookSensitivity = 0.12f;
        [SerializeField] Vector2 pitchLimits = new Vector2(-30f, 60f);
        [SerializeField] Vector2 yawLimits = new Vector2(-100000f, 100000f);
        [SerializeField] GameObject desktopHands;

        float yaw, pitch;
        bool activeMode;
        float throttle;
        bool selectA, selectB, reverse, confirm, brake, pause, pointerPressed;
        Ray pointerRay;
        bool pointerAvailable;
        Vector2 move;
        bool run;

        public bool IsAvailable => Keyboard.current != null || Mouse.current != null;
        public bool IsXR => false;
        public float ThrottleAxis => throttle;
        public bool SelectAPressed => selectA;
        public bool SelectBPressed => selectB;
        public bool ReversePressed => reverse;
        public bool ConfirmPressed => confirm;
        public bool EmergencyBrakePressed => brake;
        public bool PausePressed => pause;
        public bool PointerAvailable => pointerAvailable;
        public Ray PointerRay => pointerRay;
        public bool PointerPressed => pointerPressed;
        public Vector2 MoveAxis => move;
        public bool RunHeld => run;

        public void Configure(Camera cameraToDrive, GameObject hands, Transform anchor) { viewCamera = cameraToDrive; desktopHands = hands; standingAnchor = anchor; }

        public void SetActiveMode(bool active)
        {
            activeMode = active;
            if (desktopHands != null) desktopHands.SetActive(active);
            if (active && viewCamera != null)
            {
                yaw = 0f;
                pitch = startPitch;
                ApplyView();
            }
        }

        public void Poll()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            throttle = 0f;
            selectA = selectB = reverse = confirm = brake = pause = pointerPressed = false;
            move = Vector2.zero;
            run = false;
            if (kb != null)
            {
                if (kb.upArrowKey.isPressed) throttle += 1f;
                if (kb.downArrowKey.isPressed) throttle -= 1f;
                selectA = kb.leftArrowKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame;
                selectB = kb.rightArrowKey.wasPressedThisFrame || kb.digit2Key.wasPressedThisFrame;
                move = new Vector2((kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f), (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f));
                run = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                reverse = kb.rKey.wasPressedThisFrame;
                confirm = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                brake = kb.spaceKey.wasPressedThisFrame;
                pause = kb.escapeKey.wasPressedThisFrame;
            }
            pointerAvailable = false;
            if (mouse != null && viewCamera != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    yaw = Mathf.Clamp(yaw + d.x * lookSensitivity, yawLimits.x, yawLimits.y);
                    pitch = Mathf.Clamp(pitch - d.y * lookSensitivity, pitchLimits.x, pitchLimits.y);
                }
                Vector2 pos = mouse.position.ReadValue();
                pointerRay = viewCamera.ScreenPointToRay(new Vector3(pos.x, pos.y, 0f));
                pointerAvailable = true;
                pointerPressed = mouse.leftButton.wasPressedThisFrame;
            }
            if (activeMode) ApplyView();
        }

        void ApplyView()
        {
            if (viewCamera == null) return;
            if (standingAnchor != null)
            {
                viewCamera.transform.SetPositionAndRotation(standingAnchor.TransformPoint(eyeLocalPosition), standingAnchor.rotation * Quaternion.Euler(pitch, yaw, 0f));
                return;
            }
            viewCamera.transform.localPosition = eyeLocalPosition;
            viewCamera.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        public void ReportPointerHit(bool hit, float distance, bool interactable) { }
        public void Pulse(VelocityHapticKind kind, float amplitude) { }
    }
}