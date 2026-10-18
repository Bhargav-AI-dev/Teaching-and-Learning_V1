namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Free-play flow. Card (mission card, console pick) -> Flying -> (Hover, Alert) -> Evaluation -> Success / Rescue / Failed / Blast,
    /// then back to a Card for the next chance or level. TopicComplete follows a successful Level 3.
    /// </summary>
    public enum ArMissionPhase
    {
        Boot = 0,
        /// <summary>The mission card is showing; the learner prepares the launch (dial, START).</summary>
        Card = 1,
        /// <summary>The simulation is running (launch, climb or descent).</summary>
        Flying = 2,
        /// <summary>Level 2: the rocket hovers with the engine fire on and waits for the climb speed.</summary>
        Hover = 3,
        /// <summary>Level 2: LAUNCH IS FAILING, ten-second countdown with the rescue question.</summary>
        Alert = 4,
        /// <summary>The run has ended; the outcome is being shown.</summary>
        Evaluation = 5,
        /// <summary>Levels 1 and 3: failure rescue question with a ten-second countdown.</summary>
        Rescue = 6,
        /// <summary>A failed attempt with chances left and no blast (Level 1 only).</summary>
        Failed = 7,
        /// <summary>A level has been completed.</summary>
        Success = 8,
        /// <summary>Explosion and the lost-rocket message.</summary>
        Blast = 9,
        TopicComplete = 10
    }
}