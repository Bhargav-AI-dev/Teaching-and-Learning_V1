using System;
using System.Text;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// The final three-question check: one question at a time with Back/Next, Submit enabled only when all three are
    /// answered, no correctness shown before submission; then the score, each question's result and the route.
    /// </summary>
    public sealed class SkyBridgeQuizView : SkyBridgePanel
    {
        public TMP_Text title;
        public TMP_Text progress;
        public TMP_Text prompt;
        public SkyBridgeButtonLabel[] options = new SkyBridgeButtonLabel[3];
        public SkyBridgeButtonLabel back;
        public SkyBridgeButtonLabel next;
        public SkyBridgeButtonLabel submit;
        public TMP_Text result;
        public SkyBridgeButtonLabel continueButton;

        SkyBridgeFinalQuizController quiz;
        int index;

        public int Index => index;
        public event Action<int, int> OptionPicked;      // question, display option
        public event Action<int> QuestionShown;
        public event Action SubmitPressed, ContinuePressed;

        void Awake()
        {
            for (int i = 0; i < options.Length; i++)
            {
                int k = i;
                options[i].button.onClick.AddListener(() => OptionPicked?.Invoke(index, k));
            }
            back.button.onClick.AddListener(() => Go(index - 1));
            next.button.onClick.AddListener(() => Go(index + 1));
            submit.button.onClick.AddListener(() => SubmitPressed?.Invoke());
            continueButton.button.onClick.AddListener(() => ContinuePressed?.Invoke());
        }

        public void Show(SkyBridgeFinalQuizController controller)
        {
            quiz = controller;
            Set(title, "FINAL CHECK – NON-UNIFORM MOTION");
            Set(result, "");
            continueButton.SetVisible(false);
            Open();
            Go(0);
        }

        public void Go(int question)
        {
            if (quiz == null || quiz.Submitted) return;
            index = Mathf.Clamp(question, 0, SkyBridgeFinalQuizController.QuestionCount - 1);
            Refresh();
            QuestionShown?.Invoke(index);
        }

        public void Refresh()
        {
            if (quiz == null) return;
            var q = quiz[index];
            Set(progress, "Question " + (index + 1) + " of 3     Answered: " + Answered() + "/3");
            Set(prompt, (index + 1) + ". " + q.question.prompt);
            for (int i = 0; i < options.Length; i++)
            {
                bool used = i < q.options.Length;
                options[i].SetVisible(used);
                if (!used) continue;
                options[i].SetText(q.options[i]);
                options[i].SetInteractable(!quiz.Submitted);
                options[i].SetColor(quiz.Answer(index) == i ? SkyBridgeTheme.ButtonSelected : SkyBridgeTheme.Button);
            }
            back.SetVisible(!quiz.Submitted);
            next.SetVisible(!quiz.Submitted);
            back.SetInteractable(index > 0);
            next.SetInteractable(index < SkyBridgeFinalQuizController.QuestionCount - 1);
            submit.SetVisible(!quiz.Submitted);
            submit.SetInteractable(quiz.AllAnswered);
            submit.SetText(quiz.AllAnswered ? "Submit answers" : "Answer all 3 to submit");
        }

        int Answered()
        {
            int n = 0;
            for (int i = 0; i < SkyBridgeFinalQuizController.QuestionCount; i++) if (quiz.Answer(i) >= 0) n++;
            return n;
        }

        public void ShowResult(int score, string routeText)
        {
            var sb = new StringBuilder();
            sb.Append("<b>Score: ").Append(score).Append("/3</b>\n");
            for (int i = 0; i < SkyBridgeFinalQuizController.QuestionCount; i++)
            {
                bool ok = quiz.IsCorrect(i);
                sb.Append(ok ? "<color=#5CE680>Correct</color>  " : "<color=#FF5C52>Incorrect</color>  ");
                sb.Append("Q").Append(i + 1).Append(": ").Append(quiz[i].question.feedback).Append('\n');
            }
            sb.Append('\n').Append(routeText);
            foreach (var o in options) o.SetVisible(false);
            back.SetVisible(false);
            next.SetVisible(false);
            submit.SetVisible(false);
            Set(prompt, "");
            Set(progress, "");
            Set(result, sb.ToString());
            continueButton.SetVisible(true);
            continueButton.SetText("Continue");
        }
    }
}
