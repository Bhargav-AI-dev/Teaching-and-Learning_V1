using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Introduction panel (level title, one objective, relevant controls, START / RECENTER / COMFORT /
    /// CREDITS) and the small objective board kept beside the cockpit during the level.</summary>
    public sealed class NumInstructionPresenter : MonoBehaviour
    {
        public GameObject introPanel;
        public TMP_Text introTitle;
        public TMP_Text introObjective;
        public TMP_Text introControls;
        public TMP_Text introSetup;
        public NumWorldButton startButton;
        public NumWorldButton recenterButton;
        public NumWorldButton comfortButton;
        public NumWorldButton creditsButton;

        public GameObject objectiveBoard;
        public TMP_Text objectiveTitle;
        public TMP_Text objectiveBody;

        public bool IntroVisible => introPanel != null && introPanel.activeSelf;

        public void ShowIntro(NumLevelDefinition level, NumLevelVariant variant, bool xr, int scaffold)
        {
            if (introPanel != null) introPanel.SetActive(true);
            if (introTitle != null) introTitle.text = level.title;
            if (introObjective != null) introObjective.text = level.objective;
            if (introControls != null) introControls.text = xr ? XRControls(level.levelNumber) : DesktopControls(level.levelNumber);
            if (introSetup != null)
            {
                string hint = NumRetryController.Describe(scaffold);
                introSetup.text = $"Level {level.levelNumber} of 3  \u2022  Track setup: <b>{variant.setupName}</b>" + (string.IsNullOrEmpty(hint) ? "" : "\n<color=#3FD8F0>" + hint + "</color>");
            }
            SetObjective(level.title, level.objective);
        }

        public void ShowIntroText(string titleText, string objectiveText, string setupText, int level, bool xr)
        {
            if (introPanel != null) introPanel.SetActive(true);
            if (introTitle != null) introTitle.text = titleText;
            if (introObjective != null) introObjective.text = objectiveText;
            if (introControls != null) introControls.text = xr ? XRControls(level) : DesktopControls(level);
            if (introSetup != null) introSetup.text = setupText;
            SetObjective(titleText, objectiveText);
        }

        public void HideIntro() { if (introPanel != null) introPanel.SetActive(false); }

        public void SetObjective(string title, string body)
        {
            if (objectiveBoard != null) objectiveBoard.SetActive(true);
            if (objectiveTitle != null) objectiveTitle.text = title;
            if (objectiveBody != null) objectiveBody.text = body;
        }

        public void HideObjective() { if (objectiveBoard != null) objectiveBoard.SetActive(false); }

        static string XRControls(int level)
        {
            string s = "Trigger: press buttons and answers   \u2022   Grip: hold the safety handles\nA/X: start / confirm   \u2022   B/Y: pause & comfort   \u2022   Right stick click: recenter";

            return s;
        }

        static string DesktopControls(int level)
        {
            string s = "Mouse: aim, left click: select, hold right button: look around\nSpace: start / confirm   1 2 3 4: answers   P: pause   R: recenter   G: big graph";

            return s;
        }
    }
}