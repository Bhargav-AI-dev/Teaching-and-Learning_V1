using TMPro;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>Short mission banner with the target checklist and a timed hint/evidence line. Non-modal.</summary>
    public sealed class NSMissionPanel : MonoBehaviour
    {
        public GameObject root;
        public TMP_Text titleText;
        public TMP_Text missionText;
        public TMP_Text checklistText;
        public TMP_Text hintText;
        [Tooltip("Optional permanent board that mirrors the current task (set at runtime by NSGameManager).")]
        public NSInfoBoard board;

        float hintUntil;
        string lastHint;

        public void SetVisible(bool visible) { if (root != null) root.SetActive(visible); }

        public void SetMission(string title, string mission)
        {
            if (titleText != null) titleText.text = title;
            if (missionText != null) missionText.text = mission;
            if (board != null) board.SetTask(title, mission);
        }

        public void SetChecklist(string text)
        {
            if (checklistText != null) checklistText.text = text;
            if (board != null) board.SetChecklist(text);
        }

        /// <summary>Shows a short hint for a few seconds. Repeating the same hint only extends it.</summary>
        public void Hint(string text, float seconds, Color color)
        {
            if (hintText == null) return;
            hintUntil = Time.time + seconds;
            if (text == lastHint && hintText.gameObject.activeSelf) return;
            lastHint = text;
            hintText.text = text;
            hintText.color = color;
            hintText.gameObject.SetActive(true);
        }

        public void ClearHint()
        {
            hintUntil = 0f;
            lastHint = null;
            if (hintText != null) hintText.gameObject.SetActive(false);
        }

        void Update()
        {
            if (hintText != null && hintText.gameObject.activeSelf && Time.time > hintUntil)
            {
                hintText.gameObject.SetActive(false);
                lastHint = null;
            }
        }
    }
}
