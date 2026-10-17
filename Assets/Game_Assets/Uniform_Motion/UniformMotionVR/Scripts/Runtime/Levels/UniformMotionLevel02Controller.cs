using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>
    /// Level 2 - equal distances in equal times. Demonstrate: the target runs uniformly for a short observation
    /// interval leaving one-second footprints. Predict: it hides, resets to x0, the clock pauses and the learner
    /// marks where it will be at T. Test: target and blue ball restart together on one clock.
    /// </summary>
    public sealed class UniformMotionLevel02Controller : UniformRailLevelControllerBase
    {
        public override bool HasDemonstration => true;

        protected override void OnPrepareRail()
        {
            ShowTargetAtStart();
            telemetryFormat = "Start  x<sub>0</sub> = " + F(variant.x0) + " m\nVelocity  v = " + FS(variant.velocity) + " m/s\nTimer  {0:2} s\nTarget at  x = {1:1} m";
        }

        protected override void UpdateCards()
        {
            b.hud.SetCounter(false, "");
            b.hud.SetInfoCard(true, "TARGET SPEED", F(Mathf.Abs(variant.velocity)) + " m/s",
                (variant.velocity > 0f ? "direction  + \u2192" : "direction  \u2212 \u2190") + "\n" + TrialLine);
        }

        public override string BriefingBody()
        {
            return "<b>Observe \u2192 Predict \u2192 Test</b>\n" +
                   "The target moves at a <color=#FFC928>constant velocity</color> along the measured rail.\n\n" +
                   "1. <b>Observe</b> it for " + F(variant.observeSeconds) + " s \u2014 see the equal steps each second.\n" +
                   "2. <b>Predict</b> where it will be at <b>t = " + F(variant.horizon) + " s</b>: place your marker on the ruler.\n" +
                   "3. <b>Test</b>: socket the blue ball and launch; ball and target start together.";
        }

        public override void Demonstrate()
        {
            b.correctReveal.Clear();
            target.Hide();
            ShowTargetAtStart();
            b.graph.SetVisible(true);
            b.coordinator.StartDemonstration(target, StartPoint, TargetVelocity, variant.observeSeconds);
        }

        public override void OnDemonstrationFinished()
        {
            // The target exits; it is reset to x0 only while hidden.
            target.Hide();
            target.TryResetHidden(StartPoint);
        }

        public override void OnTick(float elapsed)
        {
            base.OnTick(elapsed);
        }

        protected override string MarkerPrompt()
        {
            return "Where will the target be at <b>t = " + F(variant.horizon) + " s</b>?\n<size=80%>It starts at x<sub>0</sub> = " + F(variant.x0) + " m with v = " + FS(variant.velocity) + " m/s   <color=#3FD8F0>(x = x<sub>0</sub> + v \u00D7 t)</color></size>";
        }
    }
}