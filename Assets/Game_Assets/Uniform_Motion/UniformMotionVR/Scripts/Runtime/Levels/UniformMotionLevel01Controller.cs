using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>
    /// Level 1 - stationary targets. The targets rest (constant zero velocity); the guided red ball moves in a
    /// straight line at the prescribed constant speed. The learner predicts t = d / v, sockets the ball and launches.
    /// Success needs the right time AND a hit on the active target.
    /// </summary>
    public sealed class UniformMotionLevel01Controller : UniformMotionLevelControllerBase
    {
        [SerializeField] internal float[] slotYaw = { -21f, 0f, 21f };
        [SerializeField] internal float[] idleDistances = { 7f, 9f, 8f };
        [SerializeField] internal float maxRange = 16f;
        [SerializeField] internal float faceHalfThickness = 0.03f;

        readonly int[] order = { 0, 1, 2, 3 };
        readonly string[] labels = new string[4];
        int selected = -1;
        float predictedTime;
        UniformTargetMover active;
        int activeSlot;
        Vector3 activeDirection;
        System.Random rng = new System.Random(11);

        public override bool HasDemonstration => false;
        public override bool CanSubmit => selected >= 0;
        public UniformTargetMover ActiveTarget => active;
        public int ActiveSlot => activeSlot;
        public float PredictedTime => predictedTime;
        public int SelectedDisplay => selected;
        public float CorrectTime => variant.CorrectTime;

        /// <summary>Display index (0-based) whose answer equals d / v (used by tests and the autopilot).</summary>
        public int CorrectDisplayIndex
        {
            get
            {
                for (int i = 0; i < variant.timeOptions.Length; i++)
                    if (Mathf.Abs(variant.timeOptions[order[i]] - variant.CorrectTime) <= Settings.timeTolerance) return i;
                return -1;
            }
        }

        Vector3 SlotDirection(int slot)
        {
            float yaw = slotYaw[slot] + variant.slotYawOffset;
            return Quaternion.Euler(0f, yaw, 0f) * b.rail.transform.forward;
        }

        Vector3 TargetPosition(int slot, float distance)
        {
            // The ball centre travels exactly d before it touches the face.
            Vector3 dir = SlotDirection(slot);
            return b.launcher.Muzzle + dir * (distance + b.settings.ballRadius + faceHalfThickness);
        }

        protected override void OnPrepare()
        {
            activeSlot = Mathf.Clamp(Successes, 0, b.targetPool.StandCount - 1);
            for (int s = 0; s < b.targetPool.StandCount; s++)
            {
                var t = b.targetPool.Stand(s);
                float d = s == activeSlot ? variant.distance : idleDistances[s];
                t.Hide();
                t.TryResetHidden(TargetPosition(s, d));
                t.Body.transform.rotation = Quaternion.LookRotation(SlotDirection(s), Vector3.up);
                t.Show(s == activeSlot ? UniformTargetVisualState.Active : UniformTargetVisualState.Solid);
            }
            b.targetPool.Rail.Hide();
            active = b.targetPool.Stand(activeSlot);
            activeDirection = SlotDirection(activeSlot);
            int n = Mathf.Min(order.Length, variant.timeOptions.Length);
            for (int i = 0; i < order.Length; i++) order[i] = i;
            rng = new System.Random(variant.id.GetHashCode() ^ (progress.TotalAttempts * 7919));
            for (int i = n - 1; i > 0; i--) { int j = rng.Next(i + 1); int tmp = order[i]; order[i] = order[j]; order[j] = tmp; }
            for (int i = 0; i < n; i++) labels[i] = F(variant.timeOptions[order[i]]) + " s";
            selected = -1;
            predictedTime = 0f;
            telemetryFormat = "Distance  d = " + F(variant.distance) + " m\nBall speed  v = " + F(variant.ballSpeed) + " m/s\nTimer  {0:2} s";
            var g = b.graph;
            g.Configure(Mathf.Max(4f, Mathf.Ceil(variant.CorrectTime) + 2f), 14f, "Distance from launcher (m)", "Ball and target: distance-time");
            g.SetVisible(false);
            b.launcher.AimAt(active.Position, variant.distance, true);
            b.launcher.HideGuide();
        }

        protected override void UpdateCards()
        {
            b.hud.SetCounter(true, "TARGETS: " + Successes + "/" + Required);
            b.hud.SetInfoCard(false, "", "", "");
        }

        public override string BriefingBody()
        {
            return "<b>Observe \u2192 Predict \u2192 Test</b>\n" +
                   "The targets are at <color=#FFC928>rest</color>. Your guided ball moves in a <color=#FFC928>straight line at constant speed</color>.\n\n" +
                   "Target " + (activeSlot + 1) + ":  distance <b>d = " + F(variant.distance) + " m</b>,  ball speed <b>v = " + F(variant.ballSpeed) + " m/s</b>\n" +
                   "1. Choose how long the ball will take.   2. Put the red ball in the launcher.   3. Launch and compare.";
        }

        public override string PredictionInstruction()
        {
            return "PREDICT: how long will the ball take?  Choose an answer (1-4 or point + trigger), then CONFIRM (ENTER / A).";
        }

        public override void BeginPrediction()
        {
            b.predictionPanel.ShowTimeChoices("How long will the ball take to reach target " + (activeSlot + 1) + "?\n<size=80%>d = " + F(variant.distance) + " m,  v = " + F(variant.ballSpeed) + " m/s   <color=#3FD8F0>(t = d \u00F7 v)</color></size>", Labels());
            b.predictionPanel.Unlock();
            if (selected >= 0) { b.predictionPanel.SetSelected(selected); b.predictionPanel.SetConfirm(true, "CONFIRM"); }
            b.ruler.Accepting = false;
        }

        string[] Labels()
        {
            int n = Mathf.Min(order.Length, variant.timeOptions.Length);
            var a = new string[n];
            for (int i = 0; i < n; i++) a[i] = labels[i];
            return a;
        }

        public override void SelectOption(int index)
        {
            if (PredictionCommitted || index < 0 || index >= Mathf.Min(order.Length, variant.timeOptions.Length)) return;
            selected = index;
            b.predictionPanel.SetSelected(index);
            b.predictionPanel.SetConfirm(true, "CONFIRM");
            events.RaiseHaptic(UniformHapticKind.Marker);
        }

        public override bool SubmitPrediction()
        {
            if (!CanSubmit || PredictionCommitted) return false;
            predictedTime = variant.timeOptions[order[selected]];
            PredictionCommitted = true;
            b.predictionPanel.Lock();
            b.predictionPanel.SetHint("Your prediction: <b>" + F(predictedTime) + " s</b> (locked)");
            return true;
        }

        public override void EnterReady()
        {
            b.launcher.AimAt(active.Position, variant.distance, true);
        }

        public override void Aim(Ray ray)
        {
            if (!PredictionCommitted || active == null) return;
            float lane = b.launcher.Muzzle.y;
            if (Mathf.Abs(ray.direction.y) < 1e-4f) return;
            float t = (lane - ray.origin.y) / ray.direction.y;
            if (t <= 0f) return;
            Vector3 p = ray.origin + ray.direction * t;
            Vector3 flat = p - b.launcher.Muzzle;
            flat.y = 0f;
            if (Vector3.Dot(flat, b.rail.transform.forward) < 2.5f) return;
            float snap = Settings.AimSnap(Generous);
            Vector3 toActive = active.Position - b.launcher.Muzzle;
            toActive.y = 0f;
            if (Vector3.Angle(flat, toActive) <= snap) b.launcher.AimAt(active.Position, variant.distance, true);
            else b.launcher.AimAt(b.launcher.Muzzle + flat.normalized * variant.distance, variant.distance, true);
        }

        public override void ResetTrial()
        {
            base.ResetTrial();
            selected = -1;
            predictedTime = 0f;
        }

        public override bool TryLaunch(out string problem)
        {
            problem = null;
            if (!PredictionCommitted) { problem = "Confirm your predicted time first."; return false; }
            if (!b.launcher.HasBall) { problem = "Put the red ball in the launcher first (grip / E)."; return false; }
            var ball = b.launcher.Release();
            float speed = variant.ballSpeed;
            if (speed < Settings.minBallSpeed || speed > Settings.maxBallSpeed) { problem = "That speed is outside the launcher range."; b.launcher.Socket(ball); return false; }
            b.launcher.HideGuide();
            var plan = new UniformAttemptPlan
            {
                Ball = ball,
                BallOrigin = b.launcher.Muzzle,
                BallVelocity = b.launcher.AimDirection * speed,
                ExpectedArrival = variant.CorrectTime,
                FlightLimit = maxRange / speed,
                FocusTarget = active,
                TargetMoves = false
            };
            b.coordinator.StartAttempt(plan);
            return true;
        }

        public override void OnTick(float elapsed)
        {
            b.hud.SetTelemetry(telemetryFormat, elapsed);
            if (b.coordinator.IsAttempt) b.breadcrumbs.ShowDots(b.coordinator.BallSegment, elapsed);
        }

        public override UniformMotionAttemptResult Evaluate(UniformRunOutcome o)
        {
            bool hitActive = o.Hit && o.HitTarget == active;
            bool hitOther = o.Hit && !hitActive;
            return UniformMotionAttemptEvaluator.EvaluateTravelTime(variant.id, predictedTime, variant.CorrectTime, hitActive, hitOther, o.HitTime, Settings.TimeTolerance(Generous));
        }

        public override void ShowResult(UniformMotionAttemptResult r)
        {
            b.hud.SetTelemetry(telemetryFormat, r.Hit ? r.HitTime : b.coordinator.Elapsed);
            var g = b.graph;
            g.SetVisible(true);
            g.PlotTarget(variant.distance, 0f, g.TMax);
            g.PlotBall(variant.ballSpeed, r.Hit ? r.HitTime : g.TMax);
            g.ShowMarker(predictedTime, variant.distance);
            g.ShowCorrect(variant.CorrectTime, variant.distance);
            string body = "Your prediction:  <b>" + F(predictedTime) + " s</b>\n" +
                          "Observed arrival:  <b>" + (r.Hit ? F(r.HitTime) + " s" : "no hit") + "</b>\n" +
                          "t = d / v = " + F(variant.distance) + " m / " + F(variant.ballSpeed) + " m/s = <b>" + F(variant.CorrectTime) + " s</b>\n" +
                          "Time error:  " + F(r.PredictionError) + " s";
            b.evidencePanel.Show(r.Success ? "EVIDENCE \u2014 SUCCESS" : "EVIDENCE", body);
            if (r.Success) b.hud.SetCounter(true, "TARGETS: " + (Successes + 1) + "/" + Required);
        }

        public override string FailureEvidence(UniformMotionAttemptResult r)
        {
            return UniformFailureReasonText.Describe(r.Reason) + "\n\n" +
                   "Your time:  <b>" + F(predictedTime) + " s</b>     Actual:  <b>" + F(variant.CorrectTime) + " s</b>     Error:  " + F(r.PredictionError) + " s\n" +
                   "Known:  d = " + F(variant.distance) + " m,  v = " + F(variant.ballSpeed) + " m/s\n" +
                   "t = d / v = " + F(variant.distance) + " / " + F(variant.ballSpeed) + " = <b>" + F(variant.CorrectTime) + " s</b>" +
                   (r.Reason == UniformFailureReason.MissedHit || r.Reason == UniformFailureReason.WrongTarget ? "\nAim the straight guide at the glowing target before launching." : "");
        }

        protected override string HintText(int level)
        {
            switch (level)
            {
                case 1: return "Hint 1: the ball covers <b>" + F(variant.ballSpeed) + " m every second</b>. Count the equal steps to " + F(variant.distance) + " m.";
                case 2: return "Hint 2: use <b>t = d / v</b> with d = " + F(variant.distance) + " m and v = " + F(variant.ballSpeed) + " m/s.";
                default: return "Hint 3: t = " + F(variant.distance) + " m \u00F7 " + F(variant.ballSpeed) + " m/s = ?";
            }
        }
    }
}