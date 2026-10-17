using UnityEngine;
using UnityEngine.InputSystem;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>
    /// Complete mouse and keyboard fallback: mouse ray + left click press buttons, the ruler and the ball;
    /// E pick up / socket, ENTER submit / launch / continue, R reset, P or Esc pause, 1-4 answers,
    /// Left/Right (or A/D) move the marker, H hint, right mouse drag looks around.
    /// </summary>
    public sealed class UniformMotionDesktopInputSource : MonoBehaviour, IUniformMotionInputSource
    {
        [SerializeField] internal Camera viewCamera;
        [SerializeField] internal Transform standingAnchor;
        [SerializeField] internal Transform holdAnchor;
        [SerializeField] internal GameObject desktopHands;
        [SerializeField] internal float eyeHeight = 1.6f;
        [SerializeField] internal float startPitch = 7f;
        [SerializeField] internal float lookSensitivity = 0.12f;
        [SerializeField] internal Vector2 pitchLimits = new Vector2(-40f, 60f);
        [SerializeField] internal Vector2 yawLimits = new Vector2(-100000f, 100000f);

        [SerializeField, Range(1f, 60f)] internal float lookSharpness = 16f;

        float yaw, pitch, targetYaw, targetPitch;
        bool activeMode;
        bool grab, confirm, reset, pause, hint, pointerPressed, pointerAvailable;
        int option, nudge;
        Vector2 move;
        Ray pointerRay;
        float seatedOffset;

        public bool IsAvailable => Keyboard.current != null || Mouse.current != null;
        public bool IsXR => false;
        public bool GrabPressed => grab;
        public bool GrabReleased => false;
        public Transform GrabHand => holdAnchor;
        public bool ConfirmPressed => confirm;
        public bool ResetPressed => reset;
        public bool PausePressed => pause;
        public bool HintPressed => hint;
        public int OptionPressed => option;
        public int NudgePressed => nudge;
        public Vector2 MoveAxis => move;
        public float TurnAxis => 0f;
        public bool PointerAvailable => pointerAvailable;
        public Ray PointerRay => pointerRay;
        public bool PointerPressed => pointerPressed;
        public Transform PointerHand => holdAnchor;

        public void SetSeatedOffset(float offset) { seatedOffset = offset; if (activeMode) ApplyView(); }

        public void SetActiveMode(bool active)
        {
            activeMode = active;
            if (desktopHands != null) desktopHands.SetActive(active);
            if (active) { yaw = targetYaw = 0f; pitch = targetPitch = startPitch; ApplyView(); }
        }

        public void Poll()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            grab = confirm = reset = pause = hint = pointerPressed = false;
            option = nudge = 0;
            move = Vector2.zero;
            if (kb != null)
            {
                grab = kb.eKey.wasPressedThisFrame;
                confirm = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                reset = kb.rKey.wasPressedThisFrame;
                pause = kb.pKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame;
                hint = kb.hKey.wasPressedThisFrame;
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) option = 1;
                else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) option = 2;
                else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) option = 3;
                else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) option = 4;
                if (kb.leftArrowKey.wasPressedThisFrame) nudge = -1;
                else if (kb.rightArrowKey.wasPressedThisFrame) nudge = 1;
                move = new Vector2((kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f), (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f));
            }
            pointerAvailable = false;
            if (mouse != null && viewCamera != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    targetYaw = Mathf.Clamp(targetYaw + d.x * lookSensitivity, yawLimits.x, yawLimits.y);
                    targetPitch = Mathf.Clamp(targetPitch - d.y * lookSensitivity, pitchLimits.x, pitchLimits.y);
                }
                Vector2 pos = mouse.position.ReadValue();
                pointerRay = viewCamera.ScreenPointToRay(new Vector3(pos.x, pos.y, 0f));
                pointerAvailable = true;
                pointerPressed = mouse.leftButton.wasPressedThisFrame;
            }
            // smooth (damped) mouse look
            float k = 1f - Mathf.Exp(-lookSharpness * Time.unscaledDeltaTime);
            yaw = Mathf.Lerp(yaw, targetYaw, k);
            pitch = Mathf.Lerp(pitch, targetPitch, k);
            if (activeMode) ApplyView();
        }

        void ApplyView()
        {
            if (viewCamera == null || standingAnchor == null) return;
            viewCamera.transform.SetPositionAndRotation(standingAnchor.TransformPoint(new Vector3(0f, eyeHeight - seatedOffset, 0f)), standingAnchor.rotation * Quaternion.Euler(pitch, yaw, 0f));
        }

        public void ReportPointerHit(bool hit, float distance, bool interactable) { }
        public void Pulse(UniformHapticKind kind, float amplitude, float duration) { }
    }
}