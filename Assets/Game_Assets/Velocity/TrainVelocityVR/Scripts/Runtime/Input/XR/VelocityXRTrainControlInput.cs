using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.InputSystem.XR.Haptics;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Four VR controls: right stick UP/DOWN = speed, right stick LEFT/RIGHT = choose Train A/B, A = GO/OK,
    /// B = reverse. Either trigger presses the button its hand points at (the ray follows the last trigger used).
    /// Left stick = walk (click = run), right grip = emergency brake (Level 3), left menu = pause.
    /// </summary>
    public sealed class VelocityXRTrainControlInput : MonoBehaviour, IVelocityTrainControlInput
    {
        [SerializeField] InputActionAsset actions;
        [SerializeField] string actionMapName = "VelocityXR";
        [SerializeField] Transform leftController;
        [SerializeField] Transform rightController;
        [SerializeField] LineRenderer rayLine;
        [SerializeField] Transform rayHitMarker;
        [SerializeField] GameObject[] xrVisuals = new GameObject[0];
        [SerializeField] float rayIdleLength = 6f;
        [SerializeField, Range(0.3f, 0.95f)] float selectThreshold = 0.6f;

        InputActionMap map;
        InputAction stickAction, pointLeftAction, pointRightAction, confirmAction, reverseAction, pauseAction, moveAction, runAction, brakeAction;
        Vector2 move;
        bool run, brake;
        float throttle;
        bool selectA, selectB, reverse, confirm, pause, pointerPressed, sideLatched, rightHandPointer = true;

        public bool IsAvailable => UnityEngine.XR.XRSettings.isDeviceActive;
        public bool IsXR => true;
        public float ThrottleAxis => throttle;
        public bool SelectAPressed => selectA;
        public bool SelectBPressed => selectB;
        public bool ReversePressed => reverse;
        public bool ConfirmPressed => confirm;
        public bool EmergencyBrakePressed => brake;
        public Vector2 MoveAxis => move;
        public bool RunHeld => run;
        public bool PausePressed => pause;
        Transform PointerHand => rightHandPointer && rightController != null ? rightController : leftController;
        public bool PointerAvailable => PointerHand != null;
        public Ray PointerRay => PointerHand != null ? new Ray(PointerHand.position, PointerHand.forward) : default;
        public bool PointerPressed => pointerPressed;

        void OnEnable()
        {
            if (actions == null) return;
            map = actions.FindActionMap(actionMapName, false);
            if (map == null) return;
            stickAction = map.FindAction("Throttle");
            pointLeftAction = map.FindAction("PointLeft");
            pointRightAction = map.FindAction("PointRight");
            confirmAction = map.FindAction("Confirm");
            reverseAction = map.FindAction("Reverse");
            pauseAction = map.FindAction("Pause");
            moveAction = map.FindAction("Move");
            runAction = map.FindAction("Run");
            brakeAction = map.FindAction("EmergencyBrake");
            map.Enable();
        }

        void OnDisable() { if (map != null) map.Disable(); }

        public void SetActiveMode(bool active)
        {
            for (int i = 0; i < xrVisuals.Length; i++) if (xrVisuals[i] != null) xrVisuals[i].SetActive(active);
            if (rayLine != null) rayLine.enabled = active;
            if (rayHitMarker != null) rayHitMarker.gameObject.SetActive(false);
        }

        static bool Pressed(InputAction a) { return a != null && a.WasPressedThisFrame(); }

        public void Poll()
        {
            Vector2 stick = stickAction != null ? stickAction.ReadValue<Vector2>() : Vector2.zero;
            selectA = selectB = false;
            bool sideways = Mathf.Abs(stick.x) > Mathf.Abs(stick.y);
            if (!sideLatched && sideways && Mathf.Abs(stick.x) > selectThreshold)
            {
                sideLatched = true;
                if (stick.x < 0f) selectA = true; else selectB = true;
            }
            else if (sideLatched && Mathf.Abs(stick.x) < 0.3f) sideLatched = false;
            throttle = sideways || sideLatched ? 0f : stick.y;

            bool left = Pressed(pointLeftAction), right = Pressed(pointRightAction);
            if (left) rightHandPointer = false;
            if (right) rightHandPointer = true;
            pointerPressed = left || right;
            confirm = Pressed(confirmAction);
            reverse = Pressed(reverseAction);
            pause = Pressed(pauseAction);
            move = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
            run = runAction != null && runAction.IsPressed();
            brake = Pressed(brakeAction);
        }

        public void ReportPointerHit(bool hit, float distance, bool interactable)
        {
            var hand = PointerHand;
            if (rayLine == null || hand == null) return;
            float length = hit ? distance : rayIdleLength;
            Vector3 start = hand.position;
            Vector3 end = start + hand.forward * length;
            rayLine.SetPosition(0, start);
            rayLine.SetPosition(1, end);
            Color c = interactable ? new Color(0.3f, 1f, 0.5f, 0.9f) : new Color(1f, 1f, 1f, 0.45f);
            rayLine.startColor = c;
            rayLine.endColor = new Color(c.r, c.g, c.b, 0.1f);
            if (rayHitMarker != null)
            {
                if (rayHitMarker.gameObject.activeSelf != hit) rayHitMarker.gameObject.SetActive(hit);
                if (hit) rayHitMarker.position = end;
            }
        }

        public void Pulse(VelocityHapticKind kind, float amplitude)
        {
            float duration;
            bool leftHand;
            switch (kind)
            {
                case VelocityHapticKind.Selection: duration = 0.05f; leftHand = false; break;
                case VelocityHapticKind.Press: duration = 0.03f; leftHand = !rightHandPointer; break;
                case VelocityHapticKind.ThrottleLimit: duration = 0.06f; leftHand = false; break;
                case VelocityHapticKind.RejectedReversal: duration = 0.15f; leftHand = false; amplitude *= 1.4f; break;
                case VelocityHapticKind.Warning: duration = 0.2f; leftHand = false; amplitude *= 1.4f; break;
                default: duration = 0.12f; leftHand = false; break;
            }
            var device = leftHand ? XRController.leftHand : XRController.rightHand;
            if (device == null) return;
            var command = SendHapticImpulseCommand.Create(0, Mathf.Clamp01(amplitude), duration);
            device.ExecuteCommand(ref command);
        }
    }
}