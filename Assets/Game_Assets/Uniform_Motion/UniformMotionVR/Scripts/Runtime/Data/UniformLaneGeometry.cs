using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>World placement of the launcher muzzle and the straight measured rail (ruler 0 m .. length).</summary>
    public readonly struct UniformLaneGeometry
    {
        public readonly Vector3 Launcher;
        public readonly Vector3 RailZero;
        public readonly Vector3 RailDirection;
        public readonly float RailLength;

        public UniformLaneGeometry(Vector3 launcher, Vector3 railZero, Vector3 railDirection, float railLength)
        {
            Launcher = launcher;
            RailZero = railZero;
            RailDirection = railDirection.normalized;
            RailLength = railLength;
        }

        public Vector3 WorldPoint(float coordinate) { return RailZero + RailDirection * coordinate; }

        public float Coordinate(Vector3 world) { return Vector3.Dot(world - RailZero, RailDirection); }

        public bool OnRail(float coordinate) { return coordinate >= -1e-4f && coordinate <= RailLength + 1e-4f; }

        /// <summary>Speed the guided ball needs to reach the given ruler coordinate in time T.</summary>
        public float BallSpeedTo(float coordinate, float horizon)
        {
            return Vector3.Distance(WorldPoint(coordinate), Launcher) / horizon;
        }
    }
}