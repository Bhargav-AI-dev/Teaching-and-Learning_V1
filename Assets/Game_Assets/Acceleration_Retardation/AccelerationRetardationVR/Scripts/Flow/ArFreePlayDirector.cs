using System;
using System.Collections;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Runs the free-play lesson. Level 1: pick a launch velocity (v = 2 h / t). Level 2: launch, hover, pick a climb speed (speed = distance /
    /// time) with the LAUNCH IS FAILING alert. Level 3: brake to a safe landing on the dusk field. Two chances per level, a ten-second rescue
    /// question on failures, an explosion when a rocket is lost, and a return to Level 1 after the last failed chance. The director owns no
    /// physics: it programs and ticks the single authoritative simulation and reacts to its result.
    /// </summary>
    public sealed partial class ArFreePlayDirector : MonoBehaviour
    {
        [Header("Data")]
        public ArRocketMissionCatalog catalog;
        [Header("Systems")]
        public ArRocketGameStateMachine states;
        public ArRocketSimulationController sim;
        public ArControlInputRouter router;
        public ArNextTopicGateway gateway;
        public ArProceduralAudioService audioService;
        public ArHapticFeedbackService haptics;
        public ArDesktopInputBridge desktop;
        public ArPlayerLocomotion locomotion;
        [Header("Presentation")]
        public ArRocketView rocketView;
        public ArRocketEffectsView effects;
        public ArLaunchSiteView launchSite;
        public ArMissionEnvironmentController environment;
        public ArConsoleView console;
        public ArExplosionEffect explosion;
        public ArTargetMarker targetMarker;
        public ArTargetMarker hoverMarker;
        [Header("UI")]
        public ArMissionHudPresenter hud;
        public ArSpeedTimeGraphPresenter boardGraph;
        public ArSpeedTimeGraphPresenter consoleGraph;
        public ArInstructionBoardPresenter board;
        public ArMissionCardPresenter card;
        public ArRescuePresenter rescue;
        public ArMessagePresenter message;
        public ArComfortSettingsPresenter comfortPanel;
        public ArPausePresenter pausePanel;
        [Header("Rig")]
        public Transform xrOrigin;
        public Transform cameraTransform;
        public Transform comfortFrame;
        [Header("Timing")]
        public float resultDelaySeconds = 1.4f;
        public float blastSeconds = 3.2f;
        public float fallSeconds = 1.6f;
        public float rescueFeedbackSeconds = 1.2f;
        /// <summary>Tests and batch renders skip the fade and the delays.</summary>
        public bool skipDelays;

        enum L2Stage { None, Launch, Hover, Climb, Done }

        ArAccessibilitySettings settings;
        ArChanceTracker chances;
        ArMissionPicker picker;
        readonly ArRescueTimer timer = new ArRescueTimer();
        ArRocketMissionDefinition def;
        ArRocketMissionVariant variant;
        ArMissionResult lastResult;
        ArMissionResult failedResult;
        L2Stage l2Stage;
        double climbStart, climbEnd;
        bool alertPending;
        /// <summary>The speed change in progress (see ArFreePlayRules.SpeedChangeSeconds); stopping: the slow-down to the alert or to the target has begun.</summary>
        double rampStart = -1.0, rampFrom, rampTo;
        bool stopping;
        /// <summary>Level 3: seconds until the rocket is released (the brake already works); negative when no countdown runs.</summary>
        float releaseCountdown = -1f;
        const float ReleaseSeconds = 3f;
        /// <summary>Level 3 landing assist: the speed the flight computer touches down at (the limit is 2 m/s).</summary>
        const double TouchdownSpeed = 1.0;
        /// <summary>Level 3 landing assist: the slow-down (m/s^2) of the speed profile it follows down to the pad.</summary>
        const double TouchdownEasing = 1.5;
        /// <summary>Level 3: the retardation (m/s², as a size) chosen on the dial when LAND was pressed.</summary>
        int landingRetardation = 5;
        /// <summary>Level 3: brake settings moved by one thumbstick flick.</summary>
        const int LandingDialStepsPerFlick = 2;        bool usedFix;
        double fixSpeed;
        double climbPick;
        int pick = 10;
        bool paused, initialised, transitioning, graphVisible = true, blastFinal;
        float blastTimer;
        int blastSeed = 17;
        Coroutine fallRoutine;
        string lastMessageTitle = string.Empty;
        ArActivePlan plan;
        ModuleSessionLogger logger;
        bool tipShown, attemptLogged, questionLogged;

        // ------------------------------------------------------------------ state for tests and the HUD
        public int Level { get { return chances != null ? chances.Level : 1; } }
        public ArChanceTracker Chances { get { return chances; } }
        public ArRescueTimer RescueTimer { get { return timer; } }
        public ArRocketMissionVariant Variant { get { return variant; } }
        public ArRocketMissionDefinition Definition { get { return def; } }
        public ArMissionResult LastResult { get { return lastResult; } }
        public ArMissionPhase Phase { get { return states != null ? states.Phase : ArMissionPhase.Boot; } }
        public bool Paused { get { return paused; } }
        public bool Transitioning { get { return transitioning; } }
        public int Pick { get { return pick; } }
        public ArAccessibilitySettings Settings { get { return settings; } }
        public bool GraphVisible { get { return graphVisible; } }
        public string LastGatewayStatus { get; private set; } = string.Empty;
        public int BlastCount { get; private set; }
        public bool LastBlastWasFinal { get { return blastFinal; } }
        public string LastMessageTitle { get { return lastMessageTitle; } }
        public bool AlertWasShown { get; private set; }
        public bool UsedFix { get { return usedFix; } }
        /// <summary>The student's checked plan, or null (guest or no plan).</summary>
        public ArActivePlan Plan { get { return plan; } }
        /// <summary>The session log, or null for a guest.</summary>
        public ModuleSessionLogger Logger { get { return logger; } }
        /// <summary>The planned tip shown on the current mission card, or null.</summary>
        public string CurrentTip
        {
            get
            {
                var l = plan != null && def != null ? plan.Level(def.level) : null;
                return l != null ? ArPlanLoader.TipText(l.tip) : null;
            }
        }
        public double RecoverySpeed { get { return variant != null && variant.kind == ArMissionKind.Cruise ? ArFreePlayRules.L2RecoverySpeed(climbPick, variant) : 0.0; } }

        // ------------------------------------------------------------------ setup
        public void Initialise(ArAccessibilitySettings runtimeSettings, int seed)
        {
            settings = runtimeSettings;
            chances = new ArChanceTracker();
            picker = new ArMissionPicker(seed);
            router.settings = settings;
            if (haptics != null) haptics.settings = settings;
            if (audioService != null) audioService.settings = settings;
            if (hud != null) hud.settings = settings;
            if (effects != null) effects.settings = settings;
            if (explosion != null) explosion.settings = settings;
            if (comfortPanel != null) comfortPanel.settings = settings;
            if (locomotion != null) { locomotion.settings = settings; locomotion.ReachChanged += OnReachChanged; }
            if (hud != null) hud.simulation = sim;
            if (audioService != null) { audioService.simulation = sim; audioService.router = router; audioService.captions = hud; audioService.effects = effects; }

            router.ActionTriggered += OnAction;
            sim.MissionFinished += OnMissionFinished;
            card.PrimaryPressed += OnConfirm;
            message.PrimaryPressed += OnConfirm;
            rescue.AnswerChosen += OnRescueAnswer;
            console.dial.ValueChanged += OnDialChanged;
            comfortPanel.SettingsChanged += ApplySettings;
            comfortPanel.ClosePressed += CloseComfort;
            pausePanel.ResumePressed += TogglePause;
            pausePanel.RestartPressed += OnPauseRestart;
            pausePanel.SettingsPressed += OpenComfort;
            pausePanel.ExitPressed += ExitLesson;
            initialised = true;
            ApplySettings();
            HideAllPanels();
        }

        /// <summary>Who is playing (call after Initialise, before Begin): loads their plan (missions, tips, start level,
        /// rescue-question order) and opens the session log. A guest (null) plays the standard lesson, unrecorded.</summary>
        public void UseStudent(RosterEntry student)
        {
            plan = ArPlanLoader.Load(student, catalog);
            if (picker != null) picker.plan = plan;
            if (plan != null && chances != null) chances.StartAt(plan.startLevel);
            if (logger != null) logger.End(SessionStatus.Incomplete);
            logger = ModuleSessionLogger.Begin(ArPlanLoader.ModuleKey, student, plan != null ? plan.planId : null, plan != null ? plan.startLevel - 1 : 0);
        }

        void OnApplicationQuit() { if (logger != null) logger.End(SessionStatus.Incomplete); }
        void OnDestroy() { if (logger != null) logger.End(SessionStatus.Incomplete); }

        /// <summary>Starts the lesson at Level 1 (or the student's planned level).</summary>
        public void Begin()
        {
            if (!initialised) return;
            EnterLevel();
        }

        void HideAllPanels()
        {
            card.Hide(); rescue.Hide(); message.Hide(); comfortPanel.Hide(); pausePanel.Hide();
        }

        void OnReachChanged(bool inReach)
        {
            if (!inReach && hud != null) hud.ShowCaption("Walk up to the console to use the dial, lever and buttons.", 3f);
        }

        // ------------------------------------------------------------------ level entry
        /// <summary>Enters the level the chance tracker is on with a freshly picked mission.</summary>
        public void EnterLevel()
        {
            def = catalog.GetLevel(chances.Level);
            var next = picker.Next(def);
            bool landing = def.kind == ArMissionKind.Landing;
            HideAllPanels();
            if (environment != null && environment.IsLandingMode != landing)
            {
                if (!skipDelays) { StartCoroutine(TransitionThenSetup(landing, next)); return; }
                environment.ApplyMode(landing, true);
                if (locomotion != null) locomotion.ResetToConsole();
            }
            SetupAttempt(next);
        }

        IEnumerator TransitionThenSetup(bool landing, ArRocketMissionVariant next)
        {
            transitioning = true;
            router.commandsEnabled = false;
            yield return environment.Transition(landing, null);
            if (locomotion != null) locomotion.ResetToConsole();
            transitioning = false;
            SetupAttempt(next);
        }

        void SetupAttempt(ArRocketMissionVariant next)
        {
            def = catalog.GetLevel(next.level);
            variant = next;
            if (fallRoutine != null) { StopCoroutine(fallRoutine); fallRoutine = null; }
            HideAllPanels();
            timer.Cancel();
            router.commandsEnabled = false;
            router.ResetControls();
            router.SetActiveKind(def.kind);
            if (explosion != null) explosion.StopNow();
            bool landing = def.kind == ArMissionKind.Landing;
            l2Stage = L2Stage.None; alertPending = false; usedFix = false; fixSpeed = 0.0; climbPick = 0.0; AlertWasShown = false;
            rampStart = -1.0; stopping = false; releaseCountdown = -1f;
            sim.landingAssist = settings.landingAssist;
            sim.Prepare(def, variant, rocketView.OriginFor(landing));
            rocketView.Bind(variant);
            rocketView.SetRocketVisible(true);
            effects.StopAll();
            effects.externalFlame = landing ? -1f : 0f;
            if (launchSite != null) launchSite.SetClamps(false);
            hud.simulation = sim;
            hud.Configure(def, variant);
            boardGraph.followLive = true; consoleGraph.followLive = true;
            boardGraph.recorder = sim.recorder; consoleGraph.recorder = sim.recorder;
            if (landing) { boardGraph.Configure(def, variant, false); consoleGraph.Configure(def, variant, false); }
            else
            {
                boardGraph.ConfigureFree(def, variant, ArSpeedTimeGraphPresenter.Channel.Speed);
                consoleGraph.ConfigureFree(def, variant, ArSpeedTimeGraphPresenter.Channel.Altitude);
            }
            board.Apply(def, variant);
            console.SetPlates(def.kind);
            console.SetStartLamp(true);
            console.SetStartLabel(landing ? "LAND" : "LAUNCH");
            if (!landing)
            {
                console.dial.Configure(variant.dialMin, variant.dialMax, variant.dialStep, variant.dialMin);
                pick = console.dial.Value;
                console.ShowDialValue(pick);
            }
            else
            {
                // Level 3: the dial sets the retardation (m/s², as a size); the engine can give up to its full brake
                int most = Mathf.FloorToInt((float)(variant.reverseThrustMax - variant.gravityContribution));
                console.dial.Configure(1, Mathf.Max(1, most), 1, 1);
                pick = console.dial.Value;
                console.ShowDialValue(pick);
            }
            if (targetMarker != null)
            {
                if (landing) targetMarker.Hide(); else targetMarker.Place(rocketView.Origin, variant, variant.targetHeight);
            }
            if (hoverMarker != null)
            {
                if (variant.kind == ArMissionKind.Cruise) hoverMarker.Place(rocketView.Origin, variant, variant.hoverAltitude); else hoverMarker.Hide();
            }
            if (states.Phase != ArMissionPhase.Card) states.TryEnter(ArMissionPhase.Card);
            string tip = CurrentTip;
            tipShown = tip != null;
            attemptLogged = false;
            card.ShowCard(def, variant, chances.CurrentChanceNumber, chances.MaxChances, pick, tip);
            if (tip != null && hud != null) hud.ShowCaption(ArPlanLoader.Plain(tip), 6f);
            if (board.graphBoard != null) board.graphBoard.gameObject.SetActive(graphVisible);
            if (logger != null)
            {
                logger.LevelStarted();
                if (tip != null) logger.HintShown(false, ArPlanLoader.Plain(tip));
            }
        }
    }
}