using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// The ten-second rescue panel used for the Level 2 alert (LAUNCH IS FAILING) and for the failure rescue question in Levels 1 and 3.
    /// A very large countdown number, a short question in m/s and three answer buttons.
    /// </summary>
    public sealed class ArRescuePresenter : ArPanelBase
    {
        public TMP_Text title;
        public TMP_Text countdown;
        public TMP_Text countdownCaption;
        public TMP_Text info;
        public TMP_Text question;
        public TMP_Text feedback;
        public ArPushButtonInteractable[] answerButtons = new ArPushButtonInteractable[3];
        public Color calmColor = new Color(1f, 0.79f, 0.16f);
        public Color urgentColor = new Color(1f, 0.29f, 0.23f);

        public event Action<int> AnswerChosen;

        void Awake()
        {
            for (int i = 0; i < answerButtons.Length; i++)
            {
                int idx = i;
                if (answerButtons[i] != null) answerButtons[i].Pressed += b => { if (AnswerChosen != null) AnswerChosen(idx); };
            }
        }

        public void ShowPanel(string heading, string infoText, ArRescueQuestion q, bool alert)
        {
            Show();
            title.text = heading;
            title.color = alert ? urgentColor : calmColor;
            info.text = infoText;
            question.text = q.Prompt;
            feedback.text = string.Empty;
            for (int i = 0; i < answerButtons.Length; i++)
            {
                if (answerButtons[i] == null) continue;
                answerButtons[i].gameObject.SetActive(true);
                answerButtons[i].SetInteractable(true);
                answerButtons[i].SetLabel((i + 1) + ")  " + q.Options[i]);
                answerButtons[i].SetSelected(false);
            }
        }

        /// <summary>Updates the big number. Under four seconds it turns red.</summary>
        public void SetCountdown(ArRescueTimer timer)
        {
            int s = timer.DisplaySeconds;
            string text = s.ToString();
            if (countdown.text != text) countdown.text = text;
            countdown.color = s <= 3 ? urgentColor : calmColor;
        }

        public void LockAnswers(int chosen, bool correct, string text)
        {
            for (int i = 0; i < answerButtons.Length; i++)
            {
                if (answerButtons[i] == null) continue;
                answerButtons[i].SetInteractable(false);
                if (i == chosen) answerButtons[i].SetSelected(true);
            }
            feedback.text = text;
            feedback.color = correct ? new Color(0.22f, 0.89f, 0.42f) : urgentColor;
        }
    }
}