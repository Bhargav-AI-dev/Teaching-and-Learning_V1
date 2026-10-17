using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Level 3 red emergency brake: strong braking on both trains; returns by itself once both are at rest.</summary>
    public sealed class VelocityEmergencyBrakeLever : VelocityLeverBase
    {
        public override void Press()
        {
            if (flow == null) return;
            if (flow.RequestEmergencyBrake()) SetPosition(true);
            else PlaySnapBack();
        }

        protected override void RefreshState()
        {
            if (flow == null) return;
            bool engaged = flow.EmergencyBrakeEngaged;
            if (!engaged && InPositionB) SetPosition(false);
            bool blink = engaged && Mathf.Repeat(Time.unscaledTime, 0.4f) < 0.2f;
            SetLamp(engaged ? (blink ? new Color(1f, 0.1f, 0.05f) : new Color(0.4f, 0.03f, 0.02f)) : new Color(0.75f, 0.1f, 0.08f));
        }
    }
}