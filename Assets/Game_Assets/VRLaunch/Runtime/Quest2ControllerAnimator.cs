using UnityEngine;
using UnityEngine.InputSystem;

namespace TeachingAndLearning.VRLaunch
{
    /// <summary>
    /// Moves the parts of the Quest 2 Touch controller model with the real controller: trigger and grip pull in, the thumbstick
    /// tilts, the face buttons press down. Parts are optional; rest poses are taken in Awake.
    /// </summary>
    public sealed class Quest2ControllerAnimator : MonoBehaviour
    {
        public bool left;
        public Transform trigger, grip, thumbstick, buttonPrimary, buttonSecondary;
        public float triggerAngle = 18f;
        public float gripTravel = 0.005f;
        public float stickAngle = 18f;
        public float buttonTravel = 0.0018f;

        InputAction triggerIn, gripIn, stickIn, primaryIn, secondaryIn;
        Quaternion triggerRest, stickRest;
        Vector3 gripRest, primaryRest, secondaryRest;

        void Awake()
        {
            if (trigger) triggerRest = trigger.localRotation;
            if (thumbstick) stickRest = thumbstick.localRotation;
            if (grip) gripRest = grip.localPosition;
            if (buttonPrimary) primaryRest = buttonPrimary.localPosition;
            if (buttonSecondary) secondaryRest = buttonSecondary.localPosition;
        }

        void OnEnable()
        {
            string hand = left ? "{LeftHand}" : "{RightHand}";
            triggerIn = Make("trigger", "<XRController>" + hand + "/trigger", "Axis");
            gripIn = Make("grip", "<XRController>" + hand + "/grip", "Axis");
            stickIn = Make("stick", "<XRController>" + hand + "/thumbstick", "Vector2");
            primaryIn = Make("primary", "<XRController>" + hand + "/primaryButton", "Button");
            secondaryIn = Make("secondary", "<XRController>" + hand + "/secondaryButton", "Button");
        }

        static InputAction Make(string n, string binding, string type)
        {
            var a = new InputAction("Quest2Model " + n, InputActionType.Value, binding, expectedControlType: type);
            a.Enable();
            return a;
        }

        void OnDisable()
        {
            foreach (var a in new[] { triggerIn, gripIn, stickIn, primaryIn, secondaryIn }) if (a != null) { a.Disable(); a.Dispose(); }
        }

        void LateUpdate()
        {
            // the paddle hangs below its pivot; a positive X turn swings it back toward the handle
            if (trigger) trigger.localRotation = triggerRest * Quaternion.Euler(triggerIn.ReadValue<float>() * triggerAngle, 0f, 0f);
            // the grip button sits on the inner side of the handle and is squeezed outward-in
            if (grip) grip.localPosition = gripRest + Vector3.right * (left ? -1f : 1f) * gripIn.ReadValue<float>() * gripTravel;
            if (thumbstick)
            {
                Vector2 s = stickIn.ReadValue<Vector2>();
                thumbstick.localRotation = stickRest * Quaternion.Euler(s.y * stickAngle, 0f, -s.x * stickAngle);
            }
            if (buttonPrimary) buttonPrimary.localPosition = primaryRest + Vector3.down * (primaryIn.IsPressed() ? buttonTravel : 0f);
            if (buttonSecondary) buttonSecondary.localPosition = secondaryRest + Vector3.down * (secondaryIn.IsPressed() ? buttonTravel : 0f);
        }
    }
}
