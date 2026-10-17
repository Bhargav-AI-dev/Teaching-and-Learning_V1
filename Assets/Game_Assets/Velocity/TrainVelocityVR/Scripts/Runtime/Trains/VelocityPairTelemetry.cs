using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Relative quantities between Train A and Train B in real metres and seconds.</summary>
    public struct VelocityPairTelemetry
    {
        public bool Collinear;
        public float SeparationMetres;      // centre-to-centre distance (along the shared axis when collinear)
        public float GapMetres;             // bumper-to-bumper gap when collinear, else centre distance
        public float SignedOffsetMetres;    // B minus A along A's positive axis
        public float ClosingSpeed;          // positive while the separation shrinks
        public Vector3 RelativeVelocity;    // vB - vA (m/s, world axes)
        public float AngleDegrees;          // angle between the two velocity vectors (0 when either is at rest)
        public float ElapsedSeconds;
    }
}