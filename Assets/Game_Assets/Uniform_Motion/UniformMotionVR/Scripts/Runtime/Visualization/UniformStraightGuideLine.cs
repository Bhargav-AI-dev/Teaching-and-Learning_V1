using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Dashed launch guide. The API only accepts two end points, so it can only ever draw a straight line
    /// (never a parabola). Cyan = observed motion, yellow = prediction.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class UniformStraightGuideLine : MonoBehaviour
    {
        [SerializeField] internal LineRenderer line;
        [SerializeField] internal Color observedColor = new Color(0.25f, 0.85f, 0.95f, 0.95f);
        [SerializeField] internal Color predictionColor = new Color(1f, 0.82f, 0.2f, 0.95f);
        [SerializeField] internal Material observedMaterial;
        [SerializeField] internal Material predictionMaterial;
        [SerializeField] internal Transform headMarker;

        public bool Visible => line != null && line.enabled;
        public Vector3 Start { get; private set; }
        public Vector3 End { get; private set; }

        public void Show(Vector3 start, Vector3 end, bool prediction)
        {
            if (line == null) return;
            Start = start;
            End = end;
            line.enabled = true;
            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            Color c = prediction ? predictionColor : observedColor;
            line.startColor = c;
            line.endColor = c;
            float length = Vector3.Distance(start, end);
            var mat = prediction ? predictionMaterial : observedMaterial;
            if (mat != null && line.sharedMaterial != mat) line.sharedMaterial = mat;
            if (headMarker != null)
            {
                headMarker.gameObject.SetActive(length > 0.2f);
                headMarker.position = end;
                if (length > 0.01f) headMarker.rotation = Quaternion.LookRotation(end - start, Vector3.up);
            }
        }

        public void Hide()
        {
            if (line != null) line.enabled = false;
            if (headMarker != null) headMarker.gameObject.SetActive(false);
        }
    }
}