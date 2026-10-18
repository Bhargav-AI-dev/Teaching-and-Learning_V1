namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>An evaluator whose run can be ended by the flow (Level 2: the climb ends or the alert times out).</summary>
    public interface ArIExternallyFinishable
    {
        void ForceFinish(bool success, ArMissionOutcome outcome);
    }
}