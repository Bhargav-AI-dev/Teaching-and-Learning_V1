using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Chooses XR input when a headset runs, otherwise the desktop fallback (or a test override), and
    /// turns the semantic input into requests to the flow controller and the ball handler.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class UniformMotionInputRouter : MonoBehaviour
    {
        [SerializeField] internal MonoBehaviour xrSourceBehaviour;
        [SerializeField] internal MonoBehaviour desktopSourceBehaviour;
        [SerializeField] internal UniformMotionGameFlowController flow;
        [SerializeField] internal UniformBallHandler ballHandler;
        [SerializeField] internal UniformMotionXRModeSelector modeSelector;
        [SerializeField] internal UniformLocomotion locomotion;
        [SerializeField] internal LayerMask pointerMask = ~0;
        [SerializeField, Min(1f)] internal float pointerRange = 40f;

        IUniformMotionInputSource xr, desktop, overrideSource, active;
        UniformPointerTarget hovered;

        public IUniformMotionInputSource Active => active;
        public bool UsingXR => active != null && active.IsXR;
        public UniformPointerTarget Hovered => hovered;

        void Awake()
        {
            xr = xrSourceBehaviour as IUniformMotionInputSource;
            desktop = desktopSourceBehaviour as IUniformMotionInputSource;
        }

        /// <summary>Test/automation hook that drives the same semantic interface the devices drive.</summary>
        public void SetOverride(IUniformMotionInputSource source) { overrideSource = source; }

        IUniformMotionInputSource Choose()
        {
            if (overrideSource != null) return overrideSource;
            if (xr != null && UniformMotionXRModeSelector.IsXRUsable() && xr.IsAvailable) return xr;
            return desktop;
        }

        void Update()
        {
            var chosen = Choose();
            if (chosen != active)
            {
                if (active != null) active.SetActiveMode(false);
                active = chosen;
                if (active != null) active.SetActiveMode(true);
                if (modeSelector != null) modeSelector.Apply(active != null && active.IsXR);
            }
            if (active == null || flow == null) return;
            active.Poll();

            if (active.PausePressed) flow.RequestPauseToggle();
            bool hoveringUI = UpdatePointer();
            if (flow.IsPaused)
            {
                if (active.ConfirmPressed) flow.RequestPauseToggle();
                return;
            }
            if (locomotion != null)
            {
                locomotion.SmoothTurn = flow.Progress != null && flow.Progress.smoothTurn;
                locomotion.Move(active.MoveAxis, Time.unscaledDeltaTime);
                locomotion.Turn(active.TurnAxis, Time.unscaledDeltaTime);
            }
            if (!hoveringUI && active.PointerAvailable) flow.RequestAim(active.PointerRay);
            if (ballHandler != null)
            {
                ballHandler.SetPointerHand(active.PointerHand);
                if (active.GrabPressed)
                {
                    if (active.IsXR) ballHandler.GripPressed(active.GrabHand);
                    else ballHandler.ToggleDesktop();
                }
                if (active.GrabReleased) ballHandler.GripReleased(active.GrabHand);
            }
            if (active.OptionPressed > 0) flow.RequestOption(active.OptionPressed);
            if (active.NudgePressed != 0) flow.RequestNudge(active.NudgePressed);
            if (active.HintPressed) flow.RequestHint();
            if (active.ResetPressed) flow.RequestReset();
            if (active.ConfirmPressed) flow.RequestConfirm();
        }

        bool UpdatePointer()
        {
            UniformPointerTarget target = null;
            bool hit = false;
            float distance = pointerRange;
            Vector3 point = Vector3.zero;
            if (active.PointerAvailable && Physics.Raycast(active.PointerRay, out RaycastHit info, pointerRange, pointerMask, QueryTriggerInteraction.Collide))
            {
                hit = true;
                distance = info.distance;
                point = info.point;
                UniformPointerTarget.TryResolve(info.collider, out target);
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
                target.Press(point);
                flow.NotifyPointerPress();
            }
            return target != null && target.IsInteractable;
        }
    }
}