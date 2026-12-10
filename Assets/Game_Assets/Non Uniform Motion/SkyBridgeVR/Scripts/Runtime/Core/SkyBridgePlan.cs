using System;
using System.Collections.Generic;
using TeachingAndLearning.StudentData;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>One level of plan.json: the level's variant ids in play order and whether to show the focus line.
    /// The field names match the earlier Non-Uniform Motion plan format, so an existing plan keeps loading; ids the
    /// Sky Bridge levels do not have are dropped by SkyBridgePlanLoader.</summary>
    [Serializable]
    public sealed class SkyBridgePlanLevel
    {
        public int level;                                   // 0-based
        public List<string> variants = new List<string>();
        public bool focusTip;
    }

    /// <summary>StudentData/students/&lt;id&gt;/non_uniform_motion/plan.json, written by the personalisation agent.</summary>
    [Serializable]
    public sealed class SkyBridgePlan : PlanHeader
    {
        public List<SkyBridgePlanLevel> levels = new List<SkyBridgePlanLevel>();
    }
}
