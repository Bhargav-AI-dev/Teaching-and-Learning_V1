using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>Slow decorative bob and spin (lanterns, orbs, crystals). Gentle: no flashing, no fast motion.</summary>
    public sealed class NSFloatBob : MonoBehaviour
    {
        public float amplitude = 0.15f;
        public float speed = 0.6f;
        public float spinDegreesPerSecond = 12f;
        public float phase;

        Vector3 rest;

        void Awake()
        {
            rest = transform.localPosition;
            if (phase == 0f) phase = (transform.position.x * 1.3f + transform.position.z * 0.7f) % 6.28f;
        }

        void Update()
        {
            transform.localPosition = rest + Vector3.up * (Mathf.Sin(Time.time * speed + phase) * amplitude);
            if (spinDegreesPerSecond != 0f) transform.Rotate(0f, spinDegreesPerSecond * Time.deltaTime, 0f, Space.World);
        }
    }
}
