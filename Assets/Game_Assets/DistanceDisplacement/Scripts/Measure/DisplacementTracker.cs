using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>DISPLACEMENT: the straight line from the start point to the player on the ground plane, every frame.</summary>
    public sealed class DisplacementTracker : MonoBehaviour
    {
        public Transform head;
        public Vector3 start;
        public bool running;
        public Vector3 Vector { get; private set; }
        public float Magnitude { get; private set; }

        public void Begin(Vector3 startPoint)
        {
            start = DDPath.Flat(startPoint);
            running = true;
            if (head != null) Measure(head.position);
        }

        public void Stop() { running = false; }

        public float Measure(Vector3 position)
        {
            var v = DDPath.Flat(position) - start;
            Vector = v;
            Magnitude = v.magnitude;
            return Magnitude;
        }

        void LateUpdate()
        {
            if (running && head != null) Measure(head.position);
        }
    }
}
