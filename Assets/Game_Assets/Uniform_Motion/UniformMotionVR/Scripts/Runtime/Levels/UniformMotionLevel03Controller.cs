using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>
    /// Level 3 - future position. From x0, v and T the learner calculates d = vT and x = x0 + d, marks x on the
    /// ruler without seeing the answer, and the yellow ball and target start together. The 0/1/2/3 s samples and
    /// the correct position are revealed only after the marker is committed.
    /// </summary>
    public sealed class UniformMotionLevel03Controller : UniformRailLevelControllerBase
    {
        public override bool HasDemonstration => false;

        protected override void OnPrepareRail()
        {
            ShowTargetAtStart();
            telemetryFormat = "Now  x<sub>0</sub> = " + F(variant.x0) + " m\nVelocity  v = " + FS(variant.velocity) + " m/s\nHorizon  T = " + F(variant.horizon) + " s\nTimer  {0:2} s   x = {1:1} m";
        }

        protected override void UpdateCards()
        {
            b.hud.SetCounter(false, "");
            b.hud.SetInfoCard(true, "TARGET WILL BE HERE IN", F(variant.horizon) + " s",
                "Moving at <color=#3FD8F0>" + FS(variant.velocity) + " m/s</color>\nfrom x<sub>0</sub> = " + F(variant.x0) + " m  \u2022  " + TrialLine);
        }

        public override string BriefingBody()
        {
            return "<b>Calculate \u2192 Mark \u2192 Intercept</b>\n" +
                   "Target now at <b>x<sub>0</sub> = " + F(variant.x0) + " m</b>, velocity <b>v = " + FS(variant.velocity) + " m/s</b>, time <b>T = " + F(variant.horizon) + " s</b>.\n\n" +
                   "1. Work out the displacement <color=#FFC928>d = vT</color> and the future position <color=#FFC928>x = x<sub>0</sub> + vT</color>.\n" +
                   "2. Mark x on the ruler and confirm.\n" +
                   "3. Socket the yellow ball and launch: ball and target must arrive <b>together</b>.";
        }

        protected override string MarkerPrompt()
        {
            return "Where will the target be in <b>T = " + F(variant.horizon) + " s</b>?\n<size=80%>x<sub>0</sub> = " + F(variant.x0) + " m,  v = " + FS(variant.velocity) + " m/s   <color=#3FD8F0>(x = x<sub>0</sub> + v \u00D7 T)</color></size>";
        }

        public override void BeginPrediction()
        {
            base.BeginPrediction();
            ShowTargetAtStart();
            b.breadcrumbs.Clear();
        }
    }
}