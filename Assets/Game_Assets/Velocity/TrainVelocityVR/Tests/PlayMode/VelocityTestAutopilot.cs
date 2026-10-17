using UnityEngine;

namespace TeachingAndLearning.VelocityVR.Tests
{
    /// <summary>
    /// Plays the activity using only learner controls (select, throttle, levers via keys, confirm). It reads the
    /// scene only to decide what a careful player would do next; it never sets game state directly.
    /// </summary>
    public sealed class VelocityTestAutopilot
    {
        readonly VelocitySceneBindings b;
        int cooldown;
        public int[] quizAnswers = { 1, 1, 2 };
        public bool confirmFailures = true;
        public bool confirmCompletions = true;
        public bool wrongLevelAnswer;
        public string lastAction = "";
        bool brakeRequested;
        const float SpeedTolerance = 0.08f;
        const int CooldownFrames = 3;

        public VelocityTestAutopilot(VelocitySceneBindings bindings) { b = bindings; }

        public void ResetLevelMemory() { brakeRequested = false; }

        VelocityCommand Discrete(VelocityCommand c, string what)
        {
            cooldown = CooldownFrames;
            lastAction = what;
            return c;
        }

        public VelocityCommand Next()
        {
            var cmd = new VelocityCommand();
            var flow = b.flow;
            var state = flow.State;
            bool canAct = cooldown <= 0;
            if (cooldown > 0) cooldown--;

            switch (state)
            {
                case VelocityGameState.Introduction:
                case VelocityGameState.LevelBriefing:
                    brakeRequested = false;
                    if (canAct) { cmd.confirm = true; return Discrete(cmd, "confirm briefing"); }
                    return cmd;
                case VelocityGameState.LevelComplete:
                    if (canAct && confirmCompletions) { cmd.confirm = true; return Discrete(cmd, "next level"); }
                    return cmd;
                case VelocityGameState.LevelFailed:
                    if (canAct && confirmFailures) { cmd.confirm = true; return Discrete(cmd, "new challenge"); }
                    return cmd;
                case VelocityGameState.FinalQuiz:
                    if (!canAct) return cmd;
                    {
                        // One question popup at a time; the next appears by itself after the answer is revealed.
                        int q = b.quiz.CurrentIndex;
                        if (q < 3 && !b.quiz.WaitingForNext && b.quiz.View(q).Selected < 0)
                        {
                            b.quiz.View(q).Choice(quizAnswers[q]).Press();
                            cooldown = CooldownFrames;
                            lastAction = "answer " + q;
                        }
                    }
                    return cmd;
                case VelocityGameState.LevelQuestion:
                    if (canAct)
                    {
                        int answer = b.levelManager.ActiveObjective.CorrectAnswer;
                        if (wrongLevelAnswer) answer = 1 - answer;
                        (answer == 0 ? b.levelQuestion.AnswerA : b.levelQuestion.AnswerB).Press();
                        cooldown = CooldownFrames;
                        lastAction = "answer level question";
                    }
                    return cmd;
                case VelocityGameState.QuizResult:
                    if (canAct) { cmd.confirm = true; return Discrete(cmd, "route"); }
                    return cmd;
                case VelocityGameState.LevelReady:
                case VelocityGameState.LevelRunning:
                    return Drive(cmd, canAct, state == VelocityGameState.LevelRunning);
            }
            return cmd;
        }

        VelocityCommand Drive(VelocityCommand cmd, bool canAct, bool running)
        {
            var lm = b.levelManager;
            var v = lm.ActiveVariant;
            var a = b.trainA;
            var t = b.trainB;
            int level = lm.ActiveLevelIndex;

            if (level == 0)
            {
                // Race: set A to 20 m/s and B to 40 m/s with the table buttons, then press START.
                if (!running) return SetThenStart(cmd, canAct, 20f, 40f);
                return cmd;
            }
            if (level == 1)
            {
                // Crossing: the train closer to the crossing gets the higher speed, so it clears it first.
                if (!running)
                {
                    float gapA = (v.crossingDistanceA - v.crossingHalfWidth) - (a.RailDistance + a.LengthMetres * 0.5f);
                    float gapB = (v.crossingDistanceB - v.crossingHalfWidth) - (t.RailDistance + t.LengthMetres * 0.5f);
                    bool aFirst = gapA < gapB;
                    return SetThenStart(cmd, canAct, aFirst ? 16f : 6f, aFirst ? 6f : 16f);
                }
                return cmd;
            }
            // Head-on: 10 m/s each, then BRAKE about 20 m before the red zone.
            if (!running) { brakeRequested = false; return SetThenStart(cmd, canAct, 10f, 10f); }
            var obj = (VelocityLevel3HeadOnRescueObjective)lm.ActiveObjective;
            if (!brakeRequested && canAct)
            {
                float aEast = a.RailDistance + a.LengthMetres * 0.5f;
                float bWest = t.RailDistance - t.LengthMetres * 0.5f;
                if (aEast >= obj.ZoneStart - 20f || bWest <= obj.ZoneEnd + 20f)
                {
                    brakeRequested = true;
                    cmd.emergencyBrake = true;
                    return Discrete(cmd, "emergency brake");
                }
            }
            return cmd;
        }

