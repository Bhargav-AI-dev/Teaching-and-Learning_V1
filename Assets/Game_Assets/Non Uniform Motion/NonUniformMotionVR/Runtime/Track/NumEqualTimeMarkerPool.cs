using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Drops a pooled ghost marker on the rail every simulated second. Close markers = slow, far apart = fast:
    /// direct evidence of unequal distances in equal time.
    /// </summary>
    public sealed class NumEqualTimeMarkerPool : MonoBehaviour
    {
        public NumCoasterController coaster;
        public NumTrackPath path;
        public GameObject markerTemplate;
        [Min(4)] public int capacity = 80;

        readonly List<GameObject> pool = new List<GameObject>();
        readonly List<float> placedDistances = new List<float>();
        int next;

        public IReadOnlyList<float> PlacedDistances => placedDistances;
        public int ActiveCount { get; private set; }

        void Awake() { EnsurePool(); }
        void OnEnable() { if (coaster != null) coaster.WholeSecondPassed += Place; }
        void OnDisable() { if (coaster != null) coaster.WholeSecondPassed -= Place; }

        void EnsurePool()
        {
            if (markerTemplate == null || pool.Count > 0) return;
            markerTemplate.SetActive(false);
            for (int i = 0; i < capacity; i++)
            {
                var m = Instantiate(markerTemplate, transform);
                m.name = "GhostMarker_" + i;
                m.SetActive(false);
                pool.Add(m);
            }
        }

        public void Clear()
        {
            EnsurePool();
            foreach (var m in pool) m.SetActive(false);
            placedDistances.Clear();
            next = 0;
            ActiveCount = 0;
        }

        public void Place(NumMotionSample s)
        {
            EnsurePool();
            if (pool.Count == 0 || path == null) return;
            // only on the measured track: not in the powered station / transfer / lift / return sections
            if (s.sectionId == NumRideSimulation.LiftSectionId || s.sectionId == NumRideSimulation.HoldSectionId) return;
            var sec = path.SectionAt(s.distance);
            if (sec != null && sec.kind.IsPowered()) return;
            var f = path.Evaluate(s.distance);
            var m = pool[next];
            next = (next + 1) % pool.Count;
            m.transform.SetPositionAndRotation(f.position + f.up * 0.05f, Quaternion.LookRotation(f.tangent, f.up));
            m.SetActive(true);
            placedDistances.Add(s.distance);
            ActiveCount = Mathf.Min(pool.Count, ActiveCount + 1);
        }
    }
}