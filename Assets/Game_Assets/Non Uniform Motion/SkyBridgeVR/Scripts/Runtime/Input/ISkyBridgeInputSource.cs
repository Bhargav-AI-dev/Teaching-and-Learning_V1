using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>A device adapter: adds this frame's semantic commands. Inactive sources are skipped.</summary>
    public interface ISkyBridgeInputSource
    {
        bool SourceActive { get; }
        void Poll(List<SkyBridgeCommand> commands);
    }
}
