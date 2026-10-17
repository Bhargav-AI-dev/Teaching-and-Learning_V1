using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>World layout (1 unit = 1 m) and the design view used to place boards like the reference image.</summary>
    public static class UniformMotionLayout
    {
        public const float EyeHeight = 1.6f;
        public const float DesignPitch = 7f;
        public const float DesignFov = 60f;
        public const float DesignAspect = 16f / 9f;
        public const float LaneHeight = 1.2f;
        public static readonly Vector3 Muzzle = new Vector3(-0.3f, LaneHeight, 0.85f);
        public const float RailDepth = 9f;
        public const float RailLength = 12f;
        public const float RailBeamTop = 0.6f;
        public const float WaterY = -0.85f;
        public const float FaceRadius = 0.5f;
        public const float BallRadius = 0.1f;

        public static Vector3 Eye => new Vector3(0f, EyeHeight, 0f);
        public static Quaternion DesignRotation => Quaternion.Euler(DesignPitch, 0f, 0f);

        static float TanH => Mathf.Tan(DesignFov * 0.5f * Mathf.Deg2Rad);
        static float TanW => TanH * DesignAspect;

        /// <summary>World point on the plane <paramref name="depth"/> metres in front of the design eye at normalised
        /// screen coordinates (u: 0 left .. 1 right, v: 0 top .. 1 bottom).</summary>
        public static Vector3 ScreenPoint(float u, float v, float depth)
        {
            var local = new Vector3((2f * u - 1f) * TanW * depth, (1f - 2f * v) * TanH * depth, depth);
            return Eye + DesignRotation * local;
        }

        /// <summary>World size of a screen-space rectangle at a depth.</summary>
        public static Vector2 ScreenSize(float du, float dv, float depth) { return new Vector2(du * 2f * TanW * depth, dv * 2f * TanH * depth); }

        /// <summary>Rotation that makes a board face the design eye (board +Z points away from the viewer).</summary>
        public static Quaternion FacingEye(Vector3 position) { return Quaternion.LookRotation(position - Eye, Vector3.up); }
    }
}