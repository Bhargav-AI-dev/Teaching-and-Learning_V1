using TMPro;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>A horizontal bar with a label at a mission height beside the launch rocket (the target height, or the hover height in Level 2).</summary>
    public sealed class ArTargetMarker : MonoBehaviour
    {
        public TMP_Text label;
        public string prefix = "TARGET";

        public bool IsShown { get { return gameObject.activeSelf; } }
        public float DisplayHeight { get; private set; }

        /// <summary>Shows the marker at the given height (metres) above the pad contact point using the mission display scale.</summary>
        public void Place(Vector3 padOrigin, ArRocketMissionVariant v, double heightMetres)
        {
            DisplayHeight = (float)(heightMetres * v.metresToWorldUnits);
            var p = transform.position;
            transform.position = new Vector3(p.x, padOrigin.y + DisplayHeight, p.z);
            if (label != null) label.text = prefix + "  " + ArFailureFeedbackFormatter.Num(heightMetres, "0") + " m";
            gameObject.SetActive(true);
        }

        public void Hide() { gameObject.SetActive(false); }
    }
}