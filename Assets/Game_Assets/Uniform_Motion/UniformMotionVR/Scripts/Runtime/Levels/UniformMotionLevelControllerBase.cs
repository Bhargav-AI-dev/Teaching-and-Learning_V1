using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Common trial lifecycle: preparing a variant, counters, prediction locking, hints, evidence and reset.</summary>
    public abstract class UniformMotionLevelControllerBase : MonoBehaviour, IUniformMotionLevelMode
    {
        [SerializeField] internal UniformMotionLevelDefinition definition;
        [SerializeField] internal GameObject levelRoot;
        [SerializeField] internal GameObject[] layoutGroups = new GameObject[0];

        protected UniformMotionSceneBindings b;
        protected UniformMotionSessionProgress progress;
        protected UniformMotionGameEvents events;
        protected UniformMotionChallengeVariant variant;
        protected int hintLevel;
        protected string telemetryFormat = "";
        int requiredOverride;
        int maxHints = 3;

        public UniformMotionLevelDefinition Definition => definition;
        public UniformMotionLevelId Id => definition.id;
        public UniformMotionChallengeVariant Variant => variant;
        public bool PredictionCommitted { get; protected set; }
        public bool RootActive => levelRoot != null && levelRoot.activeSelf;
        public int Successes => progress != null ? progress.successes[(int)Id] : 0;
        public int Required => requiredOverride > 0 ? requiredOverride : definition.successesRequired;
        public int MaxHints => maxHints;
        public int HintLevel => hintLevel;
        public abstract bool HasDemonstration { get; }
        public abstract bool CanSubmit { get; }
        protected UniformMotionGameSettings Settings => b.settings;
        protected bool Generous => progress != null && progress.generousTolerance;

        public void Initialize(UniformMotionSceneBindings bindings, UniformMotionSessionProgress sessionProgress, UniformMotionGameEvents gameEvents)
        {
            b = bindings;
            progress = sessionProgress;
            events = gameEvents;
        }

        /// <summary>A student's plan for this level: successes needed (0 = the definition's) and hints allowed (0-3).</summary>
        public void ApplyPlan(int successesRequired, int hintsAllowed)
        {
            requiredOverride = Mathf.Max(0, successesRequired);
            maxHints = Mathf.Clamp(hintsAllowed, 0, 3);
        }

        public virtual void Activate()
        {
            if (levelRoot != null) levelRoot.SetActive(true);
            b.hud.SetLevel(definition);
            b.physicsPanel.SetFocus(Id);
            b.ballHandler.SetLevel(Id);
        }

        public virtual void Deactivate()
        {
            ResetLevel();
            if (levelRoot != null) levelRoot.SetActive(false);
        }

        public void Prepare(UniformMotionChallengeVariant v)
        {
            variant = v;
            hintLevel = 0;
            PredictionCommitted = false;
            b.coordinator.Cancel();
            b.replayController.Stop();
            b.evidencePanel.Hide();
            b.breadcrumbs.Clear();
            b.learnerMarker.Clear();
            b.correctReveal.Clear();
            b.launcher.HideGuide();
            b.ballHandler.SetLevel(Id);
            for (int i = 0; i < layoutGroups.Length; i++) if (layoutGroups[i] != null) layoutGroups[i].SetActive(i == v.layoutIndex);
            OnPrepare();
            RefreshHud(0f);
        }

        protected abstract void OnPrepare();
        public virtual void Demonstrate() { }
        public virtual void OnDemonstrationFinished() { }
        public abstract void BeginPrediction();
        public virtual void SelectOption(int index) { }
        public virtual void SetMarker(float coordinate) { }
        public virtual void NudgeMarker(int direction) { }
        public virtual void Aim(Ray ray) { }
        public virtual void EnterReady() { }
        public abstract bool SubmitPrediction();
        public abstract bool TryLaunch(out string problem);
        public abstract UniformMotionAttemptResult Evaluate(UniformRunOutcome outcome);
        public abstract void ShowResult(UniformMotionAttemptResult result);
        public abstract string BriefingBody();
        public abstract string PredictionInstruction();
        public abstract string FailureEvidence(UniformMotionAttemptResult result);
        protected abstract string HintText(int level);
        public abstract void OnTick(float elapsed);

        /// <summary>Clears the learner's choice before a run (R / B). The variant stays the same.</summary>
        public virtual void ResetTrial()
        {
            PredictionCommitted = false;
            b.learnerMarker.Clear();
            b.launcher.HideGuide();
        }

        public virtual void ResetLevel()
        {
            if (b == null) return;
            b.coordinator.Cancel();
            b.breadcrumbs.Clear();
            b.learnerMarker.Clear();
            b.correctReveal.Clear();
            b.launcher.HideGuide();
        }

        public string NextHint()
        {
            if (hintLevel >= maxHints)
                return maxHints == 0 ? "Hints are off for this challenge. You can do it!" : "No more hints for this challenge.";
            hintLevel = Mathf.Min(maxHints, hintLevel + 1);
            progress.hintsUsed[(int)Id]++;
            return HintText(hintLevel);
        }

        protected void RefreshHud(float elapsed)
        {
            UpdateCards();
            b.hud.SetTelemetry(telemetryFormat, elapsed);
        }

        protected abstract void UpdateCards();

        protected string TrialLine => "Trial " + Mathf.Min(Successes + 1, Required) + " of " + Required;
        protected static string F(float v) { return UniformMotionMath.Format(v); }
        protected static string FS(float v) { return UniformMotionMath.FormatSigned(v); }
    }
}