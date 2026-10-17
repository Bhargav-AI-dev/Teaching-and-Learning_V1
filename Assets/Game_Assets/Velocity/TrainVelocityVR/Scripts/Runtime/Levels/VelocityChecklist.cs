namespace TeachingAndLearning.VelocityVR
{
    public enum VelocityChecklistState { Pending, Done, Failed }

    /// <summary>Small fixed checklist for the objective panel. Version changes only when something changes, so the
    /// panel rebuilds its text rarely.</summary>
    public sealed class VelocityChecklist
    {
        string[] labels = new string[0];
        VelocityChecklistState[] states = new VelocityChecklistState[0];

        public int Count => labels.Length;
        public int Version { get; private set; }

        public void Define(params string[] itemLabels)
        {
            labels = itemLabels;
            states = new VelocityChecklistState[itemLabels.Length];
            Version++;
        }

        public string Label(int i) { return labels[i]; }
        public VelocityChecklistState State(int i) { return states[i]; }

        public void Set(int i, VelocityChecklistState state)
        {
            if (i < 0 || i >= states.Length || states[i] == state) return;
            states[i] = state;
            Version++;
        }

        public void Set(int i, bool done) { Set(i, done ? VelocityChecklistState.Done : VelocityChecklistState.Pending); }
    }
}