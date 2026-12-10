using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>The two recovery hearts with a word under each (Locked / Earned / Spent / Unavailable) and the
    /// "Recovery lives: n/2" count of usable hearts.</summary>
    public sealed class SkyBridgeLifeView : MonoBehaviour
    {
        public Image[] hearts = new Image[SkyBridgeLifeController.SlotCount];
        public TMP_Text[] labels = new TMP_Text[SkyBridgeLifeController.SlotCount];
        public TMP_Text summary;

        public void Show(SkyBridgeLifeController lives)
        {
            if (lives == null) return;
            for (int i = 0; i < SkyBridgeLifeController.SlotCount; i++)
            {
                var s = lives[i];
                if (i < hearts.Length && hearts[i] != null) hearts[i].color = Color(s);
                if (i < labels.Length && labels[i] != null) labels[i].text = Word(s);
            }
            if (summary != null) summary.text = "Recovery lives: " + lives.EarnedCount + "/" + SkyBridgeLifeController.SlotCount;
        }

        public static string Word(SkyBridgeLifeSlotState s)
        {
            switch (s)
            {
                case SkyBridgeLifeSlotState.Earned: return "Earned";
                case SkyBridgeLifeSlotState.Spent: return "Spent";
                case SkyBridgeLifeSlotState.Unavailable: return "Unavailable";
                default: return "Locked";
            }
        }

        static Color Color(SkyBridgeLifeSlotState s)
        {
            switch (s)
            {
                case SkyBridgeLifeSlotState.Earned: return SkyBridgeTheme.HeartEarned;
                case SkyBridgeLifeSlotState.Spent: return SkyBridgeTheme.HeartSpent;
                case SkyBridgeLifeSlotState.Unavailable: return SkyBridgeTheme.HeartUnavailable;
                default: return SkyBridgeTheme.HeartLocked;
            }
        }
    }
}
