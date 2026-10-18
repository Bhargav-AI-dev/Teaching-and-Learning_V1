// BeltSelector: [LEFT BELT - 0.4 m/s] [RIGHT BELT - 0.8 m/s] tabs for Levels 2/3. A speed press sets the active belt only.
using System;
using UnityEngine;

namespace SpeedParcelSort
{
    public class BeltSelector : MonoBehaviour
    {
        public PressableButton leftTab, rightTab;
        public event Action<int> TabPressed;
        public int Active { get; private set; }

        void Awake()
        {
            if (leftTab) leftTab.onPress.AddListener(() => { if (TabPressed != null) TabPressed(0); });
            if (rightTab) rightTab.onPress.AddListener(() => { if (TabPressed != null) TabPressed(1); });
        }

        public void Refresh(int active, float left, float right, bool locked)
        {
            Active = active;
            if (leftTab)
            {
                leftTab.SetSelected(active == 0);
                leftTab.SetLocked(locked);
                leftTab.SetLabel("LEFT BELT \u2022 " + SpeedMath.Mps(left) + " m/s");
            }
            if (rightTab)
            {
                rightTab.SetSelected(active == 1);
                rightTab.SetLocked(locked);
                rightTab.SetLabel("RIGHT BELT \u2022 " + SpeedMath.Mps(right) + " m/s");
            }
        }
    }
}