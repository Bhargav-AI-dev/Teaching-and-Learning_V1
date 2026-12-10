using System;
using System.Collections.Generic;
using TeachingAndLearning.StudentData;
using UnityEngine;
using S = TeachingAndLearning.NonUniformMotionVR.SkyBridgeGameState;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// The sole owner of progression (§13): briefing, checkpoints, repairs, crossings, interval evidence, collapse
    /// and recovery, level completion, the final check and routing. The motion clock advances only while crossing;
    /// every UI step, repair, build, fall and pause is outside measured time. Pause is orthogonal and never touches
    /// Time.timeScale. Attempt ids guard against late events from an earlier attempt.
    /// </summary>
    public sealed class SkyBridgeGameFlow : MonoBehaviour
    {
        public SkyBridgeSceneBindings bindings;


        SkyBridgeSceneBindings b;
        SkyBridgeSettings settings;
        SkyBridgeSessionProgress progress;
        readonly SkyBridgeSimulationClock clock = new SkyBridgeSimulationClock();
        readonly SkyBridgeRepairController repair = new SkyBridgeRepairController();
        readonly SkyBridgeIntervalRecorder recorder = new SkyBridgeIntervalRecorder();
        SkyBridgeRecoveryQuestionController recovery;
        SkyBridgeFinalQuizController finalQuiz;
        SkyBridgePlanLoader.ActivePlan plan;
        ModuleSessionLogger logger;

        int levelIndex, segmentIndex, attemptId;
        float timer;
        System.Random choiceRandom = new System.Random(1);
        double[] choices;
        int choiceCorrect = -1, lastChoice = -1;
        bool collapseFading, bridgeBroke, focusShown, helpShown;
        float fallSpeed, fallDrop;
        SkyBridgeComfortMode crossingMode;
        SkyBridgeRepairResult lastFailure;
        SkyBridgeRoute lastRoute;
        string pauseReason = "";

        public S State { get; private set; } = S.Boot;
        public bool Paused { get; private set; }
        public bool Initialized => progress != null;
        public int LevelIndex => levelIndex;
        public int SegmentIndex => segmentIndex;
        public int AttemptId => attemptId;
        public SkyBridgeSessionProgress Progress => progress;
        public SkyBridgeSimulationClock Clock => clock;
        public SkyBridgeIntervalRecorder Recorder => recorder;
        public SkyBridgeLevelDirector Director => b != null ? b.director : null;
        public SkyBridgeFinalQuizController FinalQuiz => finalQuiz;
        public SkyBridgeRecoveryQuestionController Recovery => recovery;
        public SkyBridgeRepairResult LastFailure => lastFailure;
        public SkyBridgeRoute LastRoute => lastRoute;
        public int CompletedLevelPopups { get; private set; }
        public int FailureEvents { get; private set; }
        public double RouteX => b != null && b.traversal != null ? b.traversal.RouteX : 0;

        public event Action<S, S> StateChanged;
        public event Action<SkyBridgeRepairResult> RepairJudged;

        // ------------------------------------------------------------------ setup

        public void Initialize(RosterEntry student, int seed)
        {
            b = bindings;
            settings = b.settings;
            progress = new SkyBridgeSessionProgress(b.levels, seed)
            {
                comfortMode = settings.comfortMode,
                fallEffect = settings.fallEffect,
                haptics = settings.haptics,
            };
            recovery = new SkyBridgeRecoveryQuestionController(b.recoveryQuestions, seed + 31);
            finalQuiz = new SkyBridgeFinalQuizController(b.finalQuestions, seed + 97);
            repair.Tolerance = settings.answerTolerance;
            repair.MaxChars = settings.maxEntryChars;
            choiceRandom = new System.Random(seed + 53);
            b.haptics.enabledByUser = progress.haptics;
            plan = SkyBridgePlanLoader.Load(student, b.levels);
            if (plan != null)
                for (int i = 0; i < SkyBridgeSessionProgress.LevelCount; i++)
                    if (progress.decks[i] != null) progress.decks[i].SetPlannedOrder(plan.variants[i]);
            logger = ModuleSessionLogger.Begin(SkyBridgePlanLoader.ModuleKey, student, plan != null ? plan.planId : null, 0);
            Subscribe(true);
            HideAllPanels();
            b.replay.Stop();
            b.traversal.ShowMarker(false);
            b.collapse.ResetAll();
            b.routeBuilder.pool.HideAll();
            b.traversal.SetRoutePosition(0);
        }

        void OnDestroy()
        {
            if (b != null) Subscribe(false);
            logger?.End(SessionStatus.Incomplete);
        }

        void OnApplicationQuit() { logger?.End(SessionStatus.Incomplete); }

        void Subscribe(bool on)
        {
            if (on)
            {
                b.input.Gate = Allows;
                b.input.Command += HandleCommand;
                b.hud.PausePressed += TogglePause;
                b.message.PrimaryPressed += OnMessagePrimary;
                b.message.SecondaryPressed += OnMessageSecondary;
                b.briefing.StartPressed += OnBriefingStart;
                b.briefing.EarnLifePressed += OnBriefingEarnLife;
                b.briefing.HelpPressed += OnHelp;
                b.briefing.ComfortPressed += OnToggleComfort;
                b.formula.choices.Submitted += OnChoiceSubmit;
                b.formula.choices.Picked += OnPick;
                b.formula.HelpOpened += OnFormulaHelp;
                b.levelComplete.ReplayPressed += OnReplay;
                b.levelComplete.NextPressed += OnLevelNext;
                b.failure.UseLifePressed += OnUseLife;
                b.failure.EarnLifePressed += OnFailureEarnLife;
                b.failure.RestartPressed += OnRestartLevel;
                b.question.SubmitPressed += OnQuestionSubmit;
                b.question.ContinuePressed += OnQuestionContinue;
                b.quiz.OptionPicked += OnQuizOption;
                b.quiz.QuestionShown += OnQuizQuestionShown;
                b.quiz.SubmitPressed += OnQuizSubmit;
                b.quiz.ContinuePressed += OnQuizContinue;
                b.pause.ResumePressed += TogglePause;
                b.pause.ComfortPressed += OnToggleComfort;
                b.pause.HapticsPressed += OnToggleHaptics;
                b.pause.FallPressed += OnToggleFall;
                b.pause.RestartPressed += OnRestartLevel;
                progress.lives.Changed += RefreshLives;
            }
            else
            {
                b.input.Gate = null;
                b.input.Command -= HandleCommand;
                b.hud.PausePressed -= TogglePause;
                b.message.PrimaryPressed -= OnMessagePrimary;
                b.message.SecondaryPressed -= OnMessageSecondary;
                b.briefing.StartPressed -= OnBriefingStart;
                b.briefing.EarnLifePressed -= OnBriefingEarnLife;
                b.briefing.HelpPressed -= OnHelp;
                b.briefing.ComfortPressed -= OnToggleComfort;
                b.formula.choices.Submitted -= OnChoiceSubmit;
                b.formula.choices.Picked -= OnPick;
                b.formula.HelpOpened -= OnFormulaHelp;
                b.levelComplete.ReplayPressed -= OnReplay;
                b.levelComplete.NextPressed -= OnLevelNext;
                b.failure.UseLifePressed -= OnUseLife;
                b.failure.EarnLifePressed -= OnFailureEarnLife;
                b.failure.RestartPressed -= OnRestartLevel;
                b.question.SubmitPressed -= OnQuestionSubmit;
                b.question.ContinuePressed -= OnQuestionContinue;
                b.quiz.OptionPicked -= OnQuizOption;
                b.quiz.QuestionShown -= OnQuizQuestionShown;
                b.quiz.SubmitPressed -= OnQuizSubmit;
                b.quiz.ContinuePressed -= OnQuizContinue;
                b.pause.ResumePressed -= TogglePause;
                b.pause.ComfortPressed -= OnToggleComfort;
                b.pause.HapticsPressed -= OnToggleHaptics;
                b.pause.FallPressed -= OnToggleFall;
                b.pause.RestartPressed -= OnRestartLevel;
                if (progress != null) progress.lives.Changed -= RefreshLives;
            }
        }

        bool Go(S to)
        {
            if (!SkyBridgeStateTransitions.IsAllowed(State, to))
            {
                Debug.LogError("[Sky Bridge] refused transition " + State + " -> " + to);
                return false;
            }
            var from = State;
            State = to;
            StateChanged?.Invoke(from, to);
            return true;
        }

        void HideAllPanels()
        {
            b.message.Hide(); b.briefing.Hide(); b.formula.Hide(); b.levelComplete.Hide(); b.failure.Hide();
            b.question.Hide(); b.quiz.Hide(); b.pause.Hide();
        }

        SkyBridgeLevelDefinition Level => b.levels[levelIndex];

        // ------------------------------------------------------------------ intro and level start

        public void StartLesson()
        {
            if (!Go(S.Intro)) return;
            b.hud.Show();
            b.message.Show("SKY BRIDGE – NON-UNIFORM MOTION",
                "You are the traveller. Cross a broken bridge in the sky to reach the portal.\n\n" +
                "At each gap, read the average speed and the crossing time, work out the missing length with <b>d = v × t</b>, " +
                "pick the right one of three lengths and build the link. A wrong length collapses the whole bridge!\n\n" +
                "You cross every span by yourself. Each span lasts the same time: watch how far you travel in each one.\n\n" +
                "<size=80%><color=#A9B8D6>Point with either controller and pull the trigger to press buttons. A/X confirms, B/Y shows help, Menu pauses.</color></size>",
                "Begin");
        }

        /// <summary>Starts a level: optionally a new level session (both hearts locked), then a fresh variant.</summary>
        void BeginLevel(int level, bool newSession)
        {
            levelIndex = level;
            if (newSession)
            {
                progress.StartLevelSession(level);
                recovery.NewSession(Level.preferredRecoveryQuestions);
            }
            if (!Go(S.VariantReset)) return;
            ResetVariant();
            if (State != S.VariantReset) return;   // no valid variant: an error message is showing
            Go(S.LevelBriefing);
            ShowBriefing();
        }

        void ResetVariant()
        {
            HideAllPanels();
            b.replay.Stop();
            b.traversal.ShowMarker(false);
            b.traversal.SetDrop(0f);
            b.fallFx.Stop();
            b.comfort.SetVignette(0f);
            if (b.portalGlow != null) b.portalGlow.enabled = false;
            var deck = progress.decks[levelIndex];
            List<string> errors = null;
            for (int tries = 0; tries < deck.Ids.Count; tries++)
            {
                var variant = Level.Variant(deck.Next());
                errors = b.director.Apply(Level, variant, settings.maxSpeed);
                if (errors.Count == 0) break;
            }
            if (errors == null || errors.Count > 0)
            {
                b.message.Show("LEVEL DATA INVALID", "This level's bridge data failed validation and cannot be played:\n" + string.Join("\n", errors ?? new List<string>()), null);
                return;
            }
            attemptId = progress.NextAttempt();
            clock.Reset();
            clock.Resume();
            recorder.Clear();
            repair.Cancel();
            segmentIndex = 0;
            collapseFading = false;
            helpShown = false;
            if (Math.Abs(b.traversal.RouteX) > 0.5)
            {
                // a cut back to the start line: from black, never a visible jump
                b.comfort.Blackout();
                b.comfort.FadeTo(0f, settings.fadeSeconds * 1.5f);
            }
            b.traversal.SetRoutePosition(0);
            logger?.LevelStarted();
        }

        void ShowBriefing()
        {
            var l = Level;
            var v = b.director.Variant;
            focusShown = plan != null && plan.focusTip[levelIndex] && !string.IsNullOrEmpty(l.focusTip);
            string text = l.objective + "\n\n<color=#FFCC4D>Target: " + SkyBridgeMath.Format(l.targetDistance) + " m in " + SkyBridgeMath.Format(l.targetTime) +
                          " s of motion   •   Missing links: " + l.fixCount + "   •   Bridge colour: " + v.accentName + "</color>\n\n" +
                          "<size=85%>Motion time counts only while you move. The clock is paused while you calculate and build.\n" +
                          "Each span is a simple model: constant speed inside a span, different speeds in different spans.</size>";
            if (focusShown) text += "\n\n<color=#7FE0FF>Focus: " + l.focusTip + "</color>";
            if (focusShown) logger?.HintShown(false, l.focusTip);
            b.briefing.Show("LEVEL " + l.levelNumber + " – " + l.title.ToUpperInvariant(), text, progress.lives,
                progress.lives.NextLockedSlot >= 0, !string.IsNullOrEmpty(l.workedExample), progress.comfortMode);
        }

        // ------------------------------------------------------------------ UI handlers (public for tests)

        public void OnMessagePrimary()
        {
            switch (State)
            {
                case S.Intro: b.message.Hide(); BeginLevel(0, true); break;
                case S.ReadyToCross: OnCross(); break;
                case S.LevelBriefing: b.message.Hide(); ShowBriefing(); break;   // closes the worked example
                case S.TopicComplete: b.nextTopic.Request(settings.nextSceneName); ShowTopicComplete(); break;
            }
        }

        public void OnMessageSecondary() { }

        public void OnBriefingStart()
        {
            if (State != S.LevelBriefing || Paused) return;
            b.briefing.Hide();
            b.message.Hide();
            if (!Go(S.AtCheckpoint)) return;
            ProcessCheckpoint();
        }

        public void OnHelp()
        {
            if (State != S.LevelBriefing || string.IsNullOrEmpty(Level.workedExample)) return;
            b.briefing.Hide();
            b.message.Show("WORKED EXAMPLE (NOT ASSESSED)", Level.workedExample, "Back to briefing");
            logger?.HintShown(true, "worked example");
        }

        void OnFormulaHelp() { if (!helpShown) { helpShown = true; logger?.HintShown(true, "formula help"); } }

        void ProcessCheckpoint()
        {
            var seg = b.director.Segments[segmentIndex];
            if (seg.Missing && !b.director.Repaired[segmentIndex])
            {
                if (!Go(S.RepairInput)) return;
                repair.Begin(seg, b.director.Variant.variantId, attemptId);
                choices = SkyBridgeChoiceGenerator.Make(seg, choiceRandom, out choiceCorrect);
                b.formula.Show(seg, Level.fixCount, choices);
                b.audioFx.Play(SkyBridgeSound.Confirm);
            }
            else
            {
                if (!Go(S.ReadyToCross)) return;
                timer = 0f;   // crosses on its own after a short beat
                b.hud.Toast("Intact span " + (segmentIndex + 1) + ": crossing…", 1.5f, SkyBridgeTheme.Muted);
            }
        }

        /// <summary>The three choices of the current repair (display order) and which one is correct (tests only).</summary>
        public double[] Choices => choices;
        public int CorrectChoice => choiceCorrect;

        /// <summary>A choice from the panel (index into Choices).</summary>
        public void OnChoiceSubmit(int index)
        {
            if (choices == null || index < 0 || index >= choices.Length) return;
            OnRepairSubmit(choices[index], index);
        }

        void OnRepairSubmit(double value, int choiceIndex)
        {
            if (State != S.RepairInput || Paused) return;
            var result = repair.SubmitValue(value, attemptId);
            if (result == null) return;   // stale or duplicate: no submission
            lastChoice = choiceIndex;
            RepairJudged?.Invoke(result);
            if (result.correct)
            {
                b.formula.Hide();
                if (!Go(S.Building)) return;
                b.director.Span(segmentIndex).SetState(SkyBridgeSpanState.Assembling);
                timer = 0f;
                b.audioFx.Play(SkyBridgeSound.Build);
                Pulse(0.3f, 0.08f);
                b.hud.Toast("Correct: " + SkyBridgeMath.Format(result.required) + " m. Building the link…", 2.5f, SkyBridgeTheme.Good);
            }
            else
            {
                lastFailure = result;
                FailureEvents++;
                b.formula.Hide();
                BeginCollapse();
            }
        }

        void OnPick() { b.audioFx.Play(SkyBridgeSound.Key); logger?.Edited(); }

        public void OnCross()
        {
            if (State != S.ReadyToCross || Paused) return;
            b.message.Hide();
            var seg = b.director.Segments[segmentIndex];
            crossingMode = progress.comfortMode;
            clock.RunUntil(seg.tEnd);
            if (!Go(S.Traversing)) return;
            if (crossingMode == SkyBridgeComfortMode.GuidedCrossing) b.comfort.SetVignette(settings.vignetteStrength);
            else b.traversal.ShowMarker(true, seg.xStart);
            Pulse(0.15f, 0.05f);
        }

        // ------------------------------------------------------------------ frame update

        void Update()
        {
            if (b == null) return;
            float real = Time.unscaledDeltaTime;
            b.comfort.Tick(real);
            float dt = Paused ? 0f : Time.deltaTime;
            switch (State)
            {
                case S.Building: TickBuilding(dt); break;
                case S.ReadyToCross:
                    // no Cross button: the crossing starts by itself after a short beat
                    timer += dt;
                    if (timer >= settings.autoCrossDelay) OnCross();
                    break;
                case S.Traversing: TickTraversal(dt); break;
                case S.IntervalEvidence:
                    if (b.comfort.Fading) break;
                    timer += dt;
                    if (timer >= settings.intervalStripSeconds) AfterInterval();
                    break;
                case S.Collapse: TickCollapse(real); break;
                case S.ReplayEvidence:
                    b.replay.Tick(dt);
                    if (!b.replay.Playing) EndReplay();
                    break;
            }
            RefreshHud();
        }

        /// <summary>Planks drop in one after another from the safe edge; each landing knocks, sparks and ticks the controllers.</summary>
        void TickBuilding(float dt)
        {
            timer += dt;
            var span = b.director.Span(segmentIndex);
            // long spans lay their planks faster so every link builds in about the same short time
            float interval = Mathf.Min(settings.plankInterval, settings.maxBuildSeconds / Mathf.Max(1, span.PlankCount));
            int landed = span.TickBuild(timer, interval, settings.plankDropSeconds, out bool done, out Vector3 at);
            if (landed > 0)
            {
                b.audioFx.Play(SkyBridgeSound.Plank);
                Pulse(0.12f, 0.02f);
                if (b.buildSparks != null)
                {
                    var p = new ParticleSystem.EmitParams
                    {
                        position = b.routeBuilder.laneOrigin.TransformPoint(at + Vector3.up * 0.06f),
                        startColor = b.director.Variant.accent,
                        applyShapeToPosition = true,
                    };
                    b.buildSparks.Emit(p, 5);
                }
            }
            if (!done) return;
            span.SetState(SkyBridgeSpanState.Intact);   // collider on only now, at the exact analytical extent
            b.director.Repaired[segmentIndex] = true;
            b.audioFx.Play(SkyBridgeSound.Success);
            if (!Go(S.ReadyToCross)) return;
            timer = 0f;
            b.hud.Toast("Link built! Crossing at " + SkyBridgeMath.Format(b.director.Segments[segmentIndex].speed) + " m/s…", 2f, SkyBridgeTheme.Good);
        }

        void TickTraversal(float dt)
        {
            var seg = b.director.Segments[segmentIndex];
            bool reached = clock.Tick(dt);
            double x = b.director.Model.PositionAt(clock.Time);
            if (crossingMode == SkyBridgeComfortMode.GuidedCrossing)
            {
                b.traversal.SetRoutePosition(x);
                if (!reached && !Paused && b.comfort.HeadOffset > settings.safeRadius)
                {
                    pauseReason = "You moved away from the centre of your play space. Step back, then resume.";
                    TogglePause();
                    return;
                }
            }
            else b.traversal.ShowMarker(true, x);
            if (!reached) return;
            // exactly on the checkpoint: record from the model and the clock
            if (!recorder.Record(b.director.Model, segmentIndex, clock)) Debug.LogError("[Sky Bridge] interval " + (segmentIndex + 1) + " could not be recorded");
            var sample = recorder.Samples[recorder.Count - 1];
            b.director.Span(segmentIndex).ShowStrip(sample.Strip);
            b.hud.Toast("Interval " + (segmentIndex + 1) + " recorded: " + sample.Strip, settings.intervalStripSeconds + 0.6f, SkyBridgeTheme.Gold);
            b.comfort.SetVignette(0f);
            timer = 0f;
            Go(S.IntervalEvidence);
            if (crossingMode == SkyBridgeComfortMode.MarkerAndFade)
            {
                double end = seg.xEnd;
                b.comfort.FadeTo(1f, settings.fadeSeconds, () =>
                {
                    b.traversal.ShowMarker(false);
                    b.traversal.SetRoutePosition(end);
                    b.comfort.FadeTo(0f, settings.fadeSeconds);
                });
            }
            else b.traversal.SetRoutePosition(seg.xEnd);
        }

        void AfterInterval()
        {
            if (segmentIndex >= b.director.Segments.Length - 1) { CompleteLevel(); return; }
            segmentIndex++;
            if (!Go(S.AtCheckpoint)) return;
            ProcessCheckpoint();
        }

        // ------------------------------------------------------------------ completion

        void CompleteLevel()
        {
            var l = Level;
            var model = b.director.Model;
            var problems = new List<string>();
            if (b.director.RepairedCount != l.fixCount) problems.Add("repairs " + b.director.RepairedCount + "/" + l.fixCount);
            if (!SkyBridgeMath.NearlyEqual(clock.Time, l.targetTime)) problems.Add("motion time " + clock.Time);
            if (!SkyBridgeMath.NearlyEqual(model.PositionAt(clock.Time), l.targetDistance)) problems.Add("end position " + model.PositionAt(clock.Time));
            if (recorder.Count != b.director.Segments.Length) problems.Add("samples " + recorder.Count);
            if (!SkyBridgeMath.NearlyEqual(recorder.TotalDistance, l.targetDistance) || !SkyBridgeMath.NearlyEqual(recorder.TotalTime, l.targetTime)) problems.Add("recorded totals");
            foreach (var p in problems) Debug.LogError("[Sky Bridge] level completion check failed: " + p);
            if (!Go(S.LevelComplete)) return;
            CompletedLevelPopups++;
            progress.completed[levelIndex] = true;
            progress.evidenceSummary[levelIndex] = Summary();
            if (b.portalGlow != null) b.portalGlow.enabled = true;
            b.audioFx.Play(SkyBridgeSound.Success);
            Pulse(0.4f, 0.15f);
            logger?.Attempt(levelIndex, b.director.Variant.variantId, true, "", focusShown || helpShown,
                new NamedValue("fixes", b.director.RepairedCount), new NamedValue("distance", (float)recorder.TotalDistance),
                new NamedValue("motionTime", (float)recorder.TotalTime), new NamedValue("livesSpent", progress.livesSpent[levelIndex]),
                new NamedValue("comfortMarker", progress.comfortMode == SkyBridgeComfortMode.MarkerAndFade ? 1 : 0));
            ShowLevelComplete();
        }

        string Summary()
        {
            var parts = new List<string>();
            foreach (var s in recorder.Samples) parts.Add(SkyBridgeMath.Format(s.Distance));
            return string.Join(", ", parts) + " m in " + SkyBridgeMath.Format(recorder.Samples[0].Duration) + " s intervals";
        }

        void ShowLevelComplete()
        {
            var l = Level;
            string stats = "Motion distance: <b>" + SkyBridgeMath.Format(recorder.TotalDistance) + " m</b>     Motion time: <b>" + SkyBridgeMath.Format(recorder.TotalTime) +
                           " s</b>     Links repaired: <b>" + b.director.RepairedCount + "/" + l.fixCount + "</b>\nIntervals: " + progress.evidenceSummary[levelIndex];
            string explanation = l.completionExplanation;
            if (!string.IsNullOrEmpty(l.uniformStretchNote)) explanation += "\n" + l.uniformStretchNote;
            if (!string.IsNullOrEmpty(l.equalDistanceNote)) explanation += "\n<size=85%><color=#A9B8D6>" + l.equalDistanceNote + "</color></size>";
            b.levelComplete.evidence.Show(recorder.Samples, b.director.Variant.accent);
            ShowEqualDistanceComparison();
            b.levelComplete.Show(l.levelNumber, stats, explanation, levelIndex < 2 ? "Next level" : "Final check", b.director.Model.TotalTime);
        }

        /// <summary>Equal distance at the slowest and fastest interval speeds (no extra repair).</summary>
        void ShowEqualDistanceComparison()
        {
            double slow = double.MaxValue, fast = 0;
            foreach (var s in recorder.Samples) { slow = Math.Min(slow, s.AverageSpeed); fast = Math.Max(fast, s.AverageSpeed); }
            b.levelComplete.evidence.ShowComparison(Level.comparisonDistance, slow, fast);
        }

        public void OnReplay()
        {
            if (State != S.LevelComplete || Paused) return;
            if (!Go(S.ReplayEvidence)) return;
            b.levelComplete.Hide();
            b.replay.Play(b.director.Model);
            logger?.Replayed();
            b.hud.Toast("Replay: the whole journey in " + SkyBridgeMath.Format(b.director.Model.TotalTime) + " s of motion, no repair pauses", 4f, SkyBridgeTheme.Gold);
        }

        void EndReplay()
        {
            if (!Go(S.LevelComplete)) return;
            ShowLevelComplete();
        }

        public void OnLevelNext()
        {
            if (State != S.LevelComplete || Paused) return;
            b.levelComplete.Hide();
            b.replay.Stop();
            if (levelIndex < SkyBridgeSessionProgress.LevelCount - 1) { BeginLevel(levelIndex + 1, true); return; }
            if (!Go(S.FinalQuiz)) return;
            finalQuiz.Begin();
            b.quiz.Show(finalQuiz);
        }

        // ------------------------------------------------------------------ failure, collapse and recovery

        void BeginCollapse()
        {
            if (!Go(S.Collapse)) return;
            repair.Cancel();
            timer = 0f;
            collapseFading = false;
            bridgeBroke = false;
            fallSpeed = fallDrop = 0f;
            b.collapse.Begin(b.traversal.RouteX, settings.crackSeconds);
            b.audioFx.Play(SkyBridgeSound.Crack);
            b.audioFx.Play(SkyBridgeSound.Error);
            Pulse(0.6f, 0.2f);
            b.comfort.SetVignette(0.45f, true);
            b.hud.Toast("WRONG LENGTH – the bridge is collapsing!", 3f, SkyBridgeTheme.Bad);
            logger?.Attempt(levelIndex, b.director.Variant.variantId, false, "wrong_length", focusShown || helpShown,
                new NamedValue("fix", lastFailure.repairNumber), new NamedValue("entered", (float)lastFailure.entered), new NamedValue("choice", lastChoice),
                new NamedValue("required", (float)lastFailure.required), new NamedValue("speed", (float)lastFailure.speed),
                new NamedValue("duration", (float)lastFailure.duration), new NamedValue("fixesBefore", b.director.RepairedCount));
        }

        /// <summary>
        /// Crack (planks shudder, splinters), then the bridge gives way. With free fall on, the player drops with the
        /// planks: gravity up to a terminal speed, rising wind and speed streaks, a narrowing vignette, then a fade to
        /// cloud white as they reach the cloud sea, and a fade in on the start island. Fade-only mode keeps the player
        /// in place and fades to black. All real time: none of it is measured motion.
        /// </summary>
        void TickCollapse(float real)
        {
            timer += real;
            b.collapse.Tick(real);
            bool free = progress.fallEffect;
            if (!bridgeBroke && timer >= settings.crackSeconds)
            {
                bridgeBroke = true;
                b.audioFx.Play(SkyBridgeSound.Collapse);
                Pulse(0.9f, 0.35f);
                b.hud.Toast(free ? "FALLING!" : "The bridge has fallen.", 2f, SkyBridgeTheme.Bad);
            }
            if (bridgeBroke && free)
            {
                fallSpeed = Mathf.Min(settings.maxFallSpeed, fallSpeed + 9.81f * real);
                fallDrop += fallSpeed * real;
                b.traversal.SetDrop(-fallDrop);
                float k = fallSpeed / settings.maxFallSpeed;
                b.fallFx.SetIntensity(k);
                b.comfort.SetVignette(Mathf.Lerp(0.35f, 0.7f, k), true);
            }
            if (collapseFading) return;
            float end = settings.crackSeconds + (free ? settings.freeFallSeconds : 1.4f);
            if (timer < end) return;
            collapseFading = true;
            b.comfort.FadeTo(1f, settings.fadeSeconds, Respawn, free ? CloudWhite : Color.black);
        }

        static readonly Color CloudWhite = new Color(0.94f, 0.97f, 1f, 1f);

        /// <summary>Skips the fall presentation (the failure still counts once).</summary>
        public void SkipFall()
        {
            if (State != S.Collapse || collapseFading) return;
            collapseFading = true;
            b.comfort.FadeTo(1f, settings.fadeSeconds * 0.5f, Respawn, progress.fallEffect ? CloudWhite : Color.black);
        }

        void Respawn()
        {
            if (State != S.Collapse) return;
            Go(S.SafeRespawn);
            b.collapse.ResetAll();
            b.fallFx.Stop();
            b.routeBuilder.pool.HideAll();
            b.traversal.SetDrop(0f);
            b.traversal.SetRoutePosition(b.traversal.recoveryX);
            b.comfort.SetVignette(0f);
            clock.Reset();
            b.comfort.FadeTo(0f, settings.fadeSeconds);
            Go(S.FailureFeedback);
            ShowFailure();
        }

        void ShowFailure()
        {
            if (!progress.lives.CanRecover && State == S.FailureFeedback) Go(S.LevelFailed);
            b.failure.Show(lastFailure, progress.lives);
        }

        public void OnUseLife()
        {
            if (State != S.FailureFeedback || Paused) return;
            if (!progress.lives.TrySpend(progress.lives.SessionId)) return;
            progress.livesSpent[levelIndex]++;
            b.failure.Hide();
            if (!Go(S.SpendLife)) return;
            BeginLevel(levelIndex, false);
        }

        public void OnFailureEarnLife()
        {
            if (State != S.FailureFeedback || Paused) return;
            AskLifeQuestion(S.RecoveryQuestion);
        }

        public void OnBriefingEarnLife()
        {
            if (State != S.LevelBriefing || Paused) return;
            AskLifeQuestion(S.OptionalLifeQuestion);
        }

        void AskLifeQuestion(S questionState)
        {
            int slot = progress.lives.NextLockedSlot;
            if (slot < 0) return;
            var q = recovery.Ask(slot);
            if (q == null) { progress.lives.MarkUnavailable(slot, progress.lives.SessionId); return; }
            if (!Go(questionState)) return;
            b.failure.Hide();
            b.briefing.Hide();
            b.question.Show(q, slot);
        }

        public void OnQuestionSubmit(int option)
        {
            if ((State != S.RecoveryQuestion && State != S.OptionalLifeQuestion) || Paused) return;
            var q = recovery.Current;
            var correct = recovery.Submit(option, q);
            if (correct == null) return;
            int session = progress.lives.SessionId;
            if (correct.Value)
            {
                progress.lives.TryEarn(recovery.Slot, session);
                b.audioFx.Play(SkyBridgeSound.LifeEarned);
                Pulse(0.35f, 0.12f);
            }
            else
            {
                progress.lives.MarkUnavailable(recovery.Slot, session);
                b.audioFx.Play(SkyBridgeSound.Error);
            }
            b.question.ShowResult(correct.Value, q.correctIndex, q.question.feedback);
        }

        public void OnQuestionContinue()
        {
            if ((State != S.RecoveryQuestion && State != S.OptionalLifeQuestion) || !recovery.Submitted || Paused) return;
            b.question.Hide();
            if (State == S.RecoveryQuestion) { Go(S.FailureFeedback); ShowFailure(); }
            else { Go(S.LevelBriefing); ShowBriefing(); }
        }

        public void OnRestartLevel()
        {
            if (!SkyBridgeStateTransitions.IsAllowed(State, S.RestartLevel)) return;
            bool midAttempt = State != S.FailureFeedback && State != S.LevelFailed && State != S.LevelBriefing;
            if (midAttempt) logger?.Attempt(levelIndex, b.director.Variant.variantId, false, "restarted", focusShown || helpShown);
            if (Paused) SetPaused(false);
            HideAllPanels();
            progress.restarts[levelIndex]++;
            Go(S.RestartLevel);
            BeginLevel(levelIndex, true);
        }

        // ------------------------------------------------------------------ final check and routing

        void OnQuizQuestionShown(int q) { logger?.QuestionShown(QuestionId(q)); }

        public void OnQuizOption(int q, int option)
        {
            if (State != S.FinalQuiz || Paused) return;
            finalQuiz.Select(q, option);
            logger?.AnswerPicked(QuestionId(q), finalQuiz.OriginalAnswer(q));
            b.quiz.Refresh();
        }

        public void OnQuizSubmit()
        {
            if (State != S.FinalQuiz || Paused) return;
            int score = finalQuiz.Submit();
            if (score < 0) return;
            lastRoute = SkyBridgeAssessmentRouter.Route(score);
            progress.quizScores.Add(score);
            if (logger != null)
            {
                var ids = new List<string>(); var concepts = new List<string>(); var prompts = new List<string>();
                var answers = new List<int>(); var right = new List<int>();
                for (int i = 0; i < SkyBridgeFinalQuizController.QuestionCount; i++)
                {
                    var q = finalQuiz[i].question;
                    ids.Add(q.questionId); concepts.Add(q.concept); prompts.Add(q.prompt);
                    answers.Add(finalQuiz.OriginalAnswer(i)); right.Add(0);
                }
                logger.Quiz(ids, concepts, prompts, answers, right, lastRoute.ToString());
            }
            if (!Go(S.QuizResult)) return;
            string route;
            switch (lastRoute)
            {
                case SkyBridgeRoute.TopicComplete: route = "<color=#5CE680><b>3/3 – Topic complete.</b></color> You are ready for " + settings.nextTopicLabel + "."; break;
                case SkyBridgeRoute.RepeatFromLevel2: route = "<color=#FFCC4D><b>2/3.</b></color> Level 1 stays complete. Repair Levels 2 and 3 again, on new bridges."; break;
                default: route = "<color=#FFCC4D><b>Let's build it again.</b></color> All three levels restart, on new bridges."; break;
            }
            b.quiz.ShowResult(score, route);
            b.audioFx.Play(score == 3 ? SkyBridgeSound.Success : SkyBridgeSound.Confirm);
        }

        string QuestionId(int i) => finalQuiz != null ? finalQuiz[i].question.questionId : "";

        public void OnQuizContinue()
        {
            if (State != S.QuizResult || Paused) return;
            b.quiz.Hide();
            if (lastRoute == SkyBridgeRoute.TopicComplete)
            {
                Go(S.TopicComplete);
                logger?.End(SessionStatus.Ended);
                ShowTopicComplete();
                return;
            }
            int from = SkyBridgeAssessmentRouter.RestartLevelIndex(lastRoute);
            Go(S.Remediation);
            progress.ResetFrom(from);
            BeginLevel(from, true);
        }

        void ShowTopicComplete()
        {
            bool canGo = b.nextTopic.CanLoad(settings.nextSceneName);
            string warn = string.IsNullOrEmpty(b.nextTopic.LastWarning) ? "" : "\n\n<color=#FFCC4D>" + b.nextTopic.LastWarning + "</color>";
            b.message.Show("TOPIC COMPLETE",
                "You showed that in equal time intervals the distances were unequal, so your journey was <b>non-uniform</b>, " +
                "and that a non-uniform journey can still contain a uniform stretch.\n\nNext topic: " + settings.nextTopicLabel + warn,
                canGo ? "Go to " + settings.nextTopicLabel : null);
        }

        // ------------------------------------------------------------------ pause, settings and hardware input

        public void TogglePause() => SetPaused(!Paused);

        public void SetPaused(bool on)
        {
            if (on == Paused) return;
            if (on && (State == S.Boot || State == S.Collapse || State == S.SafeRespawn || State == S.TopicComplete)) return;
            Paused = on;
            if (on) { clock.Pause(); logger?.Paused(); b.pause.Show(pauseReason.Length > 0 ? pauseReason : "Motion time is frozen.", progress, SkyBridgeStateTransitions.InLevel(State)); }
            else { clock.Resume(); b.pause.Hide(); pauseReason = ""; }
        }

        public void OnToggleComfort()
        {
            progress.comfortMode = progress.comfortMode == SkyBridgeComfortMode.GuidedCrossing ? SkyBridgeComfortMode.MarkerAndFade : SkyBridgeComfortMode.GuidedCrossing;
            b.briefing.SetComfort(progress.comfortMode);
            if (Paused) b.pause.Refresh(progress, SkyBridgeStateTransitions.InLevel(State));
        }

        void OnToggleHaptics()
        {
            progress.haptics = !progress.haptics;
            b.haptics.enabledByUser = progress.haptics;
            b.pause.Refresh(progress, SkyBridgeStateTransitions.InLevel(State));
        }

        void OnToggleFall()
        {
            progress.fallEffect = !progress.fallEffect;
            b.pause.Refresh(progress, SkyBridgeStateTransitions.InLevel(State));
        }

        /// <summary>The router's gate: which hardware commands make sense in the current state.</summary>
        public bool Allows(SkyBridgeCommand c)
        {
            if (c == SkyBridgeCommand.Pause) return true;
            if (c == SkyBridgeCommand.Confirm || c == SkyBridgeCommand.Back) return true;
            if (c == SkyBridgeCommand.Previous || c == SkyBridgeCommand.Next)
                return !Paused && (State == S.RepairInput || State == S.RecoveryQuestion || State == S.OptionalLifeQuestion);
            return State == S.RepairInput && !Paused;   // digits, decimal and delete only while typing
        }

        public void HandleCommand(SkyBridgeCommand c)
        {
            if (c == SkyBridgeCommand.Pause) { TogglePause(); return; }
            if (Paused)
            {
                if (c == SkyBridgeCommand.Confirm || c == SkyBridgeCommand.Back) SetPaused(false);
                return;
            }
            var pad = b.formula.choices;
            // keys 1-3 pick a length (desktop testing)
            if (c >= SkyBridgeCommand.Digit1 && c <= SkyBridgeCommand.Digit3) { if (State == S.RepairInput) pad.Select(c - SkyBridgeCommand.Digit1); return; }
            // thumbstick (or arrow keys) walks through the options; A/X then commits the highlighted one
            if (c == SkyBridgeCommand.Previous || c == SkyBridgeCommand.Next)
            {
                int dir = c == SkyBridgeCommand.Next ? 1 : -1;
                if (State == S.RepairInput) pad.Step(dir);
                else if (State == S.RecoveryQuestion || State == S.OptionalLifeQuestion) b.question.Step(dir);
                return;
            }
            if (c >= SkyBridgeCommand.Digit0 && c <= SkyBridgeCommand.Digit9 || c == SkyBridgeCommand.Decimal || c == SkyBridgeCommand.Delete) return;
            if (c == SkyBridgeCommand.Back)
            {
                if (State == S.RepairInput) b.formula.ToggleHelp();
                else if (State == S.Collapse) SkipFall();
                return;
            }
            // Confirm: the one valid primary action of the state, if there is exactly one
            switch (State)
            {
                case S.Intro: OnMessagePrimary(); break;
                case S.LevelBriefing: if (b.message.IsVisible) OnMessagePrimary(); else OnBriefingStart(); break;
                case S.RepairInput: pad.Submit(); break;
                case S.ReadyToCross: OnCross(); break;
                case S.LevelComplete: OnLevelNext(); break;
                case S.RecoveryQuestion:
                case S.OptionalLifeQuestion:
                    if (recovery.Submitted) OnQuestionContinue();
                    else if (b.question.Selected >= 0) OnQuestionSubmit(b.question.Selected);
                    break;
                case S.QuizResult: OnQuizContinue(); break;
                case S.Collapse: SkipFall(); break;
            }
        }

        // ------------------------------------------------------------------ HUD

        void RefreshLives()
        {
            if (b == null) return;
            b.hud.lives.Show(progress.lives);
        }

        void RefreshHud()
        {
            if (progress == null || b.director.Model == null) return;
            var l = Level;
            b.hud.SetLevel(l.levelNumber, l.title, l.targetDistance, l.targetTime, b.director.RepairedCount, l.fixCount);
            double x = State == S.FailureFeedback || State == S.LevelFailed || State == S.RecoveryQuestion ? 0 : b.director.Model.PositionAt(clock.Time);
            b.hud.SetMotion(clock.Time, l.targetTime, x, l.targetDistance);
            string status; Color color = SkyBridgeTheme.Muted;
            if (Paused) { status = "PAUSED – motion clock frozen"; color = SkyBridgeTheme.Gold; }
            else switch (State)
            {
                case S.RepairInput: status = "Paused for repair – Fix " + b.director.Segments[segmentIndex].repairNumber + " of " + l.fixCount; color = SkyBridgeTheme.Gold; break;
                case S.Building: status = "Building link – clock paused"; break;
                case S.Traversing: status = "Moving – motion clock running"; color = SkyBridgeTheme.Good; break;
                case S.IntervalEvidence: status = "Interval recorded"; break;
                case S.Collapse: status = "BRIDGE COLLAPSING"; color = SkyBridgeTheme.Bad; break;
                case S.LevelComplete: case S.ReplayEvidence: status = "Level complete"; color = SkyBridgeTheme.Good; break;
                case S.LevelBriefing: status = "Read the briefing, then press Start"; break;
                default: status = "Motion clock stopped"; break;
            }
            b.hud.SetStatus(status, color);
            b.hud.lives.Show(progress.lives);
        }

        void Pulse(float amp, float seconds) { if (progress.haptics) b.haptics.Pulse(amp, seconds); }
    }
}
