using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Records when each train's centre crosses the checkpoint line (interpolated between samples) and the first
    /// moment both trains are side by side inside the checkpoint zone.
    /// </summary>
    public sealed class VelocityCheckpointGoal
    {
        float prevA = float.NaN, prevB = float.NaN, prevTime;

        public float Centre { get; private set; }
        public float HalfWidth { get; private set; }
        public float AlignTolerance { get; private set; }
        public float TimeTolerance { get; private set; }
        public float CrossTimeA { get; private set; } = -1f;
        public float CrossTimeB { get; private set; } = -1f;
        public bool Aligned { get; private set; }
        public float AlignTime { get; private set; }
        public float AlignSpeedA { get; private set; }
        public float AlignSpeedB { get; private set; }
        public float AlignPosition { get; private set; }

        public void Configure(float centre, float halfWidth, float alignTolerance, float timeTolerance)
        {
            Centre = centre; HalfWidth = halfWidth; AlignTolerance = alignTolerance; TimeTolerance = timeTolerance;
            Reset();
        }

        public void Reset()
        {
            prevA = prevB = float.NaN; prevTime = 0f;
            CrossTimeA = CrossTimeB = -1f;
            Aligned = false; AlignTime = 0f; AlignSpeedA = AlignSpeedB = 0f; AlignPosition = 0f;
        }

        public float ZoneStart => Centre - HalfWidth;
        public float ZoneEnd => Centre + HalfWidth;
        public bool InZone(float d) { return d >= ZoneStart && d <= ZoneEnd; }
        public bool PastZone(float d) { return d > ZoneEnd; }
        public bool BothCrossed => CrossTimeA >= 0f && CrossTimeB >= 0f;
        public float CrossingTimeDifference => BothCrossed ? Mathf.Abs(CrossTimeA - CrossTimeB) : float.PositiveInfinity;
        public bool TimesWithinTolerance => BothCrossed && CrossingTimeDifference <= TimeTolerance + 1e-4f;

        public void Observe(float distanceA, float velocityA, float distanceB, float velocityB, float time)
        {
            if (!float.IsNaN(prevA))
            {
                if (CrossTimeA < 0f && prevA < Centre && distanceA >= Centre) CrossTimeA = Interpolate(prevA, distanceA, prevTime, time);
                if (CrossTimeB < 0f && prevB < Centre && distanceB >= Centre) CrossTimeB = Interpolate(prevB, distanceB, prevTime, time);
            }
            if (!Aligned && Mathf.Abs(distanceA - distanceB) <= AlignTolerance && InZone(distanceA) && InZone(distanceB))
            {
                Aligned = true;
                AlignTime = time;
                AlignSpeedA = velocityA;
                AlignSpeedB = velocityB;
                AlignPosition = 0.5f * (distanceA + distanceB);
            }
            prevA = distanceA; prevB = distanceB; prevTime = time;
        }

        float Interpolate(float before, float after, float t0, float t1)
        {
            float span = after - before;
            if (Mathf.Abs(span) < 1e-6f) return t1;
            return Mathf.Lerp(t0, t1, (Centre - before) / span);
        }
    }
}