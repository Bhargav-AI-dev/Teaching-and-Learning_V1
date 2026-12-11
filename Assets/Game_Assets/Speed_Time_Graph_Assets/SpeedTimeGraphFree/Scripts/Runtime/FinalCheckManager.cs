using System;
using System.Globalization;
using TeachingAndLearning.StudentData;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SpeedTimeGraphFree
{
    /// <summary>
    /// Final check: 3 MCQs drawn as static graphs on the Graph Controller (slope, area, crossing).
    /// SUBMIT appears when all asked items are answered. Wrong options are logged with their misconception tag.
    /// </summary>
    public class FinalCheckManager : MonoBehaviour
    {
        public GameFlowManager game;
        public GameObject surface; public TMP_Text question, progressText, explanation;
        public Button[] options = new Button[4]; public TMP_Text[] optionLabels = new TMP_Text[4]; public Image[] optionFills = new Image[4];
        public Button prev, next, submit, proveIt;
        bool[] wording = new bool[3]; int[] items = { 0, 1, 2 }; int current; readonly int[] answers = { -1, -1, -1 };
        // study.json askConfidence: the first SUBMIT asks how sure the student is of each answer (1..3), the second submits.
        bool askSure, askingSure; readonly int[] sure = { -1, -1, -1 };
        // Display order per item so the correct answer (index 0 in the data) is not always first.
        static readonly int[][] order = { new[] { 2, 0, 3, 1 }, new[] { 1, 3, 0, 2 }, new[] { 3, 1, 2, 0 } };

        public FinalCheckItem Current => items.Length == 0 || game.catalog == null ? null : game.catalog.Item(items[current], wording[items[current]]);

        public void Begin(bool b, int[] askItems) => Begin(new[] { b, b, b }, askItems);

        /// <summary>wordingB per slot (slope, area, crossing): true = wording B.</summary>
        public void Begin(bool[] wordingB, int[] askItems)
        {
            wording = (bool[])wordingB.Clone(); items = askItems.Length > 0 ? askItems : new[] { 0, 1, 2 }; current = 0;
            for (int i = 0; i < 3; i++) { answers[i] = -1; sure[i] = -1; }
            askSure = ConfidenceAsk.Enabled(game.logger); askingSure = false;
            surface.SetActive(true); Show();
        }
        public void Hide() { if (surface) surface.SetActive(false); if (game != null) game.logger?.QuestionHidden(); }
        public void Restore() { if (game.part == Part.FinalCheck) { surface.SetActive(true); Show(); } }

        void Show()
        {
            if (askingSure) { ShowConfidence(); return; }
            var item = Current; int slot = items[current];
            game.logger?.QuestionShown(StgPlanRules.QuestionId(slot, wording[slot]));
            // The prompt gives the numbers and the formula (2-3 lines): the text shrinks to fit the box instead of overflowing.
            question.enableAutoSizing = true; question.fontSizeMin = 22; question.fontSizeMax = 44;
            question.text = $"Q{current + 1} · {item.concept}\n<size=90%>{item.prompt}</size>";
            progressText.text = $"{current + 1} / {items.Length}";
            explanation.text = "";
            for (int d = 0; d < 4; d++)
            {
                int option = order[slot][d]; int display = d;
                optionLabels[d].text = $"{(char)('A' + d)}.  {item.options[option]}";
                bool chosen = answers[slot] == option;
                optionFills[d].color = chosen ? new Color(.16f, .86f, 1f, .95f) : new Color(.05f, .22f, .45f, .95f);
                optionLabels[d].color = chosen ? new Color(.04f, .16f, .35f) : Color.white;
                options[d].onClick.RemoveAllListeners(); options[d].onClick.AddListener(() => Answer(option));
            }
            bool all = Array.TrueForAll(items, i => answers[i] >= 0);
            submit.gameObject.SetActive(all);
            prev.gameObject.SetActive(items.Length > 1); next.gameObject.SetActive(items.Length > 1);
            proveIt.gameObject.SetActive(item.concept == "CROSSING" && answers[slot] >= 0);
            game.graph.Refresh();
        }

        /// <summary>The current item's options become "how sure are you?"; the chosen answer stays in the question text.</summary>
        void ShowConfidence()
        {
            var item = Current; int slot = items[current];
            string chosen = $"{(char)('A' + Array.IndexOf(order[slot], answers[slot]))}.  {item.options[answers[slot]]}";
            question.text = $"Q{current + 1} · {item.concept}\n<size=40>Your answer: {chosen}\n{ConfidenceAsk.Prompt}</size>";
            progressText.text = $"{current + 1} / {items.Length}";
            explanation.text = "";
            for (int d = 0; d < 4; d++)
            {
                bool shown = d < ConfidenceAsk.Labels.Length; int level = ConfidenceAsk.Level(d);
                options[d].gameObject.SetActive(shown);
                if (!shown) continue;
                optionLabels[d].text = ConfidenceAsk.Labels[d];
                bool chosenLevel = sure[slot] == level;
                optionFills[d].color = chosenLevel ? new Color(.16f, .86f, 1f, .95f) : new Color(.05f, .22f, .45f, .95f);
                optionLabels[d].color = chosenLevel ? new Color(.04f, .16f, .35f) : Color.white;
                options[d].onClick.RemoveAllListeners(); options[d].onClick.AddListener(() => Sure(level));
            }
            submit.gameObject.SetActive(Array.TrueForAll(items, i => sure[i] >= 0));
            prev.gameObject.SetActive(items.Length > 1); next.gameObject.SetActive(items.Length > 1);
            proveIt.gameObject.SetActive(false);
            game.graph.Refresh();
        }

        void Sure(int level)
        {
            int slot = items[current]; sure[slot] = level;
            game.logger?.Confidence(StgPlanRules.QuestionId(slot, wording[slot]), level);
            game.sounds.Tick();
            for (int k = 1; k < items.Length; k++)
            {
                int c = (current + k) % items.Length;
                if (sure[items[c]] < 0) { current = c; break; }
            }
            Show();
        }

        public void Answer(int option)
        {
            int slot = items[current]; answers[slot] = option; var item = Current;
            game.logger?.AnswerPicked(StgPlanRules.QuestionId(slot, wording[slot]), option);
            if (option != item.correct)
            {
                string tag = $"Q{slot + 1}{item.wording}: {item.tags[option]} ({item.options[option]})";
                game.progress.Misconceptions.Add(tag); Debug.Log("[STGF] misconception " + tag);
            }
            game.sounds.Tick(); Show();
        }
        public void Next() { current = (current + 1) % items.Length; Show(); }
        public void Prev() { current = (current + items.Length - 1) % items.Length; Show(); }
        public void Submit()
        {
            if (!Array.TrueForAll(items, i => answers[i] >= 0)) return;
            if (askSure && !askingSure)
            {
                askingSure = true; current = 0;
                game.logger?.QuestionHidden();
                Show(); return;
            }
            if (askingSure && !Array.TrueForAll(items, i => sure[i] >= 0)) return;
            if (askingSure) { askingSure = false; foreach (var o in options) o.gameObject.SetActive(true); }
            var correct = new bool[3]; var asked = new bool[3];
            for (int i = 0; i < 3; i++) { asked[i] = Array.IndexOf(items, i) >= 0; correct[i] = !asked[i] || answers[i] == game.catalog.Item(i, wording[i]).correct; }
            game.LogFinal(items, wording, answers);
            Hide(); game.RouteFinal(correct, asked);
        }
        public void ProveIt() { if (Current != null && Current.concept == "CROSSING") { surface.SetActive(false); game.logger?.QuestionHidden(); game.proof.Begin(Current); } }

        /// <summary>Static graph(s) of the current item on the big graph panel.</summary>
        public void Draw(GraphPanel panel)
        {
            var item = Current; if (item == null) return;
            var ci = CultureInfo.InvariantCulture;
            if (item.concept == "CROSSING")
            {
                panel.lines.Add(new GraphPanel.Line { points = item.a, color = game.graph.vehicleColors[item.aLane], width = 7, drawPoints = false });
                panel.lines.Add(new GraphPanel.Line { points = item.b, color = game.graph.vehicleColors[Mathf.Max(0, item.bLane)], width = 7, drawPoints = false });
                panel.labels.Add(new GraphPanel.Label { text = item.aVehicle, t = item.a[1].t * .85, v = item.a[1].v * .85 + panel.maxSpeed * .07, color = game.graph.vehicleColors[item.aLane], size = 34, bold = true });
                panel.labels.Add(new GraphPanel.Label { text = item.bVehicle, t = item.b[1].t * .9, v = item.b[1].v + panel.maxSpeed * .07, color = game.graph.vehicleColors[Mathf.Max(0, item.bLane)], size = 34, bold = true });
                double tc = MotionMath.CrossingTime(item.a, item.b); if (!double.IsNaN(tc)) panel.rings.Add((tc, MotionMath.Speed(item.a, tc), 16, Color.white, false));
                if (game.proof.running) panel.cursor = game.proof.time;
            }
            else
            {
                panel.lines.Add(new GraphPanel.Line { points = item.a, color = Color.white, width = 7, slopeColors = true, drawPoints = true });
                foreach (var p in item.a) panel.labels.Add(new GraphPanel.Label { text = string.Format(ci, "({0:0.#}, {1:0.#})", p.t, p.v), t = p.t, v = p.v, offset = new Vector2(p.t == 0 ? 50 : 0, 34), size = 30 });
            }
        }
    }
}