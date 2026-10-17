using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Publishes per-train snapshots and pair data: separation, closing speed, relative velocity, displacement and
    /// average velocity since the attempt started. Runs after the trains each physics step.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public sealed class VelocityTrainTelemetry : MonoBehaviour
    {
        [SerializeField] VelocityTrainRegistry registry;

        VelocityPairTelemetry pair;
        float attemptStartTime;
        bool attemptRunning;
        float attemptEndTime;

        public VelocityPairTelemetry Pair => pair;
        public float AttemptTime => attemptRunning ? Time.time - attemptStartTime : attemptEndTime - attemptStartTime;

        public void Initialize(VelocityTrainRegistry trainRegistry) { registry = trainRegistry; }

        public void BeginAttempt() { attemptStartTime = Time.time; attemptRunning = true; }
        public void EndAttempt() { if (attemptRunning) { attemptEndTime = Time.time; attemptRunning = false; } }
        public void ResetAttempt() { attemptStartTime = Time.time; attemptEndTime = attemptStartTime; attemptRunning = false; pair = default; }

        public VelocityTrainRuntimeState Snapshot(VelocityTrainId id)
        {
            var t = registry != null ? registry.Get(id) : null;
            return t != null ? t.Snapshot(AttemptTime) : default;
        }

        public float AverageVelocity(VelocityTrainId id)
        {
            var t = registry != null ? registry.Get(id) : null;
            return t == null ? 0f : VelocityKinematics.AverageVelocity(t.Displacement, AttemptTime);
        }

        public float AverageSpeed(VelocityTrainId id)
        {
            var t = registry != null ? registry.Get(id) : null;
            return t == null ? 0f : VelocityKinematics.AverageSpeed(t.DistanceTravelled, AttemptTime);
        }

        void FixedUpdate() { Recompute(); }

        public void Recompute()
        {
            if (registry == null || registry.TrainA == null || registry.TrainB == null) return;
            pair = Compute(registry.TrainA, registry.TrainB, AttemptTime);
        }

        /// <summary>Pure pair computation from two trains (also used by tests).</summary>
        public static VelocityPairTelemetry Compute(VelocityTrainController a, VelocityTrainController b, float elapsed)
        {
            var result = new VelocityPairTelemetry { ElapsedSeconds = elapsed };
            if (a.Rail == null || b.Rail == null) return result;
            Vector3 dirA = a.Rail.PositiveDirection, dirB = b.Rail.PositiveDirection;
            float k = a.Rail.WorldUnitsPerMetre;
            Vector3 offset = (b.transform.position - a.transform.position) / k;
            result.RelativeVelocity = VelocityKinematics.RelativeVelocity(a.WorldVelocity, b.WorldVelocity);
            result.Collinear = Mathf.Abs(Vector3.Dot(dirA, dirB)) > 0.999f;
            if (result.Collinear)
            {
                float along = Vector3.Dot(offset, dirA);
                float vA = Vector3.Dot(a.WorldVelocity, dirA), vB = Vector3.Dot(b.WorldVelocity, dirA);
                result.SignedOffsetMetres = along;
                result.SeparationMetres = Mathf.Abs(along);
                result.GapMetres = Mathf.Max(0f, Mathf.Abs(along) - 0.5f * (a.LengthMetres + b.LengthMetres));
                result.ClosingSpeed = VelocityKinematics.ClosingSpeed(0f, vA, along, vB);
            }
            else
            {
                float distance = offset.magnitude;
                result.SeparationMetres = distance;
                result.GapMetres = distance;
                result.SignedOffsetMetres = Vector3.Dot(offset, dirA);
                result.ClosingSpeed = distance > 1e-4f ? -Vector3.Dot(offset / distance, result.RelativeVelocity) : 0f;
            }
            if (a.WorldVelocity.sqrMagnitude > 1e-6f && b.WorldVelocity.sqrMagnitude > 1e-6f)
                result.AngleDegrees = Vector3.Angle(a.WorldVelocity, b.WorldVelocity);
            return result;
        }
    }
}