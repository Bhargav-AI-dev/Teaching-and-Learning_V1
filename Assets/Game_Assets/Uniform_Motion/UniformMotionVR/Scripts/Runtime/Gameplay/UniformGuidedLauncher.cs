using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Holds the socketed ball, shows the straight guide and builds the constant-velocity flight.</summary>
    public sealed class UniformGuidedLauncher : MonoBehaviour
    {
        [SerializeField] internal Transform socketPoint;
        [SerializeField] internal Transform aimPivot;
        [SerializeField] internal UniformStraightGuideLine guide;
        [SerializeField] internal Renderer readyLamp;
        [SerializeField] internal Material lampIdle;
        [SerializeField] internal Material lampReady;

        UniformGuidedBall socketed;
        Vector3 aimDirection = Vector3.forward;

        public UniformGuidedBall Socketed => socketed;
        public bool HasBall => socketed != null;
        public Vector3 Muzzle => socketPoint.position;
        public Transform SocketPoint => socketPoint;
        public Vector3 AimDirection => aimDirection;
        public UniformStraightGuideLine Guide => guide;

        public void Socket(UniformGuidedBall ball)
        {
            ball.AttachTo(socketPoint, UniformBallState.Socketed);
            ball.DiscardVelocity();
            socketed = ball;
            SetLamp(true);
        }

        public UniformGuidedBall Release()
        {
            var b = socketed;
            socketed = null;
            SetLamp(false);
            return b;
        }

        void SetLamp(bool ready)
        {
            if (readyLamp != null && lampIdle != null && lampReady != null) readyLamp.sharedMaterial = ready ? lampReady : lampIdle;
        }

        /// <summary>Turns the launcher toward a point on the level lane (yaw only) and draws the straight guide.</summary>
        public void AimAt(Vector3 point, float guideLength, bool prediction)
        {
            Vector3 d = point - Muzzle;
            d.y = 0f;
            if (d.sqrMagnitude < 1e-6f) return;
            aimDirection = d.normalized;
            if (aimPivot != null) aimPivot.rotation = Quaternion.LookRotation(aimDirection, Vector3.up);
            if (guide != null) guide.Show(Muzzle, Muzzle + aimDirection * guideLength, prediction);
        }

        public void HideGuide() { if (guide != null) guide.Hide(); }

        /// <summary>Flight at a prescribed speed along the current aim (Level 1).</summary>
        public UniformMotionSegment FlightAtSpeed(float speed, float startTime, float maxRange)
        {
            return new UniformMotionSegment(Muzzle, aimDirection * speed, startTime, maxRange / Mathf.Max(0.01f, speed));
        }

        /// <summary>Flight that reaches a chosen point in exactly T seconds (Levels 2 and 3).</summary>
        public bool TryFlightTo(Vector3 end, float horizon, float startTime, float minSpeed, float maxSpeed, out UniformMotionSegment segment, out float speed)
        {
            segment = default;
            speed = 0f;
            if (!UniformMotionMath.TryRequiredVelocity(end, Muzzle, horizon, out Vector3 v)) return false;
            speed = v.magnitude;
            if (speed < minSpeed - 1e-4f || speed > maxSpeed + 1e-4f) return false;
            segment = new UniformMotionSegment(Muzzle, v, startTime, horizon);
            return true;
        }
    }
}