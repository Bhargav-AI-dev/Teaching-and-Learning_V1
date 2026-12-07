using System.Collections.Generic;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// The questions of one level, asked in order. A wrong answer keeps the question current (hint and retry); a right one
    /// moves on. Records each question's FIRST answer and whether it was right first try (the level score and the log).
    /// </summary>
    public sealed class NSAssessment
    {
        readonly List<NSBankQuestion> items;
        readonly List<int> firstAnswers = new List<int>();
        readonly List<bool> firstTryRight = new List<bool>();

        public int Index { get; private set; }
        /// <summary>Wrong answers given to the current question so far.</summary>
        public int Attempts { get; private set; }
        public int TotalWrong { get; private set; }
        public bool IsComplete { get { return Index >= items.Count; } }
        public int Count { get { return items.Count; } }
        public NSBankQuestion Current { get { return IsComplete ? null : items[Index]; } }
        public IReadOnlyList<NSBankQuestion> Items { get { return items; } }
        /// <summary>The option each question was first answered with.</summary>
        public IReadOnlyList<int> FirstAnswers { get { return firstAnswers; } }
        public IReadOnlyList<bool> FirstTryRight { get { return firstTryRight; } }
        public int FirstTryCount { get { int n = 0; foreach (var b in firstTryRight) if (b) n++; return n; } }

        public NSAssessment(NSQuestionBank bank, IEnumerable<string> ids)
        {
            items = new List<NSBankQuestion>();
            if (bank == null || ids == null) return;
            foreach (var id in ids) { var q = bank.Get(id); if (q != null) items.Add(q); }
        }

        /// <summary>Checks an answer to the current question. Right: moves on. Wrong: stays, with the option's hint.</summary>
        public NSQuestionResult SubmitChoice(int option)
        {
            var q = Current;
            var r = NSQuestionBank.CheckChoice(q, option);
            if (q == null || !r.Valid) return r;
            if (Attempts == 0) { firstAnswers.Add(option); firstTryRight.Add(r.Correct); }
            if (r.Correct) { Index++; Attempts = 0; }
            else { Attempts++; TotalWrong++; }
            return r;
        }

        /// <summary>Moves on to the question with this id (questions are asked at fixed points of the level).</summary>
        public bool IsCurrent(string id) { return Current != null && Current.id == id; }
    }
}
