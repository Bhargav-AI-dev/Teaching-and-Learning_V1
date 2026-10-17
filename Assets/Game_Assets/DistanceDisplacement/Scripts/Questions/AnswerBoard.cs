using TMPro;
using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>Step card 2: the question prompt and up to four answer rows ([A] Path A (Left) ...).</summary>
    public sealed class AnswerBoard : MonoBehaviour
    {
        public TMP_Text prompt;
        public AnswerButton[] rows = new AnswerButton[4];
        public TMP_Text[] letters = new TMP_Text[4];
        public Renderer[] badges = new Renderer[4];
        public DDQuestionData Current { get; private set; }
        public bool Routes { get; private set; }
        MaterialPropertyBlock block;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly string[] Abcd = { "A", "B", "C", "D" };
        public static readonly Color Blue = new Color(0.184f, 0.435f, 0.878f);

        public int OptionCount { get; private set; }

        public void ShowRoutes(string question, string[] labels, Color[] colors)
        {
            Current = null; Routes = true;
            Fill(question, labels, colors, "route");
        }

        public void ShowQuestion(DDQuestionData q)
        {
            Current = q; Routes = false;
            var colors = new Color[q.options.Length];
            for (int i = 0; i < colors.Length; i++) colors[i] = Blue;
            Fill(q.prompt, q.options, colors, "answer");
        }

        void Fill(string question, string[] labels, Color[] colors, string command)
        {
            gameObject.SetActive(true);
            if (prompt != null) prompt.text = question;
            OptionCount = labels.Length;
            for (int i = 0; i < rows.Length; i++)
            {
                bool used = i < labels.Length;
                rows[i].gameObject.SetActive(used);
                if (!used) continue;
                rows[i].command = command;
                rows[i].index = i;
                rows[i].SetText(labels[i]);
                rows[i].SetLook(AnswerButton.Look.Normal);
                rows[i].SetInteractable(true);
                if (letters[i] != null) letters[i].text = Abcd[i];
                Tint(badges[i], colors[i]);
            }
        }

        public void Select(int choice)
        {
            for (int i = 0; i < OptionCount; i++) rows[i].SetLook(i == choice ? AnswerButton.Look.Selected : AnswerButton.Look.Normal);
        }

        public void Lock()
        {
            for (int i = 0; i < rows.Length; i++) rows[i].SetInteractable(false);
        }

        public void MarkResult(int correct, int chosen)
        {
            for (int i = 0; i < OptionCount; i++)
                rows[i].SetLook(i == correct ? AnswerButton.Look.Correct : i == chosen ? AnswerButton.Look.Wrong : AnswerButton.Look.Disabled);
        }

        public void Clear(string message = "")
        {
            Current = null; Routes = false; OptionCount = 0;
            if (prompt != null) prompt.text = message;
            foreach (var r in rows) if (r != null) r.gameObject.SetActive(false);
        }

        void Tint(Renderer r, Color c)
        {
            if (r == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            r.SetPropertyBlock(block);
        }
    }
}
