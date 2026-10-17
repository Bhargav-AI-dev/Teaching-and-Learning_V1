using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Start signal: armed (blinking amber) while the challenge is ready; pulling it starts the run.</summary>
    public sealed class VelocityStartSignalLever : VelocityLeverBase
    {
        public override void Press()
        {
            if (flow == null) return;
            if (flow.RequestStart()) SetPosition(true);
            else PlaySnapBack();
        }

        protected override void RefreshState()
        {
            if (flow == null) return;
            var s = flow.State;
            if (s == VelocityGameState.LevelReady)
            {
                bool on = Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.5f;
                SetLamp(on ? new Color(1f, 0.75f, 0.1f) : new Color(0.35f, 0.25f, 0.05f));
                if (InPositionB) SetPosition(false);
            }
            else if (s == VelocityGameState.LevelRunning) SetLamp(new Color(0.2f, 1f, 0.35f));
            else SetLamp(new Color(0.8f, 0.12f, 0.1f));
        }
    }
}