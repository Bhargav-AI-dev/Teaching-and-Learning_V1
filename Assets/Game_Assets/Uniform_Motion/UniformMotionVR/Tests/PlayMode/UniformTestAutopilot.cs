using UnityEngine.InputSystem;

namespace TeachingAndLearning.UniformMotionVR.Tests
{
    /// <summary>Chooses the next key a learner would press in the current state. It can deliberately get a
    /// prediction wrong once per level and answer chosen quiz questions wrongly.</summary>
    public sealed class UniformTestAutopilot
    {
        readonly UniformMotionSceneBindings b;
        public readonly bool[] failOnceInLevel = new bool[3];
        readonly bool[] failed = new bool[3];
        public bool[] quizCorrect = { true, true, true };
        public string lastAction = "";

        public UniformTestAutopilot(UniformMotionSceneBindings bindings) { b = bindings; }

        bool WantWrong(UniformMotionLevelId id)
        {
            int i = (int)id;
            return failOnceInLevel[i] && !failed[i];
        }

        public void NotifyFailure(UniformMotionLevelId id) { failed[(int)id] = true; }

        static Key Digit(int n) { return n == 1 ? Key.Digit1 : n == 2 ? Key.Digit2 : n == 3 ? Key.Digit3 : Key.Digit4; }

        public Key Next()
        {
            var flow = b.flow;
            switch (flow.State)
            {
                case UniformMotionGameState.Introduction:
                case UniformMotionGameState.LevelBriefing:
                case UniformMotionGameState.Feedback:
                case UniformMotionGameState.LevelComplete:
                case UniformMotionGameState.QuizResult:
                    lastAction = "enter on " + flow.State;
                    return Key.Enter;
                case UniformMotionGameState.Prediction:
                    if (flow.Level is UniformMotionLevel01Controller l1)
                    {
                        int want = l1.CorrectDisplayIndex;
                        if (WantWrong(l1.Id)) want = (want + 1) % 4;
                        if (l1.SelectedDisplay != want) { lastAction = "choose option " + (want + 1); return Digit(want + 1); }
                        lastAction = "confirm time";
                        return Key.Enter;
                    }
                    if (flow.Level is UniformRailLevelControllerBase rl)
                    {
                        float target = rl.CorrectX + (WantWrong(rl.Id) ? (rl.CorrectX < 6f ? 1.5f : -1.5f) : 0f);
                        if (!rl.HasMarker) { lastAction = "place marker"; return Key.RightArrow; }
                        if (rl.PredictedX < target - 0.01f) { lastAction = "marker right " + rl.PredictedX; return Key.RightArrow; }
                        if (rl.PredictedX > target + 0.01f) { lastAction = "marker left " + rl.PredictedX; return Key.LeftArrow; }
                        lastAction = "confirm marker " + rl.PredictedX;
                        return Key.Enter;
                    }
                    return Key.None;
                case UniformMotionGameState.ReadyToLaunch:
                    if (b.ballHandler.IsSocketed) { lastAction = "launch"; return Key.Enter; }
                    lastAction = b.ballHandler.IsHeld ? "socket ball" : "pick up ball";
                    return Key.E;
                case UniformMotionGameState.FinalQuiz:
                    if (b.quiz.AllAnswered) { lastAction = "submit quiz"; return Key.Enter; }
                    var view = b.quiz.View(b.quiz.Focus);
                    if (view.Answered) { lastAction = "move focus"; return Key.RightArrow; }
                    int correct = view.DisplayIndexOf(view.Question.correctIndex);
                    int pick = quizCorrect[b.quiz.Focus] ? correct : (correct + 1) % 3;
                    lastAction = "answer q" + (b.quiz.Focus + 1) + " with " + (pick + 1);
                    return Digit(pick + 1);
                default:
                    return Key.None;
            }
        }
    }
}