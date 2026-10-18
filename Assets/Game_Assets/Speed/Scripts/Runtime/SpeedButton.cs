// SpeedButton: one CONVEYOR SPEED button (0.2 .. 1.0 m/s). Selected shows the stopwatch icon and cyan glow.
using UnityEngine;

namespace SpeedParcelSort
{
    public class SpeedButton : PressableButton
    {
        public float speed = 0.2f;
        public GameObject stopwatchIcon;
        public GameObject glowHalo;

        public override void RefreshVisual()
        {
            base.RefreshVisual();
            if (stopwatchIcon && stopwatchIcon.activeSelf != Selected) stopwatchIcon.SetActive(Selected);
            if (glowHalo && glowHalo.activeSelf != Selected) glowHalo.SetActive(Selected);
        }
    }
}