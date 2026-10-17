using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Straight measured rail. Maps scalar metres to world position/orientation. The positive direction is the
    /// origin's forward axis; <see cref="worldUnitsPerMetre"/> compresses the presentation only.
    /// </summary>
    public sealed class VelocityRailPath : MonoBehaviour
    {
        [SerializeField] string railId = "Rail";
        [SerializeField] Transform origin;
        [SerializeField] float minimumDistance = -50f;
        [SerializeField] float maximumDistance = 150f;
        [SerializeField, Min(0.01f)] float worldUnitsPerMetre = 0.25f;
        [SerializeField] float heightOffset;
        [SerializeField] List<VelocityRailAnchor> anchors = new List<VelocityRailAnchor>();

        public string RailId => railId;
        public float MinimumDistance => minimumDistance;
        public float MaximumDistance => maximumDistance;
        public float WorldUnitsPerMetre => worldUnitsPerMetre;
        public IReadOnlyList<VelocityRailAnchor> Anchors => anchors;
        Transform Origin => origin != null ? origin : transform;

        public Vector3 PositiveDirection
        {
            get { var f = Origin.forward; return f.sqrMagnitude < 1e-6f ? Vector3.forward : f.normalized; }
        }

        public Vector3 EvaluatePosition(float distanceMetres)
        {
            return Origin.position + PositiveDirection * (distanceMetres * worldUnitsPerMetre) + Vector3.up * heightOffset;
        }

        public Quaternion EvaluateRotation(int directionSign)
        {
            return Quaternion.LookRotation(PositiveDirection * VelocityKinematics.NormalizeSign(directionSign), Vector3.up);
        }

        /// <summary>Rail metres of a world point projected on the rail axis.</summary>
        public float DistanceOf(Vector3 worldPoint)
        {
            return Vector3.Dot(worldPoint - Origin.position, PositiveDirection) / worldUnitsPerMetre;
        }

        public bool Contains(float distanceMetres) { return distanceMetres >= minimumDistance && distanceMetres <= maximumDistance; }
        public float ClampDistance(float distanceMetres) { return Mathf.Clamp(distanceMetres, minimumDistance, maximumDistance); }

        public bool TryGetAnchor(VelocityRailAnchorKind kind, out VelocityRailAnchor anchor)
        {
            for (int i = 0; i < anchors.Count; i++)
                if (anchors[i].kind == kind) { anchor = anchors[i]; return true; }
            anchor = default;
            return false;
        }

        /// <summary>Configuration entry point for the scene assembler and tests.</summary>
        public void Configure(string id, float minimum, float maximum, float unitsPerMetre, Transform originTransform = null)
        {
            railId = id;
            minimumDistance = Mathf.Min(minimum, maximum);
            maximumDistance = Mathf.Max(minimum, maximum);
            worldUnitsPerMetre = Mathf.Max(0.01f, unitsPerMetre);
            origin = originTransform;
        }

        public void SetAnchors(IEnumerable<VelocityRailAnchor> newAnchors)
        {
            anchors.Clear();
            if (newAnchors != null) anchors.AddRange(newAnchors);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(EvaluatePosition(minimumDistance), EvaluatePosition(maximumDistance));
        }
    }
}