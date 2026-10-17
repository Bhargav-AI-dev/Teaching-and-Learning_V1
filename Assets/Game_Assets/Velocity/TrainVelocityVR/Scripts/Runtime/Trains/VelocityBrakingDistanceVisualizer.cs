using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Shows the constant-deceleration stopping distance v^2/(2a) as a strip ahead of the train and, in Level 3,
    /// colours it by the margin to the protected danger zone.
    /// </summary>
    public sealed class VelocityBrakingDistanceVisualizer : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] VelocityTrainController train;
        [SerializeField] VelocityTuningProfile tuning;
        [SerializeField] Transform strip;
        [SerializeField] Renderer stripRenderer;
        [SerializeField] TMP_Text label;
        [SerializeField] Transform labelRoot;
        [SerializeField] Transform viewer;
        [SerializeField] float stripHeight = 0.12f;
        [SerializeField] float labelHeight = 1.2f;

        bool active;
        bool hazardSet;
        float hazardDistance;
        int lastKey = int.MinValue;
        MaterialPropertyBlock block;

        public float BrakingDistanceMetres { get; private set; }
        public float StopPointMetres { get; private set; }
        public float MarginMetres { get; private set; } = float.PositiveInfinity;

        public void Configure(VelocityTrainController owner, VelocityTuningProfile profile, Transform viewerTransform)
        {
            train = owner; tuning = profile; viewer = viewerTransform;
        }

        public void SetActive(bool value)
        {
            active = value;
            if (strip != null) strip.gameObject.SetActive(value);
            if (labelRoot != null) labelRoot.gameObject.SetActive(value);
        }

        /// <summary>Rail distance of the zone edge facing this train.</summary>
        public void SetHazard(float distance) { hazardSet = true; hazardDistance = distance; }
        public void ClearHazard() { hazardSet = false; }

        void LateUpdate()
        {
            if (!active || train == null || train.Rail == null) return;
            float a = tuning == null ? 3f : (train.Motor.EmergencyBraking ? tuning.emergencyBraking : tuning.braking);
            float v = train.CurrentSpeed;
            float d = VelocityKinematics.BrakingDistance(v, a);
            if (float.IsInfinity(d)) d = 0f;
            BrakingDistanceMetres = d;
            int dir = train.DirectionSign;
            float front = train.FrontDistance;
            float stop = front + dir * d;
            StopPointMetres = stop;
            MarginMetres = hazardSet ? (dir > 0 ? hazardDistance - stop : stop - hazardDistance) : float.PositiveInfinity;

            if (strip != null)
            {
                float k = train.Rail.WorldUnitsPerMetre;
                float mid = front + dir * d * 0.5f;
                strip.position = train.Rail.EvaluatePosition(mid) + Vector3.up * stripHeight;
                strip.rotation = train.Rail.EvaluateRotation(dir);
                var s = strip.localScale;
                s.z = Mathf.Max(0.02f, d * k);
                strip.localScale = s;
                if (stripRenderer != null)
                {
                    if (block == null) block = new MaterialPropertyBlock();
                    Color c = MarginMetres > 5f ? new Color(0.25f, 0.9f, 0.35f, 0.75f) : MarginMetres > 0f ? new Color(1f, 0.7f, 0.1f, 0.85f) : new Color(1f, 0.15f, 0.1f, 0.9f);
                    stripRenderer.GetPropertyBlock(block);
                    block.SetColor(BaseColorId, c);
                    stripRenderer.SetPropertyBlock(block);
                }
            }
            if (labelRoot != null)
            {
                labelRoot.position = train.transform.position + Vector3.up * labelHeight;
                if (viewer != null)
                {
                    Vector3 look = labelRoot.position - viewer.position;
                    look.y = 0f;
                    if (look.sqrMagnitude > 1e-4f) labelRoot.rotation = Quaternion.LookRotation(look, Vector3.up);
                }
            }
            int key = Mathf.RoundToInt(d * 10f);
            if (key != lastKey && label != null)
            {
                lastKey = key;
                label.SetText("braking distance {0:1} m", key / 10f);
            }
        }
    }
}