        VelocityCommand SetThenStart(VelocityCommand cmd, bool canAct, float wantA, float wantB)
        {
            if (!canAct) return cmd;
            var deck = Object.FindFirstObjectByType<VelocityControlDeck>();
            if (b.trainA.TargetSpeed < wantA - 0.1f) { deck.PlusA.Press(); return Discrete(cmd, "plus A"); }
            if (b.trainA.TargetSpeed > wantA + 0.1f) { deck.MinusA.Press(); return Discrete(cmd, "minus A"); }
            if (b.trainB.TargetSpeed < wantB - 0.1f) { deck.PlusB.Press(); return Discrete(cmd, "plus B"); }
            if (b.trainB.TargetSpeed > wantB + 0.1f) { deck.MinusB.Press(); return Discrete(cmd, "minus B"); }
            cmd.confirm = true;
            return Discrete(cmd, "start");
        }
        static bool Near(float x, float target) { return float.IsNaN(target) || Mathf.Abs(x - target) <= SpeedTolerance; }

        /// <summary>Order speed while far away, then a gentle profile that creeps onto the mark.</summary>
        static float StationProfile(VelocityTrainController train, VelocityStationGoal goal, float cruise)
        {
            if (goal.GateOpened) return 0f;
            float remaining = goal.DistanceToMark(train);
            if (remaining <= 0.08f) return 0f;
            if (remaining <= 1.2f) return 0.3f;
            return Mathf.Clamp(Mathf.Sqrt(2f * 0.8f * (remaining - 1.0f)), 0.3f, cruise);
        }

        VelocityCommand Fix(VelocityCommand cmd, VelocityTrainId id)
        {
            if (b.registry.SelectedId != id) { if (id == VelocityTrainId.A) cmd.selectA = true; else cmd.selectB = true; return Discrete(cmd, "select " + id); }
            var train = b.registry.Get(id);
            if (!train.Motor.CanReverse) { cmd.throttle = -1f; return cmd; }
            cmd.reverse = true;
            return Discrete(cmd, "reverse " + id);
        }

        VelocityCommand Steer(VelocityCommand cmd, bool canAct, float desiredA, float desiredB)
        {
            float errA = float.IsNaN(desiredA) ? 0f : desiredA - b.trainA.TargetSpeed;
            float errB = float.IsNaN(desiredB) ? 0f : desiredB - b.trainB.TargetSpeed;
            var sel = b.registry.SelectedId;
            float errSel = sel == VelocityTrainId.A ? errA : errB;
            float errOther = sel == VelocityTrainId.A ? errB : errA;
            float desiredOther = sel == VelocityTrainId.A ? desiredB : desiredA;
            float targetOther = sel == VelocityTrainId.A ? b.trainB.TargetSpeed : b.trainA.TargetSpeed;
            bool otherNeedsStop = !float.IsNaN(desiredOther) && desiredOther <= 0f && targetOther > 0.001f;
            bool selDone = Mathf.Abs(errSel) <= SpeedTolerance && !(!float.IsNaN(sel == VelocityTrainId.A ? desiredA : desiredB) && (sel == VelocityTrainId.A ? desiredA : desiredB) <= 0f && (sel == VelocityTrainId.A ? b.trainA.TargetSpeed : b.trainB.TargetSpeed) > 0.001f);
            bool urgentOther = (Mathf.Abs(errOther) > SpeedTolerance || otherNeedsStop) && (selDone || Mathf.Abs(errOther) > Mathf.Abs(errSel) + 1.5f);
            if (urgentOther && canAct)
            {
                if (sel == VelocityTrainId.A) cmd.selectB = true; else cmd.selectA = true;
                return Discrete(cmd, "select other");
            }
            float desiredSel = sel == VelocityTrainId.A ? desiredA : desiredB;
            float targetSel = sel == VelocityTrainId.A ? b.trainA.TargetSpeed : b.trainB.TargetSpeed;
            if (!float.IsNaN(desiredSel) && desiredSel <= 0f) { if (targetSel > 0.001f) cmd.throttle = -1f; return cmd; }
            if (Mathf.Abs(errSel) > SpeedTolerance) cmd.throttle = Mathf.Sign(errSel);
            return cmd;
        }
    }
}