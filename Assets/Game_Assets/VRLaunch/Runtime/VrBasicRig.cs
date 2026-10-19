using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace TeachingAndLearning.VRLaunch
{
    /// <summary>
    /// Minimal VR player for scenes without their own rig. Headset: full 360 degree head tracking and tracked controllers
    /// (tracked pose drivers), left thumbstick moves, right thumbstick snap-turns, right stick click recentres.
    /// Desktop (no headset): hold right mouse to look, W/A/S/D to move.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public sealed class VrBasicRig : MonoBehaviour
    {
        public Transform origin;
        public Camera head;
        public float eyeHeight = 1.6f;
        public float moveSpeed = 2.5f;
        public float snapAngle = 45f;
        public float lookSensitivity = 0.15f;
        public float startPitch;

        InputAction leftStick, rightStick, rightClick;
        bool turnLatch;
        float yaw, pitch;
        Vector3 startPosition;
        Quaternion startRotation;

        void Awake()
        {
            if (origin == null) origin = transform;
            startPosition = origin.position; startRotation = origin.rotation;
            pitch = startPitch;
        }

        void OnEnable()
        {
            leftStick = Make("VrLaunchLeftStick", "<XRController>{LeftHand}/thumbstick", "Vector2");
            rightStick = Make("VrLaunchRightStick", "<XRController>{RightHand}/thumbstick", "Vector2");
            rightClick = Make("VrLaunchRightClick", "<XRController>{RightHand}/thumbstickClicked", "Button");
        }

        static InputAction Make(string n, string binding, string type)
        {
            var a = new InputAction(n, InputActionType.Value, binding, expectedControlType: type);
            a.Enable();
            return a;
        }

        void OnDisable()
        {
            foreach (var a in new[] { leftStick, rightStick, rightClick }) if (a != null) { a.Disable(); a.Dispose(); }
        }

        public static bool HeadsetActive { get { return XRSettings.isDeviceActive; } }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }

        void Update()
        {
            if (origin == null || head == null) return;
            if (HeadsetActive) XrUpdate(); else DesktopUpdate();
        }

        void XrUpdate()
        {
            Vector2 m = leftStick.ReadValue<Vector2>();
            if (m.magnitude > 0.15f)
            {
                var dir = Flat(head.transform.forward) * m.y + Flat(head.transform.right) * m.x;
                origin.position += dir * moveSpeed * Time.deltaTime;
            }
            float t = rightStick.ReadValue<Vector2>().x;
            if (!turnLatch && Mathf.Abs(t) > 0.7f) { origin.RotateAround(head.transform.position, Vector3.up, Mathf.Sign(t) * snapAngle); turnLatch = true; }
            if (Mathf.Abs(t) < 0.3f) turnLatch = false;
            if (rightClick.WasPressedThisFrame()) Recenter();
        }

        /// <summary>Puts the head back over the start spot, facing the start direction (only on request).</summary>
        public void Recenter()
        {
            float headYaw = head.transform.eulerAngles.y - origin.eulerAngles.y;
            origin.rotation = Quaternion.Euler(0f, startRotation.eulerAngles.y - headYaw, 0f);
            var offset = head.transform.position - origin.position; offset.y = 0f;
            origin.position = startPosition - offset;
        }

        void DesktopUpdate()
        {
            head.transform.localPosition = new Vector3(0f, eyeHeight, 0f);
            var mouse = Mouse.current; var kb = Keyboard.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                var d = mouse.delta.ReadValue();
                yaw += d.x * lookSensitivity;
                pitch = Mathf.Clamp(pitch - d.y * lookSensitivity, -80f, 80f);
            }
            head.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            if (kb == null) return;
            Vector2 m = new Vector2((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
            if (m.sqrMagnitude > 0f)
                origin.position += (Flat(head.transform.forward) * m.y + Flat(head.transform.right) * m.x) * moveSpeed * Time.deltaTime;
        }
    }
}