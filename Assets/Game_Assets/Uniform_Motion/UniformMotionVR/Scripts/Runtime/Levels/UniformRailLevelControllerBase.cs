using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>
    /// Shared logic of Levels 2 and 3: a target moving at constant signed velocity on the measured rail, a learner
    /// marker on the ruler, and a guided ball that reaches the marked point in exactly T seconds. Both bodies start
    /// on the same clock event; they meet only if the marker is at x = x0 + vT.
    /// </summary>
    public abstract class UniformRailLevelControllerBase : UniformMotionLevelControllerBase
    {
        [SerializeField] internal float faceHalfThickness = 0.03f;
        [SerializeField] internal float flightOvershootSeconds = 1.2f;

        protected UniformTargetMover target;
        protected float predictedX;
        protected bool hasMarker;
        float markerCursor;

        public override bool CanSubmit => hasMarker;
        public float PredictedX => predictedX;
        public bool HasMarker => hasMarker;
        public UniformTargetMover Target => target;
        public float CorrectX => variant.CorrectPosition;
        protected Vector3 RulerDirection => b.rail.Geometry.RailDirection;

        protected Vector3 StartPoint => b.rail.WorldPoint(variant.x0);
        protected Vector3 TargetVelocity => RulerDirection * variant.velocity;

        protected override void OnPrepare()
        {
            for (int s = 0; s < b.targetPool.StandCount; s++) b.targetPool.Stand(s).Hide();
            target = b.targetPool.Rail;
            target.Hide();
            b.rail.Configure(variant.rulerReversed, variant.railDepthOffset);
            target.TryResetHidden(StartPoint);
            target.Body.transform.rotation = Quaternion.LookRotation(b.rail.transform.forward, Vector3.up);
            hasMarker = false;
            predictedX = 0f;
            markerCursor = variant.x0;
            b.ruler.Accepting = false;
            var g = b.graph;
            g.Configure(Mathf.Max(4f, variant.horizon + 1f), b.rail.Length, "Position x on the ruler (m)", "Target: position-time  (slope = v)");
            g.SetVisible(false);
            OnPrepareRail();
        }

        protected abstract void OnPrepareRail();

        protected void ShowTargetAtStart()
        {
            target.TryResetHidden(StartPoint);
            target.Show(UniformTargetVisualState.Solid);
            if (target.Arrow != null) target.Arrow.Show(variant.velocity, RulerDirection);
        }

        public override void BeginPrediction()
        {
            b.ruler.Accepting = true;
            b.predictionPanel.ShowMarker(MarkerPrompt());
            b.predictionPanel.Unlock();
            if (hasMarker) { b.predictionPanel.SetMarkerReadout("Marker:  <b>" + F(predictedX) + " m</b>"); b.predictionPanel.SetConfirm(true, "CONFIRM"); }
        }

        protected abstract string MarkerPrompt();

        public override string PredictionInstruction()
        {
            return "PREDICT: point at the ruler and press trigger / click to place your marker (\u2190 \u2192 to adjust), then CONFIRM (ENTER / A).";
        }

        public override void SetMarker(float coordinate)
        {
            if (PredictionCommitted) return;
            coordinate = Mathf.Clamp(UniformMotionMath.SnapToStep(coordinate, Settings.markerStep), 0f, b.rail.Length);
            predictedX = coordinate;
            markerCursor = coordinate;
            hasMarker = true;
            b.learnerMarker.Place(b.rail, coordinate);
            b.predictionPanel.SetMarkerReadout("Marker:  <b>" + F(coordinate) + " m</b>");
            b.predictionPanel.SetConfirm(true, "CONFIRM");
            events.RaiseHaptic(UniformHapticKind.Marker);
        }

        public override void NudgeMarker(int direction)
        {
            if (PredictionCommitted) return;
            float start = hasMarker ? predictedX : markerCursor;
            float next = hasMarker ? b.ruler.Nudge(start, direction) : start;
            SetMarker(next);
        }

        public override bool SubmitPrediction()
        {
            if (!hasMarker || PredictionCommitted) return false;
            PredictionCommitted = true;
            b.ruler.Accepting = false;
            b.predictionPanel.Lock();
            b.predictionPanel.SetHint("Your marker: <b>x = " + F(predictedX) + " m</b> at t = " + F(variant.horizon) + " s (locked)");
            return true;
        }

        public override void EnterReady()
        {
            Vector3 p = b.rail.WorldPoint(predictedX);
            b.launcher.AimAt(p, Vector3.Distance(Flat(p), Flat(b.launcher.Muzzle)), true);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        public override void ResetTrial()
        {
            base.ResetTrial();
            hasMarker = false;
            predictedX = 0f;
        }

        /// <summary>Where the ball centre must be at T so that it just touches a target face centred on the marker.</summary>
        public Vector3 BallEndPoint(float coordinate)
        {
            Vector3 p = b.rail.WorldPoint(coordinate);
            Vector3 d = (p - b.launcher.Muzzle).normalized;
            Vector3 n = b.rail.transform.forward;
            float along = (b.settings.ballRadius + faceHalfThickness) / Mathf.Max(0.3f, Vector3.Dot(d, n));
            return p - d * along;
        }

        public float RequiredBallSpeed(float coordinate)
        {
            return Vector3.Distance(BallEndPoint(coordinate), b.launcher.Muzzle) / variant.horizon;
        }

        public override bool TryLaunch(out string problem)
        {
            problem = null;
            if (!PredictionCommitted) { problem = "Confirm your marker first."; return false; }
            if (!b.launcher.HasBall) { problem = "Put the ball in the launcher first (grip / E)."; return false; }
            if (!b.launcher.TryFlightTo(BallEndPoint(predictedX), variant.horizon, 0f, Settings.minBallSpeed, Settings.maxBallSpeed, out UniformMotionSegment flight, out float speed))
            {
                problem = "The launcher cannot reach that point in " + F(variant.horizon) + " s.";
                return false;
            }
            var ball = b.launcher.Release();
            b.launcher.HideGuide();
            // Hidden reset to x0, then start target and ball on the same clock event.
            target.Hide();
            ShowTargetAtStart();
            float exit = variant.velocity > 0f ? (b.rail.Length - variant.x0) / variant.velocity : variant.x0 / -variant.velocity;
            var plan = new UniformAttemptPlan
            {
                Ball = ball,
                BallOrigin = flight.Origin,
                BallVelocity = flight.Velocity,
                ExpectedArrival = variant.horizon,
                FlightLimit = variant.horizon + flightOvershootSeconds,
                FocusTarget = target,
                TargetMoves = true,
                TargetOrigin = StartPoint,
                TargetVelocity = TargetVelocity,
                TargetExitTime = Mathf.Max(exit, variant.horizon + 0.25f)
            };
            launchedBallSpeed = speed;
            b.coordinator.StartAttempt(plan);
            OnLaunched();
            return true;
        }

        protected float launchedBallSpeed;
        public float LaunchedBallSpeed => launchedBallSpeed;

        protected virtual void OnLaunched() { }

        public override void OnTick(float elapsed)
        {
            b.hud.SetTelemetry(telemetryFormat, elapsed, b.rail.Coordinate(target.Position));
            if (b.coordinator.IsRunning)
            {
                float t = Mathf.Min(elapsed, variant.horizon);
                b.breadcrumbs.ShowFootprints(b.coordinator.TargetSegment, t, UniformTargetVisualState.Ghost);
                b.graph.PlotTarget(variant.x0, variant.velocity, t);
            }
        }

        public override UniformMotionAttemptResult Evaluate(UniformRunOutcome o)
        {
            bool hit = o.Hit && o.HitTarget == target;
            float errorAtT = UniformMotionMath.SpatialError(predictedX, variant.CorrectPosition);
            return UniformMotionAttemptEvaluator.EvaluateInterception(Id, variant.id, predictedX, variant.CorrectPosition, hit, o.HitTime, variant.horizon, errorAtT,
                Settings.PositionTolerance(Generous), Settings.TimeTolerance(Generous));
        }

        public override void ShowResult(UniformMotionAttemptResult r)
        {
            target.Hide();
            if (target.Arrow != null) target.Arrow.Hide();
            b.correctReveal.Place(b.rail, variant.CorrectPosition);
            var seg = new UniformMotionSegment(StartPoint, TargetVelocity, 0f, variant.horizon);
            b.breadcrumbs.ShowFootprints(seg, variant.horizon, UniformTargetVisualState.Ghost);
            var g = b.graph;
            g.SetVisible(true);
            g.PlotTarget(variant.x0, variant.velocity, variant.horizon);
            g.ShowMarker(variant.horizon, predictedX);
            g.ShowCorrect(variant.horizon, variant.CorrectPosition);
            string body = "Your marker:  <b>x = " + F(predictedX) + " m</b>\n" +
                          "Target at t = " + F(variant.horizon) + " s:  <b>x = " + F(variant.CorrectPosition) + " m</b>\n" +
                          Substitution() + "\n" +
                          "Marker error:  " + F(r.PredictionError) + " m" + (r.Hit ? "     Hit at t = " + F(r.HitTime) + " s" : "     No hit");
            b.evidencePanel.Show(r.Success ? "EVIDENCE \u2014 SUCCESS" : "EVIDENCE", body);
        }

        protected string Substitution()
        {
            return "d = vt = " + FS(variant.velocity) + " \u00D7 " + F(variant.horizon) + " = <b>" + FS(variant.Displacement) + " m</b>     " +
                   "x = x<sub>0</sub> + d = " + F(variant.x0) + " " + (variant.Displacement >= 0f ? "+ " : "\u2212 ") + F(Mathf.Abs(variant.Displacement)) + " = <b>" + F(variant.CorrectPosition) + " m</b>";
        }

        public override string FailureEvidence(UniformMotionAttemptResult r)
        {
            return UniformFailureReasonText.Describe(r.Reason) + "\n\n" +
                   "Your marker:  <b>" + F(predictedX) + " m</b>     Actual position:  <b>" + F(variant.CorrectPosition) + " m</b>     Error:  " + F(r.PredictionError) + " m\n" +
                   "Known:  x<sub>0</sub> = " + F(variant.x0) + " m,  v = " + FS(variant.velocity) + " m/s,  T = " + F(variant.horizon) + " s\n" +
                   Substitution() + "\n<size=80%>Displacement d is how far it moved; final position x is where it ended up.</size>";
        }

        protected override string HintText(int level)
        {
            switch (level)
            {
                case 1: return "Hint 1: every second the target moves the same <b>" + F(Mathf.Abs(variant.velocity)) + " m</b> " + (variant.velocity > 0f ? "towards larger numbers" : "towards smaller numbers") + ".";
                case 2: return "Hint 2: displacement <b>d = v \u00D7 t</b> = " + FS(variant.velocity) + " \u00D7 " + F(variant.horizon) + ";  then <b>x = x<sub>0</sub> + d</b>.";
                default: return "Hint 3: d = " + FS(variant.Displacement) + " m, so x = " + F(variant.x0) + (variant.Displacement >= 0f ? " + " : " \u2212 ") + F(Mathf.Abs(variant.Displacement)) + " = ?";
            }
        }

        public override void ResetLevel()
        {
            base.ResetLevel();
            if (b == null) return;
            if (target != null) target.Hide();
            b.ruler.Accepting = false;
        }
    }
}