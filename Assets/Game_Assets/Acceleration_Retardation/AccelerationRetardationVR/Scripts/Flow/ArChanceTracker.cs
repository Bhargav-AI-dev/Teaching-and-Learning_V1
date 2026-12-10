using System;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Two chances per level. A failed attempt uses one; a rescue saves the attempt and uses none. After the last failed chance
    /// the game returns to Level 1 with fresh chances. Plain data and rules, no engine objects.
    /// </summary>
    public sealed class ArChanceTracker
    {
        public const int LevelCount = 3;

        public int Level { get; private set; } = 1;
        public int ChancesUsed { get; private set; }
        public int MaxChances { get; private set; }
        public int RocketsLost { get; private set; }
        public int Rescues { get; private set; }
        public bool TopicComplete { get; private set; }

        public ArChanceTracker(int maxChances = ArFreePlayRules.ChancesPerLevel)
        {
            if (maxChances < 1) throw new ArgumentOutOfRangeException(nameof(maxChances));
            MaxChances = maxChances;
        }

        public int ChancesLeft { get { return MaxChances - ChancesUsed; } }
        /// <summary>1-based number of the attempt the learner is on in this level.</summary>
        public int CurrentChanceNumber { get { return Math.Min(MaxChances, ChancesUsed + 1); } }
        public bool IsLastChance { get { return ChancesLeft <= 1; } }

        public enum FailureResult { RetryAvailable, FinalFailure }

        /// <summary>Records a failed attempt (the rescue did not save it). Returns whether a chance remains.</summary>
        public FailureResult RegisterFailure()
        {
            ChancesUsed++;
            if (ChancesUsed >= MaxChances) return FailureResult.FinalFailure;
            return FailureResult.RetryAvailable;
        }

        /// <summary>A correct rescue answer saves the attempt: nothing is consumed.</summary>
        public void RegisterRescue() { Rescues++; }

        /// <summary>The level was completed. Advances to the next level (or marks the topic complete after Level 3).</summary>
        public void CompleteLevel()
        {
            ChancesUsed = 0;
            if (Level >= LevelCount) { TopicComplete = true; return; }
            Level++;
        }

        /// <summary>After the final failed chance the rocket blasts and the game returns to Level 1.</summary>
        public void BlastAndReturnToLevelOne()
        {
            RocketsLost++;
            Level = 1;
            ChancesUsed = 0;
            TopicComplete = false;
        }

        /// <summary>A lost rocket with chances left: the same level restarts with a new rocket.</summary>
        public void LoseRocketKeepLevel() { RocketsLost++; }

        /// <summary>Starts the lesson at a level (1-3) with fresh chances: a student's planned start.</summary>
        public void StartAt(int level)
        {
            Level = Math.Max(1, Math.Min(LevelCount, level)); ChancesUsed = 0; TopicComplete = false;
        }

        public void RestartAll()
        {
            Level = 1; ChancesUsed = 0; TopicComplete = false;
        }
    }
}