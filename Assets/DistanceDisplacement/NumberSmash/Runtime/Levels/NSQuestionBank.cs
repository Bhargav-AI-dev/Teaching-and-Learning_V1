using System;
using System.Collections.Generic;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// One question of StudentData/distance_displacement/question_bank.json (read with JsonUtility, so public fields).
    /// Every question is multiple choice: options + correct; optionFeedback[i] is the short hint shown when option i is
    /// picked ("" for the right one). challenge = the walk a MEASUREMENT question belongs to (NSLevelData; difficulty = the
    /// walk's tier), or "" for a CONCEPT question (a pool of three per level, difficulty 1-3; the plan picks one per level).
    /// field/distance/displacement/direction record what a measurement question measures (informational).
    /// </summary>
    [Serializable]
    public class NSBankQuestion
    {
        public string id = "";
        public string concept = "";
        public int level = 1;
        public int difficulty = 1;
        public string kind = "choice";
        public string challenge = "";
        public string when = "after";
        public string prompt = "";
        public List<string> options = new List<string>();
        public int correct;
        public List<string> optionFeedback = new List<string>();
        public string explanation = "";
        public string field = "";
        public float distance;
        public float displacement;
        public string direction = "";
        public string unit = "m";
        public float tolerance = 0.5f;

        public string Feedback(int option)
        {
            if (optionFeedback != null && option >= 0 && option < optionFeedback.Count && !string.IsNullOrEmpty(optionFeedback[option]))
                return optionFeedback[option];
            return "";
        }
    }

    [Serializable]
    public class NSBankFile
    {
        public List<NSBankQuestion> questions = new List<NSBankQuestion>();
    }

    /// <summary>The result of checking one answer.</summary>
    public struct NSQuestionResult
    {
        public bool Valid;
        public bool Correct;
        public int Option;
        /// <summary>The hint for a wrong option (or the explanation when right).</summary>
        public string Feedback;
    }

    /// <summary>The question bank: StudentData's copy when present and valid, else the game's built-in defaults.</summary>
    public sealed class NSQuestionBank
    {
        public const string ModuleKey = "distance_displacement";
        readonly Dictionary<string, NSBankQuestion> byId = new Dictionary<string, NSBankQuestion>();
        public readonly List<NSBankQuestion> Questions = new List<NSBankQuestion>();
        public string Source { get; private set; }

        public NSQuestionBank(IEnumerable<NSBankQuestion> questions, string source)
        {
            Source = source;
            foreach (var q in questions)
            {
                if (q == null || Errors(q).Count > 0 || byId.ContainsKey(q.id)) continue;
                byId[q.id] = q;
                Questions.Add(q);
            }
        }

        public static NSQuestionBank Defaults() { return new NSQuestionBank(NSQuestionBankDefaults.Create(), "built-in"); }

        /// <summary>The bank from a parsed file; built-in defaults fill in any question the file lacks or breaks.</summary>
        public static NSQuestionBank FromFile(NSBankFile file, string source)
        {
            var list = new List<NSBankQuestion>();
            var seen = new HashSet<string>();
            if (file != null && file.questions != null)
                foreach (var q in file.questions)
                    if (q != null && Errors(q).Count == 0 && seen.Add(q.id)) list.Add(q);
            foreach (var d in NSQuestionBankDefaults.Create())
                if (seen.Add(d.id)) list.Add(d);
            return new NSQuestionBank(list, source);
        }

        public NSBankQuestion Get(string id)
        {
            NSBankQuestion q;
            return id != null && byId.TryGetValue(id, out q) ? q : null;
        }

        public bool Has(string id) { return id != null && byId.ContainsKey(id); }

        /// <summary>What the game would reject in a bank entry (mirrors the agent's question checks).</summary>
        public static List<string> Errors(NSBankQuestion q)
        {
            var e = new List<string>();
            if (string.IsNullOrEmpty(q.id)) e.Add("missing id");
            if (string.IsNullOrEmpty(q.prompt)) e.Add(q.id + ": missing prompt");
            if (q.options == null || q.options.Count < 2 || q.options.Count > 4) e.Add(q.id + ": needs 2-4 options");
            else if (q.correct < 0 || q.correct >= q.options.Count) e.Add(q.id + ": correct out of range");
            if (q.level < 1 || q.level > NSLevelData.LevelCount) e.Add(q.id + ": level must be 1-3");
            if (q.kind != "choice") e.Add(q.id + ": kind must be choice");
            // challenge "" = a concept question (asked at the end of its level); else the walk it measures
            var walk = string.IsNullOrEmpty(q.challenge) ? null : NSLevelData.Challenge(q.challenge);
            if (!string.IsNullOrEmpty(q.challenge) && walk == null) e.Add(q.id + ": unknown challenge " + q.challenge);
            else if (walk != null && walk.Level != q.level) e.Add(q.id + ": challenge " + q.challenge + " is a Level " + walk.Level + " walk");
            if (q.difficulty < 1 || q.difficulty > 3) e.Add(q.id + ": difficulty must be 1-3");
            return e;
        }

        public static NSQuestionResult CheckChoice(NSBankQuestion q, int option)
        {
            var r = new NSQuestionResult { Valid = q != null && option >= 0 && option < q.options.Count, Option = option };
            r.Correct = r.Valid && option == q.correct;
            if (q != null) r.Feedback = r.Correct ? q.explanation : (q.Feedback(option).Length > 0 ? q.Feedback(option) : "Not quite - try again.");
            return r;
        }
    }
}
