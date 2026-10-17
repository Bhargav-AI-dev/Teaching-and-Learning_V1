using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Short toast line in the cockpit (tags, comfort changes, hints). Colour is always paired with words.</summary>
    public sealed class NumFeedbackPresenter : MonoBehaviour
    {
        public GameObject root;
        public TMP_Text text;
        float hideAt;

        public string Current => text != null ? text.text : "";

        public void Show(string message, float seconds = 3f)
        {
            if (text != null) text.text = message;
            if (root != null) root.SetActive(true);
            hideAt = Time.time + seconds;
        }

        public void Hide() { if (root != null) root.SetActive(false); }

        void Update() { if (root != null && root.activeSelf && Time.time > hideAt) root.SetActive(false); }
    }
}