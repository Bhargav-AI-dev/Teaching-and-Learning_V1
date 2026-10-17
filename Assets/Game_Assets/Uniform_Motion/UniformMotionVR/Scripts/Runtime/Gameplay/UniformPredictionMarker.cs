using TMPro;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Translucent learner marker (or the differently styled correct-position reveal) on the ruler.</summary>
    public sealed class UniformPredictionMarker : MonoBehaviour
    {
        [SerializeField] internal UniformTargetView view;
        [SerializeField] internal TextMeshPro label;
        [SerializeField] internal UniformTargetVisualState style = UniformTargetVisualState.Prediction;
        [SerializeField] internal string caption = "YOUR MARKER";

        public bool HasValue { get; private set; }
        public float Coordinate { get; private set; }

        public void Place(UniformLaneRail rail, float coordinate)
        {
            Coordinate = coordinate;
            HasValue = true;
            transform.position = rail.WorldPoint(coordinate);
            gameObject.SetActive(true);
            if (view != null) view.SetState(style);
            if (label != null) label.text = caption + "\n<b>" + UniformMotionMath.Format(coordinate) + " m</b>";
        }

        public void Clear()
        {
            HasValue = false;
            if (view != null) view.SetState(UniformTargetVisualState.Hidden);
            gameObject.SetActive(false);
        }
    }
}