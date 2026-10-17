using TMPro;
using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>Small lower-left read-out: orange DISTANCE and blue DISPLACEMENT, rounded to 0.1 m.</summary>
    public sealed class DistanceHUD : MonoBehaviour
    {
        public TMP_Text distance;
        public TMP_Text displacement;
        public TMP_Text hint;
        public TMP_Text scoreText;
        public float ShownDistance { get; private set; }
        public float ShownDisplacement { get; private set; }

        public void Set(float d, float s)
        {
            ShownDistance = Mathf.Round(d * 10f) / 10f;
            ShownDisplacement = Mathf.Round(s * 10f) / 10f;
            if (distance != null) distance.text = "DISTANCE  <b>" + ShownDistance.ToString("0.0") + " m</b>";
            if (displacement != null) displacement.text = "DISPLACEMENT  <b>" + ShownDisplacement.ToString("0.0") + " m</b>";
        }

        public void SetHint(string text) { if (hint != null) hint.text = text; }
        public void SetScore(int score) { if (scoreText != null) scoreText.text = "Score " + score; }
    }
}
