// ScoreBoard: SCORE, STREAK x3, CORRECT 7 / 8, MISTAKES 1 / 2, MISSED 2 (+ LEFT/RIGHT belt speeds in Level 3).
using TMPro;
using UnityEngine;

namespace SpeedParcelSort
{
    public class ScoreBoard : MonoBehaviour
    {
        public TMP_Text title, lines;

        public void ShowRound(ScoreLedger l, int goal, int maxMistakes, int mistakes, string extra)
        {
            if (title) title.text = "SCORE " + l.Score;
            string s = "<color=#FFC21A>STREAK \u00D7" + l.Streak + "</color>\n"
                     + "<color=#7EE39C>CORRECT " + l.Correct + " / " + goal + "</color>\n"
                     + "<color=#FF8A8A>MISTAKES " + mistakes + " / " + maxMistakes + "</color>\n"
                     + "<color=#BFD3FF>MISSED " + l.Missed + "</color>";
            if (!string.IsNullOrEmpty(extra)) s += "\n<size=80%>" + extra + "</size>";
            if (lines) lines.text = s;
        }

        public void ShowLives(ScoreLedger l, int goal, int lives, int maxLives)
        {
            if (title) title.text = "SCORE " + l.Score;
            if (lines) lines.text = "<color=#7EE39C>COLLECTED " + l.Correct + " / " + goal + "</color>\n"
                                  + "<color=#FF8A8A>LIVES " + lives + " / " + maxLives + "</color>\n"
                                  + "<color=#FFC21A>STREAK \u00D7" + l.Streak + "</color>\n"
                                  + "<color=#BFD3FF>WRONG BIN " + l.Wrong + "</color>";
        }

        public void ShowQuiz(ScoreLedger l, int asked, int total)
        {
            if (title) title.text = "SCORE " + l.Score;
            if (lines) lines.text = "<color=#7EE39C>CORRECT " + l.QuizCorrect + " / " + total + "</color>\n<color=#BFD3FF>QUESTION " + Mathf.Min(asked, total) + " / " + total + "</color>\n<size=80%>Pass: 3 of 5</size>";
        }

        public void ShowText(string t, string body)
        {
            if (title) title.text = t;
            if (lines) lines.text = body;
        }
    }
}