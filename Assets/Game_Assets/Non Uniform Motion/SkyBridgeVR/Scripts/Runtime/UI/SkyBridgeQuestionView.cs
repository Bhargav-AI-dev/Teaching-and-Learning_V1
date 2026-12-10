using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>A recovery concept question at the life checkpoint: three neutral options (none pre-selected),
    /// Submit, then the result and one-sentence feedback, then Continue. No timer.</summary>
    public sealed class SkyBridgeQuestionView : SkyBridgePanel
    {
        public TMP_Text title;
        public TMP_Text prompt;
        public SkyBridgeButtonLabel[] options = new SkyBridgeButtonLabel[3];
        public SkyBridgeButtonLabel submit;
        public TMP_Text feedback;
        public SkyBridgeButtonLabel continueButton;

        int selected = -1;
        bool answered;

        public int Selected => selected;
        public event Action<int> SubmitPressed;
        public event Action ContinuePressed;

        void Awake()
        {
            for (int i = 0; i < options.Length; i++)
            {
                int k = i;
                options[i].button.onClick.AddListener(() => Select(k));
            }
            submit.button.onClick.AddListener(() => { if (selected >= 0 && !answered) SubmitPressed?.Invoke(selected); });
            continueButton.button.onClick.AddListener(() => ContinuePressed?.Invoke());
        }

        public void Show(SkyBridgeShuffledQuestion q, int slot)
        {
            selected = -1;
            answered = false;
            Set(title, "LIFE CHECKPOINT – HEART " + (slot + 1));
            Set(prompt, q.question.prompt);
            for (int i = 0; i < options.Length; i++)
            {
                bool used = i < q.options.Length;
                options[i].SetVisible(used);
                if (!used) continue;
                options[i].SetText(q.options[i]);
                options[i].SetInteractable(true);
                options[i].SetColor(SkyBridgeTheme.Button);
            }
            submit.SetVisible(true);
            submit.SetInteractable(false);
            Set(feedback, "");
            continueButton.SetVisible(false);
            Open();
        }

        public void Select(int index)
        {
            if (answered) return;
            selected = index;
            for (int i = 0; i < options.Length; i++) options[i].SetColor(i == index ? SkyBridgeTheme.ButtonSelected : SkyBridgeTheme.Button);
            submit.SetInteractable(true);
        }

        /// <summary>Moves the highlight one visible option down (+1) or up (-1), wrapping.</summary>
        public void Step(int dir)
        {
            if (answered) return;
            int n = 0;
            while (n < options.Length && options[n] != null && options[n].gameObject.activeSelf) n++;
            if (n == 0) return;
            Select(selected < 0 ? (dir > 0 ? 0 : n - 1) : ((selected + dir) % n + n) % n);
        }

        public void ShowResult(bool correct, int correctIndex, string explanation)
        {
            answered = true;
            for (int i = 0; i < options.Length; i++)
            {
                options[i].SetInteractable(false);
                if (i == correctIndex) options[i].SetColor(SkyBridgeTheme.Good);
                else if (i == selected) options[i].SetColor(SkyBridgeTheme.Bad);
            }
            submit.SetVisible(false);
            Set(feedback, (correct ? "<color=#5CE680><b>Correct – Life secured.</b></color> " : "<color=#FF5C52><b>Not quite – this heart is now unavailable.</b></color> ") + explanation);
            continueButton.SetVisible(true);
            continueButton.SetText("Continue");
        }
    }
}
