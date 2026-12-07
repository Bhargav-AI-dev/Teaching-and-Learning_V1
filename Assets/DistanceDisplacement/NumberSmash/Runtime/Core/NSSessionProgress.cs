namespace DistanceDisplacement.NumberSmash
{
    /// <summary>In-session progress only (no PlayerPrefs, no files): per level, the questions right first try.</summary>
    public sealed class NSSessionProgress
    {
        readonly bool[] levelComplete = new bool[NSLevelData.LevelCount + 1];
        readonly int[] firstTry = new int[NSLevelData.LevelCount + 1];
        readonly int[] questions = new int[NSLevelData.LevelCount + 1];

        static bool Valid(int level) { return level >= 1 && level <= NSLevelData.LevelCount; }

        public bool IsLevelComplete(int level) { return Valid(level) && levelComplete[level]; }

        public bool AllLevelsComplete
        {
            get { for (int l = 1; l <= NSLevelData.LevelCount; l++) if (!levelComplete[l]) return false; return true; }
        }

        /// <summary>Records a finished level's score (the latest run counts).</summary>
        public void MarkLevelComplete(int level, int rightFirstTry, int questionCount)
        {
            if (!Valid(level)) return;
            levelComplete[level] = true;
            firstTry[level] = rightFirstTry;
            questions[level] = questionCount;
        }

        public int FirstTry(int level) { return Valid(level) ? firstTry[level] : 0; }
        public int Questions(int level) { return Valid(level) ? questions[level] : 0; }

        /// <summary>"2 / 2" or "-" when not played.</summary>
        public string ScoreText(int level) { return IsLevelComplete(level) ? firstTry[level] + " / " + questions[level] : "-"; }
    }
}
