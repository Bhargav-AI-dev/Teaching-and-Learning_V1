using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>How the learner moves around the launch yard.</summary>
    public enum ArLocomotionMode
    {
        /// <summary>Smooth thumbstick walking, room-scale walking and teleport points.</summary>
        Both = 0,
        /// <summary>Smooth thumbstick walking and room-scale only.</summary>
        Smooth = 1,
        /// <summary>Teleport points and room-scale only (no smooth walking, the most comfortable option).</summary>
        Teleport = 2
    }

    /// <summary>Comfort and accessibility options. The asset holds the defaults; the runtime works on an instance copy.</summary>
    [CreateAssetMenu(menuName = "Teaching & Learning/Acceleration/Accessibility Settings", fileName = "ArAccessibilitySettings")]
    public sealed class ArAccessibilitySettings : ScriptableObject
    {
        public bool seatedMode = true;
        public bool leftHandedLayout;
        public bool highContrast;
        public bool largeText;
        public bool reducedParticles;
        public bool reducedHaptics;
        public bool muted;
        [Range(0f, 1f)] public float volume = 0.8f;
        public bool captions = true;
        [Range(0.5f, 2f)] public float leverSensitivity = 1f;
        public bool landingAssist = true;
        public bool strongDetents;
        public ArLocomotionMode locomotion = ArLocomotionMode.Both;
        /// <summary>Smooth walking speed in metres per second.</summary>
        [Range(0.5f, 3f)] public float walkSpeed = 1.6f;

        public bool SmoothWalkingAllowed { get { return locomotion != ArLocomotionMode.Teleport; } }
        public bool TeleportAllowed { get { return locomotion != ArLocomotionMode.Smooth; } }

        public ArAccessibilitySettings Clone()
        {
            var c = CreateInstance<ArAccessibilitySettings>();
            c.hideFlags = HideFlags.DontSave;
            c.CopyFrom(this);
            return c;
        }

        public void CopyFrom(ArAccessibilitySettings o)
        {
            seatedMode = o.seatedMode; leftHandedLayout = o.leftHandedLayout; highContrast = o.highContrast; largeText = o.largeText;
            reducedParticles = o.reducedParticles; reducedHaptics = o.reducedHaptics; muted = o.muted; volume = o.volume;
            captions = o.captions; leverSensitivity = o.leverSensitivity; landingAssist = o.landingAssist; strongDetents = o.strongDetents;
            locomotion = o.locomotion; walkSpeed = o.walkSpeed;
        }
    }
}