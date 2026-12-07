using System;
using System.Collections;
using System.Text;
using TeachingAndLearning.StudentData;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Lesson flow for Number Smash VR: exactly three levels (1 distance, 2 displacement, 3 the difference). The tutor
    /// agent's plan (NSPlan, read by NSSessionRecorder at session start) picks each level's walk tier, its concept question
    /// and the start level; without one every level plays its tier-1 walk (NSLevelData). Per level:
    ///   1. intro pop-up (concept, OK);  2. walk and PUNCH the named windows in order (wrong window = gentle hint);
    ///   3. measurement question(s) on the world-fixed kiosk (multiple choice; wrong = hint + retry);  4. reveal pop-up
    ///   with the numbers on the track;  [Level 3 repeats 2-4 for its second walk]  5. concept question;
    ///   6. level-complete pop-up (OK -> next level). After Level 3: the summary (score per level = first-try answers).
    /// Every pop-up stays until OK. The odometer and the blue arrow stay visible while walking; while a question is open
    /// their numbers are hidden ("?"). The state machine guards every step; Paused is an overlay.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class NSGameManager : MonoBehaviour
    {
        [Header("XR and movement")]
        public NSXRBootstrap xr;
        public NSGuidedLocomotion locomotion;
        public NSRouteGuide routeGuide;
        public NSControllerStrikeSensor[] sensors;
        public NSStrikeSettings strikeSettings = new NSStrikeSettings();
        public float floorY = 0f;

        [Header("Evidence")]
        public NSTrailView trail;
        public NSDisplacementView displacement;

        [Header("World")]
        public NSStation[] stations;
        public NSPortal portal;
        public NSShardPool shards;

        [Header("Feedback")]
        public NSHapticFeedback haptics;
        public NSAudioBank audioBank;
        public NSComfortOptions comfort;
        public NSFade fade;

        [Header("UI")]
        [Tooltip("Head-following group: only the HUD and the pause menu live there.")]
        public NSLazyFollow uiFollow;
        public NSHUD hud;
        public NSMissionPanel mission;
        [Tooltip("The multiple-choice question panel on the kiosk.")]
        public NSDialog dialog;
        public NSPauseMenu pauseMenu;
        [Tooltip("World-fixed question kiosk carrying the mission card and the question panel.")]
        public NSKiosk kiosk;
        [Tooltip("World-fixed pop-up for every message (intro, task, reveal, level complete, summary); stays until OK.")]
        public NSInstructionPopup instructions;
        [Tooltip("Permanent How-to-play board. Created at runtime if missing.")]
        public NSInfoBoard infoBoard;
        [Tooltip("Keyboard/mouse fallback while the headset is not tracking. Created at runtime if missing.")]
        public NSDesktopControls desktopControls;
        public NSWristDisplay wrist;
        public NSConfetti confetti;

        readonly NSStateMachine sm = new NSStateMachine();
        readonly NSJourneyTracker tracker = new NSJourneyTracker();
        readonly NSLevelController level = new NSLevelController();
        readonly NSSessionProgress progress = new NSSessionProgress();
        readonly NSSessionRecorder recorder = new NSSessionRecorder();
        NSStrikeValidator validator;
        InputAction menuAction;
        int currentLevel = -1;          // 0-based level being played, -1 none
        NSLevelDef currentDef;          // the level as the plan plays it (tier, concept question)
        NSSessionRecorder.LevelRun run;
        float nextHintTime;
        NSNumberGlass reachGlass;
        int lastDir = 1;
        readonly RaycastHit[] aimHits = new RaycastHit[4];

        public const string AnswerTaskLine = "Answer the question on the board";

        public NSGameState State { get { return sm.Current; } }
        public NSJourneyTracker Tracker { get { return tracker; } }
        public NSLevelController Level { get { return level; } }
        public NSSessionProgress Progress { get { return progress; } }
        public NSSessionRecorder Recorder { get { return recorder; } }
        public int CurrentLevel { get { return currentLevel; } }

        // ------------------------------------------------------------------ lifecycle
        void Awake()
        {
            validator = new NSStrikeValidator(strikeSettings);
            EnsureHelpers();
            if (locomotion != null)
            {
                locomotion.Tracker = tracker;
                locomotion.floorY = floorY;
                locomotion.CanMove = CanMove;
                locomotion.ConstraintProvider = level.CurrentConstraint;
                locomotion.Moved += OnMoved;
            }
            if (trail != null) trail.Bind(tracker);
            if (displacement != null) displacement.Bind(tracker);
            if (hud != null) hud.Bind(tracker);
            if (wrist != null) wrist.Bind(tracker);
            if (dialog != null) { dialog.InputGate = UiInputAllowed; dialog.Clicked += Click; }
            if (pauseMenu != null)
            {
                pauseMenu.ResumeRequested += Resume;
                pauseMenu.RestartRequested += RestartLevel;
                pauseMenu.MenuRequested += StartOver;
                pauseMenu.RepeatRequested += RepeatInstructions;
                pauseMenu.Clicked += Click;
            }
            if (instructions != null)
            {
                instructions.InputGate = UiInputAllowed;
                if (instructions.head == null && xr != null && xr.head != null) instructions.head = xr.head.transform;
                if (instructions.audioBank == null) instructions.audioBank = audioBank;
            }
            if (comfort != null) { comfort.Changed += ApplyGlassHeight; comfort.Changed += ApplyPunchStrength; }
            if (sensors != null) foreach (var s in sensors) if (s != null) s.manager = this;
            level.StepCompleted += OnStepCompleted;
            sm.Changed += OnStateChanged;

            menuAction = new InputAction("NS Menu", InputActionType.Button);
            menuAction.AddBinding("<XRController>{LeftHand}/{MenuButton}");
            menuAction.AddBinding("<Keyboard>/escape");
            menuAction.performed += OnMenuPressed;
        }

        /// <summary>Scenes built before these helpers existed get them at runtime (no rebuild required).</summary>
        void EnsureHelpers()
        {
            if (infoBoard == null)
            {
                var go = new GameObject("NS How To Play Board");
                go.transform.SetParent(transform.root, false);
                infoBoard = go.AddComponent<NSInfoBoard>();
                infoBoard.PlaceDefault();
            }
            if (xr != null && infoBoard.eventCamera == null) infoBoard.eventCamera = xr.head;
            if (mission != null) mission.board = infoBoard;
            if (desktopControls == null) desktopControls = gameObject.AddComponent<NSDesktopControls>();
            if (desktopControls.xr == null) desktopControls.xr = xr;
            if (desktopControls.manager == null) desktopControls.manager = this;
            if (desktopControls.locomotion == null) desktopControls.locomotion = locomotion;
            if (desktopControls.uiRoots == null || desktopControls.uiRoots.Length == 0)
                desktopControls.uiRoots = new[] { kiosk != null ? kiosk.root : transform.root, uiFollow != null ? uiFollow.transform : transform.root,
                                                  instructions != null ? instructions.transform : transform.root };
            if (xr != null) xr.ModeChanged += OnXrModeChanged;
        }

        void OnXrModeChanged(bool desktop)
        {
            if (infoBoard != null) infoBoard.SetDesktopMode(desktop);
            if (uiFollow != null) uiFollow.Recenter();
        }

        void OnEnable() { if (menuAction != null) menuAction.Enable(); }
        void OnDisable() { if (menuAction != null) menuAction.Disable(); }

        void OnDestroy()
        {
            recorder.End(false);
            if (menuAction != null) { menuAction.performed -= OnMenuPressed; menuAction.Dispose(); menuAction = null; }
            if (locomotion != null) locomotion.Moved -= OnMoved;
            if (dialog != null) dialog.Clicked -= Click;
            if (pauseMenu != null)
            {
                pauseMenu.ResumeRequested -= Resume;
                pauseMenu.RestartRequested -= RestartLevel;
                pauseMenu.MenuRequested -= StartOver;
                pauseMenu.RepeatRequested -= RepeatInstructions;
                pauseMenu.Clicked -= Click;
            }
            if (comfort != null) { comfort.Changed -= ApplyGlassHeight; comfort.Changed -= ApplyPunchStrength; }
            if (xr != null) xr.ModeChanged -= OnXrModeChanged;
            level.StepCompleted -= OnStepCompleted;
            sm.Changed -= OnStateChanged;
        }

        void OnApplicationQuit() { recorder.End(false); }

        void Start()
        {
            // a scene generated before version stamping existed has no NSSceneVersion at all: warn loudly
            if (FindAnyObjectByType<NSSceneVersion>() == null)
                NSSceneVersion.ShowWarning("no version stamp in the scene, code expects v" + NSSceneVersion.Current);
            if (infoBoard != null && xr != null) infoBoard.SetDesktopMode(xr.DesktopMode);
            ApplyGlassHeight();
            ApplyPunchStrength();
            ApplySideAccents();
            PrepareWalk(null);
            if (kiosk != null) kiosk.PlaceAtStart();
            if (uiFollow != null) uiFollow.Recenter();
            if (mission != null) mission.SetMission("WHO IS PLAYING?", "Pick your name on the panel in front of you (or play as a guest).");
            if (hud != null) hud.SetTask("");
            // the shared "WHO IS PLAYING?" panel; with no roster (or a student already picked) it returns at once
            StudentPrompt.WhenChosen(OnStudentChosen);
        }

        void OnStudentChosen(RosterEntry student)
        {
            recorder.Begin(student);
            StartLevel(Plan.startLevel);
        }

        /// <summary>The checked plan for this session (the default lesson before a student is chosen or without a plan).</summary>
        public NSActivePlan Plan { get { return recorder.Plan ?? NSActivePlan.Default(); } }

        bool CanMove()
        {
            return sm.Current == NSGameState.TravelAndSmash && (fade == null || !fade.Busy) && (dialog == null || !dialog.IsOpen);
        }

        bool UiInputAllowed() { return !sm.IsPaused; }

        void Click() { if (audioBank != null) audioBank.PlayClick(); }

        void Go(NSGameState state)
        {
            if (!sm.TryTransition(state))
                Debug.LogWarning("[Number Smash] Unexpected transition " + sm.Current + " -> " + state + "; ignored.");
        }

        void OnStateChanged(NSGameState from, NSGameState to)
        {
            if (routeGuide != null) routeGuide.visible = to == NSGameState.TravelAndSmash;
        }

        // ------------------------------------------------------------------ pause / restart
        void OnMenuPressed(InputAction.CallbackContext ctx)
        {
            if (sm.IsPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            if (sm.IsPaused) return;
            sm.Pause();
            if (pauseMenu != null) pauseMenu.Show();
            if (uiFollow != null) uiFollow.Recenter();
        }

        public void Resume()
        {
            if (!sm.IsPaused) return;
            if (pauseMenu != null) pauseMenu.Hide();
            sm.Resume();
        }

        /// <summary>Pause menu "Restart level": the current level from its intro (fresh odometer and windows).</summary>
        public void RestartLevel()
        {
            Resume();
            StartLevel(currentLevel < 0 ? 0 : currentLevel);
        }

        /// <summary>Pause menu "Start over": back to the first level of this session (Level 1 unless the plan skips ahead).</summary>
        public void StartOver()
        {
            Resume();
            StartLevel(Plan.startLevel);
        }

        void StartLevel(int lvl)
        {
            StopFlow();
            StartCoroutine(RunLevel(lvl));
        }

        /// <summary>Pause menu "Repeat instructions": the current level's intro again, until OK (any waiting pop-up comes back after).</summary>
        public void RepeatInstructions()
        {
            Resume();
            var def = currentLevel >= 0 ? currentDef : null;
            if (def == null || instructions == null)
            {
                if (hud != null) hud.ShowHint("The instructions appear when a level starts.", NSPalette.TextSoft, 3f);
                return;
            }
            instructions.ShowOver(def.Title, def.Intro, level.HasTrial ? level.Trial.Task : "", Accent(def.Number));
        }

        void StopFlow()
        {
            // nested flow steps run as child coroutines of this component: stop them all (fades included)
            StopAllCoroutines();
            if (dialog != null) dialog.Hide();
            if (instructions != null) instructions.HideImmediate();
            if (trail != null) trail.SetShowLengths(false);
            Conceal(false);
            if (fade != null) fade.Set(0f);
        }

        /// <summary>Hide (true) or show the measured numbers on the HUD, the wrist and the blue arrow's label.</summary>
        void Conceal(bool value)
        {
            if (hud != null) hud.SetConcealed(value);
            if (displacement != null) displacement.SetConcealed(value);
            if (wrist != null) wrist.SetConcealed(value);
        }

        static Color Accent(int levelNumber)
        {
            return levelNumber == 1 ? NSPalette.DistanceOrange : levelNumber == 2 ? NSPalette.DisplacementBlue : NSPalette.Purple;
        }

        /// <summary>Shows a pop-up and waits for OK.</summary>
        IEnumerator Popup(string title, string body, string task, Color accent, string button = "OK")
        {
            if (instructions == null) yield break;
            instructions.Show(title, body, task, accent, button);
            while (instructions.IsOpen) yield return null;
        }

        void SetTaskLine(string text)
        {
            if (hud != null) hud.SetTask(text);
        }

        // ------------------------------------------------------------------ a level
        IEnumerator RunLevel(int lvl)
        {
            currentLevel = lvl;
            var def = Plan.Level(lvl + 1);
            currentDef = def;
            var accent = Accent(def.Number);
            Go(NSGameState.Instructions);
            yield return FadeOut();
            PrepareWalk(def.Parts[0].Walk);
            yield return FadeIn();
            run = new NSSessionRecorder.LevelRun { Tier = def.Tier };
            recorder.LevelStarted();
            var questions = new NSAssessment(recorder.Bank ?? NSQuestionBank.Defaults(), def.QuestionIds());
            if (kiosk != null) { kiosk.PlaceAtStart(); kiosk.SetHeader(def.Title.ToUpperInvariant()); }
            if (mission != null) mission.SetMission(def.Title, def.Parts[0].Walk.Task);
            SetTaskLine(level.TaskLine());

            // 1. intro: the concept, then the task; the walk starts right after OK
            yield return Popup(def.Title, def.Intro, def.Parts[0].Walk.Task, accent);

            for (int p = 0; p < def.Parts.Length; p++)
            {
                var part = def.Parts[p];
                if (p > 0)
                {
                    // the next walk carries on from here (Level 3: on round to START, the odometer keeps counting)
                    Go(NSGameState.Instructions);
                    ContinueWalk(part.Walk);
                    if (mission != null) mission.SetMission(def.Title, part.Walk.Task);
                    SetTaskLine(level.TaskLine());
                    yield return Popup("Next", "Your odometer keeps counting from here.", part.Walk.Task, accent);
                }
                run.Walks.Add(part.Walk.Id);

                // 2. walk and punch
                Go(NSGameState.TravelAndSmash);
                ClearSensorHistory();
                SetTaskLine(level.TaskLine());
                while (!level.IsComplete) yield return null;
                yield return new WaitForSeconds(0.8f);

                // 3. measurement question(s)
                foreach (var id in part.Questions) yield return Ask(questions, id, accent);

                // 4. reveal: numbers back on, leg lengths on the orange path, the arrow's label
                Go(NSGameState.Result);
                Conceal(false);
                if (trail != null) trail.SetShowLengths(true);
                SetTaskLine("Look at the track, then press OK");
                yield return Popup("Correct! Here is what happened", RevealText(part), "", accent);
                if (trail != null) trail.SetShowLengths(false);
            }

            // 5. concept question
            yield return Ask(questions, def.ConceptQuestion, accent);
            Conceal(false);

            // 6. level complete
            Go(NSGameState.NextLevel);
            recorder.LevelDone(lvl, run, questions);
            progress.MarkLevelComplete(def.Number, questions.FirstTryCount, questions.Count);
            if (audioBank != null) audioBank.PlaySuccess();
            if (confetti != null && xr != null) confetti.Burst(xr.Head.position + xr.Head.forward * 2.5f + Vector3.up * 0.8f);
            SetTaskLine("");
            var concept = (recorder.Bank ?? NSQuestionBank.Defaults()).Get(def.ConceptQuestion);
            string body = "<color=#73F299>Correct!</color> " + (concept != null ? concept.explanation : "") +
                          "\n\nYou got <b>" + questions.FirstTryCount + " of " + questions.Count + "</b> questions right first try." +
                          "\n\n<b>You learnt:</b> " + def.Learnt;
            yield return Popup(def.Title + " complete!", body, "", NSPalette.Success, lvl < NSLevelData.LevelCount - 1 ? "NEXT LEVEL" : "OK");

            if (lvl < NSLevelData.LevelCount - 1) StartCoroutine(RunLevel(lvl + 1));
            else StartCoroutine(RunSummary());
        }

        /// <summary>One multiple-choice question on the kiosk beside the learner. Wrong: its hint, then try again.</summary>
        IEnumerator Ask(NSAssessment questions, string id, Color accent)
        {
            var q = questions.Current;
            if (q == null || q.id != id) { Debug.LogWarning("[Number Smash] question " + id + " is not next (bank incomplete?)"); yield break; }
            Go(NSGameState.Answer);
            Conceal(true);
            SetTaskLine(AnswerTaskLine);
            if (kiosk != null) { kiosk.PlaceForTrack(tracker.U, lastDir); kiosk.SetHeader("QUESTION"); }
            recorder.QuestionShown(q.id);
            string hint = null;
            while (questions.Current == q)
            {
                int choice = -1;
                string body = hint == null ? q.prompt : "<size=80%><color=#FFB347>" + hint + "</color></size>\n\n" + q.prompt;
                if (dialog != null) dialog.Show(hint == null ? "QUESTION" : "TRY AGAIN", body, q.options.ToArray(), c => choice = c, accent);
                else choice = q.correct;
                while (choice < 0) yield return null;
                recorder.AnswerPicked(q.id, choice);
                var r = questions.SubmitChoice(choice);
                if (r.Correct)
                {
                    if (audioBank != null) audioBank.PlayCorrect();
                    break;
                }
                hint = "Not quite. " + r.Feedback;
                if (audioBank != null) audioBank.PlayWrong();
                if (trail != null) trail.Pulse();
            }
        }

        /// <summary>The reveal: "Distance (orange path): 15 m + 10 m = 25 m" and/or "Displacement (blue arrow): 10 m West".</summary>
        string RevealText(NSLevelPart part)
        {
            var s = tracker.Snapshot;
            var sb = new StringBuilder();
            if (part.RevealDistance) sb.Append("<color=#FFA035>Distance (orange path): ").Append(LegSum()).Append("</color>\n");
            if (part.RevealArrow) sb.Append("<color=#52CCFF>Displacement (blue arrow): <b>").Append(s.DisplacementText).Append("</b></color>\n");
            if (!string.IsNullOrEmpty(part.RevealNote)) sb.Append('\n').Append(part.RevealNote);
            return sb.ToString().TrimEnd('\n');
        }

        /// <summary>"15 m + 10 m = 25 m" from the walked legs (one leg: just "40 m").</summary>
        string LegSum()
        {
            var sb = new StringBuilder();
            int n = 0;
            foreach (var leg in tracker.Legs)
            {
                if (leg.Length < 1e-3) continue;
                if (n++ > 0) sb.Append(" + ");
                sb.Append(NSDirectionUtil.Metres(leg.Length));
            }
            string total = "<b>" + NSDirectionUtil.Metres(tracker.Distance) + "</b>";
            return n > 1 ? sb + " = " + total : total;
        }

        // ------------------------------------------------------------------ the end
        IEnumerator RunSummary()
        {
            Go(NSGameState.Completed);
            currentLevel = -1;
            recorder.End(true);
            if (portal != null) portal.Open();
            if (audioBank != null) audioBank.PlaySuccess();
            if (mission != null) mission.SetMission("LESSON COMPLETE!", "Press the menu button to play again.");
            var sb = new StringBuilder("<b>Your score</b> (questions right first try)\n");
            for (int l = 1; l <= NSLevelData.LevelCount; l++)
                sb.Append("Level ").Append(l).Append("  ").Append(NSLevelData.Level(l).Topic).Append(":  <b>")
                  .Append(l - 1 < Plan.startLevel && !progress.IsLevelComplete(l) ? "already mastered" : progress.ScoreText(l)).Append("</b>\n");
            sb.Append("\n<color=#FFA035>Distance</color> = the whole path you walk. <color=#52CCFF>Displacement</color> = the straight line from START to the finish, with a direction. Distance ≥ displacement.");
            yield return Popup("Lesson complete!", sb.ToString(), "", NSPalette.Success);
        }

        // ------------------------------------------------------------------ walk setup
        IEnumerator FadeOut() { if (fade != null) yield return fade.FadeOut(); }
        IEnumerator FadeIn() { if (fade != null) yield return fade.FadeIn(); }

        /// <summary>
        /// A fresh walk from START: resets origin, odometer and trail together, rebuilds every window and places the rig at
        /// START facing the first target (no measured travel). trial == null leaves the arena idle at START.
        /// </summary>
        void PrepareWalk(NSTrialDefinition trial)
        {
            if (trial != null) level.Begin(trial); else level.Clear();
            validator.ResetRound();
            double start = trial != null ? trial.StartU : 0.0;
            tracker.Reset(start);
            lastDir = 1;
            if (shards != null) shards.Clear();
            if (stations != null) foreach (var st in stations) if (st != null && st.glass != null) st.glass.Restore();
            if (portal != null && !progress.AllLevelsComplete) portal.Close();
            Conceal(false);
            if (trail != null) trail.SetShowLengths(false);
            if (mission != null) mission.ClearHint();
            if (locomotion != null) locomotion.SnapRigToTrack();
            if (xr != null)
            {
                int dir = 1;
                NSTargetStep first;
                if (level.TryGetCurrentStep(out first) && first.AnchorU < start) dir = -1;
                var forward = NSTrackGeometry.TravelDirection(start, dir);
                xr.FaceYaw(Quaternion.LookRotation(forward, Vector3.up).eulerAngles.y);
                if (locomotion != null) locomotion.SnapRigToTrack();
            }
            ClearSensorHistory();
            reachGlass = null;
            ApplyStationVisuals();
            if (uiFollow != null) uiFollow.Recenter();
        }

        /// <summary>The next walk of the same level, from where the learner stands: nothing is reset.</summary>
        void ContinueWalk(NSTrialDefinition trial)
        {
            level.Begin(trial);
            ClearSensorHistory();
            reachGlass = null;
            ApplyStationVisuals();
        }

        void ClearSensorHistory()
        {
            if (sensors == null) return;
            foreach (var s in sensors) if (s != null) s.ClearHistory();
        }

        void ApplyPunchStrength()
        {
            if (comfort != null) strikeSettings.minPunchSpeed = comfort.easyPunch ? NSStrikeSettings.EasyPunchSpeed : NSStrikeSettings.NormalPunchSpeed;
        }

        void ApplyGlassHeight()
        {
            if (stations == null) return;
            float h = comfort != null ? comfort.GlassHeight : NSComfortOptions.StandingGlassHeight;
            foreach (var st in stations) if (st != null) st.SetGlassHeight(h, floorY);
        }

        /// <summary>Each side of the square has its own accent colour on the window rims (state colours still override it).</summary>
        void ApplySideAccents()
        {
            if (stations == null) return;
            foreach (var st in stations)
                if (st != null && st.glass != null) st.glass.SetAccent(NSPalette.SideAccent(NSTrackGeometry.StationSide(st.StationId)));
        }

        void ApplyStationVisuals()
        {
            if (stations == null) return;
            var pending = level.PendingSmashStations();
            int next = level.NextSmashStation;
            bool homeActive = level.HomeWindowActive;
            foreach (var st in stations)
            {
                if (st == null || st.glass == null) continue;
                var g = st.glass;
                bool isHome = st.StationId == 0 && !homeActive;
                g.SetHome(isHome);
                if (g.IsBroken) continue;
                if (st.StationId == next) g.SetBaseState(NSGlassState.NextTarget);
                else if (pending.Contains(st.StationId) && !isHome) g.SetBaseState(NSGlassState.Highlighted);
                else g.SetBaseState(NSGlassState.Idle);
            }
            if (sm.Current == NSGameState.TravelAndSmash) SetTaskLine(level.TaskLine());
        }

        // ------------------------------------------------------------------ movement and strikes
        void OnMoved(double delta)
        {
            if (delta != 0) lastDir = delta > 0 ? 1 : -1;
        }

        void OnStepCompleted(int stepIndex)
        {
            ApplyStationVisuals();
        }

        /// <summary>Called by a strike sensor when its fist begins touching an intact window.</summary>
        public void ReportContact(NSControllerStrikeSensor sensor, NSNumberGlass glass, float approachSpeed)
        {
            if (sensor == null || glass == null) return;
            var head = xr != null ? xr.Head.position : sensor.transform.position;
            HandleStrike(sensor, glass, Evidence(glass, head, CanMove(), sensor.IsTracked, approachSpeed));
        }

        /// <summary>
        /// DESKTOP / EDITOR TESTING ONLY (headset not tracking): a mouse/Space "punch" on the window in front of the camera.
        /// It goes through the same validator, so the player must still stand at the window's station and respect the
        /// target order. Ignored whenever the headset is tracking.
        /// </summary>
        public void ReportDesktopTap(NSNumberGlass glass)
        {
            if (glass == null || xr == null || !xr.DesktopMode) return;
            var e = Evidence(glass, xr.Head.position, CanMove(), true, strikeSettings.minPunchSpeed + 1f);
            HandleStrike(null, glass, e);
        }

        NSStrikeEvidence Evidence(NSNumberGlass glass, Vector3 head, bool gameplay, bool tracked, float approachSpeed)
        {
            var g = glass.Centre;
            return new NSStrikeEvidence
            {
                StationId = glass.StationId,
                GameplayActive = gameplay,
                ControllerTracked = tracked,
                Contact = true,
                Rearmed = true,
                PlayerU = tracker.U,
                HeadToGlassHorizontal = new Vector2(head.x - g.x, head.z - g.z).magnitude,
                ApproachSpeed = approachSpeed,
                GlassBroken = glass.IsBroken,
                Rule = level.RuleFor(glass.StationId, tracker.U),
                Frame = Time.frameCount
            };
        }

        void HandleStrike(NSControllerStrikeSensor sensor, NSNumberGlass glass, NSStrikeEvidence e)
        {
            var outcome = validator.TryAccept(e);
            int label = NSTrackGeometry.Label(glass.StationId);
            switch (outcome)
            {
                case NSStrikeOutcome.Accepted:
                    Smash(sensor, glass, e.ApproachSpeed);
                    break;
                case NSStrikeOutcome.TooSoft:
                    glass.Crack();
                    if (run != null) run.SoftPunches++;
                    if (audioBank != null) audioBank.PlayCrack(glass.Centre);
                    if (haptics != null) haptics.Pulse(sensor, 0.15f, 0.04f);
                    Hint("PUNCH it harder! Make a fist and punch through the glass.", NSPalette.NextGold, true);
                    break;
                case NSStrikeOutcome.WrongTarget:
                    glass.FlashWrong();
                    if (run != null) { run.WrongPunches++; run.WrongWindows++; run.Mistake("wrong_window"); }
                    if (audioBank != null) audioBank.PlayWrong();
                    if (haptics != null) haptics.Wrong(sensor);
                    Hint(WrongTargetHint(), NSPalette.WrongAmber, true);
                    break;
                case NSStrikeOutcome.NotAtAnchor:
                    Hint("Stop right at window " + label + ", then punch.", NSPalette.NextGold, true);
                    break;
                case NSStrikeOutcome.TooFar:
                    Hint("Move closer - walk to window " + label + " first.", NSPalette.NextGold, false);
                    break;
                case NSStrikeOutcome.NoIntent:
                    Hint("Pull your fist back, then PUNCH the glass.", NSPalette.TextSoft, false);
                    break;
            }
        }

        /// <summary>A gentle "Not this one - go to window X".</summary>
        string WrongTargetHint()
        {
            NSTargetStep s;
            if (!level.TryGetCurrentStep(out s)) return "Not this one.";
            return s.Kind == NSStepKind.HomeSmash ? "Not this one — go round to START (window 0)."
                                                  : "Not this one — go to window " + NSTrackGeometry.Label(s.StationId) + ".";
        }

        void Smash(NSControllerStrikeSensor sensor, NSNumberGlass glass, float punchSpeed)
        {
            // short, visible, MEASURED capture onto the exact stop anchor (at most the 0.05 m anchor tolerance)
            NSTargetStep step;
            if (level.TryGetCurrentStep(out step) && Math.Abs(tracker.U - step.AnchorU) > 1e-9)
            {
                tracker.MoveTo(step.AnchorU);
                if (locomotion != null) locomotion.SnapRigToTrack();
            }
            glass.Break();
            float power = Mathf.Clamp(punchSpeed / Mathf.Max(0.1f, strikeSettings.minPunchSpeed), 1f, 2f);
            if (shards != null) shards.Burst(glass.Centre, glass.transform.rotation, glass.FaceNormal, glass.AccentColor, power);
            if (audioBank != null) audioBank.PlayShatter(glass.Centre, power);
            if (haptics != null) haptics.Punch(sensor, power);
            Hint("SMASHED " + NSTrackGeometry.Label(glass.StationId) + "!", NSPalette.Success, true, 1.5f);
            level.RegisterHit(glass.StationId);
        }

        void Hint(string text, Color color, bool force, float seconds = 3f)
        {
            if (!force && Time.time < nextHintTime) return;
            nextHintTime = Time.time + 2.5f;
            // one place only: the small HUD strip
            if (hud != null) hud.ShowHint(text, color, seconds);
        }

        void Update()
        {
            if (sm.Current != NSGameState.TravelAndSmash) { SetReach(null); return; }
            UpdateReach();
            UpdateAimHint();
        }

        void UpdateReach()
        {
            int next = level.NextSmashStation;
            NSNumberGlass target = null;
            if (next >= 0 && stations != null && next < stations.Length && stations[next] != null) target = stations[next].glass;
            if (target != null && !target.IsBroken && level.AtCurrentAnchor(tracker.U) && xr != null)
            {
                var h = xr.Head.position; var c = target.Centre;
                if (new Vector2(h.x - c.x, h.z - c.z).magnitude <= strikeSettings.nearRange)
                {
                    SetReach(target);
                    Hint(xr.DesktopMode ? "Press Space (or click the window) to punch the glass." : "Make a fist and PUNCH the glass!", NSPalette.InReachWhite, false);
                    return;
                }
            }
            SetReach(null);
        }

        void SetReach(NSNumberGlass g)
        {
            if (reachGlass == g) return;
            if (reachGlass != null) reachGlass.SetInReach(false);
            reachGlass = g;
            if (reachGlass != null) reachGlass.SetInReach(true);
        }

        /// <summary>"Move closer" when a controller points at a distant window (hint only; rays never smash).</summary>
        void UpdateAimHint()
        {
            if (sensors == null || Time.time < nextHintTime) return;
            foreach (var s in sensors)
            {
                if (s == null || !s.isActiveAndEnabled || !s.Active) continue;
                int n = Physics.RaycastNonAlloc(s.transform.position, s.transform.forward, aimHits, 25f, s.glassMask, QueryTriggerInteraction.Collide);
                for (int i = 0; i < n; i++)
                {
                    var g = aimHits[i].collider != null ? aimHits[i].collider.GetComponentInParent<NSNumberGlass>() : null;
                    if (g == null || g.IsBroken) continue;
                    if (NSTrackGeometry.DistanceToStation(tracker.U, g.StationId) > strikeSettings.approachTolerance)
                    {
                        Hint("Move closer to window " + NSTrackGeometry.Label(g.StationId) + " - pointing cannot smash glass.", NSPalette.NextGold, false);
                        return;
                    }
                }
            }
        }
    }
}
