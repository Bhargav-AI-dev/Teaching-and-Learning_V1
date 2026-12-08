using System.Collections.Generic;
using TeachingAndLearning.StudentData;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Final assessment shown as one popup per level: each question pops up on its own, the answer is revealed
    /// briefly (correct / incorrect with a short explanation) and the next question follows. After the last one the
    /// score is sent to the flow, which routes the learner.
    /// </summary>
    public sealed class VelocityQuizController : MonoBehaviour
    {
        static readonly string[] LevelNames = { "LEVEL 1  -  SAME DIRECTION", "LEVEL 2  -  DIFFERENT DIRECTIONS", "LEVEL 3  -  OPPOSITE DIRECTIONS" };

        [SerializeField] GameObject panelRoot;
        [SerializeField] TMP_Text headerText;
        [SerializeField] VelocityQuizQuestion[] questions = new VelocityQuizQuestion[3];
        [SerializeField] VelocityQuizQuestionView[] views = new VelocityQuizQuestionView[3];
        [SerializeField] VelocityUIButton submitButton;
        [SerializeField] TMP_Text resultText;
        [SerializeField] VelocityUIButton continueButton;
        [SerializeField] VelocityGameFlowController flow;
        [SerializeField, Min(0.2f)] float revealSeconds = 2.4f;

        VelocityQuizQuestion[] standard;   // the scene's questions, kept while a check shows others
        VelocitySessionProgress progress;
        bool submitted;
        bool askSure;               // study.json askConfidence: "how sure are you?" before each answer is revealed
        int current;
        float advanceTimer = -1f;
        readonly List<int> answers = new List<int>(3);
        readonly List<int> correct = new List<int>(3);

        public bool Visible => panelRoot != null && panelRoot.activeSelf;
        public bool SubmitEnabled => submitButton != null && submitButton.gameObject.activeInHierarchy && submitButton.Interactable;
        public int QuestionCount => questions.Length;
        public int CurrentIndex => current;
        public bool WaitingForNext => advanceTimer > 0f;
        public VelocityQuizQuestion Question(int i) { return questions[i]; }
        /// <summary>The scene's standard question of each slot.</summary>
        public VelocityQuizQuestion[] Standard => standard ?? questions;

        /// <summary>The questions the next <see cref="Begin"/> shows, one per slot (a null slot keeps its standard one).</summary>
        public void Use(VelocityQuizQuestion[] picked)
        {
            if (standard == null) standard = (VelocityQuizQuestion[])questions.Clone();
            for (int i = 0; i < questions.Length; i++) questions[i] = picked != null && i < picked.Length && picked[i] != null ? picked[i] : standard[i];
        }
        /// <summary>Question i's id in the session log.</summary>
        public string QuestionId(int i) { return i < questions.Length && questions[i] != null ? questions[i].name : "Q" + (i + 1); }
        public VelocityQuizQuestionView View(int i) { return views[i]; }
        public string ResultText => resultText != null ? resultText.text : string.Empty;
        public string Header => headerText != null ? headerText.text : string.Empty;

        public void Initialize(VelocityGameFlowController controller) { flow = controller; }

        void OnEnable()
        {
            for (int i = 0; i < views.Length; i++) if (views[i] != null) { views[i].AnswerChosen += OnAnswer; views[i].ConfidenceChosen += OnConfidence; }
            if (continueButton != null) continueButton.Pressed += OnContinue;
        }

        void OnDisable()
        {
            for (int i = 0; i < views.Length; i++) if (views[i] != null) { views[i].AnswerChosen -= OnAnswer; views[i].ConfidenceChosen -= OnConfidence; }
            if (continueButton != null) continueButton.Pressed -= OnContinue;
        }

        public void Begin(VelocitySessionProgress session)
        {
            progress = session;
            submitted = false;
            current = 0;
            advanceTimer = -1f;
            askSure = ConfidenceAsk.Enabled(flow != null ? flow.Logger : null);
            if (panelRoot != null) panelRoot.SetActive(true);
            for (int i = 0; i < views.Length && i < questions.Length; i++) if (views[i] != null && questions[i] != null) views[i].Bind(i, questions[i]);
            if (submitButton != null) submitButton.gameObject.SetActive(false);
            if (resultText != null) resultText.text = string.Empty;
            if (continueButton != null) continueButton.gameObject.SetActive(false);
            ShowQuestion(0);
        }

        void ShowQuestion(int index)
        {
            for (int i = 0; i < views.Length; i++) if (views[i] != null) views[i].gameObject.SetActive(i == index);
            if (headerText != null)
                headerText.text = index < views.Length
                    ? "QUESTION " + (index + 1) + " OF " + views.Length + "     <color=#9AA3AF>" + (index < LevelNames.Length ? LevelNames[index] : string.Empty) + "</color>"
                    : "FINAL ASSESSMENT";
            if (index < views.Length && flow != null && flow.Logger != null) flow.Logger.QuestionShown(QuestionId(index));
        }

        void OnAnswer(int question, int choice)
        {
            if (submitted || progress == null || question != current || advanceTimer > 0f) return;
            progress.SetAnswer(question, choice);
            if (flow != null && flow.Logger != null) { flow.Logger.AnswerPicked(QuestionId(question), choice); flow.Logger.QuestionHidden(); }
            if (askSure && views[question] != null) { views[question].AskConfidence(); return; }
            RevealCurrent();
        }

        void OnConfidence(int question, int level)
        {
            if (submitted || question != current || advanceTimer > 0f) return;
            if (flow != null && flow.Logger != null) flow.Logger.Confidence(QuestionId(question), level);
            RevealCurrent();
        }

        void RevealCurrent()
        {
            if (views[current] != null && questions[current] != null) views[current].Reveal(questions[current]);
            advanceTimer = revealSeconds;
        }

        bool AskingConfidence => current < views.Length && views[current] != null && views[current].AskingConfidence;

        void Update()
        {
            if (advanceTimer <= 0f) return;
            advanceTimer -= Time.unscaledDeltaTime;
            if (advanceTimer <= 0f) Advance();
        }

        void Advance()
        {
            advanceTimer = -1f;
            current++;
            if (current < views.Length) { ShowQuestion(current); return; }
            Submit();
        }

        /// <summary>Confirm (A / Enter): skips the short answer reveal; after the last question it submits.</summary>
        public bool TrySubmit()
        {
            if (submitted || progress == null) return false;
            if (advanceTimer > 0f) { Advance(); return true; }
            if (AskingConfidence || !progress.AllAnswered()) return false;
            Submit();
            return true;
        }

        void Submit()
        {
            if (submitted) return;
            submitted = true;
            answers.Clear();
            correct.Clear();
            for (int i = 0; i < questions.Length; i++)
            {
                answers.Add(progress.GetAnswer(i));
                correct.Add(questions[i] != null ? questions[i].correctIndex : -1);
            }
            int score = VelocityAssessmentRouter.Score(answers, correct);
            for (int i = 0; i < views.Length; i++) if (views[i] != null) views[i].gameObject.SetActive(false);
            if (headerText != null) headerText.text = "FINAL ASSESSMENT";
            if (flow != null) flow.RequestQuizSubmit(score);
        }

        public void ShowResult(int score, VelocityAssessmentRoute route)
        {
            if (resultText != null)
            {
                string next = route == VelocityAssessmentRoute.TopicComplete ? "All answers are correct."
                    : route == VelocityAssessmentRoute.ReviewFromLevel2 ? "Level 1 remains complete. Levels 2 and 3 will be repeated with a new configuration."
                    : "The topic will be repeated from Level 1 with a new configuration.";
                resultText.text = "You answered <color=#FFD54A>" + score + " of 3</color> correctly.\n" + next;
            }
            if (continueButton != null)
            {
                continueButton.gameObject.SetActive(true);
                continueButton.SetLabel(route == VelocityAssessmentRoute.TopicComplete ? "CONTINUE" : "BEGIN REVIEW");
            }
        }

        public void ShowTopicComplete()
        {
            if (headerText != null) headerText.text = "TOPIC COMPLETE";
            if (resultText != null) resultText.text = "<color=#5CFF7A>TOPIC COMPLETE</color>\nVelocity is speed in a stated direction. Same speed with a different direction is a different velocity.";
            if (continueButton != null) { continueButton.gameObject.SetActive(true); continueButton.SetLabel("NEXT TOPIC"); }
        }

        void OnContinue() { if (flow != null) flow.RequestConfirm(); }

        public void Hide() { advanceTimer = -1f; if (panelRoot != null) panelRoot.SetActive(false); }
    }
}