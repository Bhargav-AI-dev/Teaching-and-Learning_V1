using TeachingAndLearning.StudentData;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>
    /// The only authority for state changes and progression: Introduction -> Level briefings -> (Demonstration) ->
    /// Prediction -> ReadyToLaunch -> AttemptRunning -> AttemptEvaluating -> next trial / Feedback -> new variant /
    /// LevelComplete -> ... -> FinalQuiz -> QuizResult -> TopicComplete or remediation. Views only send requests.
    /// </summary>
    public sealed class UniformMotionGameFlowController : MonoBehaviour
    {
        [SerializeField] internal UniformMotionSceneBindings bindings;

        UniformMotionGameState state = UniformMotionGameState.Boot;
        UniformMotionGameState pausedFrom;
        UniformMotionSessionProgress progress;
        readonly UniformMotionGameEvents events = new UniformMotionGameEvents();
        UniformMotionLevelControllerBase level;
        UniformMotionAttemptResult lastResult;
        UniformAssessmentRoute lastRoute;
        float advanceTimer = -1f;
        string failureTitle, failureBody, failureHint;
        bool subscribed;
        System.Random quizRng;
        UniformMotionActivePlan plan;          // the student's plan, made safe; null = curated challenges
        ModuleSessionLogger logger;           // null for a guest

        public UniformMotionGameState State => state;
        public UniformMotionGameState StateBeforePause => pausedFrom;
        public bool IsPaused => state == UniformMotionGameState.Paused;
        public UniformMotionSessionProgress Progress => progress;
        public UniformMotionGameEvents Events => events;
        public UniformMotionLevelControllerBase Level => level;
        public UniformMotionLevelId ActiveLevel => level != null ? level.Id : UniformMotionLevelId.Level1StationaryTargets;
        public UniformMotionAttemptResult LastResult => lastResult;
        public UniformAssessmentRoute LastRoute => lastRoute;
        public int TransitionCount { get; private set; }
        public UniformMotionActivePlan Plan => plan;
        public ModuleSessionLogger Logger => logger;

        UniformMotionSceneBindings B => bindings;

        public void BeginSession()
        {
            progress = new UniformMotionSessionProgress();
            progress.ApplyDefaults(B.settings);
            B.deck.Initialize(B.settings.randomSeed);
            quizRng = new System.Random(B.settings.randomSeed == 0 ? System.Environment.TickCount : B.settings.randomSeed + 17);
            B.level1.Initialize(B, progress, events);
            B.level2.Initialize(B, progress, events);
            B.level3.Initialize(B, progress, events);
            if (B.audioHooks != null) B.audioHooks.Initialize(events);
            if (B.haptics != null) B.haptics.Initialize(events, progress, B.settings.hapticAmplitude);
            if (B.nextTopic != null && !string.IsNullOrEmpty(B.settings.nextTopicSceneName) && string.IsNullOrEmpty(B.nextTopic.NextTopicSceneName))
                B.nextTopic.NextTopicSceneName = B.settings.nextTopicSceneName;
            Subscribe();
            HideAllPanels();
            B.targetPool.HideAll();
            for (int i = 0; i < B.levelRoots.Length; i++) if (B.levelRoots[i] != null) B.levelRoots[i].SetActive(false);
            var start = ApplyStudentPlan();
            level = B.director.Activate(start);
            level.Prepare(B.deck.Next(level.Definition, progress));
            ApplySeated();
            Go(UniformMotionGameState.Introduction);
        }

        /// <summary>Loads the chosen student's plan (if any) into the deck and the levels, and opens the session log.
        /// Returns the level to start at. A guest plays the curated challenges and is not recorded.</summary>
        UniformMotionLevelId ApplyStudentPlan()
        {
            var student = CurrentStudent.Student;
            plan = null;
            try { plan = UniformMotionPlanLoader.Load(student, B.settings, B.rail); }
            catch (System.Exception e) { Debug.LogWarning("[Uniform Motion VR] plan not used: " + e.Message); }
            var levels = new UniformMotionLevelControllerBase[] { B.level1, B.level2, B.level3 };
            for (int i = 0; i < 3; i++)
            {
                B.deck.SetPlanned((UniformMotionLevelId)i, plan != null ? plan.variants[i] : null);
                levels[i].ApplyPlan(plan != null ? plan.successesRequired[i] : 0, plan != null ? plan.maxHints[i] : 3);
            }
            var start = plan != null ? plan.startLevel : UniformMotionLevelId.Level1StationaryTargets;
            for (int i = 0; i < (int)start; i++) progress.levelComplete[i] = true;
            if (plan != null && plan.generousTolerance) progress.generousTolerance = true;
            logger = ModuleSessionLogger.Begin(UniformMotionPlanLoader.ModuleKey, student, plan?.planId, (int)start);
            return start;
        }

        void Subscribe()
        {
            if (subscribed) return;
            subscribed = true;
            B.coordinator.Ticked += OnTick;
            B.coordinator.DemonstrationFinished += OnDemonstrationFinished;
            B.coordinator.AttemptFinished += OnAttemptFinished;
            B.briefingPanel.PrimaryPressed += OnBriefingStart;
            B.failurePanel.PrimaryPressed += OnFailureContinue;
            B.failurePanel.SecondaryPressed += OnWatchAttempt;
            B.levelCompletePanel.PrimaryPressed += OnNextLevel;
            B.levelCompletePanel.SecondaryPressed += OnReplaySuccess;
            B.topicCompletePanel.PrimaryPressed += OnNextTopic;
            B.pausePanel.PrimaryPressed += RequestPauseToggle;
            B.pausePanel.SeatedToggled += OnSeatedToggled;
            B.pausePanel.GenerousToggled += OnGenerousToggled;
            B.pausePanel.HapticsToggled += OnHapticsToggled;
            B.pausePanel.TurnToggled += OnTurnToggled;
            B.predictionPanel.OptionPressed += i => RequestOption(i + 1);
            B.predictionPanel.NudgePressed += RequestNudge;
            B.predictionPanel.ConfirmPressed += OnPanelConfirm;
            B.predictionPanel.HintPressed += RequestHint;
            B.ruler.CoordinatePicked += OnRulerPicked;
            B.ballHandler.Changed += OnBallChanged;
            B.quiz.Submitted += OnQuizSubmitted;
            B.quiz.ContinuePressed += OnQuizContinue;
            B.quiz.AnswerChanged += OnQuizAnswerChanged;
            B.quiz.ConfidenceChosen += OnQuizConfidence;
        }

        void OnApplicationQuit() { logger?.End(SessionStatus.Incomplete); }

        void OnDestroy()
        {
            logger?.End(SessionStatus.Incomplete);
            if (!subscribed || B == null) return;
            B.coordinator.Ticked -= OnTick;
            B.coordinator.DemonstrationFinished -= OnDemonstrationFinished;
            B.coordinator.AttemptFinished -= OnAttemptFinished;
            B.briefingPanel.PrimaryPressed -= OnBriefingStart;
            B.failurePanel.PrimaryPressed -= OnFailureContinue;
            B.failurePanel.SecondaryPressed -= OnWatchAttempt;
            B.levelCompletePanel.PrimaryPressed -= OnNextLevel;
            B.levelCompletePanel.SecondaryPressed -= OnReplaySuccess;
            B.topicCompletePanel.PrimaryPressed -= OnNextTopic;
            B.pausePanel.PrimaryPressed -= RequestPauseToggle;
            B.pausePanel.SeatedToggled -= OnSeatedToggled;
            B.pausePanel.GenerousToggled -= OnGenerousToggled;
            B.pausePanel.HapticsToggled -= OnHapticsToggled;
            B.pausePanel.TurnToggled -= OnTurnToggled;
            B.predictionPanel.NudgePressed -= RequestNudge;
            B.predictionPanel.ConfirmPressed -= OnPanelConfirm;
            B.predictionPanel.HintPressed -= RequestHint;
            B.ruler.CoordinatePicked -= OnRulerPicked;
            B.ballHandler.Changed -= OnBallChanged;
            B.quiz.Submitted -= OnQuizSubmitted;
            B.quiz.ContinuePressed -= OnQuizContinue;
            B.quiz.AnswerChanged -= OnQuizAnswerChanged;
            B.quiz.ConfidenceChosen -= OnQuizConfidence;
        }

        void HideAllPanels()
        {
            B.briefingPanel.Hide();
            B.failurePanel.Hide();
            B.levelCompletePanel.Hide();
            B.topicCompletePanel.Hide();
            B.pausePanel.Hide();
            B.predictionPanel.Hide();
            B.evidencePanel.Hide();
            B.quiz.Hide();
        }

        // ------------------------------------------------------------------ transitions

        bool Go(UniformMotionGameState next)
        {
            if (!UniformMotionStateRules.IsLegal(state, next))
            {
                Debug.LogError("[Uniform Motion VR] Illegal transition " + state + " -> " + next);
                return false;
            }
            var previous = state;
            state = next;
            TransitionCount++;
            events.RaiseStateChanged(previous, next);
            if (IsModal(next) && B.hudFollower != null) B.hudFollower.Recenter(false);
            Enter(next);
            RefreshClock();
            return true;
        }

        static bool IsModal(UniformMotionGameState s)
        {
            return s == UniformMotionGameState.Introduction || s == UniformMotionGameState.LevelBriefing || s == UniformMotionGameState.Feedback ||
                   s == UniformMotionGameState.LevelComplete || s == UniformMotionGameState.FinalQuiz || s == UniformMotionGameState.TopicComplete;
        }

        void RefreshClock()
        {
            bool run = state == UniformMotionGameState.Demonstration || state == UniformMotionGameState.AttemptRunning;
            B.clock.SetPaused(!run);
            B.replayController.SetPaused(state == UniformMotionGameState.Paused);
        }

        void Enter(UniformMotionGameState s)
        {
            switch (s)
            {
                case UniformMotionGameState.Introduction:
                    B.briefingPanel.SetAccent(new Color(0.12f, 0.53f, 0.9f));
                    B.briefingPanel.Show("BALL TARGET CHALLENGE",
                        "Observe constant motion and predict where the target will be.\n\n" +
                        "<b>Level 1</b>  Stationary targets: predict the travel time <b>t = d / v</b>.\n" +
                        "<b>Level 2</b>  Constant-speed targets: <b>equal distance in equal time</b>.\n" +
                        "<b>Level 3</b>  Future position: <b>x = x<sub>0</sub> + vt</b>, ball and target meet.\n\n" +
                        "<color=#3FD8F0>Move: left stick / WASD    Turn: right stick / right-drag    Teleport: point at the deck and press trigger / click</color>\n\n" +
                        "<size=80%>The training ball is guided: it always moves in a straight, level line at constant speed, so only uniform motion is tested.</size>",
                        "START");
                    SetHandling(false);
                    B.hud.SetInstruction("Press START (ENTER / A, or point and click).");
                    break;
                case UniformMotionGameState.LevelBriefing:
                    B.evidencePanel.Hide();
                    B.predictionPanel.Hide();
                    B.briefingPanel.SetAccent(level.Definition.accent);
                    B.briefingPanel.Show(level.Definition.title, level.BriefingBody(), "START");
                    SetHandling(false);
                    B.hud.SetInstruction("Read the briefing, then press START (ENTER / A).");
                    break;
                case UniformMotionGameState.Demonstration:
                    B.briefingPanel.Hide();
                    B.predictionPanel.Hide();
                    SetHandling(false);
                    B.hud.SetInstruction("OBSERVE: the target moves the same distance every second.");
                    level.Demonstrate();
                    break;
                case UniformMotionGameState.Prediction:
                    B.briefingPanel.Hide();
                    B.evidencePanel.Hide();
                    level.BeginPrediction();
                    SetHandling(true);
                    B.hud.SetInstruction(level.PredictionInstruction());
                    break;
                case UniformMotionGameState.ReadyToLaunch:
                    level.EnterReady();
                    SetHandling(true);
                    UpdateReadyInstruction();
                    break;
                case UniformMotionGameState.AttemptRunning:
                    SetHandling(false);
                    B.predictionPanel.SetConfirm(false, "RUNNING\u2026");
                    B.hud.SetInstruction("TEST: watch the straight, constant-velocity motion.");
                    break;
                case UniformMotionGameState.Feedback:
                    B.predictionPanel.Hide();
                    B.failurePanel.ShowFailure(failureTitle, failureBody, failureHint);
                    B.hud.SetInstruction("Review the evidence. A NEW challenge of the same kind comes next.");
                    break;
                case UniformMotionGameState.VariantTransition:
                    B.failurePanel.Hide();
                    B.replayController.Stop();
                    level.ResetLevel();
                    level.Prepare(B.deck.Next(level.Definition, progress));
                    Go(UniformMotionGameState.LevelBriefing);
                    break;
                case UniformMotionGameState.LevelComplete:
                    B.predictionPanel.Hide();
                    SetHandling(false);
                    B.levelCompletePanel.ShowComplete(level.Definition, Metrics(level.Id), level.Id == UniformMotionLevelId.Level3FutureInterception);
                    B.hud.SetInstruction("Level complete!");
                    break;
                case UniformMotionGameState.SuccessReplay:
                    B.levelCompletePanel.Hide();
                    B.hud.SetInstruction("REPLAY of your successful attempt.");
                    if (!B.replayController.Play(OnSuccessReplayDone)) { }
                    break;
                case UniformMotionGameState.FinalQuiz:
                    B.levelCompletePanel.Hide();
                    B.evidencePanel.Hide();
                    B.predictionPanel.Hide();
                    B.targetPool.HideAll();
                    level.ResetLevel();
                    progress.ClearQuiz();
                    SetLauncherVisible(false);
                    B.quiz.askConfidence = ConfidenceAsk.Enabled(logger);
                    var picked = UniformQuizBank.Pick(B.quiz.Standard, plan?.questionIds, progress.askedQuestions, progress.lastQuestions, quizRng);
                    B.quiz.Use(picked);
                    progress.RecordQuestions(System.Array.ConvertAll(picked, q => q != null ? q.name : ""));
                    B.quiz.Begin(quizRng);
                    logger?.QuestionsShown(new[] { QuizId(0), QuizId(1), QuizId(2) });
                    B.hud.SetInstruction("Answer all three questions (point + trigger, or keys 1-3), then SUBMIT ANSWERS.");
                    break;
                case UniformMotionGameState.QuizResult:
                    break;
                case UniformMotionGameState.TopicComplete:
                    B.quiz.Hide();
                    B.topicCompletePanel.SetAccent(new Color(0.18f, 0.72f, 0.29f));
                    B.topicCompletePanel.Show("TOPIC COMPLETE", "You can describe and predict uniform motion.\n\n" + Metrics(UniformMotionLevelId.Level3FutureInterception) +
                        "\n\n<size=80%>Constant velocity \u2022 equal distance in equal time \u2022 d = vt \u2022 x = x<sub>0</sub> + vt</size>", "NEXT TOPIC");
                    B.hud.SetInstruction("Topic complete!");
                    B.nextTopic.Request();
                    break;
            }
        }

        void SetHandling(bool on) { B.ballHandler.SetHandlingEnabled(on); }

        string Metrics(UniformMotionLevelId id)
        {
            int i = (int)id;
            return "Attempts: " + progress.attempts[i] + "   Successful trials: " + progress.successes[i] + "   Hints used: " + progress.hintsUsed[i] + "   Evidence replay: available";
        }

        void SetLauncherVisible(bool on)
        {
            B.launcher.gameObject.SetActive(on);
            B.ballPool.gameObject.SetActive(on);
        }

        void StartLevel(UniformMotionLevelId id)
        {
            SetLauncherVisible(true);
            level = B.director.Activate(id);
            level.Prepare(B.deck.Next(level.Definition, progress));
            Go(UniformMotionGameState.LevelBriefing);
        }

        /// <summary>Test hook: from the introduction, start any level directly (a legal Introduction -> LevelBriefing step).</summary>
        internal bool JumpFromIntroduction(UniformMotionLevelId id)
        {
            if (state != UniformMotionGameState.Introduction) return false;
            B.briefingPanel.Hide();
            StartLevel(id);
            return true;
        }

        void BeginTrialPhase()
        {
            logger?.LevelStarted();
            Go(level.HasDemonstration ? UniformMotionGameState.Demonstration : UniformMotionGameState.Prediction);
        }

        // ------------------------------------------------------------------ requests from input and views

        public void RequestConfirm()
        {
            switch (state)
            {
                case UniformMotionGameState.Introduction:
                case UniformMotionGameState.LevelBriefing: B.briefingPanel.TryPressPrimary(); break;
                case UniformMotionGameState.Prediction:
                    if (B.ballHandler.IsHeld) B.ballHandler.PutInSocket();
                    else TrySubmit();
                    break;
                case UniformMotionGameState.ReadyToLaunch:
                    if (B.ballHandler.IsHeld) B.ballHandler.PutInSocket();
                    else Launch();
                    break;
                case UniformMotionGameState.Feedback: B.failurePanel.TryPressPrimary(); break;
                case UniformMotionGameState.LevelComplete: B.levelCompletePanel.TryPressPrimary(); break;
                case UniformMotionGameState.FinalQuiz: B.quiz.Submit(); break;
                case UniformMotionGameState.QuizResult: B.quiz.TryContinue(); break;
                case UniformMotionGameState.TopicComplete: B.topicCompletePanel.TryPressPrimary(); break;
            }
        }

        void OnPanelConfirm()
        {
            if (state == UniformMotionGameState.Prediction) TrySubmit();
            else if (state == UniformMotionGameState.ReadyToLaunch) Launch();
        }

        void TrySubmit()
        {
            if (state != UniformMotionGameState.Prediction) return;
            if (!level.CanSubmit) { B.hud.Toast("Make your prediction first"); events.RaiseHaptic(UniformHapticKind.Warning); return; }
            if (!level.SubmitPrediction()) return;
            events.RaiseHaptic(UniformHapticKind.Marker);
            Go(UniformMotionGameState.ReadyToLaunch);
        }

        void Launch()
        {
            if (state != UniformMotionGameState.ReadyToLaunch) return;
            if (!level.TryLaunch(out string problem))
            {
                B.hud.Toast(problem);
                events.RaiseHaptic(UniformHapticKind.Warning);
                return;
            }
            events.RaiseAudio(UniformAudioCue.Launch);
            Go(UniformMotionGameState.AttemptRunning);
        }

        public void RequestOption(int number)
        {
            if (state == UniformMotionGameState.Prediction) level.SelectOption(number - 1);
            else if (state == UniformMotionGameState.FinalQuiz && number <= 3) B.quiz.AnswerFocused(number - 1);
        }

        public void RequestNudge(int direction)
        {
            if (state == UniformMotionGameState.Prediction) level.NudgeMarker(direction);
            else if (state == UniformMotionGameState.FinalQuiz) B.quiz.MoveFocus(direction);
        }

        public void RequestMarker(float coordinate) { if (state == UniformMotionGameState.Prediction) level.SetMarker(coordinate); }

        void OnRulerPicked(float coordinate) { RequestMarker(coordinate); }

        public void RequestAim(Ray ray)
        {
            if (state == UniformMotionGameState.ReadyToLaunch) level.Aim(ray);
        }

        public void RequestHint()
        {
            if (state != UniformMotionGameState.Prediction) return;
            int before = level.HintLevel;
            B.predictionPanel.SetHint(level.NextHint());
            if (level.HintLevel > before) logger?.HintShown(true);
        }

        /// <summary>Reset is only allowed before a run (Prediction or ReadyToLaunch); the same variant is kept.</summary>
        public void RequestReset()
        {
            if (state != UniformMotionGameState.Prediction && state != UniformMotionGameState.ReadyToLaunch) return;
            level.ResetTrial();
            B.ballHandler.ReturnToRack();
            if (state == UniformMotionGameState.ReadyToLaunch) Go(UniformMotionGameState.Prediction);
            else level.BeginPrediction();
            B.hud.Toast("Prediction cleared");
        }

        public void RequestPauseToggle()
        {
            if (state == UniformMotionGameState.Boot) return;
            if (state == UniformMotionGameState.Paused)
            {
                var resume = pausedFrom;
                state = resume;
                B.pausePanel.Hide();
                RefreshClock();
                events.RaiseStateChanged(UniformMotionGameState.Paused, resume);
                return;
            }
            if (!UniformMotionStateRules.IsLegal(state, UniformMotionGameState.Paused)) return;
            pausedFrom = state;
            var from = state;
            state = UniformMotionGameState.Paused;
            if (B.hudFollower != null) B.hudFollower.Recenter(true);
            B.pausePanel.Show("PAUSED", "The motion clock is stopped. Comfort options:", "RESUME");
            B.pausePanel.Refresh(progress);
            RefreshClock();
            events.RaiseStateChanged(from, UniformMotionGameState.Paused);
        }

        public void NotifyPointerPress() { events.RaiseAudio(UniformAudioCue.Click); }

        void OnSeatedToggled() { progress.seated = !progress.seated; ApplySeated(); B.pausePanel.Refresh(progress); }
        void OnGenerousToggled() { progress.generousTolerance = !progress.generousTolerance; B.pausePanel.Refresh(progress); }
        void OnHapticsToggled() { progress.hapticsEnabled = !progress.hapticsEnabled; B.pausePanel.Refresh(progress); }
        void OnTurnToggled() { progress.smoothTurn = !progress.smoothTurn; B.pausePanel.Refresh(progress); }

        void ApplySeated()
        {
            float raise = progress.seated ? B.settings.seatedRaise : 0f;
            if (B.cameraOffset != null) B.cameraOffset.localPosition = new Vector3(0f, raise, 0f);
            if (B.desktopInput != null) B.desktopInput.SetSeatedOffset(-raise);
        }

        void OnBallChanged()
        {
            if (B.ballHandler.IsSocketed) events.RaiseHaptic(UniformHapticKind.Socket);
            if (state == UniformMotionGameState.ReadyToLaunch) UpdateReadyInstruction();
        }

        void UpdateReadyInstruction()
        {
            string ball = level.Definition.ballName.ToLowerInvariant();
            if (B.ballHandler.IsSocketed)
            {
                B.hud.SetInstruction("READY: press LAUNCH (ENTER / A).");
                B.predictionPanel.SetConfirm(true, "LAUNCH");
            }
            else
            {
                B.hud.SetInstruction(B.ballHandler.IsHeld ? "Place the " + ball + " ball in the launcher (release grip over it / E)." : "Grab the " + ball + " ball (grip / E) and place it in the launcher.");
                B.predictionPanel.SetConfirm(false, "LAUNCH");
            }
        }

        // ------------------------------------------------------------------ coordinator callbacks

        void OnTick(float elapsed) { if (level != null) level.OnTick(elapsed); }

        void OnDemonstrationFinished()
        {
            if (state != UniformMotionGameState.Demonstration) return;
            level.OnDemonstrationFinished();
            Go(UniformMotionGameState.Prediction);
        }

        void OnAttemptFinished(UniformRunOutcome outcome)
        {
            if (state != UniformMotionGameState.AttemptRunning) return;
            Go(UniformMotionGameState.AttemptEvaluating);
            var result = level.Evaluate(outcome);
            lastResult = result;
            int li = (int)level.Id;
            progress.attempts[li]++;
            level.ShowResult(result);
            LogAttempt(result);
            events.RaiseAttemptResolved(result);
            if (outcome.Hit) events.RaiseHaptic(UniformHapticKind.Hit);
            if (result.Success)
            {
                progress.successes[li]++;
                events.RaiseAudio(UniformAudioCue.Success);
                B.hud.Toast(progress.successes[li] >= level.Required ? "SUCCESS!" : "SUCCESS!  Trial " + progress.successes[li] + " of " + level.Required);
                advanceTimer = B.settings.successPauseSeconds;
            }
            else
            {
                progress.failures[li]++;
                events.RaiseAudio(UniformAudioCue.Failure);
                events.RaiseHaptic(UniformHapticKind.Warning);
                failureTitle = "NOT YET \u2014 " + Short(result.Reason);
                failureBody = level.FailureEvidence(result);
                failureHint = "Next: a different challenge of the same kind (new numbers and layout).";
                Go(UniformMotionGameState.Feedback);
            }
        }

        void LogAttempt(UniformMotionAttemptResult r)
        {
            if (logger == null) return;
            var v = level.Variant;
            var values = new System.Collections.Generic.List<NamedValue>
            {
                new NamedValue("hints", level.HintLevel),
                new NamedValue("predicted", r.Predicted),
                new NamedValue("correct", r.Correct),
            };
            if (v != null && v.IsLevel1) { values.Add(new NamedValue("distance", v.distance)); values.Add(new NamedValue("ballSpeed", v.ballSpeed)); }
            else if (v != null)
            {
                values.Add(new NamedValue("x0", v.x0));
                values.Add(new NamedValue("velocity", v.velocity));
                values.Add(new NamedValue("horizon", v.horizon));
                values.Add(new NamedValue("rulerReversed", v.rulerReversed ? 1f : 0f));
            }
            if (r.Hit && !float.IsInfinity(r.TemporalError)) values.Add(new NamedValue("temporalError", r.TemporalError));
            if (progress.generousTolerance) values.Add(new NamedValue("generous", 1f));
            logger.Attempt((int)level.Id, r.VariantId, r.Success, UniformMotionPlanLoader.ReasonCode(r.Reason), level.HintLevel > 0, values.ToArray());
        }

        string QuizId(int i)
        {
            var qs = B.quiz.Questions;
            return qs != null && i < qs.Length && qs[i] != null ? qs[i].name : "q" + (i + 1);
        }

        void OnQuizAnswerChanged(int i) => logger?.AnswerPicked(QuizId(i), B.quiz.View(i).SelectedOriginal);
        void OnQuizConfidence(int i, int level) => logger?.Confidence(QuizId(i), level);

        void LogQuiz()
        {
            if (logger == null) return;
            var qs = B.quiz.Questions;
            var ids = new string[qs.Length]; var concepts = new string[qs.Length]; var prompts = new string[qs.Length];
            var answers = new int[qs.Length]; var right = new int[qs.Length];
            for (int i = 0; i < qs.Length; i++)
            {
                ids[i] = QuizId(i);
                concepts[i] = UniformMotionPlanLoader.QuizConcept(qs[i], i);
                prompts[i] = qs[i] != null ? qs[i].prompt : "";
                answers[i] = i < progress.quizAnswers.Length ? progress.quizAnswers[i] : -1;
                right[i] = qs[i] != null ? qs[i].correctIndex : -1;
            }
            logger.Quiz(ids, concepts, prompts, answers, right, lastRoute.ToString());
        }

        static string Short(UniformFailureReason r)
        {
            switch (r)
            {
                case UniformFailureReason.WrongTime: return "WRONG TIME";
                case UniformFailureReason.WrongMarker: return "WRONG MARKER";
                case UniformFailureReason.WrongTarget: return "WRONG TARGET";
                case UniformFailureReason.TemporalMiss: return "NOT AT THE SAME TIME";
                case UniformFailureReason.Timeout: return "TIMED OUT";
                default: return "MISSED";
            }
        }

        void Update()
        {
            if (advanceTimer < 0f || state != UniformMotionGameState.AttemptEvaluating) return;
            advanceTimer -= Time.deltaTime;
            if (advanceTimer > 0f) return;
            advanceTimer = -1f;
            int li = (int)level.Id;
            if (progress.successes[li] >= level.Required)
            {
                progress.levelComplete[li] = true;
                events.RaiseLevelCompleted(level.Id);
                events.RaiseHaptic(UniformHapticKind.Complete);
                events.RaiseAudio(UniformAudioCue.LevelComplete);
                Go(UniformMotionGameState.LevelComplete);
            }
            else
            {
                level.Prepare(B.deck.Next(level.Definition, progress));
                BeginTrialPhase();
            }
        }

        // ------------------------------------------------------------------ popups

        void OnBriefingStart()
        {
            if (state == UniformMotionGameState.Introduction) { B.briefingPanel.Hide(); level.Prepare(level.Variant); Go(UniformMotionGameState.LevelBriefing); }
            else if (state == UniformMotionGameState.LevelBriefing) { B.briefingPanel.Hide(); BeginTrialPhase(); }
        }

        void OnFailureContinue() { if (state == UniformMotionGameState.Feedback) Go(UniformMotionGameState.VariantTransition); }

        void OnWatchAttempt()
        {
            if (state != UniformMotionGameState.Feedback) return;
            B.failurePanel.Hide();
            B.hud.SetInstruction("REPLAY of your attempt (ghost ball and ghost target).");
            B.replayController.Play(() => { if (state == UniformMotionGameState.Feedback) Enter(UniformMotionGameState.Feedback); });
        }

        void OnNextLevel()
        {
            if (state != UniformMotionGameState.LevelComplete) return;
            B.levelCompletePanel.Hide();
            if (level.Id == UniformMotionLevelId.Level3FutureInterception) Go(UniformMotionGameState.FinalQuiz);
            else StartLevel(level.Id + 1);
        }

        void OnReplaySuccess() { if (state == UniformMotionGameState.LevelComplete) Go(UniformMotionGameState.SuccessReplay); }

        void OnSuccessReplayDone() { if (state == UniformMotionGameState.SuccessReplay) Go(UniformMotionGameState.LevelComplete); }

        void OnQuizSubmitted(int score)
        {
            if (state != UniformMotionGameState.FinalQuiz) return;
            for (int i = 0; i < 3; i++) progress.quizAnswers[i] = B.quiz.View(i).SelectedOriginal;
            progress.quizRounds++;
            lastRoute = UniformMotionAssessmentRouter.Route(score);
            LogQuiz();
            events.RaiseQuizSubmitted(score);
            Go(UniformMotionGameState.QuizResult);
            string text = score + " of 3 correct. ";
            string label;
            switch (lastRoute)
            {
                case UniformAssessmentRoute.TopicComplete: text += "Excellent \u2014 uniform motion mastered!"; label = "CONTINUE"; break;
                case UniformAssessmentRoute.ReviewFromLevel2: text += "Level 1 stays complete. Let's review Levels 2 and 3 with a new challenge."; label = "REVIEW FROM LEVEL 2"; break;
                default: text += "Let's rebuild the idea from Level 1 with new challenges."; label = "RESTART FROM LEVEL 1"; break;
            }
            B.quiz.SetResult(text, label);
        }

        void OnQuizContinue()
        {
            if (state != UniformMotionGameState.QuizResult) return;
            if (lastRoute == UniformAssessmentRoute.TopicComplete) { logger?.End(SessionStatus.Ended); Go(UniformMotionGameState.TopicComplete); return; }
            var start = UniformMotionAssessmentRouter.Apply(lastRoute, progress);
            B.quiz.Hide();
            StartLevel(start);
        }

        void OnNextTopic() { if (state == UniformMotionGameState.TopicComplete) B.nextTopic.Request(); }
    }
}