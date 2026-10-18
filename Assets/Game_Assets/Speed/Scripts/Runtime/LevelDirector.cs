// LevelDirector: one warehouse station re-configured per level without a scene reload (1 belt -> 2 belts -> 2 mixed
// belts + 4 bins), plus which floating panels are visible, with a 0.3 s navy fade on each change.
using UnityEngine;

namespace SpeedParcelSort
{
    public class LevelDirector : MonoBehaviour
    {
        [Header("Station")]
        public GameObject beltCenter;
        public GameObject beltLeft, beltRight, divider;
        public GameObject markers;
        public GameObject binsLevel1, binsLevel2, binsLevel3;
        public GameObject practice;
        public GameObject pedestalSpeedKeys;
        [Header("Panels")]
        public GameObject speedBar, beltSelector, header, timer, score, question, results, welcome, guide, countdown, help;
        public ScreenFader[] faders;

        public int CurrentLevel { get; private set; }

        public void Station(int level, bool tutorial, bool twoBinMode)
        {
            CurrentLevel = level;
            bool one = level <= 1;
            Set(beltCenter, one);
            Set(beltLeft, !one);
            Set(beltRight, !one);
            Set(divider, !one);
            Set(markers, level == 1 && !tutorial);
            Set(binsLevel1, level == 1 && !tutorial);
            Set(binsLevel2, level == 2 || (level == 3 && twoBinMode));
            Set(binsLevel3, level == 3 && !twoBinMode);
            Set(practice, tutorial);
            Set(pedestalSpeedKeys, !tutorial);
        }

        public void Panels(bool speedBarOn, bool selectorOn, bool headerOn, bool timerOn, bool scoreOn, bool questionOn, bool resultsOn, bool welcomeOn)
        {
            Set(speedBar, speedBarOn);
            Set(beltSelector, selectorOn);
            Set(header, headerOn);
            Set(timer, timerOn);
            Set(score, scoreOn);
            Set(question, questionOn);
            Set(results, resultsOn);
            Set(welcome, welcomeOn);
            Set(guide, true);
        }

        public void Fade()
        {
            if (faders == null) return;
            foreach (var f in faders) if (f && f.isActiveAndEnabled) f.Flash();
        }

        public static void Set(GameObject g, bool on) { if (g && g.activeSelf != on) g.SetActive(on); }
    }
}