// WelcomePanel: "Welcome to Parcel Sort VR - Speed Challenge" with START TUTORIAL, SKIP, the three level buttons
// (Level 2/3 unlock by passing the previous level) and the SEATED MODE toggle.
using System;
using TMPro;
using UnityEngine;

namespace SpeedParcelSort
{
    public class WelcomePanel : MonoBehaviour
    {
        public TMP_Text title, subtitle, info;
        public PressableButton startTutorial, skip, seated;
        public PressableButton[] levels = new PressableButton[3];
        public event Action StartTutorialPressed, SkipPressed, SeatedPressed;
        public event Action<int> LevelPressed;

        void Awake()
        {
            if (startTutorial) startTutorial.onPress.AddListener(() => { if (StartTutorialPressed != null) StartTutorialPressed(); });
            if (skip) skip.onPress.AddListener(() => { if (SkipPressed != null) SkipPressed(); });
            if (seated) seated.onPress.AddListener(() => { if (SeatedPressed != null) SeatedPressed(); });
            for (int i = 0; i < levels.Length; i++)
            {
                int lv = i + 1;
                if (levels[i]) levels[i].onPress.AddListener(() => { if (LevelPressed != null) LevelPressed(lv); });
            }
        }

        public void Refresh(int unlocked, bool seatedOn, string best)
        {
            for (int i = 0; i < levels.Length; i++)
                if (levels[i]) { levels[i].SetLocked(i + 1 > unlocked); levels[i].SetLabel("LEVEL " + (i + 1) + (i + 1 > unlocked ? "  (LOCKED)" : "")); }
            if (seated) { seated.SetLabel(seatedOn ? "SEATED MODE: ON" : "SEATED MODE: OFF"); seated.SetSelected(seatedOn); }
            if (info) info.text = best;
        }
    }
}