using System.Collections.Generic;
using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>Glowing orange trail of the route actually walked, drawn just above the ground.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class TrailRecorder : MonoBehaviour
    {
        public Transform head;
        public float minSpacing = 0.25f;
        public float height = 0.09f;
        public bool recording;
        readonly List<Vector3> points = new List<Vector3>();
        LineRenderer line;

        public int Count => points.Count;
        public IReadOnlyList<Vector3> Points => points;

        void Awake() { line = GetComponent<LineRenderer>(); line.useWorldSpace = true; }

        public void Begin(Vector3 from)
        {
            if (line == null) Awake();
            points.Clear();
            Add(from, true);
            recording = true;
            line.enabled = true;
        }

        public void Stop() { recording = false; }

        public void Clear()
        {
            if (line == null) Awake();
            points.Clear();
            line.positionCount = 0;
            recording = false;
        }

        public void SetVisible(bool on) { if (line == null) Awake(); line.enabled = on; }

        public void Add(Vector3 p, bool force = false)
        {
            p = new Vector3(p.x, height, p.z);
            if (!force && points.Count > 0 && (DDPath.Flat(p - points[points.Count - 1])).magnitude < minSpacing) return;
            points.Add(p);
            line.positionCount = points.Count;
            line.SetPosition(points.Count - 1, p);
        }

        void LateUpdate()
        {
            if (recording && head != null) Add(head.position);
        }
    }
}
