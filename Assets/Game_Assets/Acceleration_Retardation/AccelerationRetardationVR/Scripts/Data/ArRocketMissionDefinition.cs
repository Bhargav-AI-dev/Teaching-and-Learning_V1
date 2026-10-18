using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>A level: its kind, control ranges, wording and the ordered list of validated variants (first is canonical).</summary>
    [CreateAssetMenu(menuName = "Teaching & Learning/Acceleration/Mission Definition", fileName = "ArMission")]
    public sealed class ArRocketMissionDefinition : ScriptableObject
    {
        public int level = 1;
        public ArMissionKind kind = ArMissionKind.Acceleration;
        public string title = string.Empty;
        public string objective = string.Empty;
        public string axisStatement = string.Empty;
        public string conceptSuccess = string.Empty;
        /// <summary>True when +s points downward (Level 3).</summary>
        public bool positiveAxisDown;
        public string[] howToSteps = new string[0];
        public string controlName = string.Empty;
        /// <summary>Maximum positive net acceleration of the throttle lever (m/s^2).</summary>
        public double throttleMaxForward = 6.0;
        /// <summary>Maximum retardation of the fine-trim range behind neutral (m/s^2, Level 2).</summary>
        public double throttleMaxTrim = 3.0;
        public List<ArRocketMissionVariant> variants = new List<ArRocketMissionVariant>();

        public ArRocketMissionVariant Canonical { get { return variants.Count > 0 ? variants[0] : null; } }

        public ArRocketMissionVariant Find(string variantId)
        {
            for (int i = 0; i < variants.Count; i++)
                if (variants[i] != null && variants[i].variantId == variantId) return variants[i];
            return null;
        }
    }
}
