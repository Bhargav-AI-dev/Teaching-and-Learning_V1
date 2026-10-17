using TMPro;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>The corrected PHYSICS board: constant velocity, equal distance in equal time, d = vt, x = x0 + vt,
    /// with the formula for the active level highlighted.</summary>
    public sealed class UniformPhysicsPanel : MonoBehaviour
    {
        [SerializeField] internal TMP_Text linesText;

        const string Hi = "<color=#FFC928>";
        const string End = "</color>";

        public string Text => linesText != null ? linesText.text : "";

        public void SetFocus(UniformMotionLevelId level)
        {
            if (linesText == null) return;
            bool l1 = level == UniformMotionLevelId.Level1StationaryTargets;
            bool l2 = level == UniformMotionLevelId.Level2ConstantVelocity;
            bool l3 = level == UniformMotionLevelId.Level3FutureInterception;
            linesText.text =
                "\u2022 " + (l1 ? Hi : "") + "Constant velocity" + (l1 ? End : "") + "\n" +
                "\u2022 " + (l2 ? Hi : "") + "Equal distance in equal time" + (l2 ? End : "") + "\n" +
                "\u2022 " + (l1 || l2 ? Hi : "") + "d = vt" + (l1 || l2 ? End : "") + (l1 ? "   t = d / v" : "") + "\n" +
                "\u2022 " + (l3 ? Hi : "") + "x = x<sub>0</sub> + vt" + (l3 ? End : "");
        }
    }
}