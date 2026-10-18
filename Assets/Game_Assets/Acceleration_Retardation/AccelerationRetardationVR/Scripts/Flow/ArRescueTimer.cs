using System;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>The ten-second rescue countdown. Time is advanced explicitly so it can be tested without an engine clock.</summary>
    public sealed class ArRescueTimer
    {
        public enum State { Idle, Running, Saved, Expired, WrongAnswer }

        public double Duration { get; private set; } = ArFreePlayRules.RescueSeconds;
        public double Remaining { get; private set; }
        public State Current { get; private set; } = State.Idle;
        public ArRescueQuestion Question { get; private set; }
        public int WrongAnswers { get; private set; }

        public bool IsRunning { get { return Current == State.Running; } }

        public void Start(ArRescueQuestion question, double durationSeconds = ArFreePlayRules.RescueSeconds)
        {
            if (question == null) throw new ArgumentNullException(nameof(question));
            if (durationSeconds <= 0.0) throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            Question = question;
            Duration = durationSeconds;
            Remaining = durationSeconds;
            WrongAnswers = 0;
            Current = State.Running;
        }

        /// <summary>Advances the countdown. Returns true when it expired during this call.</summary>
        public bool Tick(double dt)
        {
            if (Current != State.Running || dt <= 0.0) return false;
            Remaining -= dt;
            if (Remaining <= 0.0)
            {
                Remaining = 0.0;
                Current = State.Expired;
                return true;
            }
            return false;
        }

        /// <summary>The whole seconds shown on the big counter (10 .. 1, then 0 on expiry).</summary>
        public int DisplaySeconds { get { return Current == State.Expired ? 0 : (int)Math.Ceiling(Remaining - 1e-9); } }

        /// <summary>Submits an answer. A correct answer inside the time saves the attempt; a wrong one ends the rescue.</summary>
        public bool Answer(int optionIndex)
        {
            if (Current != State.Running || Question == null) return false;
            if (optionIndex == Question.CorrectIndex) { Current = State.Saved; return true; }
            WrongAnswers++;
            Current = State.WrongAnswer;
            return false;
        }

        /// <summary>Saves the attempt directly (Level 2: the learner fixed the speed in time).</summary>
        public void MarkSaved() { if (Current == State.Running) Current = State.Saved; }

        public void Cancel() { Current = State.Idle; }
    }
}