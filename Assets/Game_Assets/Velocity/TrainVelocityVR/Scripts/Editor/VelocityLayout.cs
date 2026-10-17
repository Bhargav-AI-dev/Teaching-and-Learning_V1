using UnityEngine;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>
    /// Single source of the layout numbers. The world is designed in "plan units" (1 m = K units) and then the
    /// environment and level roots are scaled by WorldScale, so the finished scene is real size (1 unit = 1 m).
    /// </summary>
    public static class VelocityLayout
    {
        public const string SourceRoot = "Assets/Game_Assets/Velocity";
        public const string ScenePath = "Assets/Scenes/Velocity.unity";
        /// <summary>Plan units per metre while building.</summary>
        public const float K = 0.25f;
        /// <summary>Scale applied to the environment/level roots after building (plan units -> metres).</summary>
        public const float WorldScale = 4f;
        /// <summary>Rails measure real metres in the finished, real-size world.</summary>
        public const float RailUnitsPerMetre = K * WorldScale;
        /// <summary>Trains and ghosts are real size.</summary>
        public const float TrainScale = K * WorldScale;
        public const float TrainLengthMetres = 23.82f;

        /// <summary>Design eye (plan units) the floating panels were laid out around; they follow the head from there.</summary>
        public static readonly Vector3 DesignEye = new Vector3(0f, 5.6f, -15f);
        public static Vector3 Eye => DesignEye;
        public const float EyeHeight = 1.6f;

        /// <summary>Operator tower at the west end (viewpoint A): the platform floor height and position in world metres.</summary>
        public const float PlatformHeight = 20.4f;
        public static readonly Vector3 StartPosition = new Vector3(-130f, PlatformHeight, -18f);
        /// <summary>Looks along the tracks toward (20, 0, 20).</summary>
        public const float StartYaw = 75.8f;
        public const float StartPitch = 8f;

        /// <summary>Station placement chosen by the user in the Editor (plan units, under SharedEnvironment/StationWrapper).</summary>
        public static readonly Vector3 StationPosition = new Vector3(-0.11f, -0.08f, 11.05f);
        public const float StationYawDegrees = -136.92f;
        public const float StationUniformScale = 1.601f;

        // Level 1: two parallel east rails. d = 0 at x = -6.25.
        public const float L1OriginX = -6.25f;
        public const float L1FarZ = 3f;
        public const float L1NearZ = 0f;
        public const float L1Min = -70f, L1Max = 300f;
        public const float L1Start = -50f, L1Finish = 280f;

        // Level 2: east line at z = 3 from x = -30; north line at x = -16 from z = -12 (west of the station).
        public const float L2EastOriginX = -30f, L2EastZ = 3f, L2EastMin = 0f, L2EastMax = 200f;
        public const float L2NorthX = -16f, L2NorthOriginZ = -12f, L2NorthMin = 0f, L2NorthMax = 120f;
        public const float L2CrossingDistanceA = (L2NorthX - L2EastOriginX) / K;     // 56 m
        public const float L2CrossingDistanceB = (L2EastZ - L2NorthOriginZ) / K;     // 60 m

        // Level 3: one shared rail on an embankment and bridge east of the station. d = 0 at x = -5, bridge at x = 20.
        public const float L3OriginX = -5f, L3Z = 1.5f, L3Height = 0.15f, L3Min = 0f, L3Max = 200f;
        public const float L3BridgeX = L3OriginX + 100f * K;
    }
}