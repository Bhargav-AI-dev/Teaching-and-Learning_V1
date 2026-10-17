namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Blocking LEVEL COMPLETE popup with the concept explanation, NEXT LEVEL and REPLAY SUCCESS.</summary>
    public sealed class UniformLevelCompletePanel : UniformModalPanel
    {
        public void ShowComplete(UniformMotionLevelDefinition level, string metrics, bool lastLevel)
        {
            Show("LEVEL COMPLETE", "<b>" + level.completeTitle + "</b>\n" + level.completeText + "\n\n<size=75%>" + metrics + "</size>",
                lastLevel ? "FINAL QUESTIONS" : "NEXT LEVEL", "REPLAY SUCCESS");
        }
    }
}