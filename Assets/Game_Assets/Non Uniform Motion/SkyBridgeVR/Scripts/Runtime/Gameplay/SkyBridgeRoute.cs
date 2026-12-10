namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Where the final check sends the learner.</summary>
    public enum SkyBridgeRoute
    {
        /// <summary>3/3: topic complete, on to the next topic.</summary>
        TopicComplete,
        /// <summary>2/3: Level 1 stays complete; Levels 2 and 3 again.</summary>
        RepeatFromLevel2,
        /// <summary>0–1/3: all three levels again.</summary>
        RepeatFromLevel1
    }
}
