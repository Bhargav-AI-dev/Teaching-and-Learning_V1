using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Coordinates the motor, rail, selection, visuals, safety and telemetry for one train. Moves a kinematic
    /// Rigidbody in FixedUpdate from the scalar rail distance, so visuals and calculations always agree.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VelocityTrainController : MonoBehaviour, IVelocityTrainView
    {
        [SerializeField] VelocityTrainId trainId = VelocityTrainId.A;
        [SerializeField] VelocityTuningProfile tuning;
        [SerializeField] VelocityRailPath rail;
        [SerializeField] Rigidbody body;
        [SerializeField] VelocityTrainVisualFeedback visuals;
        [SerializeField] VelocityTrainSafetySensor safety;
        [SerializeField, Min(1f)] float lengthMetres = 23.8f;

        readonly VelocityTrainMotor motor = new VelocityTrainMotor();
        int railIndex;
        bool selected, arrived, failed, configured;
        Vector3 worldVelocity;

        public VelocityTrainId Id => trainId;
        public VelocityTrainMotor Motor => motor;
        public VelocityRailPath Rail => rail;
        public int RailIndex => railIndex;
        public VelocityTrainVisualFeedback Visuals => visuals;
        public VelocityTrainSafetySensor Safety => safety;
        public bool Selected => selected;
        public bool Arrived { get => arrived; set => arrived = value; }
        public bool Failed { get => failed; set => failed = value; }

        public float RailDistance => motor.RailDistance;
        public float SignedVelocity => motor.SignedVelocity;
        public float CurrentSpeed => motor.CurrentSpeed;
        public float TargetSpeed => motor.TargetSpeed;
        public int DirectionSign => motor.DirectionSign;
        public float LengthMetres => lengthMetres;
        public bool IsStopped => motor.IsStopped;
        public float RailMinimum => rail != null ? rail.MinimumDistance : float.NegativeInfinity;
        public float RailMaximum => rail != null ? rail.MaximumDistance : float.PositiveInfinity;
        public float DistanceTravelled => motor.DistanceTravelled;
        public float Displacement => motor.Displacement;
        public Vector3 WorldVelocity => worldVelocity;
        public float FrontDistance => motor.RailDistance + motor.DirectionSign * lengthMetres * 0.5f;
        public float MaxEndDistance => motor.RailDistance + lengthMetres * 0.5f;
        public float MinEndDistance => motor.RailDistance - lengthMetres * 0.5f;

        void Awake() { EnsureConfigured(); }

        void EnsureConfigured()
        {
            if (configured) return;
            configured = true;
            if (body == null) body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            motor.Configure(tuning != null ? tuning.MotorSettings : VelocityMotorSettings.Default);
            if (tuning != null) lengthMetres = tuning.trainLengthMetres;
        }

        /// <summary>Explicit setup used by the scene and tests.</summary>
        public void Initialize(VelocityTrainId id, VelocityTuningProfile profile, VelocityRailPath startRail)
        {
            trainId = id;
            tuning = profile;
            rail = startRail;
            configured = false;
            EnsureConfigured();
        }

        /// <summary>Assigns new rail/start data for a level or variant and snaps the pose.</summary>
        public void PlaceOnRail(VelocityRailPath newRail, int newRailIndex, float distance, int direction, float speed, float maximumSpeedOverride)
        {
            EnsureConfigured();
            rail = newRail;
            railIndex = newRailIndex;
            motor.SetMaximumSpeedOverride(maximumSpeedOverride);
            motor.ResetState(distance, direction, speed);
            motor.ReleaseEmergencyBrake();
            arrived = false;
            failed = false;
            ApplyPose(true);
            if (safety != null) safety.ResetSensor();
        }

        void FixedUpdate()
        {
            if (rail == null) return;
            motor.Step(Time.fixedDeltaTime);
            ApplyPose(false);
        }

        void ApplyPose(bool snap)
        {
            if (rail == null) return;
            Vector3 position = rail.EvaluatePosition(motor.RailDistance);
            Quaternion rotation = rail.EvaluateRotation(motor.DirectionSign);
            worldVelocity = VelocityKinematics.WorldVelocity(rail.PositiveDirection, motor.SignedVelocity);
            if (snap || body == null)
            {
                transform.SetPositionAndRotation(position, rotation);
                if (body != null) { body.position = position; body.rotation = rotation; }
            }
            else
            {
                body.MovePosition(position);
                body.MoveRotation(rotation);
            }
        }

        public void SetSelected(bool value) { selected = value; }
        public void SetThrottle(float input) { motor.SetThrottle(input); }
        public void SetMotionEnabled(bool value) { motor.MotionEnabled = value; if (!value) motor.SetThrottle(0f); }
        public void SetThrottleEnabled(bool value) { motor.ThrottleEnabled = value; if (!value) motor.SetThrottle(0f); }
        public void SetHeld(bool value) { motor.SetHeld(value); }
        public void SetTargetSpeed(float speed) { motor.SetTargetSpeed(speed); }

        /// <summary>Requests a direction flip. Rejected unless current and target speed are at rest.</summary>
        public bool RequestReverse() { return motor.TryReverse() && Repose(); }

        public bool RequestDirection(int sign) { bool ok = motor.TrySetDirection(sign); if (ok) ApplyPose(true); return ok; }

        bool Repose() { ApplyPose(true); return true; }

        public void EngageEmergencyBrake() { motor.EngageEmergencyBrake(); }
        public void ReleaseEmergencyBrake() { motor.ReleaseEmergencyBrake(); }

        /// <summary>Immediate safe freeze before any visual impact.</summary>
        public void Freeze()
        {
            motor.ForceStop();
            motor.MotionEnabled = false;
            motor.ThrottleEnabled = false;
        }

        public void SetVisible(bool visible) { if (visuals != null) visuals.SetModelVisible(visible); }

        public VelocityTrainRuntimeState Snapshot(float time)
        {
            return new VelocityTrainRuntimeState(trainId, time, motor.TargetSpeed, motor.CurrentSpeed, motor.DirectionSign,
                motor.SignedVelocity, worldVelocity, motor.RailDistance, railIndex, selected, motor.IsBraking, motor.IsStopped,
                arrived, failed, motor.EmergencyBraking, motor.DistanceTravelled, motor.Displacement);
        }
    }
}