using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Lesson flow. Each level has two sub-levels: A (the learner chooses the distance between gates) and B (the
    /// learner chooses the time between markers). Introduction -> choice (Prediction state) -> Ride -> results board
    /// (CheckpointPause -> LevelComplete). After Level 3-B the final check asks exactly three questions, one per level,
    /// built from the learner's own readings; 3/3 next topic, 2/3 Level 2, 0-1/3 Level 1. Every number comes from the
    /// recorder.
    /// </summary>
    public sealed class NumGameFlowController : MonoBehaviour
    {
        [Header("Data")]
        public NumGameConfig config;
        [Header("Systems")]
        public NumInputRouter router;
        public NumCoasterController coaster;
        public NumMotionRecorder recorder;
        public NumTrackPath path;
        public NumVariantSelector selector;
        public NumSceneRouter sceneRouter;
        public NumComfortController comfort;
        public NumRecenterController recenter;
        public NumEqualTimeMarkerPool markers;
        public NumRideFeedback rideFeedback;
        public NumTrackSectionSensor sensor;
        public NumProceduralRideAudio rideAudio;
        [Header("Levels (1, 2, 3)")]
        public NumLevelController[] levels = new NumLevelController[3];
        [Header("UI")]
        public NumInstructionPresenter instruction;
        public NumPredictionConsolePresenter console;
        public NumLevelResultPopup popup;
        public NumFinalQuizPresenter quiz;
        public NumFeedbackPresenter toast;
        public NumCreditsPresenter credits;
        public NumPausePresenter pause;
        public NumCheckpointLabelPresenter labels;
        public NumGatePresenter gates;
        public NumSpeedTimeGraph worldGraph;
        public NumSpeedTimeGraph evidenceGraph;
        public GameObject evidenceGraphPanel;
        public GameObject completionPanel;
        [Tooltip("Decorations shown only while the cart waits (e.g. the parked display train on the climb).")]
        public GameObject[] hideDuringRide = new GameObject[0];

        NumSessionProgress progress;
        NumProgressRepository repository;
        NumFinalAssessmentController assessment;
        NumQuestionDefinition choiceQuestion;
        int choiceIndex = -1;
        int quizSeed = 1234;
        bool userPaused;
        readonly List<NumSubLevelResult> results = new List<NumSubLevelResult>();

        public NumGameState State { get; private set; } = NumGameState.Boot;
        public int CurrentLevel { get; private set; } = 1;
        public NumMeasureMode CurrentMode { get; private set; } = NumMeasureMode.Distance;
        public float CurrentSpacing { get; private set; }
        public NumLevelController Level => levels[Mathf.Clamp(CurrentLevel - 1, 0, levels.Length - 1)];
        public NumLevelVariant CurrentVariant { get; private set; }
        public NumLevelVariant RideVariant { get; private set; }
        public NumSessionProgress Progress => progress;
        public NumFinalAssessmentController Assessment => assessment;
        public IReadOnlyList<NumSubLevelResult> Results => results;
        public NumSubLevelResult LastSubLevel => results.Count > 0 ? results[results.Count - 1] : null;
        public NumRouteDestination? LastRoute { get; private set; }
        public bool CompletionShown { get; private set; }
        public int IllegalTransitionAttempts { get; private set; }
        public int CommandCount { get; private set; }
        public NumInteractionCommand LastCommand { get; private set; }
        public bool UserPaused => userPaused;
        /// <summary>True while the cart is being moved to another course behind the fade; START is ignored meanwhile.</summary>
        public bool Relocating { get; private set; }

        public event Action<NumGameState> StateChanged;
        public event Action LessonCompleted;

        public bool TryTransition(NumGameState to)
        {
            if (!NumGameStateRules.CanTransition(State, to))
            {
                IllegalTransitionAttempts++;
                Debug.LogWarning($"[Non-Uniform Motion] illegal transition {State} -> {to}");
                return false;
            }
            State = to;
            StateChanged?.Invoke(to);
            return true;
        }

        public void Initialize(NumSessionProgress loaded, NumProgressRepository repo, int seed)
        {
            progress = loaded ?? new NumSessionProgress();
            repository = repo;
            quizSeed = seed;
            if (selector != null) selector.SetSeed(seed);
            if (router != null) router.Command += HandleCommand;
            if (coaster != null) coaster.Finished += OnRideFinished;
            if (markers != null) markers.enabled = false; // sub-level B places its own time markers
            if (pause != null)
            {
                pause.ResumeRequested += () => SetPaused(false);
                pause.RecenterRequested += () => DoRecenter();
                pause.CreditsRequested += () => { if (credits != null) credits.Toggle(); };
                pause.EmergencyRequested += EmergencyStop;
            }
            if (instruction != null)
            {
                if (instruction.startButton != null) instruction.startButton.Pressed += () => { if (State == NumGameState.Introduction) BeginChoice(); };
                if (instruction.recenterButton != null) instruction.recenterButton.Pressed += DoRecenter;
                if (instruction.comfortButton != null) instruction.comfortButton.Pressed += () => TogglePausePanel();
                if (instruction.creditsButton != null) instruction.creditsButton.Pressed += () => { if (credits != null) credits.Toggle(); };
            }
            if (sceneRouter != null && config != null) sceneRouter.nextTopicSceneName = config.nextTopicSceneName;
            HideAllPanels();
        }

        void OnDestroy()
        {
            if (router != null) router.Command -= HandleCommand;
            if (coaster != null) coaster.Finished -= OnRideFinished;
        }

        void HideAllPanels()
        {
            if (console != null) console.Hide();
            if (popup != null) popup.Hide();
            if (quiz != null) quiz.Hide();
            if (credits != null) credits.Hide();
            if (pause != null) pause.Hide();
            if (toast != null) toast.Hide();
            if (completionPanel != null) completionPanel.SetActive(false);
            if (instruction != null) instruction.HideIntro();
        }

        void Save() { repository?.Save(progress); }

        void SetZoneArrows(bool on)
        {
            foreach (var l in levels)
                if (l != null && l.levelRoot != null)
                    foreach (Transform c in l.levelRoot.transform) if (c.name.StartsWith("ZoneArrow_")) c.gameObject.SetActive(on);
        }

        public string SectionName(string id)
        {
            if (string.IsNullOrEmpty(id)) return "track";
            if (id == NumRideSimulation.LiftSectionId) return Level != null && Level.path != null && Level.path.FindSection(id) != null ? Level.path.FindSection(id).displayName.Split('(')[0].Trim().ToLowerInvariant() : "lift";
            var s = Level != null && Level.path != null ? Level.path.FindSection(id) : null;
            return s != null ? s.displayName.Split('(')[0].Trim().ToLowerInvariant() : id;
        }

        // ---------------------------------------------------------------- levels and sub-levels

        public void StartLesson() { EnterLevel(1, NumMeasureMode.Distance, null, true); }

        /// <summary>Opens a sub-level introduction. A null variant selects one (the canonical one first, else unseen).</summary>
        public void EnterLevel(int level, NumMeasureMode mode, NumLevelVariant variant, bool first)
        {
            bool firstEntry = State == NumGameState.Boot;
            if (firstEntry) TryTransition(NumGameState.Introduction);
            else if (!TryTransition(NumGameState.Introduction)) return;
            CurrentLevel = Mathf.Clamp(level, 1, 3);
            CurrentMode = mode;
            progress.level = CurrentLevel;
            var def = config.Level(CurrentLevel);
            CurrentVariant = variant != null ? variant : (first ? selector.SelectFirst(def, progress) : selector.Select(def, progress));
            Save();
            for (int i = 0; i < levels.Length; i++)
                if (levels[i] != null && levels[i].levelRoot != null) levels[i].levelRoot.SetActive(i == CurrentLevel - 1);
            var lc = Level;
            lc.Prepare(CurrentVariant);
            HideAllPanels();
            userPaused = false;
            float start = lc.RideStart;
            bool relocate = coaster.path != lc.path || Mathf.Abs(coaster.VisualDistance - start) > 0.5f;
            Action place = () =>
            {
                coaster.path = lc.path;
                if (sensor != null) sensor.path = lc.path;
                if (labels != null) labels.path = lc.path;
                coaster.PlaceAt(start);
                recorder.ResetRecording(CurrentVariant.variantId);
                var f = lc.path.Evaluate(start);
                recorder.SetCurrent(new NumMotionSample { time = 0f, distance = start, speed = 0f, tangent = f.tangent, position = f.position, sectionId = "", variantId = CurrentVariant.variantId });
                if (gates != null) gates.Clear();
                if (labels != null) labels.Configure(CurrentVariant.checkpoints);
                if (worldGraph != null) worldGraph.Clear();
                if (evidenceGraph != null) evidenceGraph.Clear();
                Relocating = false;
            };
            Relocating = true;
            if (relocate && !firstEntry && comfort != null && comfort.isActiveAndEnabled && Application.isPlaying) comfort.FadeThrough(place); else place();
            string setup = $"Level {CurrentLevel} of 3  \u2022  Sub-level {NumLevelController.SubLevelLetter(mode)} of 2  \u2022  Track setup: <b>{CurrentVariant.setupName}</b>";
            if (instruction != null) instruction.ShowIntroText(lc.SubLevelTitle(mode), lc.Objective(mode), setup, CurrentLevel, router != null && router.XRActive);
            foreach (var g in hideDuringRide) if (g != null) g.SetActive(CurrentLevel == 2);
            SetZoneArrows(true);
        }

        /// <summary>The learner chooses the gate distance (A) or marker time (B).</summary>
        public void BeginChoice()
        {
            if (Relocating || !TryTransition(NumGameState.Prediction)) return;
            if (instruction != null) instruction.HideIntro();
            var options = CurrentMode == NumMeasureMode.Distance ? NumGapAnalysis.DistanceChoices : NumGapAnalysis.TimeChoices;
            choiceQuestion = new NumQuestionDefinition { id = "choice", prompt = Level.ChoicePrompt(CurrentMode), explanation = "" };
            foreach (var v in options) choiceQuestion.choices.Add(new NumAnswerChoice(NumLevelController.ChoiceLabel(CurrentMode, v), false));
            choiceIndex = -1;
            console.Show($"LEVEL {CurrentLevel} \u2022 SUB-LEVEL {NumLevelController.SubLevelLetter(CurrentMode)}", choiceQuestion,
                CurrentMode == NumMeasureMode.Distance ? "Gates are built at equal distances along the measured part of the ride." : "Markers drop at equal times while the cart rides the measured part.",
                false, idx => choiceIndex = idx, BeginRide);
        }

        public void BeginRide()
        {
            if (choiceIndex < 0) return;
            if (!TryTransition(NumGameState.Ride)) return;
            console.Hide();
            var options = CurrentMode == NumMeasureMode.Distance ? NumGapAnalysis.DistanceChoices : NumGapAnalysis.TimeChoices;
            CurrentSpacing = options[Mathf.Clamp(choiceIndex, 0, options.Length - 1)];
            var lc = Level;
            if (CurrentMode == NumMeasureMode.Distance)
            {
                var dists = NumGapAnalysis.GateDistances(lc.MeasureStart, lc.MeasureEnd, CurrentSpacing);
                RideVariant = NumGapAnalysis.WithGates(CurrentVariant, dists);
                if (gates != null) gates.ConfigureDistance(lc.path, dists, CurrentSpacing);
            }
            else
            {
                RideVariant = CurrentVariant;
                if (gates != null) gates.ConfigureTime(lc.path, CurrentSpacing, lc.MeasureStart, lc.MeasureEnd);
            }
            if (comfort != null) comfort.Apply();
            float k = coaster.timeScale;
            float duration = CurrentVariant.measuredDuration > 0f ? CurrentVariant.measuredDuration / k : 30f;
            float vmax = CurrentVariant.measuredMaxSpeed > 0f ? CurrentVariant.measuredMaxSpeed * k : 20f;
            if (worldGraph != null) worldGraph.BeginAttempt(duration, vmax);
            if (evidenceGraph != null) evidenceGraph.BeginAttempt(duration, vmax);
            foreach (var g in hideDuringRide) if (g != null) g.SetActive(false);
            SetZoneArrows(false);
            coaster.Begin(RideVariant, lc.RideStart, lc.RideEnd, lc.StartSpeed, lc.HoldAtEnd, -1f);
            if (instruction != null) instruction.SetObjective(lc.SubLevelTitle(CurrentMode), CurrentMode == NumMeasureMode.Distance ? $"Gates every {CurrentSpacing:0} m: watch the time for each gap." : $"A marker every {CurrentSpacing:0} s: watch the distance for each gap.");
            if (rideAudio != null) rideAudio.PlayConfirm();
        }

        void OnRideFinished(bool completed)
        {
            if (State != NumGameState.Ride) return;
            if (!completed)
            {
                if (toast != null) toast.Show("Ride stopped safely. Choose again when you are ready.", 4f);
                EnterLevel(CurrentLevel, CurrentMode, CurrentVariant, false);
                return;
            }
            TryTransition(NumGameState.CheckpointPause);
            SetZoneArrows(true);
            if (labels != null) { labels.RevealSubtitles(); labels.ShowAllOpaque(); }
            var intervals = NumVelocityAnalyzer.Segment(recorder.SampleList, 0.3f, config.physics.directionRateTolerance, config.physics.minimumInterval);
            Func<string, string> word = id => id == "descent" || id == "plunge" || id == "drop" ? "downhill" : (id == "climb" || id == "crest" || id == "rise" || id == "hill" || id == "tophat") ? "uphill" : id == "brake" || id == NumRideSimulation.HoldSectionId ? "brake" : id == NumFinalQuestionBuilder.SteadySection ? "steady" : "";
            if (worldGraph != null) worldGraph.ShowEvidenceCallouts(intervals, word);
            if (evidenceGraph != null) evidenceGraph.ShowEvidenceCallouts(intervals, word);
            var lc = Level;
            var r = new NumSubLevelResult { level = CurrentLevel, mode = CurrentMode, spacing = CurrentSpacing, variantId = CurrentVariant.variantId, duration = recorder.Current.time };
            r.rows = CurrentMode == NumMeasureMode.Distance
                ? NumGapAnalysis.DistanceRows(recorder.CheckpointList)
                : NumGapAnalysis.TimeRows(recorder.SampleList, CurrentSpacing, lc.MeasureStart, lc.MeasureEnd);
            results.Add(r);
            TryTransition(NumGameState.LevelComplete);
            if (rideAudio != null) rideAudio.PlayConfirm();
            string title = $"LEVEL {CurrentLevel}-{NumLevelController.SubLevelLetter(CurrentMode)} RESULTS";
            string body = (CurrentMode == NumMeasureMode.Distance ? "<color=#FFC928><b>Equal distances \u2192 how long did each take?</b></color>\n" : "<color=#FFC928><b>Equal times \u2192 how far did each go?</b></color>\n") + NumGapAnalysis.RowsText(r, SectionName);
            string values = NumGapAnalysis.SummaryText(r, SectionName) + "\n\n<color=#3FD8F0><b>Checkpoint speeds</b></color>\n" + KeyReadings();
            string next; Color nextColor = new Color(0.18f, 0.66f, 0.3f); Action nextAction;
            if (CurrentMode == NumMeasureMode.Distance) { next = "NEXT: SUB-LEVEL B"; nextAction = () => EnterLevel(CurrentLevel, NumMeasureMode.Time, CurrentVariant, false); }
            else if (CurrentLevel < 3) { next = "NEXT LEVEL"; nextAction = () => EnterLevel(CurrentLevel + 1, NumMeasureMode.Distance, null, true); }
            else { next = "FINAL CHECK"; nextAction = StartFinalQuiz; }
            popup.ShowInfo(title, body, values, next, nextColor, nextAction, CurrentMode == NumMeasureMode.Distance ? "RIDE AGAIN (OTHER DISTANCE)" : "RIDE AGAIN (OTHER TIME)",
                () => EnterLevel(CurrentLevel, CurrentMode, CurrentVariant, false));
        }

        string KeyReadings()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var c in recorder.Checkpoints)
                if (!NumGapAnalysis.IsGate(c.checkpointId)) sb.Append(c.title).Append(": <b>").Append(NumAnswerEvaluator.FormatSpeed(c.Speed)).Append("</b>\n");
            return sb.ToString().TrimEnd();
        }

        // ---------------------------------------------------------------- final assessment

        public List<NumQuestionDefinition> FinalQuestions()
        {
            return NumFinalQuestionBuilder.Build(results, config.finalQuestions, SectionName);
        }

        public void StartFinalQuiz()
        {
            if (!TryTransition(NumGameState.FinalQuiz)) return;
            HideAllPanels();
            if (evidenceGraphPanel != null) evidenceGraphPanel.SetActive(false);
            assessment = new NumFinalAssessmentController(FinalQuestions(), quizSeed + results.Count);
            ShowQuizQuestion();
        }

        void ShowQuizQuestion()
        {
            if (assessment.Finished) { FinishQuiz(); return; }
            quiz.ShowQuestion(assessment.Index, assessment.Count, assessment.Current, idx => assessment.Submit(idx), () => { assessment.Advance(); ShowQuizQuestion(); });
        }

        void FinishQuiz()
        {
            int score = assessment.Score;
            progress.finalScore = score;
            var route = NumSceneRouter.Route(score);
            LastRoute = route;
            Save();
            if (route == NumRouteDestination.NextTopic)
            {
                progress.completed = true;
                Save();
                TryTransition(NumGameState.Transition);
                bool loading = sceneRouter != null && sceneRouter.NextTopicAvailable;
                quiz.ShowResult(score, loading ? "Excellent! 3 out of 3. Loading the next topic..." : "Excellent! 3 out of 3. You measured and explained non-uniform motion.\n<size=80%>(The next topic scene is configurable in NUM_GameConfig.)</size>",
                    "PLAY AGAIN", () => { results.Clear(); EnterLevel(1, NumMeasureMode.Distance, null, false); });
                CompletionShown = !loading;
                if (completionPanel != null) completionPanel.SetActive(!loading);
                LessonCompleted?.Invoke();
                if (sceneRouter != null) sceneRouter.GoToNextTopic();
            }
            else if (route == NumRouteDestination.RestartLevel2)
                quiz.ShowResult(score, "2 out of 3. Let's ride Level 2 again on a new track setup, then take the final check again.", "GO TO LEVEL 2",
                    () => { quiz.Hide(); EnterLevel(2, NumMeasureMode.Distance, null, false); });
            else
                quiz.ShowResult(score, score + " out of 3. Let's start again from Level 1 on a new track setup.", "GO TO LEVEL 1",
                    () => { quiz.Hide(); EnterLevel(1, NumMeasureMode.Distance, null, false); });
        }

        // ---------------------------------------------------------------- commands

        public void HandleCommand(NumInteractionCommand c)
        {
            CommandCount++;
            LastCommand = c;
            switch (c)
            {
                case NumInteractionCommand.StartConfirm:
                    if (pause != null && pause.Visible) { SetPaused(false); break; }
                    if (State == NumGameState.Introduction) { BeginChoice(); break; }
                    if (console != null && console.AwaitingContinue) { console.Continue(); break; }
                    if (popup != null && popup.Visible) { popup.PressPrimary(); break; }
                    if (quiz != null && quiz.AwaitingNext) { quiz.Next(); break; }
                    break;
                case NumInteractionCommand.Answer1:
                case NumInteractionCommand.Answer2:
                case NumInteractionCommand.Answer3:
                case NumInteractionCommand.Answer4:
                    int i = c - NumInteractionCommand.Answer1;
                    if (console != null && console.AwaitingAnswer) console.Select(i);
                    else if (quiz != null && quiz.AwaitingAnswer) quiz.Select(i);
                    break;
                case NumInteractionCommand.Pause:
                case NumInteractionCommand.ComfortMenu:
                    TogglePausePanel();
                    break;
                case NumInteractionCommand.Recenter:
                    DoRecenter();
                    break;
                case NumInteractionCommand.ToggleGraph:
                    if (evidenceGraphPanel != null) evidenceGraphPanel.SetActive(!evidenceGraphPanel.activeSelf);
                    break;
                case NumInteractionCommand.TagSpeedingUp:
                case NumInteractionCommand.TagSlowingDown:
                case NumInteractionCommand.TagSameSpeedTurning:
                    Tag(c);
                    break;
                case NumInteractionCommand.EmergencyStop:
                    EmergencyStop();
                    break;
            }
        }

        void TogglePausePanel()
        {
            if (pause == null) return;
            SetPaused(!pause.Visible);
        }

        public void SetPaused(bool paused)
        {
            userPaused = paused;
            if (pause != null) { if (paused) pause.Show(State == NumGameState.Ride); else pause.Hide(); }
            if (coaster != null) coaster.SetUserPaused(paused);
        }

        void DoRecenter()
        {
            if (recenter != null) recenter.Recenter(router != null && router.XRActive);
            if (toast != null) toast.Show("View recentred.", 1.5f);
        }

        void EmergencyStop()
        {
            if (State != NumGameState.Ride) return;
            SetPaused(false);
            coaster.EmergencyStop();
            if (toast != null) toast.Show("EMERGENCY STOP - easing to a halt.", 3f);
        }

        void Tag(NumInteractionCommand c)
        {
            if (State != NumGameState.Ride || toast == null) return;
            float a = recorder.Current.longitudinalAcceleration;
            bool ok = c == NumInteractionCommand.TagSpeedingUp ? a > 0.3f : c == NumInteractionCommand.TagSlowingDown ? a < -0.3f : Mathf.Abs(a) <= 0.6f;
            string name = c == NumInteractionCommand.TagSpeedingUp ? "SPEEDING UP" : c == NumInteractionCommand.TagSlowingDown ? "SLOWING DOWN" : "ABOUT CONSTANT SPEED";
            toast.Show((ok ? "\u2714 Matches the data: " : "\u2716 Check the data: ") + name + $"  (a = {a:+0.00;\u22120.00} m/s\u00B2)", 3f);
        }
    }
}