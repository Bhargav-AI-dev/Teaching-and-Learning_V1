using System;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Initialize / brief / arm / run / evaluate / complete / fail lifecycle. Success and failure are decided here,
    /// never in UI. Evaluation takes read-only train views so the rules are testable without a scene.
    /// </summary>
    public abstract class VelocityLevelObjectiveBase : MonoBehaviour
    {
        readonly VelocityChecklist checklist = new VelocityChecklist();
        VelocityObjectiveStatus status = VelocityObjectiveStatus.Idle;
        float runStartTime;

        protected VelocityLevelVariant Variant { get; private set; }
        protected VelocityTuningProfile Tuning { get; private set; }
        protected int LevelIndex { get; private set; }

        public VelocityObjectiveStatus Status => status;
        public VelocityChecklist Checklist => checklist;
        public VelocityFailureReport LastFailure { get; private set; }
        public VelocitySuccessReport LastSuccess { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public float TimeLimitSeconds => Variant != null ? Variant.timeLimitSeconds : 0f;
        public abstract VelocityObjectiveType ObjectiveType { get; }

        public event Action<VelocityLevelObjectiveBase> StatusChanged;

        protected float StopThreshold => Tuning != null ? Tuning.stopThreshold : 0.05f;

        public void Initialize(int levelIndex, VelocityLevelVariant variant, VelocityTuningProfile tuning)
        {
            LevelIndex = levelIndex;
            Variant = variant;
            Tuning = tuning;
            ElapsedSeconds = 0f;
            LastFailure = default;
            LastSuccess = default;
            SetStatus(VelocityObjectiveStatus.Idle);
            OnInitialize();
        }

        public void Brief() { SetStatus(VelocityObjectiveStatus.Briefed); OnBrief(); }
        public void Arm() { SetStatus(VelocityObjectiveStatus.Armed); OnArm(); }

        public void Run(float time)
        {
            runStartTime = time;
            ElapsedSeconds = 0f;
            SetStatus(VelocityObjectiveStatus.Running);
            OnRun();
        }

        public VelocityObjectiveStatus Evaluate(IVelocityTrainView a, IVelocityTrainView b, float time)
        {
            if (status != VelocityObjectiveStatus.Running) return status;
            ElapsedSeconds = time - runStartTime;
            if (CheckRailEnd(a) || CheckRailEnd(b)) return status;
            OnEvaluate(a, b, ElapsedSeconds);
            if (status == VelocityObjectiveStatus.Running && Variant != null && ElapsedSeconds > Variant.timeLimitSeconds)
                Fail(VelocityFailureCause.Timeout, VelocityTrainId.A, TimeoutMessage(), TimeoutHint(), ElapsedSeconds);
            return status;
        }

        bool CheckRailEnd(IVelocityTrainView t)
        {
            if (t == null) return false;
            float half = t.LengthMetres * 0.5f;
            if (!VelocityTrainSafetySensor.IsBeyondRailEnd(t.RailDistance - half, t.RailDistance + half, t.RailMinimum, t.RailMaximum, 0.5f)) return false;
            Fail(VelocityFailureCause.RailEnd, t.Id, t.Id.DisplayName() + " reached the end of its track.",
                "Watch how much track is left ahead of each train, and how long it takes to slow down.", ElapsedSeconds);
            return true;
        }

        protected void Complete(float decisiveTime, string debrief)
        {
            if (status != VelocityObjectiveStatus.Running) return;
            LastSuccess = new VelocitySuccessReport(LevelIndex, decisiveTime, debrief);
            SetStatus(VelocityObjectiveStatus.Succeeded);
            OnCompleted();
        }

        protected void Fail(VelocityFailureCause cause, VelocityTrainId train, string message, string hint, float causalTime)
        {
            if (status != VelocityObjectiveStatus.Running) return;
            LastFailure = new VelocityFailureReport(LevelIndex, cause, train, message, hint, causalTime);
            SetStatus(VelocityObjectiveStatus.Failed);
            OnFailed();
        }

        void SetStatus(VelocityObjectiveStatus value)
        {
            if (status == value) return;
            status = value;
            StatusChanged?.Invoke(this);
        }

        /// <summary>Learner-facing objective (what to achieve, never how).</summary>
        public abstract string ObjectiveText { get; }

        /// <summary>One short live status line for the selected train (allocation-light; refreshed at a low rate).</summary>
        public virtual string LiveStatus(IVelocityTrainView a, IVelocityTrainView b, VelocityTrainId selected) { return string.Empty; }

        protected abstract void OnInitialize();
        protected virtual void OnBrief() { }
        protected virtual void OnArm() { }
        protected virtual void OnRun() { }
        protected abstract void OnEvaluate(IVelocityTrainView a, IVelocityTrainView b, float elapsed);
        protected virtual void OnCompleted() { }
        protected virtual void OnFailed() { }
        protected virtual string TimeoutMessage() { return "Time ran out before the objective was reached."; }
        protected virtual string TimeoutHint() { return "Watch both trains together and decide which one needs to change speed."; }

        /// <summary>Checked when START is pressed; a level can refuse to start with a message.</summary>
        public virtual bool CanStart(IVelocityTrainView a, IVelocityTrainView b, out string message) { message = null; return true; }

        /// <summary>True when this train has finished its run and should stop where it is.</summary>
        public virtual bool HasFinished(VelocityTrainId id) { return false; }

        /// <summary>Levels with a question after the run (Level 1: "Which train is faster?").</summary>
        public virtual bool HasQuestion => false;
        public virtual string QuestionPrompt => string.Empty;
        public virtual int CorrectAnswer => 0;

        /// <summary>Failure detected outside the rules (e.g. physical trigger contact backup).</summary>
        public void ReportExternalFailure(VelocityFailureCause cause, VelocityTrainId train, string message, string hint)
        {
            Fail(cause, train, message, hint, ElapsedSeconds);
        }

        /// <summary>
        /// Plain-language next step for the NEXT STEP panel (what to do now, never the exact solution), with the
        /// step number. Refreshed a few times per second, not per physics step.
        /// </summary>
        public virtual string NextStep(IVelocityTrainView a, IVelocityTrainView b, VelocityTrainId selected, out int step, out int steps)
        {
            step = 1; steps = 1;
            return ObjectiveText;
        }

        protected static string Choose(VelocityTrainId id) { return id == VelocityTrainId.A ? "Use the Train A controls" : "Use the Train B controls"; }

        /// <summary>Level 2 gate request. Other levels do not use gates.</summary>
        public virtual VelocityGateResult RequestGate(VelocityTrainId id, IVelocityTrainView train) { return VelocityGateResult.NotApplicable; }

        /// <summary>Level 2 crossing signal toggle. Returns false when the level has no crossing.</summary>
        public virtual bool ToggleCrossingSignal() { return false; }

        /// <summary>Level 3 bookkeeping for a reversal request refused while the train was moving.</summary>
        public virtual void NotifyRejectedReversal(VelocityTrainId id) { }

        /// <summary>Called by the flow once trains are frozen after a failure (for outlines, alarms).</summary>
        public virtual void ShowFailureHighlight(bool on) { }
    }
}