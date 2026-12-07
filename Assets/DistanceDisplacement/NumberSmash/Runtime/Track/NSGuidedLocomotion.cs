using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Guided track locomotion: the left thumbstick moves the measured coordinate u along the square, clamped to the mission's stop
    /// anchors. The rig root is rendered at TrackPoint(u); the headset's own yaw is never changed here. Movement is disabled while
    /// CanMove is false (modals, pause, fades). Distance is accumulated only from accepted deltas.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class NSGuidedLocomotion : MonoBehaviour
    {
        public NSXRBootstrap xr;
        public float floorY = 0f;
        [Range(0.6f, 3f)] public float speed = 2.0f;
        [Tooltip("Stick forward moves along the guide arrow (the step's required direction). Off: forward = increasing station numbers.")]
        public bool followGuide = true;
        [Tooltip("Optional XRI action (XRI Left Locomotion/Move) read in addition to the local binding.")]
        public InputActionReference xriMoveAction;
        [Tooltip("W/S and Up/Down keys move along the track. Set by NSDesktopControls (desktop fallback only).")]
        public bool keyboardEnabled;

        InputAction stickAction;
        InputAction keyboardAction;

        public NSJourneyTracker Tracker { get; set; }
        public Func<bool> CanMove;
        public Func<double, NSMoveConstraint> ConstraintProvider;
        /// <summary>Raised after each accepted (non-zero) movement with the delta.</summary>
        public event Action<double> Moved;
        /// <summary>Accepted speed this frame (m/s), used by the comfort vignette.</summary>
        public float CurrentSpeed { get; private set; }
        /// <summary>Stick pushed this frame but blocked (wrong direction or at an anchor).</summary>
        public bool BlockedThisFrame { get; private set; }
        /// <summary>Test/desktop hook: when set, overrides the stick value.</summary>
        public float? StickOverride;
        /// <summary>Free roaming stopped at a window: wait until the stick is released before moving on.</summary>
        public bool WaitingForRelease { get; private set; }

        void OnEnable()
        {
            if (stickAction == null)
            {
                stickAction = new InputAction("NS Track Move", InputActionType.Value, expectedControlType: "Vector2");
                stickAction.AddBinding("<XRController>{LeftHand}/{Primary2DAxis}");
                stickAction.AddBinding("<Gamepad>/leftStick");
                keyboardAction = new InputAction("NS Track Move Keys", InputActionType.Value, expectedControlType: "Axis");
                keyboardAction.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/s").With("Positive", "<Keyboard>/w");
                keyboardAction.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/downArrow").With("Positive", "<Keyboard>/upArrow");
            }
            stickAction.Enable();
            keyboardAction.Enable();
        }

        void OnDisable()
        {
            if (stickAction != null) stickAction.Disable();
            if (keyboardAction != null) keyboardAction.Disable();
        }

        void OnDestroy()
        {
            if (stickAction != null) { stickAction.Dispose(); stickAction = null; }
            if (keyboardAction != null) { keyboardAction.Dispose(); keyboardAction = null; }
        }

        public float ReadStick()
        {
            if (StickOverride.HasValue) return StickOverride.Value;
            float y = 0f;
            if (stickAction != null) y = stickAction.ReadValue<Vector2>().y;
            if (xriMoveAction != null && xriMoveAction.action != null && xriMoveAction.action.enabled)
            {
                float v = xriMoveAction.action.ReadValue<Vector2>().y;
                if (Mathf.Abs(v) > Mathf.Abs(y)) y = v;
            }
            if (keyboardEnabled && keyboardAction != null)
            {
                float k = keyboardAction.ReadValue<float>();
                if (Mathf.Abs(k) > Mathf.Abs(y)) y = k;
            }
            return y;
        }

        void LateUpdate()
        {
            CurrentSpeed = 0f;
            BlockedThisFrame = false;
            if (Tracker == null) return;
            float dt = Time.deltaTime;
            bool allowed = CanMove == null || CanMove();
            var constraint = ConstraintProvider != null ? ConstraintProvider(Tracker.U) : NSMoveConstraint.Locked;
            float stick = ReadStick();
            if (WaitingForRelease)
            {
                // free roaming stops at each window; push again (after letting go) to continue
                if (!constraint.StopAtStations || NSLocomotionMath.ShapeStick(stick) == 0f || StickOverride.HasValue) WaitingForRelease = false;
                else { SnapRigToTrack(); return; }
            }
            double delta = NSLocomotionMath.ComputeDelta(Tracker.U, stick, dt, speed, constraint, allowed, followGuide);
            if (delta != 0.0)
            {
                Tracker.Move(delta);
                if (constraint.StopAtStations && NSLocomotionMath.AtStation(Tracker.U)) WaitingForRelease = true;
                CurrentSpeed = dt > 0f ? (float)(Math.Abs(delta) / dt) : 0f;
                if (Moved != null) Moved(delta);
            }
            else if (allowed && NSLocomotionMath.ShapeStick(stick) != 0f)
            {
                BlockedThisFrame = true;
            }
            SnapRigToTrack();
        }

        /// <summary>Keeps the rig root exactly on the measured centreline position (also after snap turns).</summary>
        public void SnapRigToTrack()
        {
            if (xr == null || Tracker == null) return;
            xr.PlaceRig(NSTrackGeometry.TrackPoint(Tracker.U, floorY));
        }

        /// <summary>Direction the guide arrow should show (+1/-1), or 0 when no movement is allowed.</summary>
        public int GuideDirection()
        {
            if (Tracker == null || ConstraintProvider == null) return 0;
            var c = ConstraintProvider(Tracker.U);
            return c.IsLocked ? 0 : (c.Direction != 0 ? c.Direction : 1);
        }
    }
}
