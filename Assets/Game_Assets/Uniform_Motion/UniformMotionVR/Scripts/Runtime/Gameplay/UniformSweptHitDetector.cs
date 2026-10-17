using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Sphere sweep between two analytic positions so a fast ball can never skip through a target.</summary>
    public sealed class UniformSweptHitDetector : MonoBehaviour
    {
        [SerializeField] internal LayerMask mask = ~(1 << 5);

        readonly RaycastHit[] hits = new RaycastHit[16];
        readonly Collider[] overlaps = new Collider[16];

        /// <summary>Sweeps a sphere from <paramref name="from"/> to <paramref name="to"/> and returns the nearest visible
        /// target sensor. <paramref name="fraction"/> is 0..1 along the sweep.</summary>
        public bool Sweep(Vector3 from, Vector3 to, float radius, out UniformTargetHitSensor sensor, out float fraction)
        {
            sensor = null;
            fraction = 1f;
            Physics.SyncTransforms();
            Vector3 d = to - from;
            float length = d.magnitude;
            float best = float.MaxValue;
            if (length > 1e-5f)
            {
                int n = Physics.SphereCastNonAlloc(from, radius, d / length, hits, length, mask, QueryTriggerInteraction.Collide);
                for (int i = 0; i < n; i++)
                {
                    if (!hits[i].collider.TryGetComponent(out UniformTargetHitSensor s) || s.Target == null || s.Target.IsHidden) continue;
                    float dist = hits[i].distance;
                    if (dist < best) { best = dist; sensor = s; }
                }
                if (sensor != null) { fraction = Mathf.Clamp01(best / length); return true; }
            }
            int m = Physics.OverlapSphereNonAlloc(to, radius, overlaps, mask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < m; i++)
            {
                if (!overlaps[i].TryGetComponent(out UniformTargetHitSensor s) || s.Target == null || s.Target.IsHidden) continue;
                sensor = s;
                fraction = 1f;
                return true;
            }
            return false;
        }
    }
}