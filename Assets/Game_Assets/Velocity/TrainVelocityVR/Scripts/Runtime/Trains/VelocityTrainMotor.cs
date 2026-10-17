using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Deterministic scalar rail-distance motor. Owns target/current speed (both non-negative), the direction sign,
    /// signed velocity, rail distance, distance travelled and displacement. No Unity objects, no allocations.
    /// </summary>
    public sealed class VelocityTrainMotor
    {
        VelocityMotorSettings settings = VelocityMotorSettings.Default;
        float targetSpeed, currentSpeed, railDistance, startDistance, travelled, throttle, maximumOverride;
        int directionSign = 1;
        bool emergency, held;

        public bool MotionEnabled { get; set; } = true;
        public bool ThrottleEnabled { get; set; } = true;

        public VelocityMotorSettings Settings => settings;
        public float TargetSpeed => targetSpeed;
        public float CurrentSpeed => currentSpeed;
        public int DirectionSign => directionSign;
        public float SignedVelocity => VelocityKinematics.SignedVelocity(currentSpeed, directionSign);
        public float RailDistance => railDistance;
        public float StartDistance => startDistance;
        public float DistanceTravelled => travelled;
        public float Displacement => railDistance - startDistance;
        public float Throttle => throttle;
        public bool EmergencyBraking => emergency;
        public bool Held => held;
        public bool IsStopped => currentSpeed <= settings.stopThreshold;
        public bool IsBraking => emergency || currentSpeed > targetSpeed + 1e-4f;
        public bool CanReverse => currentSpeed <= settings.stopThreshold && targetSpeed <= settings.stopThreshold;
        public float MaximumSpeed => maximumOverride > 0f ? maximumOverride : settings.maximumSpeed;
        public bool AtThrottleLimit => (throttle > 0f && targetSpeed >= MaximumSpeed - 1e-4f) || (throttle < 0f && targetSpeed <= 1e-4f);

        public void Configure(VelocityMotorSettings motorSettings) { settings = motorSettings; }

        public void SetMaximumSpeedOverride(float maximum) { maximumOverride = Mathf.Max(0f, maximum); targetSpeed = Mathf.Min(targetSpeed, MaximumSpeed); }

        /// <summary>Throttle in [-1, 1] after the dead zone. Zero holds the target speed.</summary>
        public void SetThrottle(float input) { throttle = Mathf.Clamp(input, -1f, 1f); }

        public void ResetState(float distance, int direction, float speed)
        {
            railDistance = distance;
            startDistance = distance;
            directionSign = VelocityKinematics.NormalizeSign(direction);
            currentSpeed = Mathf.Clamp(speed, 0f, MaximumSpeed);
            targetSpeed = currentSpeed;
            travelled = 0f;
            throttle = 0f;
            emergency = false;
            held = false;
        }

        /// <summary>Sets the target directly (used for scripted starts such as the Level 3 emergency).</summary>
        public void SetTargetSpeed(float speed) { targetSpeed = Mathf.Clamp(speed, 0f, MaximumSpeed); }

        /// <summary>Race start: the train leaves the line already at its set speed.</summary>
        public void LaunchAtTarget() { currentSpeed = targetSpeed; }

        public void Step(float dt)
        {
            if (dt <= 0f) return;
            if (emergency || held) targetSpeed = 0f;
            else if (ThrottleEnabled) targetSpeed = Mathf.Clamp(targetSpeed + throttle * settings.throttleAdjustRate * dt, 0f, MaximumSpeed);

            if (!MotionEnabled) return;

            float rate = emergency ? settings.emergencyBraking : (currentSpeed < targetSpeed ? settings.acceleration : settings.braking);
            currentSpeed = VelocityKinematics.MoveToward(currentSpeed, targetSpeed, rate * dt);
            float v = SignedVelocity;
            railDistance += v * dt;
            travelled += Mathf.Abs(v) * dt;
        }

        /// <summary>Reverses only when both current and target speed are at or below the stop threshold.</summary>
        public bool TryReverse()
        {
            if (!CanReverse) return false;
            directionSign = -directionSign;
            currentSpeed = 0f;
            targetSpeed = 0f;
            return true;
        }

        public bool TrySetDirection(int sign)
        {
            sign = VelocityKinematics.NormalizeSign(sign);
            if (sign == directionSign) return true;
            return TryReverse();
        }

        public void EngageEmergencyBrake() { emergency = true; targetSpeed = 0f; }
        public void ReleaseEmergencyBrake() { emergency = false; }
        public void SetHeld(bool value) { held = value; if (held) targetSpeed = 0f; }

        /// <summary>Immediate safe freeze (used before any visual impact).</summary>
        public void ForceStop() { currentSpeed = 0f; targetSpeed = 0f; throttle = 0f; }

        /// <summary>Clamps the rail position (rail-end protection) without changing totals.</summary>
        public void ClampDistance(float min, float max) { railDistance = Mathf.Clamp(railDistance, min, max); }
    }
}