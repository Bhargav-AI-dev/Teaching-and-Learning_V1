using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Guarded lesson flow: Boot, Introduction, Assembly, LevelComplete, EscapeTasks, HatchUnlocked, Gallery, FinalAssessment,
    /// Remediation or TopicComplete. Owns station moves, popups, persistence and score routing. Pause is an overlay.
    /// </summary>
    public sealed class EomGameFlowController : MonoBehaviour
    {
        public EomGameConfig config;
        public EomProgressRepository repository;
        public EomVariantSelector selector;
        public EomRetryController retry;
        public EomInputRouter router;
        public EomPlayerStationController stations;
        public EomAssemblyController assembly;
        public EomEscapeController escape;
        public EomGalleryController gallery;
        public EomFinalAssessmentController assessment;
        public EomInstructionPresenter instructions;
        public EomLevelResultPresenter levelResult;
        public EomPausePresenter pause;
        public EomTitlePresenter title;
        public EomBlockRecovery recovery;
        public EomHatchController finalExit;
        public EomNextTopicGateway gateway;
        public EomProceduralAudio audioFx;
        public Transform[] popupAnchors = new Transform[3];
        public bool autoStart = true;

        public EomGameState State { get; private set; } = EomGameState.Boot;
        public int CompletedLevel { get; private set; }
        public EomAssessmentRoute? LastRoute { get; private set; }
        public int Transitions { get; private set; }
        public EomSessionProgress Progress { get; private set; }
        public event Action<EomGameState> StateChanged;
        bool wired;

        static readonly Dictionary<EomGameState, EomGameState[]> Allowed = new Dictionary<EomGameState, EomGameState[]>
        {
            { EomGameState.Boot, new[] { EomGameState.Introduction } },
            { EomGameState.Introduction, new[] { EomGameState.Assembly, EomGameState.EscapeTasks, EomGameState.Gallery, EomGameState.FinalAssessment } },
            { EomGameState.Assembly, new[] { EomGameState.LevelComplete } },
            { EomGameState.LevelComplete, new[] { EomGameState.EscapeTasks, EomGameState.Assembly, EomGameState.Gallery, EomGameState.FinalAssessment } },
            { EomGameState.EscapeTasks, new[] { EomGameState.HatchUnlocked } },
            { EomGameState.HatchUnlocked, new[] { EomGameState.Gallery, EomGameState.EscapeTasks } },
            { EomGameState.Gallery, new[] { EomGameState.LevelComplete } },
            { EomGameState.FinalAssessment, new[] { EomGameState.Remediation, EomGameState.TopicComplete } },
            { EomGameState.Remediation, new[] { EomGameState.Assembly, EomGameState.EscapeTasks } },
            { EomGameState.TopicComplete, new[] { EomGameState.Introduction } },
        };

        public static bool IsAllowed(EomGameState from, EomGameState to)
        {
            EomGameState[] next;
            return Allowed.TryGetValue(from, out next) && Array.IndexOf(next, to) >= 0;
        }

        bool Go(EomGameState to)
        {
            if (!IsAllowed(State, to)) { Debug.LogWarning("[Eom] blocked transition " + State + " -> " + to); return false; }
            State = to;
            Transitions++;
            if (StateChanged != null) StateChanged(to);
            return true;
        }

        void Start() { if (autoStart) Boot(); }

        void Wire()
        {
            if (wired) return;
            wired = true;
            assembly.Completed += OnAssemblyCompleted;
            escape.Completed += OnEscapeCompleted;
            escape.TaskSolved += fam => { if (Progress.MarkSolved(Progress.escapeSolved, fam)) Save(); };
            gallery.Completed += OnGalleryCompleted;
            assessment.Finished += OnAssessmentFinished;
            if (instructions.primaryButton != null) instructions.primaryButton.Pressed += b => OnPrimary();
            if (instructions.secondaryButton != null) instructions.secondaryButton.Pressed += b => RestartTopic();
            if (levelResult.continueButton != null) levelResult.continueButton.Pressed += b => Continue();
            if (levelResult.replayButton != null) levelResult.replayButton.Pressed += b => Replay();
            if (assessment.presenter != null && assessment.presenter.continueButton != null) assessment.presenter.continueButton.Pressed += b => AfterAssessment();
            router.CommandRaised += OnCommand;
            router.PauseChanged += p => { if (pause != null) pause.SetVisible(p); };
            if (pause != null)
            {
                pause.Wire();
                if (pause.resumeButton != null) pause.resumeButton.Pressed += b => router.SetPaused(false);
                if (pause.recenterButton != null) pause.recenterButton.Pressed += b => stations.Recenter();
                if (pause.recoverButton != null) pause.recoverButton.Pressed += b => { if (recovery != null) recovery.RecoverAll(); };
                if (pause.restartButton != null) pause.restartButton.Pressed += b => { router.SetPaused(false); RestartTopic(); };
            }
        }

        void Save() { repository.Current = Progress; repository.Save(); }

        public void Boot()
        {
            config.EnsureContent();
            Progress = repository.Load();
            selector.History = Progress.history;
            selector.SetSeed(config.seed);
            if (gateway != null) gateway.nextTopicSceneName = config.nextTopicSceneName;
            Wire();
            if (levelResult != null) levelResult.Hide();
            if (assessment.presenter != null) assessment.presenter.SetVisible(false);
            if (pause != null) pause.SetVisible(false);
            if (finalExit != null) { finalExit.Lock(); finalExit.SetMessage("EXIT LOCKED", "FINISH THE FINAL CHECK"); }
            Go(EomGameState.Introduction);
            ShowIntroduction();
        }

        void ShowIntroduction()
        {
            stations.Place(0);
            assembly.Deactivate(); escape.Deactivate(); gallery.Deactivate();
            if (Progress.level >= 5) Progress.ResetFrom(1);
            if (popupAnchors.Length > 0) instructions.PlaceAt(popupAnchors[0]);
            bool resume = Progress.level > 1;
            instructions.Show("9. EQUATIONS OF MOTION",
                "Complete the challenges in three levels to open the exit.\n\nLevel 1  Equation Assembly \u2014 build all three equations.\nLevel 2  Kinematics Escape Room \u2014 solve three problems to open the hatch.\nLevel 3  Equation Shooting Gallery \u2014 pick the equation that solves each problem.\n\n" + EomEquationDefinition.Condition,
                resume ? "CONTINUE LEVEL " + Mathf.Min(Progress.level, 4) : "START",
                resume ? "RESTART TOPIC" : null);
            if (title != null) title.SetSubtitle("Complete the challenges in three levels to open the exit.");
        }

        void OnPrimary()
        {
            if (State != EomGameState.Introduction) return;
            instructions.Hide();
            switch (Progress.level)
            {
                case 2: EnterEscape(Progress.escapeSolved.Count == 0 && retry.level2.attempts == 0); break;
                case 3: EnterGallery(true); break;
                case 4: EnterAssessment(); break;
                default: EnterAssembly(Progress.layoutId); break;
            }
        }

        public void RestartTopic()
        {
            repository.Clear();
            Progress = repository.Current;
            selector.History = Progress.history;
            selector.SetSeed(config.seed);
            retry.ResetLevel(1); retry.ResetLevel(2); retry.ResetLevel(3);
            if (levelResult != null) levelResult.Hide();
            if (assessment.presenter != null) assessment.presenter.SetVisible(false);
            if (finalExit != null) finalExit.Lock();
            router.CancelHolds();
            State = EomGameState.Introduction;   // explicit reset from any state (pause menu / play again)
            Transitions++;
            if (StateChanged != null) StateChanged(State);
            ShowIntroduction();
        }

        void Station(int i, Action begin)
        {
            if (stations != null) stations.GoTo(i, begin); else begin();
        }

        public void EnterAssembly(int layoutId)
        {
            if (!Go(EomGameState.Assembly)) return;
            Progress.level = 1; Progress.layoutId = layoutId; Save();
            escape.Deactivate(); gallery.Deactivate();
            Station(0, () => assembly.Begin(EomAssemblyLayout.Generate(layoutId, config.seed)));
        }

        void OnAssemblyCompleted()
        {
            if (!Go(EomGameState.LevelComplete)) return;
            CompletedLevel = 1;
            Progress.level = 2; Save();
            ShowResult(assembly.Result(), "CONTINUE TO LEVEL 2", 0);
        }

        void ShowResult(EomLevelResult r, string label, int anchor)
        {
            if (anchor >= 0 && anchor < popupAnchors.Length) levelResult.PlaceAt(popupAnchors[anchor]);
            levelResult.Show(r, label);
            if (audioFx != null) audioFx.Play(EomSound.Fanfare);
        }

        public void EnterEscape(bool firstAttempt)
        {
            if (!Go(EomGameState.EscapeTasks)) return;
            Progress.level = 2; Save();
            assembly.Deactivate(); gallery.Deactivate();
            Station(1, () => escape.Begin(firstAttempt, Progress.escapeSolved));
        }

        void OnEscapeCompleted()
        {
            if (!Go(EomGameState.HatchUnlocked)) return;
            CompletedLevel = 2;
            Progress.level = 3; Save();
            ShowResult(escape.Result(), "GO THROUGH THE HATCH", 1);
        }

        public void EnterGallery(bool firstAttempt)
        {
            if (!Go(EomGameState.Gallery)) return;
            Progress.level = 3; Save();
            if (escape.hatch != null) escape.hatch.Unlock();
            assembly.Deactivate(); escape.Deactivate();
            Station(2, () => gallery.Begin(firstAttempt, Progress.gallerySolved));
        }

        void OnGalleryCompleted()
        {
            if (!Go(EomGameState.LevelComplete)) return;
            CompletedLevel = 3;
            Progress.gallerySolved = gallery.SolvedFamilies();
            Progress.level = 4; Save();
            ShowResult(gallery.Result(), "START FINAL CHECK", 2);
        }

        public void EnterAssessment()
        {
            if (!Go(EomGameState.FinalAssessment)) return;
            Progress.level = 4; Save();
            assembly.Deactivate(); escape.Deactivate(); gallery.Deactivate();
            Station(2, () => assessment.Begin(Progress.assessmentRound));
        }

        void Continue()
        {
            if (State != EomGameState.LevelComplete && State != EomGameState.HatchUnlocked) return;
            levelResult.Hide();
            if (CompletedLevel == 1) EnterEscape(retry.level2.attempts == 0 && Progress.assessmentRound == 0);
            else if (CompletedLevel == 2) EnterGallery(retry.level3.attempts == 0 && Progress.assessmentRound == 0);
            else EnterAssessment();
        }

        void Replay()
        {
            if (State != EomGameState.LevelComplete && State != EomGameState.HatchUnlocked) return;
            levelResult.Hide();
            if (CompletedLevel == 1) EnterAssembly(selector.NextLayout(config.layoutCount));
            else if (CompletedLevel == 2) { Progress.escapeSolved.Clear(); EnterEscape(false); }
            else { Progress.gallerySolved.Clear(); EnterGallery(false); }
        }

        void OnAssessmentFinished(int correct)
        {
            Progress.assessmentRound++;
            Progress.lastScore = correct;
            var route = EomAssessmentRoutingPolicy.Route(correct);
            LastRoute = route;
            string summary = correct + " / 3 correct\n\n" + assessment.Summary() + "\n" + EomAssessmentRoutingPolicy.Describe(route);
            if (route == EomAssessmentRoute.TopicComplete)
            {
                Go(EomGameState.TopicComplete);
                Progress.level = 5; Progress.topicComplete = true; Save();
                if (finalExit != null) finalExit.Unlock();
                if (audioFx != null) audioFx.Play(EomSound.Fanfare);
                assessment.presenter.ShowSummary("TOPIC COMPLETE", summary, "FINISH");
            }
            else
            {
                Go(EomGameState.Remediation);
                Save();
                assessment.presenter.ShowSummary("KEEP PRACTISING", summary, "CONTINUE");
            }
        }

        void AfterAssessment()
        {
            if (State == EomGameState.TopicComplete)
            {
                assessment.presenter.SetVisible(false);
                if (gateway != null) gateway.Invoke();
                if (popupAnchors.Length > 2) instructions.PlaceAt(popupAnchors[2]);
                if (gateway == null || !gateway.LastInvocationLoadedScene)
                    instructions.Show("TOPIC COMPLETE", "You assembled, applied and chose the three equations of motion.\nThe exit is open.", null, "PLAY AGAIN");
                return;
            }
            if (State != EomGameState.Remediation || !LastRoute.HasValue) return;
            assessment.presenter.SetVisible(false);
            if (LastRoute.Value == EomAssessmentRoute.RestartLevel2)
            {
                Progress.ResetFrom(2); retry.ResetLevel(2); retry.ResetLevel(3); Save();
                EnterEscape(false);
            }
            else
            {
                Progress.ResetFrom(1); retry.ResetLevel(1); retry.ResetLevel(2); retry.ResetLevel(3); Save();
                EnterAssembly(selector.NextLayout(config.layoutCount));
            }
        }

        void OnCommand(EomCommand c, int arg)
        {
            if (c == EomCommand.Recenter) { stations.Recenter(); return; }
            if (router.Paused) return;
            switch (c)
            {
                case EomCommand.Recover: if (recovery != null) recovery.RecoverAll(); return;
                case EomCommand.Hint:
                    if (State == EomGameState.Assembly) assembly.ShowHint();
                    else if (State == EomGameState.EscapeTasks) escape.ShowHint();
                    else if (State == EomGameState.Gallery) gallery.ShowHint();
                    return;
                case EomCommand.Confirm:
                    Confirm();
                    return;
            }
            if (State == EomGameState.EscapeTasks) { escape.Command(c, arg); return; }
            if (c == EomCommand.Submit) { Confirm(); return; }
            if (c != EomCommand.Digit && c != EomCommand.Choice) return;
            if (State == EomGameState.FinalAssessment && assessment.Active) assessment.Choose(arg - 1);
            else if (State == EomGameState.Gallery && arg >= 1 && arg <= gallery.targets.Length) gallery.Select(gallery.targets[arg - 1].Equation, gallery.targets[arg - 1]);
        }

        void Confirm()
        {
            switch (State)
            {
                case EomGameState.Introduction: if (instructions.Visible) OnPrimary(); break;
                case EomGameState.LevelComplete:
                case EomGameState.HatchUnlocked: if (levelResult.Visible) Continue(); break;
                case EomGameState.Gallery: gallery.Next(); break;
                case EomGameState.Remediation:
                case EomGameState.TopicComplete: AfterAssessment(); break;
            }
        }
    }
}