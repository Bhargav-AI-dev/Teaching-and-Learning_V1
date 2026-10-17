using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Picks XR input when a headset is running, otherwise the desktop fallback, and exposes one gameplay API:
    /// selection, throttle for the selected train only, actions, pointer presses and haptics.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public sealed class VelocityInputRouter : MonoBehaviour
    {
        [SerializeField] MonoBehaviour xrInputBehaviour;
        [SerializeField] MonoBehaviour desktopInputBehaviour;
        [SerializeField] VelocityGameFlowController flow;
        [SerializeField] VelocityTrainRegistry registry;
        [SerializeField] VelocityTuningProfile tuning;
        [SerializeField] VelocityCameraFeedController cameraFeed;
        [SerializeField] VelocityPlayerMover mover;
        [SerializeField] LayerMask pointerMask = ~0;
        [SerializeField, Min(1f)] float pointerRange = 120f;

        IVelocityTrainControlInput xrInput, desktopInput, overrideInput, active;
        VelocityPointerTarget hovered;
        VelocityGameEvents events;
        bool wasAtLimit;

        public IVelocityTrainControlInput Active => active;
        public bool UsingXR => active != null && active.IsXR;
        public float AppliedThrottle { get; private set; }
        public VelocityPointerTarget Hovered => hovered;

        public void Initialize(VelocityGameEvents gameEvents)
        {
            xrInput = xrInputBehaviour as IVelocityTrainControlInput;
            desktopInput = desktopInputBehaviour as IVelocityTrainControlInput;
            if (events != null) events.HapticRequested -= OnHaptic;
            events = gameEvents;
            if (events != null) events.HapticRequested += OnHaptic;
        }

        void OnDestroy() { if (events != null) events.HapticRequested -= OnHaptic; }

        /// <summary>Test/automation hook: drives the same API the devices drive.</summary>
        public void SetOverride(IVelocityTrainControlInput input) { overrideInput = input; }

        public static float ApplyDeadZone(float axis, float deadZone)
        {
            float m = Mathf.Abs(axis);
            if (m < deadZone) return 0f;
            return Mathf.Sign(axis) * Mathf.Clamp01((m - deadZone) / Mathf.Max(1e-4f, 1f - deadZone));
        }

        IVelocityTrainControlInput Choose()
        {
            if (overrideInput != null) return overrideInput;
            if (xrInput != null && xrInput.IsAvailable) return xrInput;
            return desktopInput;
        }

        void Update()
        {
            var chosen = Choose();
            if (chosen != active)
            {
                if (active != null) active.SetActiveMode(false);
                active = chosen;
                if (active != null) active.SetActiveMode(true);
            }
            if (active == null || flow == null || registry == null) return;
            active.Poll();

            if (active.PausePressed) flow.RequestPauseToggle();
            if (mover != null && flow.State != VelocityGameState.Paused) mover.Move(active.MoveAxis, active.RunHeld, Time.unscaledDeltaTime);
            UpdatePointer();
            if (active.SelectAPressed) flow.RequestSelect(VelocityTrainId.A);
            if (active.SelectBPressed) flow.RequestSelect(VelocityTrainId.B);
            if (active.ReversePressed) flow.RequestReverse(registry.SelectedId);
            if (active.ConfirmPressed) flow.RequestConfirm();
            if (active.EmergencyBrakePressed) flow.RequestEmergencyBrake();

            float dz = tuning != null ? tuning.throttleDeadZone : 0.2f;
            float throttle = flow.ThrottleAllowed ? ApplyDeadZone(active.ThrottleAxis, dz) : 0f;
            AppliedThrottle = throttle;
            registry.ApplyThrottle(throttle);

            var selected = registry.Selected;
            bool atLimit = throttle != 0f && selected != null && selected.Motor.AtThrottleLimit;
            if (atLimit && !wasAtLimit && events != null) events.RaiseHaptic(VelocityHapticKind.ThrottleLimit);
            wasAtLimit = atLimit;
        }

        void UpdatePointer()
        {
            VelocityPointerTarget target = null;
            bool hit = false;
            float distance = pointerRange;
            if (active.PointerAvailable)
            {
                Ray ray = active.PointerRay;
                if (Physics.Raycast(ray, out RaycastHit info, pointerRange, pointerMask, QueryTriggerInteraction.Collide))
                {
                    hit = true;
                    distance = info.distance;
                    VelocityPointerTarget.TryResolve(info.collider, out target);
                }
            }
            if (target != hovered)
            {
                if (hovered != null) hovered.SetHovered(false);
                hovered = target;
                if (hovered != null) hovered.SetHovered(true);
            }
            active.ReportPointerHit(hit, distance, target != null && target.IsInteractable);
            if (active.PointerPressed && target != null && target.IsInteractable)
            {
                target.Press();
                if (events != null) events.RaiseHaptic(VelocityHapticKind.Press);
            }
        }

        void OnHaptic(VelocityHapticKind kind)
        {
            if (active == null) return;
            if (tuning != null && !tuning.hapticsEnabled) return;
            if (flow != null && flow.Progress != null && !flow.Progress.HapticsEnabled) return;
            active.Pulse(kind, tuning != null ? tuning.hapticAmplitude : 0.35f);
        }
    }
}