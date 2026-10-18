// ResultsPanel: stars, score, accuracy, speeds used, correct per belt, catch windows, the 2 m table with the used
// speeds highlighted, the closing message, and RETRY / NEXT LEVEL (or FINISH) / MENU.
using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SpeedParcelSort
{
    public class ResultsPanel : MonoBehaviour
    {
        public TMP_Text title, stats, table, message;
        public Image[] stars = new Image[3];
        public Sprite starFull, starEmpty;
        public PressableButton retry, next, menu;
        public event Action RetryPressed, NextPressed, MenuPressed;

        public const string ClosingMessage = "The faster the conveyor moves, the less time you have to catch a parcel over the same distance. Speed = Distance \u00F7 Time.";

        void Awake()
        {
            if (retry) retry.onPress.AddListener(() => { if (RetryPressed != null) RetryPressed(); });
            if (next) next.onPress.AddListener(() => { if (NextPressed != null) NextPressed(); });
            if (menu) menu.onPress.AddListener(() => { if (MenuPressed != null) MenuPressed(); });
        }

        public void Show(string heading, int starCount, string statsText, float[] usedSpeeds, bool canNext, string nextLabel) { Show(heading, starCount, statsText, usedSpeeds, SpeedMath.Speeds, canNext, nextLabel); }

        public void Show(string heading, int starCount, string statsText, float[] usedSpeeds, double[] rows, bool canNext, string nextLabel)
        {
            gameObject.SetActive(true);
            if (title) title.text = heading;
            for (int i = 0; i < stars.Length; i++)
                if (stars[i]) { stars[i].sprite = i < starCount ? starFull : starEmpty; stars[i].color = i < starCount ? new Color(1f, 0.8f, 0.1f) : new Color(1f, 1f, 1f, 0.35f); }
            if (stats) stats.text = statsText;
            if (table) table.text = rows != null && rows.Length > 0 ? BuildTable(usedSpeeds, rows) : "";
            if (message) message.text = ClosingMessage;
            if (next) { next.gameObject.SetActive(true); next.SetLocked(!canNext); next.SetLabel(nextLabel); }
        }

        public static string BuildTable(float[] used) { return BuildTable(used, SpeedMath.Speeds); }

        public static string BuildTable(float[] used, double[] rows)
        {
            var sb = new StringBuilder();
            sb.Append("<b>Belt speed   A\u2192B (2 m)   Catch window (" + SpeedMath.Metres(SpeedMath.GrabZoneLength) + " m)   Spacing</b>\n");
            foreach (var v in rows)
            {
                bool hl = false;
                if (used != null) foreach (var u in used) if (Mathf.Abs(u - (float)v) < 1e-3f) hl = true;
                string row = SpeedMath.Mps(v) + " m/s        " + SpeedMath.Sec(SpeedMath.TravelTime(2, v)) + " s              "
                           + SpeedMath.Sec(SpeedMath.CatchWindow(SpeedMath.GrabZoneLength, v)) + " s                     " + SpeedMath.Sec(SpeedMath.Spacing(v)) + " m";
                sb.Append(hl ? "<mark=#29B6FF55><color=#FFFFFF><b>" + row + "</b></color></mark>" : "<color=#AFC3E8>" + row + "</color>");
                sb.Append('\n');
            }
            return sb.ToString();
        }
    }
}