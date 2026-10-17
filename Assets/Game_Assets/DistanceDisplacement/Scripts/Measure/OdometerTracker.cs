using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>
    /// DISTANCE: the sum of horizontal (XZ) head movement. Vertical motion (head bob) is ignored, steps
    /// shorter than 2 cm are ignored (tracking jitter), and the total never decreases.
    /// </summary>
    public sealed class OdometerTracker : MonoBehaviour
    {
        public Transform head;
        public float minStep = 0.02f;
        public bool running;
        Vector3 anchor;
        public float Distance { get; private set; }

        public void Begin(Vector3 headPosition)
        {
            Distance = 0f;
            anchor = DDPath.Flat(headPosition);
            running = true;
        }

        public void Stop() { running = false; }

        /// <summary>Move the reference point without counting it (teleport behind a fade, soft-wall push).</summary>
        public void Rebase(Vector3 headPosition) { anchor = DDPath.Flat(headPosition); }

        /// <summary>Feeds one head sample and returns the distance added (0 for jitter).</summary>
        public float Feed(Vector3 headPosition)
        {
            var p = DDPath.Flat(headPosition);
            float step = (p - anchor).magnitude;
            if (step < minStep) return 0f;
            Distance += step;
            anchor = p;
            return step;
        }

        void LateUpdate()
        {
            if (running && head != null) Feed(head.position);
        }
    }
}
