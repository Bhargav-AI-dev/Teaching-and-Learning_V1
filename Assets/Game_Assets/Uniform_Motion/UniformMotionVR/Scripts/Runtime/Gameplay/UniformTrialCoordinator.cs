using System;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>What happened physically during one guided attempt.</summary>
    public struct UniformRunOutcome
    {
        public bool Hit;
        public UniformTargetMover HitTarget;
        public float HitTime;
        public Vector3 HitPoint;
        public bool TimedOut;
    }

    /// <summary>Everything an attempt needs; both bodies start from the same clock event.</summary>
    public struct UniformAttemptPlan
    {
        public UniformGuidedBall Ball;
        public Vector3 BallOrigin;
        public Vector3 BallVelocity;
        public float ExpectedArrival;
        public float FlightLimit;
        public UniformTargetMover FocusTarget;
        public bool TargetMoves;
        public Vector3 TargetOrigin;
        public Vector3 TargetVelocity;
        public float TargetExitTime;
    }

    /// <summary>
    /// Starts demonstrations and attempts from one clock event, evaluates every body analytically from the shared
    /// clock, sweeps the ball between consecutive analytic positions and reports exactly one outcome per attempt.
    /// </summary>
    public sealed class UniformTrialCoordinator : MonoBehaviour
    {
        [SerializeField] internal UniformSimulationClock clock;
        [SerializeField] internal UniformSweptHitDetector detector;
        [SerializeField] internal UniformReplayRecorder recorder;
        [SerializeField] internal float postHitHold = 0.9f;
        [SerializeField] internal float postMissHold = 0.4f;
        [SerializeField] internal float timeoutPadding = 3f;

        enum Mode { Idle, Demonstration, Attempt }

        Mode mode;
        float start;
        float demoDuration;
        float lastElapsed;
        UniformTargetMover demoTarget;
        UniformMotionSegment targetSegment;
        UniformMotionSegment ballSegment;
        UniformAttemptPlan plan;
        bool resolved;
        float holdUntil;
        UniformRunOutcome outcome;

        public event Action<float> Ticked;
        public event Action DemonstrationFinished;
        public event Action<UniformRunOutcome> AttemptFinished;

        public bool IsRunning => mode != Mode.Idle;
        public bool IsAttempt => mode == Mode.Attempt;
        public float Elapsed => mode == Mode.Idle ? lastElapsed : Mathf.Max(0f, clock.Time - start);
        public UniformMotionSegment TargetSegment => targetSegment;
        public UniformMotionSegment BallSegment => ballSegment;
        public float RunStart => start;
        public IUniformSimulationClock Clock => clock;

        void OnEnable() { if (clock != null) clock.Stepped += OnStepped; }
        void OnDisable() { if (clock != null) clock.Stepped -= OnStepped; }

        public void Configure(float hitHold, float padding) { postHitHold = hitHold; timeoutPadding = padding; }

        public void StartDemonstration(UniformTargetMover target, Vector3 origin, Vector3 velocity, float duration)
        {
            mode = Mode.Idle;
            start = clock.Time;
            demoTarget = target;
            demoDuration = duration;
            targetSegment = new UniformMotionSegment(origin, velocity, start, duration);
            target.BeginRun(targetSegment);
            if (recorder != null) recorder.Begin();
            mode = Mode.Demonstration;
            Ticked?.Invoke(0f);
        }

        public void StartAttempt(UniformAttemptPlan attemptPlan)
        {
            mode = Mode.Idle;
            plan = attemptPlan;
            start = clock.Time;
            ballSegment = new UniformMotionSegment(plan.BallOrigin, plan.BallVelocity, start, plan.ExpectedArrival);
            plan.Ball.Launch(ballSegment);
            if (plan.TargetMoves && plan.FocusTarget != null)
            {
                targetSegment = new UniformMotionSegment(plan.TargetOrigin, plan.TargetVelocity, start, plan.TargetExitTime);
                plan.FocusTarget.BeginRun(targetSegment);
            }
            else if (plan.FocusTarget != null)
            {
                targetSegment = new UniformMotionSegment(plan.FocusTarget.Position, Vector3.zero, start, plan.FlightLimit);
            }
            resolved = false;
            outcome = default;
            if (recorder != null) recorder.Begin();
            mode = Mode.Attempt;
            Ticked?.Invoke(0f);
        }

        public void Cancel()
        {
            if (mode == Mode.Attempt && plan.FocusTarget != null) plan.FocusTarget.StopRun();
            if (mode == Mode.Demonstration && demoTarget != null) demoTarget.StopRun();
            mode = Mode.Idle;
        }

        void OnStepped(float previous, float now)
        {
            if (mode == Mode.Demonstration) StepDemonstration(now);
            else if (mode == Mode.Attempt) StepAttempt(Mathf.Max(previous, start), now);
        }

        void StepDemonstration(float now)
        {
            float e = now - start;
            bool done = e >= demoDuration;
            float t = done ? start + demoDuration : now;
            demoTarget.ApplyTime(t);
            Record(Mathf.Min(e, demoDuration), Vector3.zero, false, demoTarget.Position, true);
            Ticked?.Invoke(Mathf.Min(e, demoDuration));
            if (!done) return;
            demoTarget.StopRun();
            lastElapsed = demoDuration;
            mode = Mode.Idle;
            DemonstrationFinished?.Invoke();
        }

        void StepAttempt(float previous, float now)
        {
            float e0 = previous - start;
            float e1 = now - start;
            var target = plan.FocusTarget;
            bool targetRunning = plan.TargetMoves && target != null && target.IsRunning;
            if (targetRunning)
            {
                target.ApplyTime(now);
                if (e1 >= plan.TargetExitTime) target.Hide();
            }

            if (!resolved)
            {
                Vector3 from = ballSegment.Evaluate(previous);
                Vector3 to = ballSegment.Evaluate(now);
                plan.Ball.ApplyTime(now);
                // Sweep in the target's frame: shift the start by the target's own motion during this step.
                Vector3 shift = targetRunning ? targetSegment.Evaluate(now) - targetSegment.Evaluate(previous) : Vector3.zero;
                if (detector.Sweep(from + shift, to, plan.Ball.Radius, out UniformTargetHitSensor sensor, out float fraction))
                {
                    float hitE = Mathf.Max(0f, e0 + fraction * (e1 - e0));
                    Vector3 ballAtHit = ballSegment.Evaluate(start + hitE);
                    Vector3 stick = ballAtHit;
                    var hitTarget = sensor.Target;
                    if (hitTarget == target && targetRunning) stick = target.Position + (ballAtHit - targetSegment.Evaluate(start + hitE));
                    plan.Ball.Finish(stick, hitTarget.Body.transform);
                    hitTarget.Show(UniformTargetVisualState.Hit);
                    outcome = new UniformRunOutcome { Hit = true, HitTarget = hitTarget, HitTime = hitE, HitPoint = ballAtHit };
                    resolved = true;
                    holdUntil = now + postHitHold;
                }
                else if (e1 >= plan.FlightLimit || e1 >= plan.ExpectedArrival + timeoutPadding)
                {
                    outcome = new UniformRunOutcome { Hit = false, TimedOut = e1 < plan.FlightLimit, HitTime = e1 };
                    plan.Ball.HideBall();
                    resolved = true;
                    holdUntil = now + postMissHold;
                }
            }

            bool ballVisible = plan.Ball.gameObject.activeSelf;
            Record(e1, plan.Ball.Position, ballVisible, target != null ? target.Position : Vector3.zero, target != null && !target.IsHidden);
            Ticked?.Invoke(e1);
            if (resolved && now >= holdUntil)
            {
                lastElapsed = e1;
                mode = Mode.Idle;
                AttemptFinished?.Invoke(outcome);
            }
        }

        void Record(float time, Vector3 ball, bool ballVisible, Vector3 target, bool targetVisible)
        {
            if (recorder != null) recorder.Record(new UniformReplaySample(time, ball, ballVisible, target, targetVisible));
        }
    }
}