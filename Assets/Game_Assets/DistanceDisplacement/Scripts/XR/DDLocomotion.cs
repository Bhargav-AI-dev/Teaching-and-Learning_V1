using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DistanceDisplacement
{
    /// <summary>
    /// Continuous move on the left thumbstick (up to 2 m/s, in the direction the head faces) and 30 degree
    /// snap turn on the right thumbstick. No teleport: teleporting would break the distance count.
    /// </summary>
    public sealed class DDLocomotion : MonoBehaviour
    {
        public XROrigin origin;
        public Transform head;
        public float maxSpeed = 2.0f;
        public float snapAngle = 30f;
        public ComfortVignette vignette;
        public bool locked;
        InputAction move;
        InputAction turn;
        bool turnArmed = true;
        public float CurrentSpeed { get; private set; }

        void OnEnable()
        {
            move = new InputAction("DD Move", InputActionType.Value, expectedControlType: "Vector2");
            move.AddBinding("<XRController>{LeftHand}/{Primary2DAxis}");
            move.AddBinding("<XRController>{LeftHand}/thumbstick");
            turn = new InputAction("DD Snap Turn", InputActionType.Value, expectedControlType: "Vector2");
            turn.AddBinding("<XRController>{RightHand}/{Primary2DAxis}");
            turn.AddBinding("<XRController>{RightHand}/thumbstick");
            move.Enable();
            turn.Enable();
        }

        void OnDisable()
        {
            move?.Disable(); move?.Dispose();
            turn?.Disable(); turn?.Dispose();
            if (vignette != null) vignette.SetTarget(0f);
        }

        void Update()
        {
            CurrentSpeed = 0f;
            if (!DDXRRigSetup.IsXR || origin == null || head == null) { if (vignette != null) vignette.SetTarget(0f); return; }
            var stick = locked ? Vector2.zero : move.ReadValue<Vector2>();
            float amount = Mathf.Clamp01((stick.magnitude - 0.15f) / 0.85f);
            if (amount > 0f)
            {
                var forward = DDPath.Flat(head.forward).normalized;
                var right = new Vector3(forward.z, 0f, -forward.x);
                var dir = (forward * stick.y + right * stick.x).normalized;
                CurrentSpeed = maxSpeed * amount;
                origin.transform.position += dir * CurrentSpeed * Time.deltaTime;
            }
            if (vignette != null) vignette.SetTarget(amount);
            float x = turn.ReadValue<Vector2>().x;
            if (turnArmed && Mathf.Abs(x) > 0.75f)
            {
                origin.RotateAroundCameraUsingOriginUp(Mathf.Sign(x) * snapAngle);
                turnArmed = false;
            }
            else if (Mathf.Abs(x) < 0.3f) turnArmed = true;
        }
    }
}
