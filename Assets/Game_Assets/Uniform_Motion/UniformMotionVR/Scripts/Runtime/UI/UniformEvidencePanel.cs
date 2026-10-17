using TMPro;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Prediction, actual value, substituted equation and errors - shown only after an attempt resolves -
    /// next to the position-time graph.</summary>
    public sealed class UniformEvidencePanel : MonoBehaviour
    {
        [SerializeField] internal GameObject root;
        [SerializeField] internal TMP_Text titleText;
        [SerializeField] internal TMP_Text bodyText;
        [SerializeField] internal UniformPositionTimeGraph graph;

        public UniformPositionTimeGraph Graph => graph;
        public string Body => bodyText != null ? bodyText.text : "";
        public bool IsVisible => root != null && root.activeSelf;

        public void Show(string title, string body)
        {
            if (titleText != null) titleText.text = title;
            if (bodyText != null) bodyText.text = body;
            if (root != null) root.SetActive(true);
        }

        public void Hide() { if (root != null) root.SetActive(false); }
    }
}