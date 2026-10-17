using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.InputSystem.XR.Haptics;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>
    /// OpenXR controllers through the feature-owned Input Actions: grip = pick up / socket the ball (release over the
    /// launcher), trigger + ray = press buttons, the ruler and answers, A = confirm/launch, B = reset, X = hint,
    /// left stick = walk, right stick = snap/smooth turn, trigger on the floor = teleport, menu = pause. Short haptics with capability checks.
    /// </summary>
    public sealed class UniformMotionXRInputSource : MonoBehaviour, IUniformMotionInputSource
    {
        [SerializeField] internal InputActionAsset actions;
        [SerializeField] internal string actionMapName = "UniformMotionXR";
        [SerializeField] internal Transform leftController;
        [SerializeField] internal Transform rightController;
        [Tooltip("Smoothed hand visuals: the ray and the held ball follow these so they never jitter.")]
        [SerializeField] internal Transform leftSmoothed;
        [SerializeField] internal Transform rightSmoothed;
        [SerializeField] internal Transform leftHold;
        [SerializeField] internal Transform rightHold;
        [SerializeField] internal LineRenderer rayLine;
        [SerializeField] internal Transform rayHitMarker;
        [SerializeField] internal GameObject[] xrVisuals = new GameObject[0];
        [SerializeField] internal float rayIdleLength = 8f;

        InputActionMap map;
        InputAction gripL, gripR, triggerL, triggerR, confirmA, resetB, hintX, pauseMenu, moveAxis, turnAxis;
        bool grab, release, confirm, reset, pause, hint, pointerPressed, rightPointer = true;
        Vector2 move;
        float turn;
        Transform grabHand;

        public bool IsAvailable => leftController != null && rightController != null;
        public bool IsXR => true;
        public bool GrabPressed => grab;
        public bool GrabReleased => release;
        public Transform GrabHand => grabHand;
        public bool ConfirmPressed => confirm;
        public bool ResetPressed => reset;
        public bool PausePressed => pause;
        public bool HintPressed => hint;
        public int OptionPressed => 0;
        public int NudgePressed => 0;
        public Vector2 MoveAxis => move;
        public float TurnAxis => turn;
        public Transform PointerHand => rightPointer ? Smooth(false) : Smooth(true);
        Transform Smooth(bool left) { var s = left ? leftSmoothed : rightSmoothed; return s != null ? s : (left ? leftController : rightController); }
        Transform Hold(bool left) { var h = left ? leftHold : rightHold; return h != null ? h : Smooth(left); }
        public bool PointerAvailable => PointerHand != null;
        public Ray PointerRay => PointerHand != null ? new Ray(PointerHand.position, PointerHand.forward) : default;
        public bool PointerPressed => pointerPressed;

        void OnEnable()
        {
            if (actions == null) return;
            map = actions.FindActionMap(actionMapName, false);
            if (map == null) return;
            gripL = map.FindAction("GripLeft");
            gripR = map.FindAction("GripRight");
            triggerL = map.FindAction("TriggerLeft");
            triggerR = map.FindAction("TriggerRight");
            confirmA = map.FindAction("Confirm");
            resetB = map.FindAction("Reset");
            hintX = map.FindAction("Hint");
            pauseMenu = map.FindAction("Pause");
            moveAxis = map.FindAction("Move");
            turnAxis = map.FindAction("Turn");
            map.Enable();
        }

        void OnDisable() { if (map != null) map.Disable(); }

        public void SetActiveMode(bool active)
        {
            for (int i = 0; i < xrVisuals.Length; i++) if (xrVisuals[i] != null) xrVisuals[i].SetActive(active);
            if (rayLine != null) rayLine.enabled = active;
            if (rayHitMarker != null) rayHitMarker.gameObject.SetActive(false);
        }

        static bool Down(InputAction a) { return a != null && a.WasPressedThisFrame(); }
        static bool Up(InputAction a) { return a != null && a.WasReleasedThisFrame(); }

        public void Poll()
        {
            grab = release = false;
            if (Down(gripL)) { grab = true; grabHand = Hold(true); }
            else if (Down(gripR)) { grab = true; grabHand = Hold(false); }
            if (Up(gripL)) { release = true; grabHand = Hold(true); }
            else if (Up(gripR)) { release = true; grabHand = Hold(false); }
            bool tl = Down(triggerL), tr = Down(triggerR);
            if (tl) rightPointer = false;
            if (tr) rightPointer = true;
            pointerPressed = tl || tr;
            confirm = Down(confirmA);
            reset = Down(resetB);
            hint = Down(hintX);
            pause = Down(pauseMenu);
            move = moveAxis != null ? moveAxis.ReadValue<Vector2>() : Vector2.zero;
            turn = turnAxis != null ? turnAxis.ReadValue<Vector2>().x : 0f;
        }

        public void ReportPointerHit(bool hit, float distance, bool interactable)
        {
            var hand = PointerHand;
            if (rayLine == null || hand == null) return;
            Vector3 start = hand.position;
            Vector3 end = start + hand.forward * (hit ? distance : rayIdleLength);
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

        public void Pulse(UniformHapticKind kind, float amplitude, float duration)
        {
            bool left = kind == UniformHapticKind.Press ? !rightPointer : grabHand == Hold(true);
            var device = left ? XRController.leftHand : XRController.rightHand;
            if (device == null) return;
            var command = SendHapticImpulseCommand.Create(0, Mathf.Clamp01(amplitude), duration);
            device.ExecuteCommand(ref command);
        }
    }
}