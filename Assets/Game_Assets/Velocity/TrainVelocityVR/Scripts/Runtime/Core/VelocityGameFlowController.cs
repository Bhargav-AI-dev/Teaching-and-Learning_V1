using System.Collections.Generic;
using TeachingAndLearning.StudentData;
using UnityEngine;
using UnityEngine.Events;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// The one authority over game state: legal transitions, pause, level progression, adaptive retries, replays and
    /// the final assessment. UI and levers call the Request* methods; they never set state themselves.
    /// Runs after trains, sensors and telemetry each physics step so objectives judge the latest positions.
    /// </summary>
    [DefaultExecutionOrder(-30)]
    public sealed class VelocityGameFlowController : MonoBehaviour
    {
        [SerializeField] VelocitySceneBindings bindings;
        [Tooltip("Scene loaded after TOPIC COMPLETE (must be in Build Settings). Leave blank to stay on the completion screen.")]
        [SerializeField] string nextTopicSceneName = "";
        [SerializeField] UnityEvent nextTopicRequested = new UnityEvent();

        readonly VelocityGameStateMachine machine = new VelocityGameStateMachine();
        readonly VelocityAssessmentRouter router = new VelocityAssessmentRouter();
        VelocitySessionProgress progress;
        VelocityGameEvents events;
        VelocityVariantReason briefingReason;
        VelocityFailureReport pendingFailure;
        VelocitySuccessReport pendingSuccess;
        VelocityAssessmentRoute lastRoute;
        float transitionTimer = -1f;
        float savedTimeScale = 1f;
        bool emergencyEngaged;
        bool initialized;
        VelocityActivePlan plan;                      // the student's plan, made safe; null = curated variants
        readonly System.Random quizRng = new System.Random();   // picks retake questions
        ModuleSessionLogger logger;                   // null for a guest
        VelocityLevelDefinition[] originals;          // the scene's definitions, restored for every new session
        readonly List<VelocityLevelDefinition> planned = new List<VelocityLevelDefinition>();
        readonly int[] required = { 1, 1, 1 };
        int startLevel;
        float runSpeedA, runSpeedB;

        public VelocityGameState State => machine.Current;
        public VelocitySessionProgress Progress => progress;
        public VelocityGameEvents Events => events;
        public UnityEvent NextTopicRequested => nextTopicRequested;
        public string NextTopicSceneName { get => nextTopicSceneName; set => nextTopicSceneName = value; }
        public bool EmergencyBrakeEngaged => emergencyEngaged;
        public int LastScore { get; private set; } = -1;
        public VelocityAssessmentRoute LastRoute => lastRoute;
        public VelocityFailureReport LastFailure => pendingFailure;
        public VelocitySuccessReport LastSuccess => pendingSuccess;
        public VelocityVariantReason BriefingReason => briefingReason;
        public VelocityActivePlan Plan => plan;
        public ModuleSessionLogger Logger => logger;
        public int PlanStartLevel => startLevel;
        public int Required(int level) { return required[Mathf.Clamp(level, 0, required.Length - 1)]; }
        public int ActiveLevel => bindings != null && bindings.levelManager != null ? bindings.levelManager.ActiveLevelIndex : -1;

        VelocityTrainRegistry Registry => bindings.registry;
        VelocityLevelManager Levels => bindings.levelManager;
        VelocityLevelObjectiveBase Objective => bindings.levelManager.ActiveObjective;
        VelocityLevelDefinition Definition => bindings.levelManager.ActiveDefinition;
        VelocityLevelVariant Variant => bindings.levelManager.ActiveVariant;

        public bool ThrottleAllowed =>
            machine.Current == VelocityGameState.LevelRunning
            || (machine.Current == VelocityGameState.LevelReady && Variant != null && Variant.allowThrottleBeforeStart);

        public bool SelectionAllowed => machine.Current == VelocityGameState.LevelRunning || machine.Current == VelocityGameState.LevelReady;

        public void Initialize(VelocitySceneBindings sceneBindings, VelocityGameEvents gameEvents, VelocitySessionProgress session)
        {
            bindings = sceneBindings;
            events = gameEvents;
            progress = session;
            initialized = true;
        }

        public void BeginSession()
        {
            if (!initialized) return;
            if (machine.IsPaused) Time.timeScale = savedTimeScale;
            machine.Reset();
            progress.ResetSession();
            ApplyStudentPlan();
            HidePopups();
            if (bindings.ghostReplay != null) bindings.ghostReplay.Stop();
            Transition(VelocityGameState.Introduction);
        }

        /// <summary>Loads the chosen student's plan (if any): planned variants replace a level's curated ones and are played
        /// in order, levels before the plan's start level count as complete, and the session log opens. A guest plays
        /// the curated variants and is not recorded.</summary>
        void ApplyStudentPlan()
        {
            logger?.End(SessionStatus.Incomplete);
            RestoreDefinitions();
            int n = Levels.LevelCount;
            if (originals == null)
            {
                originals = new VelocityLevelDefinition[n];
                for (int i = 0; i < n; i++) originals[i] = Levels.Definition(i);
            }
            var curated = new IList<VelocityLevelVariant>[n];
            for (int i = 0; i < n; i++) curated[i] = originals[i] != null ? originals[i].variants : null;
            var student = CurrentStudent.Student;
            plan = null;
            try { plan = VelocityPlanLoader.Load(student, curated); }
            catch (System.Exception e) { Debug.LogWarning("[Velocity] plan not used: " + e.Message); }
            for (int i = 0; i < n && i < required.Length; i++)
            {
                required[i] = plan != null ? plan.successesRequired[i] : 1;
                var list = plan != null ? plan.variants[i] : null;
                bool use = list != null && originals[i] != null;
                if (use)
                {
                    var def = Instantiate(originals[i]);
                    def.hideFlags = HideFlags.DontSave;
                    def.name = originals[i].name;
                    def.variants = list.ToArray();
                    def.showcaseVariantIndex = 0;
                    Levels.Root(i).UseDefinition(def);
                    planned.Add(def);
                }
                bindings.variantManager.SetPlanned(i, use);
            }
            startLevel = plan != null ? Mathf.Clamp(plan.startLevel, 0, n - 1) : 0;
            for (int i = 0; i < startLevel; i++) progress.MarkComplete(i);
            logger = ModuleSessionLogger.Begin(VelocityPlanLoader.ModuleKey, student, plan?.planId, startLevel);
        }

        void RestoreDefinitions()
        {
            if (originals != null)
                for (int i = 0; i < originals.Length; i++) if (originals[i] != null) Levels.Root(i).UseDefinition(originals[i]);
            foreach (var def in planned)
            {
                if (def == null) continue;
                foreach (var v in def.variants) VelocityPlanLoader.Release(v);
                if (Application.isPlaying) Destroy(def); else DestroyImmediate(def);
            }
            planned.Clear();
        }

        void OnApplicationQuit() { logger?.End(SessionStatus.Incomplete); }

        void OnDestroy()
        {
            logger?.End(SessionStatus.Incomplete);
            RestoreDefinitions();
        }

        static NamedValue Value(string name, float value) { return new NamedValue(name, Mathf.Round(value * 100f) / 100f); }

        /// <summary>One run for the agent: the speeds set at START, timing and the level's own measurements.</summary>
        void LogAttempt(bool success, string reason, VelocityTrainId train, int answer)
        {
            if (logger == null || Variant == null) return;
            var values = new List<NamedValue> { Value("speedA", runSpeedA), Value("speedB", runSpeedB) };
            if (Objective != null) values.Add(Value("elapsed", Objective.ElapsedSeconds));
            values.Add(Value("timeLimit", Variant.timeLimitSeconds));
            if (Objective is VelocityLevel1CatchUpObjective race)
            {
                values.Add(Value("distance", race.FinishDistance - Variant.startDistanceA));
                if (race.FinishTimeA >= 0f) values.Add(Value("finishTimeA", race.FinishTimeA));
                if (race.FinishTimeB >= 0f) values.Add(Value("finishTimeB", race.FinishTimeB));
            }
            else if (Objective is VelocityLevel2DirectionDeliveryObjective crossing)
            {
                if (crossing.PassTimeA >= 0f) values.Add(Value("passTimeA", crossing.PassTimeA));
                if (crossing.PassTimeB >= 0f) values.Add(Value("passTimeB", crossing.PassTimeB));
            }
            else if (Objective is VelocityLevel3HeadOnRescueObjective headOn)
            {
                values.Add(Value("closingSpeed", runSpeedA + runSpeedB));
                if (!float.IsInfinity(headOn.MinimumGap)) values.Add(Value("minimumGap", headOn.MinimumGap));
            }
            if (!success) values.Add(Value("train", train == VelocityTrainId.A ? 0 : 1));
            if (answer >= 0) { values.Add(Value("answer", answer)); values.Add(Value("correctAnswer", Objective.CorrectAnswer)); }
            logger.Attempt(Levels.ActiveLevelIndex, Variant.variantId, success, reason, false, values.ToArray());
        }

        void LogQuiz()
        {
            if (logger == null || bindings.quiz == null) return;
            var ids = new List<string>(); var concepts = new List<string>(); var prompts = new List<string>();
            var answers = new List<int>(); var right = new List<int>();
            for (int i = 0; i < bindings.quiz.QuestionCount; i++)
            {
                var q = bindings.quiz.Question(i);
                ids.Add(bindings.quiz.QuestionId(i));
                string concept = VelocityQuizBank.ConceptOf(bindings.quiz.QuestionId(i));
                concepts.Add(concept.Length > 0 ? concept : i < VelocityPlanLoader.Concepts.Length ? VelocityPlanLoader.Concepts[i] : "");
                prompts.Add(q != null ? q.prompt : "");
                answers.Add(i < VelocitySessionProgress.QuestionCount ? progress.GetAnswer(i) : -1);
                right.Add(q != null ? q.correctIndex : -1);
            }
            logger.Quiz(ids, concepts, prompts, answers, right, lastRoute.ToString());
        }

        bool Transition(VelocityGameState to)
        {
            var from = machine.Current;
            if (!machine.TryTransition(to))
            {
                Debug.LogWarning("[Velocity] Illegal state change " + from + " -> " + to + " was rejected.", this);
                return false;
            }
            OnEnter(to, from);
            events.RaiseStateChanged(from, to);
            return true;
        }

        /// <summary>The table (train cards and buttons) is shown only while the trains are being driven or replayed.</summary>
        public static bool TableVisibleIn(VelocityGameState state)
        {
            return state == VelocityGameState.Boot || state == VelocityGameState.LevelReady || state == VelocityGameState.LevelRunning
                || state == VelocityGameState.FailureReplay || state == VelocityGameState.SuccessReplay;
        }

        void OnEnter(VelocityGameState state, VelocityGameState from)
        {
            bool table = TableVisibleIn(state);
            if (bindings.tableControls != null)
                foreach (var go in bindings.tableControls) if (go != null && go.activeSelf != table) go.SetActive(table);
            switch (state)
            {
                case VelocityGameState.Introduction:
                    Levels.DeactivateAll();
                    Registry.FreezeAll();
                    Registry.SetVisible(false);
                    bindings.objectivePanel.Hide();
                    bindings.briefing.ShowIntroduction();
                    RefreshBoard(false);
                    break;

                case VelocityGameState.LevelBriefing:
                    HidePopups();
                    Registry.SetMotionEnabled(false);
                    Registry.SetThrottleEnabled(false);
                    bindings.objectivePanel.Hide();
                    bindings.briefing.ShowBriefing(Definition, Variant, briefingReason, ValuesToSet());
                    Objective.Brief();
                    RefreshBoard(false);
                    break;

                case VelocityGameState.LevelReady:
                    bindings.briefing.Hide();
                    Objective.Arm();
                    Registry.SetMotionEnabled(false);
                    Registry.SetThrottleEnabled(Variant.allowThrottleBeforeStart);
                    bindings.objectivePanel.Show(Objective, Definition);
                    events.PostMessage(Variant.allowThrottleBeforeStart
                        ? "Follow the NEXT STEP instruction."
                        : "Both trains are already in motion. Follow the NEXT STEP instruction.");
                    break;

                case VelocityGameState.LevelRunning:
                    Registry.SetMotionEnabled(true);
                    Registry.SetThrottleEnabled(true);
                    runSpeedA = Registry.TrainA.TargetSpeed;
                    runSpeedB = Registry.TrainB.TargetSpeed;
                    bindings.telemetry.BeginAttempt();
                    bindings.replayRecorder.Begin();
                    if (Variant != null && Variant.raceStart)
                    {
                        Registry.TrainA.Motor.LaunchAtTarget();
                        Registry.TrainB.Motor.LaunchAtTarget();
                    }
                    Objective.Run(Time.time);
                    break;

                case VelocityGameState.LevelQuestion:
                    bindings.objectivePanel.Hide();
                    bindings.levelQuestion.Show(Objective.QuestionPrompt);
                    break;

                case VelocityGameState.LevelFailed:
                    bindings.objectivePanel.Hide();
                    if (bindings.levelQuestion != null) bindings.levelQuestion.Hide();
                    Registry.SetVisible(true);
                    bindings.failurePopup.Show(pendingFailure);
                    break;

                case VelocityGameState.FailureReplay:
                    bindings.failurePopup.Hide();
                    Registry.SetVisible(false);
                    bindings.ghostReplay.PlayFailure(bindings.replayRecorder, Levels.ActiveRoot, pendingFailure, OnFailureReplayFinished);
                    break;

                case VelocityGameState.VariantTransition:
                    bindings.failurePopup.Hide();
                    if (Objective != null) Objective.ShowFailureHighlight(false);
                    bindings.objectivePanel.Hide();
                    bindings.briefing.ShowTransition(Definition);
                    transitionTimer = bindings.tuning != null ? bindings.tuning.variantTransitionSeconds : 1.5f;
                    break;

                case VelocityGameState.LevelComplete:
                    Registry.SetVisible(true);
                    bindings.objectivePanel.Hide();
                    int done = Levels.ActiveLevelIndex;
                    if (progress.IsComplete(done)) bindings.completePopup.Show(Definition, pendingSuccess, done >= Levels.LevelCount - 1);
                    else bindings.completePopup.Show(Definition, pendingSuccess, false,
                        "CHALLENGE COMPLETE  (" + progress.History(done).successes + " of " + Required(done) + ")", "NEXT CHALLENGE");
                    RefreshBoard(false);
                    break;

                case VelocityGameState.SuccessReplay:
                    bindings.completePopup.Hide();
                    Registry.SetVisible(false);
                    bindings.ghostReplay.PlaySuccess(bindings.replayRecorder, Levels.ActiveRoot, pendingSuccess, Definition.successReplayFormula, OnSuccessReplayFinished);
                    break;

                case VelocityGameState.FinalQuiz:
                    HidePopups();
                    bindings.objectivePanel.Hide();
                    progress.ClearQuizAnswers();
                    var picked = VelocityQuizBank.Pick(bindings.quiz.Standard, plan?.questionIds, progress.AskedQuestions, progress.LastQuestions, quizRng);
                    bindings.quiz.Use(picked);
                    progress.RecordQuestions(System.Array.ConvertAll(picked, q => q != null ? q.name : ""));
                    bindings.quiz.Begin(progress);
                    RefreshBoard(true);
                    break;

                case VelocityGameState.QuizResult:
                    bindings.quiz.ShowResult(LastScore, lastRoute);
                    break;

                case VelocityGameState.TopicComplete:
                    bindings.quiz.ShowTopicComplete();
                    RefreshBoard(true);
                    break;

                case VelocityGameState.Paused:
                    logger?.Paused();
                    savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
                    Time.timeScale = 0f;
                    bindings.pausePanel.Show();
                    break;
            }
        }

        /// <summary>The speeds (and Level 3 brake timing) the briefing tells the learner to set for this run.</summary>
        string ValuesToSet()
        {
            if (Definition == null || Variant == null || Registry.TrainA == null) return string.Empty;
            var tuning = bindings.tuning;
            return VelocitySpeedAdvisor.Text(Definition.objectiveType, Variant, Registry.TrainA.LengthMetres, Definition.speedStep,
                Registry.TrainA.Motor.MaximumSpeed, tuning != null ? tuning.emergencyBraking : 8f, VelocityLevel3HeadOnRescueObjective.MinimumRunMetres);
        }

        void HidePopups()
        {
            bindings.briefing.Hide();
            bindings.failurePopup.Hide();
            bindings.completePopup.Hide();
            bindings.quiz.Hide();
            bindings.pausePanel.Hide();
            if (bindings.levelQuestion != null) bindings.levelQuestion.Hide();
        }

        void RefreshBoard(bool inAssessment)
        {
            if (bindings.levelBoard != null) bindings.levelBoard.Refresh(progress, inAssessment);
        }

        void StartLevel(int level, VelocityVariantReason reason)
        {
            var definition = Levels.Definition(level);
            int index = bindings.variantManager.SelectVariant(definition, level, progress, reason);
            progress.SetActiveLevel(level);
            emergencyEngaged = false;
            briefingReason = reason;
            Registry.SetVisible(true);
            Levels.ActivateLevel(level, index);
            logger?.LevelStarted();
            events.RaiseLevelActivated(level, definition.Variant(index));
            Transition(VelocityGameState.LevelBriefing);
        }

        void FixedUpdate()
        {
            if (!initialized || machine.Current != VelocityGameState.LevelRunning) return;
            var objective = Objective;
            if (objective == null) return;
            var a = Registry.TrainA;
            var b = Registry.TrainB;
            if ((a.Safety != null && a.Safety.ContactDetected) || (b.Safety != null && b.Safety.ContactDetected))
                objective.ReportExternalFailure(VelocityFailureCause.Collision, VelocityTrainId.A, "The trains touched.", "Watch how fast the gap between the trains closes.");
            var status = objective.Evaluate(a, b, Time.time);
            if (objective.HasFinished(VelocityTrainId.A) && a.Motor.MotionEnabled) a.Freeze();
            if (objective.HasFinished(VelocityTrainId.B) && b.Motor.MotionEnabled) b.Freeze();
            if (status != VelocityObjectiveStatus.Running) bindings.replayRecorder.Mark(VelocityReplayFlags.Final);
            bindings.replayRecorder.Sample(objective.ElapsedSeconds, a, b);
            if (status == VelocityObjectiveStatus.Failed) HandleFailure(objective.LastFailure);
            else if (status == VelocityObjectiveStatus.Succeeded) HandleSuccess(objective.LastSuccess);
        }

        void HandleFailure(VelocityFailureReport report)
        {
            Registry.FreezeAll();
            bindings.telemetry.EndAttempt();
            bindings.replayRecorder.End(report.CausalTime);
            var culprit = Registry.Get(report.Train);
            if (culprit != null && culprit.Visuals != null) culprit.Visuals.SetAlert(true);
            Objective.ShowFailureHighlight(true);
            emergencyEngaged = false;
            pendingFailure = report;
            LogAttempt(false, VelocityPlanLoader.ReasonCode(report.Cause), report.Train, -1);
            events.RaiseLevelFailed(report);
            events.RaiseHaptic(VelocityHapticKind.Warning);
            Transition(VelocityGameState.LevelFailed);
        }

        void HandleSuccess(VelocitySuccessReport report)
        {
            Registry.FreezeAll();
            bindings.telemetry.EndAttempt();
            bindings.replayRecorder.End(report.DecisiveTime);
            if (Objective.HasQuestion)
            {
                pendingSuccess = report;
                Transition(VelocityGameState.LevelQuestion);
                return;
            }
            progress.CountSuccess(Levels.ActiveLevelIndex, Required(Levels.ActiveLevelIndex));
            emergencyEngaged = false;
            pendingSuccess = report;
            LogAttempt(true, "", VelocityTrainId.A, -1);
            events.RaiseLevelSucceeded(report);
            events.RaiseHaptic(VelocityHapticKind.LevelSuccess);
            Transition(VelocityGameState.LevelComplete);
        }

        void Update()
        {
            if (!initialized) return;
            if (machine.Current == VelocityGameState.VariantTransition && transitionTimer >= 0f)
            {
                transitionTimer -= Time.unscaledDeltaTime;
                if (transitionTimer < 0f) StartLevel(Levels.ActiveLevelIndex, VelocityVariantReason.AfterFailure);
            }
            if (emergencyEngaged && Registry.TrainA.IsStopped && Registry.TrainB.IsStopped)
            {
                emergencyEngaged = false;
                Registry.TrainA.ReleaseEmergencyBrake();
                Registry.TrainB.ReleaseEmergencyBrake();
                events.PostMessage("Both trains have stopped.");
            }
        }

        void OnFailureReplayFinished()
        {
            if (machine.Current != VelocityGameState.FailureReplay) return;
            Registry.SetVisible(true);
            Transition(VelocityGameState.LevelFailed);
        }

        void OnSuccessReplayFinished()
        {
            if (machine.Current != VelocityGameState.SuccessReplay) return;
            Registry.SetVisible(true);
            Transition(VelocityGameState.LevelComplete);
        }

        bool ControlAllowed(VelocityControlFlags flag)
        {
            return Definition != null && (Definition.allowedControls & flag) != 0;
        }

        // ---------------------------------------------------------------- learner requests

        /// <summary>Enter / right A / the panel's primary button.</summary>
        public bool RequestConfirm()
        {
            switch (machine.Current)
            {
                case VelocityGameState.Introduction: StartLevel(startLevel, VelocityVariantReason.FirstVisit); return true;
                case VelocityGameState.LevelBriefing: return Transition(VelocityGameState.LevelReady);
                case VelocityGameState.LevelReady: return RequestStart();
                case VelocityGameState.LevelFailed: return RequestNewChallenge();
                case VelocityGameState.LevelComplete: return RequestNextLevel();
                case VelocityGameState.FinalQuiz: return bindings.quiz.TrySubmit();
                case VelocityGameState.QuizResult: return RequestQuizRoute();
                case VelocityGameState.TopicComplete: return RequestNextTopic();
                case VelocityGameState.Paused: return RequestPauseToggle();
                case VelocityGameState.FailureReplay:
                case VelocityGameState.SuccessReplay: return RequestSkipReplay();
                default: return false;
            }
        }

        /// <summary>Answer to the level question (0 = Train A, 1 = Train B).</summary>
        public bool RequestLevelAnswer(int choice)
        {
            if (machine.Current != VelocityGameState.LevelQuestion) return false;
            bindings.levelQuestion.Hide();
            if (choice == Objective.CorrectAnswer)
            {
                progress.CountSuccess(Levels.ActiveLevelIndex, Required(Levels.ActiveLevelIndex));
                LogAttempt(true, "", VelocityTrainId.A, choice);
                events.RaiseLevelSucceeded(pendingSuccess);
                events.RaiseHaptic(VelocityHapticKind.LevelSuccess);
                return Transition(VelocityGameState.LevelComplete);
            }
            pendingFailure = new VelocityFailureReport(Levels.ActiveLevelIndex, VelocityFailureCause.WrongAnswer, choice == 0 ? VelocityTrainId.A : VelocityTrainId.B,
                "Incorrect. " + (choice == 0 ? "Train A" : "Train B") + " had the lower speed.",
                "Both trains covered the same distance. The train that finished first took less time and therefore had the greater speed.", pendingSuccess.DecisiveTime);
            LogAttempt(false, VelocityPlanLoader.ReasonCode(VelocityFailureCause.WrongAnswer), pendingFailure.Train, choice);
            events.RaiseLevelFailed(pendingFailure);
            events.RaiseHaptic(VelocityHapticKind.Warning);
            return Transition(VelocityGameState.LevelFailed);
        }

        public bool RequestStart()
        {
            if (machine.Current != VelocityGameState.LevelReady || !ControlAllowed(VelocityControlFlags.StartSignal)) return false;
            if (Objective != null && !Objective.CanStart(Registry.TrainA, Registry.TrainB, out string why))
            {
                events.RaiseRejected(Registry.SelectedId, why);
                events.RaiseHaptic(VelocityHapticKind.RejectedReversal);
                return false;
            }
            events.RaiseHaptic(VelocityHapticKind.Press);
            return Transition(VelocityGameState.LevelRunning);
        }

        public bool RequestSelect(VelocityTrainId id)
        {
            if (!SelectionAllowed) return false;
            Registry.Select(id);
            events.RaiseTrainSelected(id);
            events.RaiseHaptic(VelocityHapticKind.Selection);
            return true;
        }

        /// <summary>Table "+" / "-" button: chooses the train and changes its target speed by one step.</summary>
        public bool RequestSpeedStep(VelocityTrainId id, float delta)
        {
            if (!SelectionAllowed) return false;
            RequestSelect(id);
            if (!ThrottleAllowed)
            {
                events.RaiseRejected(id, "Speeds can be adjusted after the run has started.");
                return false;
            }
            var train = Registry.Get(id);
            float before = train.TargetSpeed;
            float step = Definition != null ? Definition.speedStep : 1f;
            train.SetTargetSpeed(before + Mathf.Sign(delta) * step);
            if (Mathf.Approximately(before, train.TargetSpeed))
            {
                events.RaiseHaptic(VelocityHapticKind.ThrottleLimit);
                events.PostMessage(delta > 0f ? id.DisplayName() + " is at its maximum speed." : id.DisplayName() + " is already set to zero speed.");
                return false;
            }
            events.RaiseHaptic(VelocityHapticKind.Press);
            logger?.Edited();
            return true;
        }

        /// <summary>Direction lever / R key. Refused (with feedback) unless the train is at rest.</summary>
        public bool RequestReverse(VelocityTrainId id)
        {
            if (!SelectionAllowed || !ControlAllowed(VelocityControlFlags.DirectionLevers)) return false;
            var train = Registry.Get(id);
            if (train.RequestReverse())
            {
                events.PostMessage(id.DisplayName() + " now faces " + VelocityKinematics.CompassWord(train.Rail.PositiveDirection * train.DirectionSign).ToUpperInvariant() + ".");
                events.RaiseHaptic(VelocityHapticKind.Press);
                return true;
            }
            events.RaiseRejected(id, id.DisplayName() + " must be fully stopped before its direction can be reversed.");
            events.RaiseHaptic(VelocityHapticKind.RejectedReversal);
            if (machine.Current == VelocityGameState.LevelRunning && Objective != null) Objective.NotifyRejectedReversal(id);
            return false;
        }

        public bool RequestCrossingToggle()
        {
            if (!SelectionAllowed || !ControlAllowed(VelocityControlFlags.CrossingSignal) || Objective == null) return false;
            bool ok = Objective.ToggleCrossingSignal();
            if (ok) events.RaiseHaptic(VelocityHapticKind.Press);
            return ok;
        }

        public VelocityGateResult RequestGate(VelocityTrainId id)
        {
            if (machine.Current != VelocityGameState.LevelRunning || !ControlAllowed(VelocityControlFlags.StationGates) || Objective == null)
                return VelocityGateResult.NotApplicable;
            var train = Registry.Get(id);
            var result = Objective.RequestGate(id, train);
            if (result == VelocityGateResult.Opened)
            {
                train.SetHeld(true);
                events.PostMessage("Gate " + id.Letter() + " open: " + id.DisplayName() + " delivered.");
                events.RaiseHaptic(VelocityHapticKind.Press);
            }
            else if (result == VelocityGateResult.Rejected)
            {
                events.RaiseRejected(id, "Gate " + id.Letter() + " opens by itself when " + id.DisplayName() + " stops on its platform mark.");
                events.RaiseHaptic(VelocityHapticKind.RejectedReversal);
            }
            return result;
        }

        public bool RequestEmergencyBrake()
        {
            if (machine.Current != VelocityGameState.LevelRunning || !ControlAllowed(VelocityControlFlags.EmergencyBrake)) return false;
            Registry.TrainA.EngageEmergencyBrake();
            Registry.TrainB.EngageEmergencyBrake();
            emergencyEngaged = true;
            bindings.replayRecorder.Mark(VelocityReplayFlags.EmergencyBrake);
            events.PostMessage("Emergency brake applied to both trains.");
            events.RaiseHaptic(VelocityHapticKind.Warning);
            return true;
        }

        public bool RequestWatchReplay()
        {
            if (machine.Current != VelocityGameState.LevelFailed) return false;
            logger?.Replayed();
            return Transition(VelocityGameState.FailureReplay);
        }

        public bool RequestNewChallenge()
        {
            if (machine.Current != VelocityGameState.LevelFailed) return false;
            return Transition(VelocityGameState.VariantTransition);
        }

        public bool RequestReplaySuccess()
        {
            if (machine.Current != VelocityGameState.LevelComplete) return false;
            logger?.Replayed();
            return Transition(VelocityGameState.SuccessReplay);
        }

        public bool RequestSkipReplay()
        {
            if (machine.Current != VelocityGameState.FailureReplay && machine.Current != VelocityGameState.SuccessReplay) return false;
            bindings.ghostReplay.Finish();
            return true;
        }

        public bool RequestNextLevel()
        {
            if (machine.Current != VelocityGameState.LevelComplete) return false;
            int active = Levels.ActiveLevelIndex;
            // A level that needs more successful runs: a new challenge of the same level.
            if (!progress.IsComplete(active)) { StartLevel(active, VelocityVariantReason.Review); return true; }
            int next = active + 1;
            if (next >= Levels.LevelCount) return Transition(VelocityGameState.FinalQuiz);
            StartLevel(next, progress.History(next).seenVariants.Count > 0 ? VelocityVariantReason.Review : VelocityVariantReason.FirstVisit);
            return true;
        }

        /// <summary>Called by the quiz once all three questions are answered.</summary>
        public bool RequestQuizSubmit(int correct)
        {
            if (machine.Current != VelocityGameState.FinalQuiz) return false;
            LastScore = correct;
            lastRoute = VelocityAssessmentRouter.RouteForScore(correct);
            LogQuiz();
            events.RaiseQuizScored(correct);
            return Transition(VelocityGameState.QuizResult);
        }

        public bool RequestQuizRoute()
        {
            if (machine.Current != VelocityGameState.QuizResult) return false;
            if (lastRoute == VelocityAssessmentRoute.TopicComplete) { logger?.End(SessionStatus.Ended); return Transition(VelocityGameState.TopicComplete); }
            int start = router.ApplyRoute(lastRoute, progress);
            bindings.quiz.Hide();
            StartLevel(start, VelocityVariantReason.Review);
            return true;
        }

        public bool RequestNextTopic()
        {
            if (machine.Current != VelocityGameState.TopicComplete) return false;
            nextTopicRequested.Invoke();
            return router.TryLoadNextTopic(nextTopicSceneName);
        }

        public bool RequestPauseToggle()
        {
            if (machine.IsPaused)
            {
                machine.TryResume();
                Time.timeScale = savedTimeScale;
                bindings.pausePanel.Hide();
                events.RaiseStateChanged(VelocityGameState.Paused, machine.Current);
                return true;
            }
            if (!VelocityGameStateMachine.CanPauseFrom(machine.Current)) return false;
            return Transition(VelocityGameState.Paused);
        }
    }
}