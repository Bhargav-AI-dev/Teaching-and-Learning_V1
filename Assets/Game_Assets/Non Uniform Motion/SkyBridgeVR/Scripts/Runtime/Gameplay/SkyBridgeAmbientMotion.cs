using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Gentle scenery life, decorative only (never the measured route): windmill blades turning, a hot-air balloon
    /// and floating rocks bobbing, birds circling and flapping. Runs in real time, independent of the lesson clock.
    /// </summary>
    public sealed class SkyBridgeAmbientMotion : MonoBehaviour
    {
        public enum Mode { Spin, Bob, Orbit, Flap }

        public Mode mode = Mode.Bob;
        [Tooltip("Spin: degrees per second about local Z. Orbit: degrees per second about the start point.")]
        public float speed = 20f;
        [Tooltip("Bob / Flap: height of the motion (m) or flap angle (degrees). Orbit: radius (m).")]
        public float amount = 0.3f;
        public float phase;

        Vector3 origin;
        Quaternion baseRotation;

        void Start()
        {
            origin = transform.localPosition;
            baseRotation = transform.localRotation;
            if (phase == 0f) phase = (origin.x * 0.37f + origin.z * 0.21f) % 6.28f;
        }

        void Update()
        {
            float t = Time.time + phase;
            switch (mode)
            {
                case Mode.Spin:
                    transform.Rotate(0f, 0f, speed * Time.deltaTime, Space.Self);
                    break;
                case Mode.Bob:
                    transform.localPosition = origin + Vector3.up * (Mathf.Sin(t * 0.6f) * amount);
                    transform.localRotation = baseRotation * Quaternion.Euler(Mathf.Sin(t * 0.4f) * 2f, 0f, Mathf.Cos(t * 0.5f) * 2f);
                    break;
                case Mode.Orbit:
                    float a = t * speed * Mathf.Deg2Rad;
                    transform.localPosition = origin + new Vector3(Mathf.Cos(a) * amount, Mathf.Sin(t * 0.8f) * 0.6f, Mathf.Sin(a) * amount);
                    transform.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * Mathf.Sign(speed));
                    break;
                case Mode.Flap:
                    transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(t * speed) * amount);
                    break;
            }
        }
    }
}
