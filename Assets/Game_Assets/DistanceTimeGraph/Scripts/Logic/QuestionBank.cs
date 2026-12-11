using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace DistanceTimeGraph.Logic
{
    /// StudentData/question_bank.json. Prompts and options may contain placeholders such as {L1.goal} that are filled
    /// with the student's own course numbers (QuestionBank.Fill; the list is PlanValidator.TemplateKeys).
    [Serializable]
    public class QuestionBank
    {
        public List<AssessmentQuestion> questions = new List<AssessmentQuestion>();

        public AssessmentQuestion Find(string id) => questions.Find(q => q.id == id);

        static readonly Regex Placeholder = new Regex(@"\{(L[123]\.[A-Za-z]+)\}");

        /// A copy of the question with every placeholder replaced by the numbers of `courses` (index = level).
        /// A placeholder whose level has no course keeps the built-in course's number.
        public static AssessmentQuestion Fill(AssessmentQuestion q, IList<VariantSpec> courses)
        {
            var c = q.Clone();
            c.prompt = Fill(q.prompt, courses);
            c.options = Array.ConvertAll(q.options ?? new string[0], o => Fill(o, courses));
            return c;
        }

        public static string Fill(string text, IList<VariantSpec> courses)
        {
            if (string.IsNullOrEmpty(text)) return text;
            var defaults = VariantCatalog.Defaults();
            return Placeholder.Replace(text, m =>
            {
                string key = m.Groups[1].Value;
                int level = key[1] - '1';
                var v = courses != null && level < courses.Count && courses[level] != null ? courses[level]
                    : defaults.Find(x => (int)x.kind == level);
                string value = Value(v, key.Substring(3));
                return value ?? m.Value;
            });
        }

        static string Value(VariantSpec v, string field)
        {
            switch (field)
            {
                case "start": return v.start.ToString();
                case "goal": return v.goal.ToString();
                case "half": return (v.start + (v.goal - v.start) / 2).ToString();   // halfway to the goal, in m
                case "waitPad": return v.waitPad.ToString();
                case "bridgeEnd": return v.bridgeEnd.ToString();
                case "bridgeOpen": return v.bridgeOpen.ToString("0");
                case "bridgeClose": return v.bridgeClose.ToString("0");
                case "waitTime": return v.waitTime.ToString("0");
                case "waitStart": return (v.bridgeOpen - v.waitTime).ToString("0");   // latest time to be on the pad
                case "turnaround": return v.turnaround.ToString();
                case "back": return (v.turnaround - v.goal).ToString();                // metres driven back
                case "total": return (v.turnaround + v.turnaround - v.goal).ToString(); // metres driven in all
                default: return null;
            }
        }
    }
}
